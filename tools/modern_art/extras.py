"""Biscuit the cat, Emelie's portrait from docs/concept-art/world-vision.png, and the repair bench in evening colours."""
import sys
from pathlib import Path

from canvas import LINE, OUT, Canvas, color, mix, shade

ROOT = OUT.parent.parent.parent.parent
SPRITES = OUT.parent

# W white, G grey patch, D shade, P pink, E eye, . nothing
SITTING = [
    "...............",
    "..W....W.......",
    ".WPW..WPW......",
    ".GGWWWWWW......",
    ".GGWWWWWW......",
    ".GEWWWEWW......",
    ".WWWPPWWW......",
    "..WWWWWW.......",
    "..WWWWWWWW.....",
    ".WWWWWWWGGG....",
    ".WWWWWWWGGGG...",
    ".WWDWWWWWGGG..W",
    ".WWDWWWWWWWW..W",
    ".WWDWWDWWWWW.WW",
    ".WWDWWDWWWWWWW.",
    "..WW.WWWWWWWW..",
]
SLEEPING = [
    "....................",
    "..W...W.............",
    ".WPW.WPW...WWWWW....",
    ".GGWWWWW.WWWWGGGWW..",
    ".GGWWWWWWWWWGGGGGWW.",
    ".EEWWEEWWWWWWGGGWWW.",
    ".WWWPWWWWWWWWWWWWWW.",
    "..WWWWWDDWWWWWWWWWW.",
    "..WWWWWWWDDDWWWWWWW.",
    "...WWWWWWWWWWWWWWW..",
]
TONES = {"W": "#ece6ee", "G": "#8a8496", "D": "#c0b8c8", "P": "#e09aa4", "E": "#2a2234"}


def cat(name, rows):
    w, h = len(rows[0]) + 2, len(rows) + 2
    c = Canvas(w, h)
    filled = {(x + 1, y + 1): k for y, row in enumerate(rows) for x, k in enumerate(row) if k != "."}
    for (x, y) in filled:
        for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            if (x + dx, y + dy) not in filled:
                c.dot(x + dx, y + dy, LINE)
    for (x, y), k in filled.items():
        tone = color(TONES[k])
        if k in "WG" and (x, y + 1) not in filled:
            tone = shade(tone, -0.2)
        c.dot(x, y, tone)
    c.save(OUT / "characters" / f"{name}.png")


def emelie():
    source = Canvas.load(ROOT / "docs" / "concept-art" / "world-vision.png")
    left, top, size = 591, 751, 118
    c = Canvas(59, 59)
    for y in range(59):
        for x in range(59):
            px = [source.get(left + x * 2 + i, top + y * 2 + j) for i in (0, 1) for j in (0, 1)]
            c.dot(x, y, tuple(sorted(p[k] for p in px)[1] for k in range(3)))
    c.save(OUT / "portraits" / "emelie.png")


def recolor(name, tint, dark):
    """The same drawing in the light of the new rooms."""
    image = Canvas.load(SPRITES / name)
    cache = {}
    for row in image.px:
        for x, p in enumerate(row):
            if p[3]:
                if p not in cache:
                    lit = tuple(int(v * t) for v, t in zip(p[:3], tint))
                    cache[p] = mix(lit, "#2a2040", dark) + (p[3],)
                row[x] = cache[p]
    image.save(OUT / name)


if __name__ == "__main__":
    cat("biscuit_sitting", SITTING)
    cat("biscuit_sleeping", SLEEPING)
    emelie()
    recolor("desk.png", (0.78, 0.74, 0.92), 0.22)
    recolor("repair_mat.png", (0.92, 0.9, 1.1), 0.22)
