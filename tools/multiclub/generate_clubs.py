"""Generate extra clubs for the multi-club demo as uSync files.

Each generated club is a clone of the Havnebyen FC site (its "Havnebyen FC" content tree): its own root node with
its own hostnames, colors and crest, its own entry under "Klubber" so match results count for it, and the same
document types and templates. The club also gets its own media folder with a copy of every image in Havnebyen's
(each with its own file, so deleting one club's media never removes another club's file). Havnebyen is set up
exactly like a generated club, so no club is special. The opponent clubs
under "Klubber" and their crests in the "Clubs" media folder stay shared.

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
import shutil
import sys
import uuid
from dataclasses import dataclass
from pathlib import Path

REPO = Path(__file__).resolve().parents[2]
SITE = REPO / "src" / "FootballClub"
USYNC = SITE / "uSync" / "v17"
MEDIA_ROOT = SITE / "wwwroot" / "media"
CREST_FOLDER = "club-crests"
CLUB_MEDIA_FOLDER = "club-media"  # wwwroot/media/club-media/<slug>/<file>

sys.path.insert(0, str(REPO / "tools" / "media"))
from generate_media import CHALK, Club as CrestClub, crest  # noqa: E402

NAMESPACE = uuid.UUID("6f1c7f0e-5b8e-4d3a-9b8a-2a1f0c5d7e11")
PREFIX = "club-"  # every generated file name starts with this, so reruns can clean up

HOME_KEY = "f1d69048-6823-48db-bcfa-ad0f9dc80c9b"  # the Havnebyen FC root node
HOME_ALIAS = "HavnebyenFC"
HOME_SLUG = "havnebyen-fc"
# Local development first (the console listing links to it), then live and dev on Umbraco Cloud.
# DNS has wildcard CNAMEs *.clubs.cloud.bergmania.dk (live) and *.clubs.dev.cloud.bergmania.dk (dev) -> dns.umbraco.io; each hostname is still added in the Cloud portal.
HOSTS = ["localhost:44389", "localhost:27424", "clubs.cloud.bergmania.dk", "clubs.dev.cloud.bergmania.dk"]
OWN_CLUB_KEY = "67584806-215d-4169-a5af-43dbc766bada"  # Klubber/Havnebyen FC
HOME_LOGO_MEDIA_KEYS = ("48409dbb-1095-44e6-9907-cd9b138826af", "143bc92d-b2dd-4d85-9d87-e5a110ab850c")
EMPTY_KEY = "00000000-0000-0000-0000-000000000000"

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
        text = file.read_text(encoding="utf-8-sig")
        if file.name.startswith(PREFIX) or "<Empty " in text:  # uSync delete markers hold no item
            continue
        key = re.search(r'<Content Key="([^"]+)"', text).group(1).lower()
        parent = re.search(r'<Parent Key="([^"]+)"', text).group(1).lower()
        items[key] = (file, parent, text)
    return items


def read_media() -> dict[str, tuple[Path, str, str]]:
    """Returns key -> (file, parent key, text) for every media item uSync has, except generated ones."""
    items = {}
    for file in sorted((USYNC / "Media").glob("*.config")):
        text = file.read_text(encoding="utf-8-sig")
        if file.name.startswith(PREFIX) or "<Empty " in text:  # uSync delete markers hold no item
            continue
        key = re.search(r'<Media Key="([^"]+)"', text).group(1).lower()
        parent = re.search(r'<Parent Key="([^"]+)"', text).group(1).lower()
        items[key] = (file, parent, text)
    return items


HOME_MEDIA_FOLDER_KEY = str(uuid.uuid5(NAMESPACE, f"media-root:{HOME_KEY}"))
HOME_CREST_KEY = "a1a072ab-4090-49e3-81c5-e5a32c0bd759"


def site_media(media: dict[str, tuple[Path, str, str]]) -> list[str]:
    """The media each club gets a copy of: everything in Havnebyen's media folder except its crest and the home
    logos (the club's own crest replaces them). Parents come before their children."""
    skip = {HOME_MEDIA_FOLDER_KEY, HOME_CREST_KEY, *HOME_LOGO_MEDIA_KEYS}
    return [k for k in subtree(media, HOME_MEDIA_FOLDER_KEY) if k not in skip]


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


def block_keys(text: str, new_key) -> dict[str, str]:
    """Block and media-picker entries carry their own instance keys; give each clone its own. The block layout and
    expose lists refer to the same keys as contentKey/settingsKey, so the mapping is applied to the whole node."""
    return {m.group(2).lower(): new_key(m.group(2)) for m in BLOCK_KEY.finditer(text)}


def rename(text: str, club: GeneratedClub) -> str:
    compact = ascii_fold(club.name).lower().replace(" ", "")
    return text.replace("Havnebyen FC", club.name).replace("havnebyenfc", compact).replace("Havnebyen", club.town)


def clone_content(club: GeneratedClub, items, tree: list[str], media_keys: list[str]) -> dict[str, str]:
    files = {}
    crest_key = club.key("crest")
    mapping = {key: club.key(key) for key in tree + media_keys}
    mapping[OWN_CLUB_KEY] = club.key(OWN_CLUB_KEY)
    mapping.update({key: crest_key for key in HOME_LOGO_MEDIA_KEYS})

    for key in tree:
        file, _, text = items[key]
        text = remap(text, mapping | block_keys(text, lambda g: club.key("block:" + key + g))).replace(f"<Path>/{HOME_ALIAS}", f"<Path>/{club.alias}")
        text = rename(text, club)
        if key == HOME_KEY:
            # rename() has already given the root node the club's name.
            text = text.replace("<SortOrder>1</SortOrder>", f"<SortOrder>{10 + club.number}</SortOrder>", 1)
            text = re.sub(r"(<accentColor>\s*<Value><!\[CDATA\[)[^\]]*", rf"\g<1>{club.accent}", text, count=1)
            text = re.sub(r"(<primaryColor>\s*<Value><!\[CDATA\[)[^\]]*", rf"\g<1>{club.primary}", text, count=1)
        files[f"Content/{PREFIX}{club.number:03d}-{file.name.replace('havnebyen-fc', club.slug)}"] = text

    file, _, text = items[OWN_CLUB_KEY]
    text = remap(text, {OWN_CLUB_KEY: club.key(OWN_CLUB_KEY), "a1a072ab-4090-49e3-81c5-e5a32c0bd759": crest_key}
                 | block_keys(text, lambda g: club.key("block:club" + g)))
    text = rename(text, club).replace(f"<Path>/Klubber/{club.town}FC", f"<Path>/Klubber/{club.alias}")
    text = text.replace("<SortOrder>0</SortOrder>", f"<SortOrder>{10 + club.number}</SortOrder>")
    files[f"Content/{PREFIX}{club.number:03d}-klub.config"] = text
    return files


def media_item(key: str, name: str, parent_key: str, parent_name: str, path: str, level: int, content_type: str,
               sort_order: int, properties: str) -> str:
    return f"""\ufeff<?xml version="1.0" encoding="utf-8"?>
<Media Key="{key}" Alias="{name}" Level="{level}">
  <Info>
    <Parent Key="{parent_key}">{parent_name}</Parent>
    <Path>{path}</Path>
    <Trashed>false</Trashed>
    <ContentType>{content_type}</ContentType>
    <CreateDate>2026-12-14T09:00:00</CreateDate>
    <NodeName Default="{name}" />
    <SortOrder>{sort_order}</SortOrder>
  </Info>
{properties}
</Media>"""


def image_properties(src: str) -> str:
    return f"""  <Properties>
    <umbracoFile>
      <Value><![CDATA[{{
  "src": "{src}"
}}]]></Value>
    </umbracoFile>
  </Properties>"""


def media_root_key(club: GeneratedClub) -> str:
    """Derived from the club's root node key, the same way Features/Clubs/ClubMediaFolder.cs does, so the site
    finds a club's media folder by key and never by a name an editor could change."""
    return str(uuid.uuid5(NAMESPACE, f"media-root:{club.key(HOME_KEY)}"))


def alias_of(text: str) -> str:
    return re.search(r' Alias="([^"]*)"', text).group(1)


def clone_media(club: GeneratedClub, media, media_keys: list[str], file_dir: Path) -> dict[str, str]:
    """The club's own media folder: its crest plus a copy of every site image, each with its own file."""
    root_key = media_root_key(club)
    files = {
        f"Media/{PREFIX}{club.number:03d}-media-root.config": media_item(
            root_key, club.name, EMPTY_KEY, "", f"/{club.alias}", 1, "Folder", 100 + club.number, "  <Properties />"),
        f"Media/{PREFIX}{club.number:03d}-crest.config": media_item(
            club.key("crest"), f"{club.name} crest", root_key, club.name, f"/{club.alias}/Crest", 2, "Image", 0,
            image_properties(f"/media/{CREST_FOLDER}/{club.slug}.png")),
    }
    for key in media_keys:
        file, parent, text = media[key]
        new_parent = root_key if parent == HOME_MEDIA_FOLDER_KEY else club.key(parent)
        parent_name = club.name if parent == HOME_MEDIA_FOLDER_KEY else alias_of(media[parent][2])
        text = text.replace(f'<Media Key="{key}"', f'<Media Key="{club.key(key)}"', 1)
        text = re.sub(r'<Parent Key="[^"]*">[^<]*</Parent>', f'<Parent Key="{new_parent}">{parent_name}</Parent>',
                      text, count=1)
        text = text.replace(f"<Path>/{HOME_ALIAS}/", f"<Path>/{club.alias}/", 1)
        src = re.search(r'"src":\s*"(/media/[^"]+)"', text)
        if src:
            name = src.group(1).rsplit("/", 1)[1]
            shutil.copyfile(SITE / "wwwroot" / src.group(1).lstrip("/"), file_dir / name)
            text = text.replace(src.group(1), f"/media/{CLUB_MEDIA_FOLDER}/{club.slug}/{name}")
        files[f"Media/{PREFIX}{club.number:03d}-{file.name}"] = rename(text, club)
    return files


def domain_names(slug: str, hosts: list[str]) -> list[tuple[str, str]]:
    return [(f"{slug}.{host}{path}", culture) for host in hosts for path, culture in (("", "da-DK"), ("/en", "en-US"))]


def domain_item(key: str, name: str, culture: str, root_key: str, root_alias: str) -> str:
    return f"""﻿<?xml version="1.0" encoding="utf-8"?>
<Domain Key="{key}" Alias="{name}">
  <Info>
    <IsWildcard>false</IsWildcard>
    <Language>{culture}</Language>
    <Root Key="{root_key}">/{root_alias}</Root>
  </Info>
</Domain>"""


def domains(club: GeneratedClub, hosts: list[str]) -> dict[str, str]:
    return {f"Domains/{PREFIX}{club.number:03d}-{re.sub(r'[^a-z0-9]+', '-', name)}.config":
            domain_item(club.key("domain:" + name), name, culture, club.key(HOME_KEY), club.alias)
            for name, culture in domain_names(club.slug, hosts)}


def home_domains(hosts: list[str]) -> dict[str, str]:
    """Havnebyen FC is a club like the others, so it gets the same hostnames as the generated clubs."""
    return {f"Domains/{HOME_SLUG}-{re.sub(r'[^a-z0-9]+', '-', name.removeprefix(HOME_SLUG + '.'))}_{culture.lower()}.config":
            domain_item(str(uuid.uuid5(NAMESPACE, f"havnebyen-domain:{name}")), name, culture, HOME_KEY, HOME_ALIAS)
            for name, culture in domain_names(HOME_SLUG, hosts)}


def main() -> None:
    parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    parser.add_argument("--count", type=int, default=100)
    parser.add_argument("--hosts", default=",".join(HOSTS),
                        help="comma-separated host[:port] suffixes; each club gets <slug>.<host> and <slug>.<host>/en")
    args = parser.parse_args()

    for folder in ("Content", "Media", "Domains"):
        for old in (USYNC / folder).glob(f"{PREFIX}*.config"):
            old.unlink()
    for old in (USYNC / "Domains").glob(f"{HOME_SLUG}-*.config"):
        old.unlink()
    crest_dir = MEDIA_ROOT / CREST_FOLDER
    for old in crest_dir.glob("*.png"):
        old.unlink()
    crest_dir.mkdir(parents=True, exist_ok=True)
    shutil.rmtree(MEDIA_ROOT / CLUB_MEDIA_FOLDER, ignore_errors=True)

    items = read_content()
    tree = subtree(items, HOME_KEY)
    media = read_media()
    media_keys = site_media(media)
    hosts = [h.strip() for h in args.hosts.split(",") if h.strip()]
    written = 0
    for club in clubs(args.count):
        file_dir = MEDIA_ROOT / CLUB_MEDIA_FOLDER / club.slug
        file_dir.mkdir(parents=True, exist_ok=True)
        files = clone_content(club, items, tree, media_keys)
        files.update(clone_media(club, media, media_keys, file_dir))
        files.update(domains(club, hosts))
        for rel, text in files.items():
            (USYNC / rel).write_text(text, encoding="utf-8")
        written += len(files)
        crest(CrestClub(club.initials, rgb(club.primary), CHALK, club.stripe), 97, 160) \
            .save(crest_dir / f"{club.slug}.png", optimize=True)
        print(f"{club.number:3d} {club.name:<22} http://{club.slug}.{hosts[0]}/  {club.primary} {club.accent}")

    for rel, text in home_domains(hosts).items():
        (USYNC / rel).write_text(text, encoding="utf-8")
        written += 1

    leftovers = set(tree) | {OWN_CLUB_KEY, HOME_MEDIA_FOLDER_KEY, HOME_CREST_KEY} | set(media_keys) | set(HOME_LOGO_MEDIA_KEYS)
    for rel in [*(USYNC / "Content").glob(f"{PREFIX}*.config"), *(USYNC / "Media").glob(f"{PREFIX}*.config")]:
        found = {g.lower() for g in GUID.findall(rel.read_text(encoding="utf-8"))} & leftovers
        if found:
            raise SystemExit(f"{rel.name} still points at the original site: {sorted(found)}")
    print(f"Wrote {written} uSync files and {args.count} crests for {args.count} clubs.")


if __name__ == "__main__":
    main()
