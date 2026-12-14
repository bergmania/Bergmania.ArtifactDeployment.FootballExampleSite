"""Generate extra clubs for the multi-club demo as uSync files.

Each generated club is a clone of the Havnebyen FC site (the "Forside" content tree): its own root node with
its own hostnames, colors and crest, its own entry under "Klubber" so match results count for it, and the same
document types and templates. The opponent clubs under "Klubber" stay shared.

Every key is derived from the club number and the original key (UUID v5), so running the script again gives
the same files. Files it wrote before are removed first, so changing --count also removes clubs.

Run from the repository root:  python3 tools/multiclub/generate_clubs.py [--count 100]
Requires Pillow (pip install pillow), like tools/media/generate_media.py, whose crest drawing it reuses.
Club and town names are made up from word parts. Any match with a real club is accidental.
"""

from __future__ import annotations

import argparse
import colorsys
import re
import sys
import uuid
from dataclasses import dataclass
from pathlib import Path

REPO = Path(__file__).resolve().parents[2]
SITE = REPO / "src" / "FootballClub"
USYNC = SITE / "uSync" / "v17"
MEDIA_ROOT = SITE / "wwwroot" / "media"
CREST_FOLDER = "club-crests"

sys.path.insert(0, str(REPO / "tools" / "media"))
from generate_media import CHALK, Club as CrestClub, crest  # noqa: E402

NAMESPACE = uuid.UUID("6f1c7f0e-5b8e-4d3a-9b8a-2a1f0c5d7e11")
PREFIX = "club-"  # every generated file name starts with this, so reruns can clean up

HOME_KEY = "f1d69048-6823-48db-bcfa-ad0f9dc80c9b"  # Forside, the Havnebyen FC root
OWN_CLUB_KEY = "67584806-215d-4169-a5af-43dbc766bada"  # Klubber/Havnebyen FC
CLUB_MEDIA_FOLDER_KEY = "e19f4814-d3eb-4a32-8fa9-87bbb824c963"  # media folder "Clubs"
HOME_LOGO_MEDIA_KEYS = ("48409dbb-1095-44e6-9907-cd9b138826af", "143bc92d-b2dd-4d85-9d87-e5a110ab850c")

TOWN_STARTS = ["Ege", "Bøge", "Lyng", "Sand", "Kær", "Mose", "Hede", "Bakke", "Dal", "Ravn", "Ørne", "Ulve",
               "Hjorte", "Rønne", "Kilde", "Sø", "Elle", "Pile", "Tjørne", "Hassel"]
TOWN_ENDS = ["by", "lund", "holm", "strup", "sted", "rup", "vig", "høj"]
CLUB_SUFFIXES = ["FC", "IF", "BK", "Boldklub", "United", "IK", "GIF", "SK"]
STRIPES = ["band", "split", "chevron", "hoop", "cross"]
GUID = re.compile(r"[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}")
BLOCK_KEY = re.compile(r'("key":\s*")(' + GUID.pattern + ')(")')


@dataclass(frozen=True)
class GeneratedClub:
    number: int
    town: str
    name: str
    slug: str
    primary: str
    accent: str
    stripe: str

    @property
    def alias(self) -> str:
        return re.sub(r"[^A-Za-z0-9]", "", ascii_fold(self.name))

    @property
    def initials(self) -> str:
        return (self.town[0] + "".join(w[0] for w in self.name.split()[1:])).upper()[:3]

    def key(self, original: str) -> str:
        return str(uuid.uuid5(NAMESPACE, f"club-{self.number}:{original.lower()}"))


def ascii_fold(value: str) -> str:
    return value.replace("æ", "ae").replace("ø", "oe").replace("å", "aa") \
        .replace("Æ", "Ae").replace("Ø", "Oe").replace("Å", "Aa")


def hex_color(h: float, l: float, s: float) -> str:
    r, g, b = colorsys.hls_to_rgb(h, l, s)
    return "#{:02x}{:02x}{:02x}".format(round(r * 255), round(g * 255), round(b * 255))


def rgb(value: str) -> tuple[int, int, int]:
    return tuple(int(value[i:i + 2], 16) for i in (1, 3, 5))  # type: ignore[return-value]


def clubs(count: int) -> list[GeneratedClub]:
    result = []
    for n in range(count):
        start = TOWN_STARTS[n % len(TOWN_STARTS)]
        end = TOWN_ENDS[(n // len(TOWN_STARTS) + n) % len(TOWN_ENDS)]
        town = start + end
        name = f"{town} {CLUB_SUFFIXES[(n * 3) % len(CLUB_SUFFIXES)]}"
        hue = (n * 0.618034) % 1.0
        primary = hex_color(hue, 0.32, 0.65)  # dark enough for white text
        accent = hex_color((hue + 0.45) % 1.0, 0.55, 0.85)
        slug = re.sub(r"[^a-z0-9]+", "-", ascii_fold(name).lower()).strip("-")
        result.append(GeneratedClub(n + 1, town, name, slug, primary, accent, STRIPES[n % len(STRIPES)]))
    if len({c.slug for c in result}) != len(result):
        raise SystemExit("Club names are not unique; extend the word lists.")
    return result


def read_content() -> dict[str, tuple[Path, str, str]]:
    """Returns key -> (file, parent key, text) for every content item uSync has."""
    items = {}
    for file in sorted((USYNC / "Content").glob("*.config")):
        if file.name.startswith(PREFIX):
            continue
        text = file.read_text(encoding="utf-8-sig")
        key = re.search(r'<Content Key="([^"]+)"', text).group(1).lower()
        parent = re.search(r'<Parent Key="([^"]+)"', text).group(1).lower()
        items[key] = (file, parent, text)
    return items


def subtree(items: dict[str, tuple[Path, str, str]], root: str) -> list[str]:
    keys = [root]
    for key in keys:
        keys.extend(k for k, (_, parent, _) in items.items() if parent == key)
    return keys


def remap(text: str, mapping: dict[str, str]) -> str:
    text = GUID.sub(lambda m: mapping.get(m.group(0).lower(), m.group(0)), text)
    # Content pickers store compact udis: umb://document/<32 hex>.
    text = re.sub(r"umb://document/([0-9a-f]{32})",
                  lambda m: "umb://document/" + mapping.get(str(uuid.UUID(m.group(1))), str(uuid.UUID(m.group(1)))).replace("-", ""),
                  text)
    return text


def rename(text: str, club: GeneratedClub) -> str:
    compact = ascii_fold(club.name).lower().replace(" ", "")
    return text.replace("Havnebyen FC", club.name).replace("havnebyenfc", compact).replace("Havnebyen", club.town)


def clone_content(club: GeneratedClub, items, tree: list[str]) -> dict[str, str]:
    files = {}
    crest_key = club.key("crest")
    mapping = {key: club.key(key) for key in tree}
    mapping[OWN_CLUB_KEY] = club.key(OWN_CLUB_KEY)
    mapping.update({key: crest_key for key in HOME_LOGO_MEDIA_KEYS})

    for key in tree:
        file, _, text = items[key]
        # Block and media-picker entries carry their own instance keys; give each clone its own.
        text = BLOCK_KEY.sub(lambda m: m.group(1) + club.key("block:" + key + m.group(2)) + m.group(3), text)
        text = rename(remap(text, mapping), club)
        text = text.replace("<Path>/Forside", f"<Path>/{club.alias}")
        if key == HOME_KEY:
            text = text.replace('Alias="Forside"', f'Alias="{club.name}"')
            text = re.sub(r"<NodeName Default=\"Forside\">.*?</NodeName>",
                          f'<NodeName Default="{club.name}">\n      <Name Culture="da-DK">{club.name}</Name>\n'
                          f'      <Name Culture="en-US">{club.name}</Name>\n    </NodeName>',
                          text, flags=re.S)
            text = text.replace("<SortOrder>1</SortOrder>", f"<SortOrder>{10 + club.number}</SortOrder>", 1)
            text = text.replace("  <Properties>\n",
                                "  <Properties>\n"
                                f"    <accentColor>\n      <Value><![CDATA[{club.accent}]]></Value>\n    </accentColor>\n"
                                f"    <primaryColor>\n      <Value><![CDATA[{club.primary}]]></Value>\n    </primaryColor>\n", 1)
        files[f"Content/{PREFIX}{club.number:03d}-{file.name.replace('havnebyen-fc', club.slug)}"] = text

    file, _, text = items[OWN_CLUB_KEY]
    text = BLOCK_KEY.sub(lambda m: m.group(1) + club.key("block:club" + m.group(2)) + m.group(3), text)
    text = remap(text, {OWN_CLUB_KEY: club.key(OWN_CLUB_KEY), "a1a072ab-4090-49e3-81c5-e5a32c0bd759": crest_key})
    text = rename(text, club).replace(f"<Path>/Klubber/{club.town}FC", f"<Path>/Klubber/{club.alias}")
    text = text.replace("<SortOrder>0</SortOrder>", f"<SortOrder>{10 + club.number}</SortOrder>")
    files[f"Content/{PREFIX}{club.number:03d}-klub.config"] = text
    return files


def crest_media(club: GeneratedClub) -> str:
    return f"""﻿<?xml version="1.0" encoding="utf-8"?>
<Media Key="{club.key('crest')}" Alias="{club.name}" Level="2">
  <Info>
    <Parent Key="{CLUB_MEDIA_FOLDER_KEY}">Clubs</Parent>
    <Path>/Clubs/{club.alias}</Path>
    <Trashed>false</Trashed>
    <ContentType>Image</ContentType>
    <CreateDate>2026-12-14T09:00:00</CreateDate>
    <NodeName Default="{club.name}" />
    <SortOrder>{10 + club.number}</SortOrder>
  </Info>
  <Properties>
    <umbracoFile>
      <Value><![CDATA[{{
  "src": "/media/{CREST_FOLDER}/{club.slug}.png"
}}]]></Value>
    </umbracoFile>
  </Properties>
</Media>"""


def domains(club: GeneratedClub, hosts: list[str]) -> dict[str, str]:
    files = {}
    for host in hosts:
        for path, culture in (("", "da-DK"), ("/en", "en-US")):
            name = f"{club.slug}.{host}{path}"
            files[f"Domains/{PREFIX}{club.number:03d}-{re.sub(r'[^a-z0-9]+', '-', name)}.config"] = \
                f"""﻿<?xml version="1.0" encoding="utf-8"?>
<Domain Key="{club.key('domain:' + name)}" Alias="{name}">
  <Info>
    <IsWildcard>false</IsWildcard>
    <Language>{culture}</Language>
    <Root Key="{club.key(HOME_KEY)}">/{club.alias}</Root>
  </Info>
</Domain>"""
    return files


def main() -> None:
    parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    parser.add_argument("--count", type=int, default=100)
    parser.add_argument("--hosts", default="localhost:44389,localhost:27424",
                        help="comma-separated host[:port] suffixes; each club gets <slug>.<host> and <slug>.<host>/en")
    args = parser.parse_args()

    for folder in ("Content", "Media", "Domains"):
        for old in (USYNC / folder).glob(f"{PREFIX}*.config"):
            old.unlink()
    crest_dir = MEDIA_ROOT / CREST_FOLDER
    for old in crest_dir.glob("*.png"):
        old.unlink()
    crest_dir.mkdir(parents=True, exist_ok=True)

    items = read_content()
    tree = subtree(items, HOME_KEY)
    hosts = [h.strip() for h in args.hosts.split(",") if h.strip()]
    written = 0
    for club in clubs(args.count):
        files = clone_content(club, items, tree)
        files[f"Media/{PREFIX}{club.number:03d}-crest.config"] = crest_media(club)
        files.update(domains(club, hosts))
        for rel, text in files.items():
            (USYNC / rel).write_text(text, encoding="utf-8")
        written += len(files)
        crest(CrestClub(club.initials, rgb(club.primary), CHALK, club.stripe), 97, 160) \
            .save(crest_dir / f"{club.slug}.png", optimize=True)
        print(f"{club.number:3d} {club.name:<22} http://{club.slug}.{hosts[0]}/  {club.primary} {club.accent}")

    leftovers = set(tree) | {OWN_CLUB_KEY}
    for rel in (USYNC / "Content").glob(f"{PREFIX}*.config"):
        found = {g.lower() for g in GUID.findall(rel.read_text(encoding="utf-8"))} & leftovers
        if found:
            raise SystemExit(f"{rel.name} still points at the original site: {sorted(found)}")
    print(f"Wrote {written} uSync files and {args.count} crests for {args.count} clubs.")


if __name__ == "__main__":
    main()
