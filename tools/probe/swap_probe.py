"""Watch a site through a deployment or slot swap and record who answered every request.
Stop it with Ctrl+C or SIGTERM.

Usage:
    python3 tools/probe/swap_probe.py run URL LOG.jsonl [--rate 4] [--marker REGEX]
    python3 tools/probe/swap_probe.py analyze LOG.jsonl

`run` sends RATE requests a second until stopped (Ctrl+C) and writes one JSON line per response:
  t        local time the request started
  status   HTTP status, or "ERR <type>" for timeouts, resets and DNS failures
  ms       total time, including reading the body
  ip       the address the connection went to
  version  the first match of --marker in the body, to tell the old and new build apart
           (default: the stylesheet and its cache buster, e.g. "club.css?v=8e62377a")
  instance the App Service instance from the ARRAffinity cookie, when the platform sets one
  h        response headers that say where the answer came from (server, x-powered-by, ...)
Non-200 answers also get every header and the first 2 KB of the body, so a 503 shows whether the
app, IIS/ARR or a proxy in front produced it.

`analyze` prints status counts, every switch of version and instance, and the full detail of
every non-200 answer.
"""
from __future__ import annotations

import argparse
import http.client
import json
import re
import signal
import ssl
import sys
import threading
import time
from collections import Counter
from datetime import datetime
from urllib.parse import urlsplit

TIMEOUT = 15
KEEP_HEADERS = (
    "server", "x-powered-by", "x-aspnet-version", "x-azure-ref", "x-ms-request-id", "x-cache",
    "x-served-by", "via", "age", "cf-ray", "cf-cache-status", "retry-after", "content-length",
)
DEFAULT_MARKER = r"/assets/css/[a-z]+\.css\?v=[^\"&]+"


def now() -> str:
    return datetime.now().strftime("%H:%M:%S.%f")[:-3]


class Probe:
    def __init__(self, url: str, log: str, marker: str) -> None:
        parts = urlsplit(url)
        self.https = parts.scheme == "https"
        self.host = parts.hostname or ""
        self.port = parts.port
        self.path = (parts.path or "/") + (f"?{parts.query}" if parts.query else "")
        self.log = log
        self.marker = re.compile(marker.encode())
        self.lock = threading.Lock()
        self.context = ssl.create_default_context()

    def write(self, record: dict) -> None:
        line = json.dumps(record, ensure_ascii=False)
        with self.lock, open(self.log, "a", encoding="utf-8") as f:
            f.write(line + "\n")

    def once(self) -> None:
        record: dict = {"t": now()}
        started = time.monotonic()
        conn = (http.client.HTTPSConnection(self.host, self.port, timeout=TIMEOUT, context=self.context)
                if self.https else http.client.HTTPConnection(self.host, self.port, timeout=TIMEOUT))
        try:
            # A fresh connection per request, so every request goes through the load balancer again.
            conn.request("GET", self.path, headers={
                "User-Agent": "swap-probe", "Cache-Control": "no-cache", "Connection": "close"})
            record["ip"] = conn.sock.getpeername()[0] if conn.sock else None
            response = conn.getresponse()
            body = response.read()
            record["status"] = response.status
            headers = {k.lower(): v for k, v in response.getheaders()}
            record["h"] = {k: headers[k] for k in KEEP_HEADERS if k in headers}
            cookies = response.headers.get_all("set-cookie") or []
            affinity = next((c.split(";")[0].split("=", 1)[1] for c in cookies
                             if c.lower().startswith("arraffinity=")), None)
            if affinity:
                record["instance"] = affinity[:12]
            match = self.marker.search(body)
            record["version"] = match.group(0).decode(errors="replace").rsplit("/", 1)[-1] if match else None
            if response.status != 200:
                # Cookie values are left out of the log; their names are kept.
                record["headers"] = {k: v for k, v in headers.items() if k != "set-cookie"}
                record["set_cookie"] = [c.split(";")[0].split("=")[0] for c in cookies]
                record["body"] = body[:2048].decode(errors="replace")
        except Exception as e:  # timeouts, resets, DNS
            record["status"] = f"ERR {type(e).__name__}: {e}"
        finally:
            conn.close()
        record["ms"] = round((time.monotonic() - started) * 1000)
        self.write(record)

    def run(self, rate: float) -> None:
        # Stop cleanly on Ctrl+C and on kill/TaskStop (SIGTERM); background shells ignore SIGINT.
        signal.signal(signal.SIGTERM, signal.default_int_handler)
        self.write({"t": now(), "start": f"{'https' if self.https else 'http'}://{self.host}{self.path}", "rate": rate})
        interval = 1 / rate
        next_tick = time.monotonic()
        try:
            while True:
                threading.Thread(target=self.once, daemon=True).start()
                next_tick += interval
                time.sleep(max(0.0, next_tick - time.monotonic()))
        except KeyboardInterrupt:
            time.sleep(TIMEOUT)  # let requests in flight finish
            self.write({"t": now(), "stop": True})


def analyze(path: str) -> None:
    records = [json.loads(line) for line in open(path, encoding="utf-8") if line.strip()]
    hits = sorted((r for r in records if "status" in r), key=lambda r: r["t"])
    if not hits:
        print("No responses logged.")
        return

    print(f"{hits[0]['t']} to {hits[-1]['t']}, {len(hits)} responses")
    print("Status:", dict(Counter(str(r["status"]) for r in hits)))
    slow = [r for r in hits if r.get("status") == 200 and r["ms"] > 1000]
    if slow:
        worst = max(slow, key=lambda r: r["ms"])
        print(f"Over 1 s: {len(slow)} (from {slow[0]['t']} to {slow[-1]['t']}, slowest {worst['ms']} ms at {worst['t']})")

    for key in ("version", "instance", "ip"):
        print(f"\n{key} switches:")
        last = object()
        for r in hits:
            if r.get("status") != 200 and key == "version":
                continue
            if r.get(key) != last:
                print(f"  {r['t']}  {r.get(key)}")
                last = r.get(key)

    failures = [r for r in hits if r.get("status") != 200]
    print(f"\nNon-200 answers: {len(failures)}")
    seen: set[str] = set()
    for r in failures:
        print(f"  {r['t']}  {r['status']}  {r['ms']} ms  ip={r.get('ip')}  instance={r.get('instance')}")
        # Headers like date and cf-ray change on every answer; compare on the ones that say who answered.
        h = r.get("headers") or {}
        detail = json.dumps([r["status"], [h.get(k) for k in ("server", "x-powered-by", "content-type")],
                             " ".join((r.get("body") or "").split())[:400]], ensure_ascii=False)
        if detail not in seen:  # print each distinct answer once
            seen.add(detail)
            for k, v in (r.get("headers") or {}).items():
                print(f"      {k}: {v}")
            if r.get("body"):
                print("      body: " + " ".join(r["body"].split())[:400])
            if r.get("set_cookie"):
                print("      set-cookie names: " + ", ".join(r["set_cookie"]))


def main() -> None:
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    sub = parser.add_subparsers(dest="command", required=True)
    run = sub.add_parser("run")
    run.add_argument("url")
    run.add_argument("log")
    run.add_argument("--rate", type=float, default=4)
    run.add_argument("--marker", default=DEFAULT_MARKER)
    show = sub.add_parser("analyze")
    show.add_argument("log")
    args = parser.parse_args()
    if args.command == "run":
        Probe(args.url, args.log, args.marker).run(args.rate)
    else:
        analyze(args.log)


if __name__ == "__main__":
    sys.exit(main())
