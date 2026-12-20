#!/usr/bin/env bash
# Asks for every club's front page, in both languages, once, so the first visitors after a swap don't wait while
# Umbraco renders and caches each page for the first time. The clubs' hostnames come from the uSync domains in the
# checkout: every domain under the same parent as the given club URL (havnebyen-fc.clubs.cloud.bergmania.dk gives
# *.clubs.cloud.bergmania.dk). At most 8 requests a second, one at a time. It never fails the job.
#   warm-up.sh https://havnebyen-fc.clubs.cloud.bergmania.dk
set -uo pipefail
club_url="${1%/}"
host="${club_url#*://}"
parent="${host#*.}"
domains_dir="$(dirname "$0")/../../src/FootballClub/uSync/v17/Domains"

if [ -z "$parent" ] || [ "$parent" = "$host" ] || [ ! -d "$domains_dir" ]; then
  echo "::warning::Can't work out the clubs to warm up from '$club_url'. Skipping."
  exit 0
fi

# Wait for the site to answer ready, as the tests do.
for i in $(seq 1 36); do
  code=$(curl -s -o /dev/null -w '%{http_code}' --max-time 10 "$club_url/umbraco/api/health/ready" || true)
  [ "$code" = "200" ] && break
  sleep 5
done

parent_pattern="${parent//./\\.}"
mapfile -t urls < <(grep -ho 'Alias="[^"]*"' "$domains_dir"/*.config \
  | sed -E 's/^Alias="//; s/"$//' \
  | grep -E "^[a-z0-9-]+\.${parent_pattern}(/[a-z-]+)?$" \
  | sort -u \
  | sed -E 's|^|https://|; s|$|/|')

if [ "${#urls[@]}" = 0 ]; then
  echo "::warning::No club domains under $parent in uSync. Skipping."
  exit 0
fi

slow=0; failed=0; start=$(date +%s)
for url in "${urls[@]}"; do
  result=$(curl -s -o /dev/null -w '%{http_code} %{time_total}' --max-time 60 "$url" || echo "000 0")
  code="${result% *}"; seconds="${result#* }"
  [ "$code" = "200" ] || { failed=$((failed + 1)); echo "$code $url"; }
  awk "BEGIN { exit !($seconds > 1) }" && slow=$((slow + 1))
  sleep 0.125
done

summary="Warmed up ${#urls[@]} club front pages in $(( $(date +%s) - start )) s: $slow took over a second, $failed didn't answer 200."
echo "$summary"
[ -n "${GITHUB_STEP_SUMMARY:-}" ] && echo "$summary" >> "$GITHUB_STEP_SUMMARY"
exit 0
