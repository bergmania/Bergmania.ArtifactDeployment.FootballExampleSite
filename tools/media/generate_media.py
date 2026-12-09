"""Generate the demo site's media files.

Every image under src/FootballClub/wwwroot/media is drawn by this script from simple shapes, so the
repository can ship them under its own license. Nothing here depicts a real person, club or brand.
Paths and pixel sizes match the media items in uSync, so the content keeps pointing at the same files.

Run from the repository root:  python3 tools/media/generate_media.py
Requires Pillow (pip install pillow). Text uses Pillow's bundled Aileron font (CC0).
"""

from __future__ import annotations

import math
import random
from dataclasses import dataclass
from pathlib import Path

from PIL import Image, ImageDraw, ImageFilter, ImageFont

ROOT = Path(__file__).resolve().parents[2] / "src" / "FootballClub" / "wwwroot" / "media"
SCALE = 4  # draw large, then downsample for smooth edges

INK = (11, 31, 51)
PITCH = (22, 121, 76)
PITCH_DARK = (14, 84, 52)
CHALK = (246, 243, 236)
CORAL = (255, 90, 60)
SKY = (120, 170, 210)


@dataclass(frozen=True)
class Club:
    initials: str
    primary: tuple[int, int, int]
    secondary: tuple[int, int, int]
    stripe: str  # "band", "split", "chevron", "hoop", "cross"


HOME = Club("HFC", PITCH, CHALK, "band")
CLUBS = {
    "pro-soccer-fc": HOME,
    "gladiators": Club("FIF", (32, 86, 160), CHALK, "split"),
    "horned-frogs": Club("SBK", (40, 96, 60), (240, 150, 40), "chevron"),
    "red-eagles": Club("NFC", (196, 40, 46), CHALK, "hoop"),
    "hustlin-owls": Club("VU", (18, 120, 128), INK, "cross"),
}


def font(size: int) -> ImageFont.FreeTypeFont:
    return ImageFont.load_default(size=size)


def canvas(w: int, h: int, color=(0, 0, 0, 0)) -> tuple[Image.Image, ImageDraw.ImageDraw]:
    img = Image.new("RGBA", (w * SCALE, h * SCALE), color)
    return img, ImageDraw.Draw(img)


def finish(img: Image.Image, w: int, h: int) -> Image.Image:
    return img.resize((w, h), Image.LANCZOS)


def text(draw: ImageDraw.ImageDraw, xy, value: str, size: int, fill, anchor="mm", weight=0):
    draw.text(xy, value, font=font(size), fill=fill, anchor=anchor, stroke_width=weight, stroke_fill=fill)


def shield_points(x: float, y: float, w: float, h: float) -> list[tuple[float, float]]:
    pts = [(x, y), (x + w, y), (x + w, y + h * 0.55)]
    steps = 24
    for i in range(1, steps):
        t = i / steps
        px = x + w - t * w
        py = y + h * 0.55 + math.sin(t * math.pi) * h * 0.45
        pts.append((px, py))
    pts.append((x, y + h * 0.55))
    return pts


def crest(club: Club, w: int, h: int) -> Image.Image:
    img, d = canvas(w, h)
    s = SCALE
    pad = 0.06 * w * s
    sw, sh = w * s - 2 * pad, min(h * s - 2 * pad, (w * s - 2 * pad) * 1.25)
    sx, sy = pad, (h * s - sh) / 2
    outline = shield_points(sx, sy, sw, sh)
    d.polygon(outline, fill=club.secondary)
    inset = sw * 0.07
    inner = shield_points(sx + inset, sy + inset, sw - 2 * inset, sh - 2 * inset)
    mask = Image.new("L", img.size, 0)
    ImageDraw.Draw(mask).polygon(inner, fill=255)
    layer = Image.new("RGBA", img.size, club.primary + (255,))
    ld = ImageDraw.Draw(layer)
    cx = sx + sw / 2
    if club.stripe == "band":
        ld.rectangle([sx, sy + sh * 0.18, sx + sw, sy + sh * 0.34], fill=club.secondary)
    elif club.stripe == "split":
        ld.rectangle([cx, sy, sx + sw, sy + sh], fill=club.secondary)
    elif club.stripe == "chevron":
        ld.polygon([(sx, sy + sh * 0.2), (cx, sy + sh * 0.42), (sx + sw, sy + sh * 0.2),
                    (sx + sw, sy + sh * 0.32), (cx, sy + sh * 0.54), (sx, sy + sh * 0.32)], fill=club.secondary)
    elif club.stripe == "hoop":
        for i in range(3):
            top = sy + sh * (0.14 + i * 0.16)
            ld.rectangle([sx, top, sx + sw, top + sh * 0.07], fill=club.secondary)
    elif club.stripe == "cross":
        ld.rectangle([cx - sw * 0.08, sy, cx + sw * 0.08, sy + sh], fill=club.secondary)
        ld.rectangle([sx, sy + sh * 0.3, sx + sw, sy + sh * 0.42], fill=club.secondary)
    img.paste(layer, (0, 0), mask)
    # ball emblem and initials
    r = sw * 0.16
    by = sy + sh * 0.66
    d.ellipse([cx - r, by - r, cx + r, by + r], fill=CHALK, outline=INK, width=int(r * 0.12))
    pent = [(cx + r * 0.42 * math.cos(a), by + r * 0.42 * math.sin(a))
            for a in [math.radians(-90 + 72 * k) for k in range(5)]]
    d.polygon(pent, fill=INK)
    label_size = int(sw * (0.26 if len(club.initials) > 2 else 0.32))
    text_color = INK if club.secondary == CHALK and club.stripe in ("split", "band", "hoop") else club.secondary
    d.text((cx, sy + sh * 0.27), club.initials, font=font(label_size), fill=CHALK if text_color == INK else text_color,
           anchor="mm", stroke_width=max(2, label_size // 10), stroke_fill=INK)
    return finish(img, w, h)


def wordmark(label: str, w: int, h: int, color) -> Image.Image:
    img, d = canvas(w, h)
    s = SCALE
    r = h * s * 0.36
    d.ellipse([h * s * 0.14, h * s / 2 - r, h * s * 0.14 + 2 * r, h * s / 2 + r], fill=color)
    text(d, (h * s * 0.14 + 2 * r + h * s * 0.25, h * s / 2), label, int(h * s * 0.55), color, anchor="lm", weight=2)
    return finish(img, w, h)


def pitch_background(w: int, h: int, seed: int, tone=PITCH) -> Image.Image:
    rnd = random.Random(seed)
    img, d = canvas(w, h, tone + (255,))
    s = SCALE
    stripe = max(1, int(w * s / 10))
    for i in range(0, w * s, stripe * 2):
        d.rectangle([i, 0, i + stripe, h * s], fill=tuple(max(0, c - 10) for c in tone))
    line = (*CHALK, 200)
    lw = max(2, int(min(w, h) * s * 0.008))
    m = min(w, h) * s * 0.08
    d.rectangle([m, m, w * s - m, h * s - m], outline=line, width=lw)
    cx = w * s * rnd.uniform(0.35, 0.65)
    d.line([cx, m, cx, h * s - m], fill=line, width=lw)
    cr = min(w, h) * s * 0.2
    d.ellipse([cx - cr, h * s / 2 - cr, cx + cr, h * s / 2 + cr], outline=line, width=lw)
    return img


def ball(d: ImageDraw.ImageDraw, cx: float, cy: float, r: float):
    d.ellipse([cx - r, cy - r, cx + r, cy + r], fill=CHALK, outline=INK, width=max(2, int(r * 0.06)))
    pent = [(cx + r * 0.38 * math.cos(a), cy + r * 0.38 * math.sin(a))
            for a in [math.radians(-90 + 72 * k) for k in range(5)]]
    d.polygon(pent, fill=INK)
    for k in range(5):
        a = math.radians(-90 + 72 * k)
        d.line([cx + r * 0.38 * math.cos(a), cy + r * 0.38 * math.sin(a),
                cx + r * 0.92 * math.cos(a), cy + r * 0.92 * math.sin(a)], fill=INK, width=max(2, int(r * 0.05)))


def jersey(d: ImageDraw.ImageDraw, cx: float, top: float, width: float, color, trim, number: str):
    w = width
    h = w * 1.1
    body = [
        (cx - w * 0.28, top), (cx - w * 0.12, top + h * 0.04), (cx + w * 0.12, top + h * 0.04), (cx + w * 0.28, top),
        (cx + w * 0.5, top + h * 0.12), (cx + w * 0.42, top + h * 0.34), (cx + w * 0.32, top + h * 0.3),
        (cx + w * 0.32, top + h), (cx - w * 0.32, top + h), (cx - w * 0.32, top + h * 0.3),
        (cx - w * 0.42, top + h * 0.34), (cx - w * 0.5, top + h * 0.12),
    ]
    d.polygon(body, fill=color)
    d.line([(cx - w * 0.12, top + h * 0.04), (cx, top + h * 0.13), (cx + w * 0.12, top + h * 0.04)],
           fill=trim, width=max(3, int(w * 0.03)))
    d.line([(cx + w * 0.42, top + h * 0.34), (cx + w * 0.5, top + h * 0.12)], fill=trim, width=max(3, int(w * 0.04)))
    d.line([(cx - w * 0.42, top + h * 0.34), (cx - w * 0.5, top + h * 0.12)], fill=trim, width=max(3, int(w * 0.04)))
    text(d, (cx, top + h * 0.58), number, int(w * 0.38), trim, weight=max(2, int(w * 0.012)))


def player_cutout(w: int, h: int, number: str, club: Club = HOME) -> Image.Image:
    img, d = canvas(w, h)
    s = SCALE
    jersey(d, w * s / 2, h * s * 0.12, w * s * 0.86, club.primary, club.secondary, number)
    ball(d, w * s * 0.74, h * s * 0.88, w * s * 0.14)
    return finish(img, w, h)


def scene(w: int, h: int, seed: int, number: str | None = None, tone=PITCH) -> Image.Image:
    rnd = random.Random(seed)
    img = pitch_background(w, h, seed, tone)
    d = ImageDraw.Draw(img)
    s = SCALE
    jx = w * s * rnd.uniform(0.3, 0.45)
    if number:
        jersey(d, jx, h * s * 0.16, min(w, h) * s * 0.62, CHALK, PITCH_DARK, number)
        bx = jx + min(w, h) * s * 0.55
    else:
        bx = w * s * rnd.uniform(0.2, 0.8)
    ball(d, min(bx, w * s * 0.88), h * s * rnd.uniform(0.6, 0.75), min(w, h) * s * rnd.uniform(0.06, 0.1))
    glow = Image.new("RGBA", img.size, (0, 0, 0, 0))
    gd = ImageDraw.Draw(glow)
    gd.ellipse([w * s * 0.6, -h * s * 0.6, w * s * 1.6, h * s * 0.5], fill=(*CHALK, 60))
    img = Image.alpha_composite(img, glow.filter(ImageFilter.GaussianBlur(w * s * 0.06)))
    return finish(img, w, h).convert("RGB")


def stadium(w: int, h: int) -> Image.Image:
    img, d = canvas(w, h, INK + (255,))
    s = SCALE
    for i, y in enumerate(range(int(h * s * 0.45), int(h * s * 0.75), max(1, int(h * s * 0.05)))):
        shade = 30 + i * 8
        d.polygon([(0, y), (w * s, y - h * s * 0.08), (w * s, y + h * s * 0.06), (0, y + h * s * 0.14)],
                  fill=(shade, shade + 18, shade + 30))
    d.rectangle([0, h * s * 0.72, w * s, h * s], fill=PITCH)
    for x in (0.08, 0.32, 0.68, 0.92):
        px = w * s * x
        d.line([px, h * s * 0.1, px, h * s * 0.55], fill=(70, 90, 110), width=int(6 * s))
        d.rectangle([px - 40 * s, h * s * 0.05, px + 40 * s, h * s * 0.12], fill=CHALK)
    glow = Image.new("RGBA", img.size, (0, 0, 0, 0))
    gd = ImageDraw.Draw(glow)
    for x in (0.08, 0.32, 0.68, 0.92):
        px = w * s * x
        gd.ellipse([px - 260 * s, -h * s * 0.2, px + 260 * s, h * s * 0.45], fill=(*CHALK, 70))
    img = Image.alpha_composite(img, glow.filter(ImageFilter.GaussianBlur(60 * s)))
    return finish(img, w, h).convert("RGB")


def not_found(w: int, h: int) -> Image.Image:
    img, d = canvas(w, h, CHALK + (255,))
    s = SCALE
    d.rectangle([w * s * 0.12, h * s * 0.2, w * s * 0.88, h * s * 0.62], outline=INK, width=int(4 * s))
    for i in range(1, 8):
        x = w * s * (0.12 + i * 0.095)
        d.line([x, h * s * 0.2, x, h * s * 0.62], fill=(*INK, 90), width=s)
    for i in range(1, 4):
        y = h * s * (0.2 + i * 0.105)
        d.line([w * s * 0.12, y, w * s * 0.88, y], fill=(*INK, 90), width=s)
    ball(d, w * s * 0.82, h * s * 0.14, w * s * 0.08)
    text(d, (w * s / 2, h * s * 0.8), "404", int(h * s * 0.2), CORAL, weight=3 * s)
    return finish(img, w, h).convert("RGB")


def save(rel: str, image: Image.Image):
    path = ROOT / rel
    expected = Image.open(path).size if path.exists() else None
    if expected and expected != image.size:
        raise SystemExit(f"{rel}: size {image.size} differs from existing {expected}")
    if path.suffix.lower() in (".jpg", ".jpeg"):
        image.convert("RGB").save(path, quality=85, optimize=True, progressive=True)
    else:
        image.save(path, optimize=True)
    print(f"{rel} {image.size[0]}x{image.size[1]}")


def main():
    for folder, name in [("es2omf5z", "pro-soccer-fc"), ("3z5d4xoq", "gladiators"), ("1b0nvjg3", "horned-frogs")]:
        save(f"{folder}/{name}.png", crest(CLUBS[name], 97 if name != "horned-frogs" else 92, 160))
    save("hezbgvo2/red-eagles.png", crest(CLUBS["red-eagles"], 34, 40))
    save("a0ybq2d4/hustlin-owls.png", crest(CLUBS["hustlin-owls"], 61, 73))
    save("grlbn5x2/logo.png", crest(HOME, 97, 160))
    save("uibh1ivu/footer-logo.png", crest(HOME, 70, 116))

    save("tlzdr02m/sponsor-1.png", wordmark("NORDLYS", 200, 41, CHALK))
    save("eozdrrr4/sponsor-2.png", wordmark("KAJBANK", 201, 35, CHALK))
    save("syojdsry/sponsor-3.png", wordmark("BOELGE", 200, 33, CHALK))

    for folder, number in [("zapf0rm5", "1"), ("i31pd4ax", "4"), ("ibubkbue", "8"), ("2s4dlnax", "9")]:
        size = Image.open(next((ROOT / folder).iterdir())).size
        name = next((ROOT / folder).iterdir()).name
        save(f"{folder}/{name}", player_cutout(*size, number))
    save("xu5ffpxr/hero-player.png", player_cutout(330, 634, "9"))
    save("x1cffznm/player-portrait.jpg", scene(270, 400, 11, "7"))
    save("5jdfwwtl/player-detail-1.jpg", scene(370, 208, 12, "5"))
    save("g0ph02pr/player-detail-2.jpg", scene(870, 350, 13, "11"))

    gallery = {"2mdebsj3": 1, "mzmp010j": 2, "dwvj0tu5": 3, "23zd4izi": 4, "405jrfde": 5, "ikmpvrql": 6,
               "ho0lvpic": 7, "0mqblk3j": 8, "sbhlxm1j": 9, "ud0ll5tf": 10, "g3fl5h0x": 11}
    tones = [PITCH, PITCH_DARK, (30, 70, 110), INK, (40, 110, 90)]
    for folder, n in gallery.items():
        save(f"{folder}/gallery-{n}.jpg", scene(384, 500, 100 + n, None, tones[n % len(tones)]))

    news = {"awmkkl2l": ("news-1.jpg", 520, 200), "sd3d0dhm": ("news-2.jpg", 520, 200),
            "gxcjbpzb": ("news-3.jpg", 370, 200), "ywjnzki4": ("news-4.jpg", 370, 200),
            "pfkf2wbz": ("news-5.jpg", 520, 200), "spsle4lf": ("news-6.jpg", 520, 200)}
    for i, (folder, (name, w, h)) in enumerate(news.items()):
        save(f"{folder}/{name}", scene(w, h, 200 + i, str(i + 2) if i % 2 == 0 else None, tones[i % len(tones)]))

    save("0rilrgxz/about-the-club.jpg", scene(570, 321, 300, None, PITCH))
    save("wxvmmrf0/match-action.jpg", scene(370, 208, 301, "9", PITCH_DARK))
    save("rswploxe/stadium.jpg", stadium(1920, 500))
    save("vtrlabwg/not-found.jpg", not_found(335, 331))


if __name__ == "__main__":
    main()
