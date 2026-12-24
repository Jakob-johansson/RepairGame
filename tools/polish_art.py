"""Builds the sprites in game/assets/sprites from the hand-drawn originals in docs/original-art/sprites.

    python tools/polish_art.py             polish everything and draw what was missing
    python tools/polish_art.py --restore   put the originals back exactly as they were

The originals are never changed. Sizes and outlines stay the same, because the bench uses them for clicks.
"""
import math
import random
import shutil
import struct
import sys
import zlib
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
ORIGINALS = ROOT / "docs" / "original-art" / "sprites"
SPRITES = ROOT / "game" / "assets" / "sprites"


def rgb(code):
    return tuple(int(code[i:i + 2], 16) for i in (1, 3, 5))


def shade(color, amount):
    """Lighter for a positive amount, darker for a negative one."""
    target = 255 if amount > 0 else 0
    return tuple(int(c + (target - c) * abs(amount)) for c in color[:3])


class Image:
    def __init__(self, width, height):
        self.w, self.h = width, height
        self.px = [[(0, 0, 0, 0)] * width for _ in range(height)]

    @staticmethod
    def load(path):
        data = Path(path).read_bytes()
        pos, packed = 8, b""
        while pos < len(data):
            size, kind = struct.unpack(">I4s", data[pos:pos + 8])
            body = data[pos + 8:pos + 8 + size]
            if kind == b"IHDR":
                width, height, _, color_type = struct.unpack(">IIBB", body[:10])
            elif kind == b"IDAT":
                packed += body
            pos += 12 + size

        channels = {6: 4, 2: 3}[color_type]
        raw, stride = zlib.decompress(packed), width * channels
        image, above = Image(width, height), bytearray(stride)
        for y in range(height):
            start = y * (stride + 1)
            method, row = raw[start], bytearray(raw[start + 1:start + 1 + stride])
            for i in range(stride):
                left = row[i - channels] if i >= channels else 0
                up, corner = above[i], above[i - channels] if i >= channels else 0
                guess = left + up - corner
                nearest = min((abs(guess - left), 0, left), (abs(guess - up), 1, up), (abs(guess - corner), 2, corner))[2]
                row[i] = (row[i] + (0, left, up, (left + up) // 2, nearest)[method]) & 255
            image.px[y] = [tuple(row[x * channels:x * channels + channels]) + (() if channels == 4 else (255,)) for x in range(width)]
            above = row
        return image

    def save(self, path):
        def chunk(kind, body):
            return struct.pack(">I", len(body)) + kind + body + struct.pack(">I", zlib.crc32(kind + body))

        raw = b"".join(b"\0" + b"".join(bytes(p) for p in row) for row in self.px)
        path = Path(path)
        path.parent.mkdir(parents=True, exist_ok=True)
        path.write_bytes(b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", self.w, self.h, 8, 6, 0, 0, 0))
                         + chunk(b"IDAT", zlib.compress(raw, 9)) + chunk(b"IEND", b""))

    def get(self, x, y):
        return self.px[y][x] if 0 <= x < self.w and 0 <= y < self.h else (0, 0, 0, 0)

    def put(self, x, y, color, inside=False):
        """inside=True only paints where there already is something, so the outline is kept."""
        if 0 <= x < self.w and 0 <= y < self.h and (not inside or self.px[y][x][3] > 0):
            color = rgb(color) if isinstance(color, str) else color
            self.px[y][x] = tuple(color[:3]) + (255,)

    def rect(self, x, y, w, h, color, inside=False):
        for yy in range(y, y + h):
            for xx in range(x, x + w):
                self.put(xx, yy, color, inside)

    def box(self, x, y, w, h, color):
        """Dark outline with cut corners and light from the top left, like the rest of the game."""
        color = rgb(color) if isinstance(color, str) else color
        for yy in range(h):
            for xx in range(w):
                edge = xx in (0, w - 1) or yy in (0, h - 1)
                if (xx in (0, w - 1)) and (yy in (0, h - 1)):
                    continue
                tint = -0.6 if edge else 0.28 if yy == 1 else 0.16 if xx == 1 else -0.2 if xx == w - 2 or yy == h - 2 else 0
                self.put(x + xx, y + yy, shade(color, tint) if tint else color)

    def disc(self, cx, cy, r, color):
        for y in range(int(cy - r) - 1, int(cy + r) + 2):
            for x in range(int(cx - r) - 1, int(cx + r) + 2):
                if (x - cx) ** 2 + (y - cy) ** 2 <= r * r:
                    self.put(x, y, color)

    def outline(self, color):
        edge = [(x, y) for y in range(self.h) for x in range(self.w) if self.px[y][x][3] == 0
                and any(self.get(x + dx, y + dy)[3] > 0 for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)))]
        for x, y in edge:
            self.put(x, y, color)

    def tint(self, amount):
        """amount(x, y, color) says how much lighter or darker each visible pixel gets."""
        self.px = [[(shade(p, amount(x, y, p)) + (p[3],)) if p[3] else p for x, p in enumerate(row)] for y, row in enumerate(self.px)]


# --- The phone. All parts share a 100x200 canvas ---

def screen(im):
    # A glass edge, a speaker, a camera and light falling in from the top left.
    def glass(x, y, _):
        line = x + y * 0.55
        return 0.13 if 34 < line < 58 else 0.07 if 64 < line < 71 else 0.03 * (1 - y / 200)
    im.tint(glass)
    edge = [(x, y, im.get(x, y)) for y in range(im.h) for x in range(im.w) if im.get(x, y)[3]
            and any(not im.get(x + dx, y + dy)[3] for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)))]
    for x, y, _ in edge:
        im.put(x, y, "#5a626c" if x + y * 0.5 < 90 else "#2a2e35")
    im.rect(40, 7, 20, 2, "#33383f")
    im.disc(66, 8, 1.5, "#26405c")
    im.put(65, 7, "#6296c4")


def phone_outside(im):
    im.tint(lambda x, y, p: 0.35 if x < 3 or y < 3 else -0.15 if x > 96 or y > 196 else 0.1)


def phone_frame(im):
    def bevel(x, y, p):
        light = p[0] > 90
        if light and im.get(x, y - 1)[0] < 80:
            return 0.35
        if light and im.get(x, y + 1)[0] < 80:
            return -0.3
        return 0.05 if light and (x * 7 + y * 3) % 11 == 0 else 0
    copy = Image(im.w, im.h)
    copy.px = [row[:] for row in im.px]
    im.tint(lambda x, y, p: bevel(x, y, p))
    # Small arrows and a serial number, the kind of thing nobody ever reads.
    for i in range(9):
        im.rect(66 + i * 2, 178, 1, 3 if i % 3 else 5, "#9aa0a6", inside=True)


def shield(im):
    def metal(x, y, _):
        brushed = ((x * 13 + y * 1) % 17 == 0) * 0.06 - ((y * 5) % 7 == 0) * 0.04
        return brushed + 0.22 * max(0, 1 - abs((x + y * 0.4) - 60) / 26)
    im.tint(metal)
    x0, y0, x1, y1 = 7, 8, 92, 177
    for x in range(x0, x1 + 1):
        im.put(x, y0, "#c3c9ce", inside=True)
        im.put(x, y1, "#4b5157", inside=True)
    for y in range(y0, y1 + 1):
        im.put(x0, y, "#b4bbc1", inside=True)
        im.put(x1, y, "#4b5157", inside=True)
    # A pressed-in frame and a warning sticker.
    for x in range(16, 84):
        im.put(x, 24, "#5c6369"); im.put(x, 25, "#a7aeb4"); im.put(x, 160, "#5c6369"); im.put(x, 161, "#a7aeb4")
    for y in range(24, 162):
        im.put(16, y, "#5c6369"); im.put(17, y, "#a7aeb4"); im.put(83, y, "#5c6369"); im.put(84, y, "#a7aeb4")
    im.box(34, 80, 32, 22, "#d9b23c")
    im.rect(48, 85, 3, 7, "#2a2118")
    im.rect(48, 94, 3, 2, "#2a2118")
    for sx, sy in ((10, 6), (89, 6), (10, 179), (89, 179)):
        im.disc(sx, sy, 2.3, "#3d434a"); im.rect(sx - 1, sy - 1, 3, 3, "#c3c9ce"); im.rect(sx - 1, sy, 3, 1, "#5c6369")


def motherboard(im):
    def board(x, y, p):
        green = p[1] > p[0] + 15 and p[1] > p[2] + 15
        return 0.14 + (0.1 if (x + y) % 9 == 0 or (x - y) % 13 == 0 else 0) if green else 0.12 if p[0] > 150 else 0.04
    im.tint(board)
    # A little light on the two big chips.
    for x, y, w in ((56, 27, 14), (74, 95, 11)):
        im.rect(x, y, w, 1, "#4b525b", inside=True)
        im.rect(x, y + 3, w // 2, 1, "#6b737d", inside=True)
        im.rect(x, y + 5, w // 3, 1, "#6b737d", inside=True)


def battery(im):
    im.tint(lambda x, y, p: 0.16 if x in (3, 4) and p[0] < 90 else -0.18 if x > 48 and p[0] < 90 else 0.05)
    im.rect(4, 72, 46, 14, "#a00a0a", inside=True)
    im.rect(4, 72, 46, 1, "#d2412f", inside=True)
    im.rect(4, 85, 46, 1, "#5c0505", inside=True)
    im.rect(10, 75, 2, 8, "#f0e2c2"); im.rect(7, 78, 8, 2, "#f0e2c2")   # plus
    for i, w in enumerate((18, 12)):
        im.rect(18, 76 + i * 4, w, 2, "#f0c0b0")
    im.rect(14, 62, 22, 2, "#6f757c"); im.rect(14, 66, 14, 2, "#6f757c")
    im.rect(6, 92, 40, 1, "#4b525b"); im.rect(6, 96, 30, 1, "#4b525b")


def camera(im):
    # Two lenses with rings and a blue glint.
    im.tint(lambda x, y, p: 0.12 if p[0] < 60 else 0.08)
    for cx, cy, r in ((19, 18, 4.5), (18, 33, 7)):
        im.disc(cx, cy, r, "#4b525b"); im.disc(cx, cy, r - 1.4, "#14181e"); im.disc(cx, cy, r - 3, "#26405c")
        im.put(int(cx - 1), int(cy - 1), "#a9d0ee"); im.put(int(cx), int(cy - 1), "#6296c4")


def charging_port(im):
    im.tint(lambda x, y, p: 0.3 if p[0] > 90 and y < 190 else 0.12 * (1 - (x - 37) / 26) if p[0] > 90 else 0.05)
    im.rect(40, 190, 20, 3, "#15181c"); im.rect(43, 191, 14, 1, "#e6bd5a")


# --- Tools ---

def heat_gun(im):
    def body(x, y, p):
        rim = -0.1 if y > 19 else 0.24 if y in (12, 13) else 0.1 if y < 16 else 0
        return rim + (0.18 if p[0] > 110 and y < 17 else 0)
    im.tint(body)
    for x in range(26, 34, 2):
        im.rect(x, 14, 1, 8, "#1c1f22", inside=True)
    im.box(44, 14, 12, 7, "#a00a0a"); im.rect(47, 16, 5, 1, "#ffc870")
    im.rect(62, 17, 2, 2, "#7fd0a0", inside=True)


def pry_pick(im):
    im.tint(lambda x, y, p: 0.38 if y < 17 and p[0] > 80 else -0.1 if y > 27 else 0.08)
    for x, y in ((14, 18), (13, 20), (12, 22)):
        im.put(x, y, "#9aa4ad", inside=True)


def spudger(im):
    im.tint(lambda x, y, p: 0.26 if x in (3, 4) and y > 12 else 0.12 if x == 5 else 0.08 if y < 12 else -0.12 if x > 10 else 0.03)
    for y in range(62, 84, 3):
        im.rect(5, y, 6, 1, "#4b525b", inside=True)


def screwdriver(im):
    im.tint(lambda x, y, p: 0.25 if x in (9, 10) and p[0] < 200 else -0.1 if x > 15 else 0.05)


def glue(im):
    im.tint(lambda x, y, p: 0.2 if p[0] > 130 and x < 9 else -0.12 if x > 27 and p[0] > 130 else 0.04)
    im.rect(17, 1, 2, 8, "#d8dde2", inside=True)


def brush(im):
    im.tint(lambda x, y, p: 0.25 if y in (8, 9) else -0.12 if y > 13 else 0.03)
    # A wooden handle, so it doesn't look like the tweezers.
    for x in range(34, 75):
        for y in range(6, 17):
            p = im.get(x, y)
            if p[3] and im.get(x, y - 1)[3] and im.get(x, y + 1)[3]:
                im.put(x, y, shade(rgb("#a66e43"), 0.25 if y < 9 else -0.2 if y > 13 else 0.08 if (x + y * 5) % 9 == 0 else 0))
    im.rect(33, 7, 2, 8, "#6f757c", inside=True)


def draw_tweezers():
    im = Image(24, 110)
    for y in range(3, 107):
        # Two arms that meet at the top and nearly touch at the tips.
        t = (y - 3) / 103
        gap = 6.2 * math.sin(math.pi * min(1, t * 1.02)) * (1 - 0.25 * t)
        width = 3 if t < 0.72 else 2 if t < 0.9 else 1
        left, right = int(11 - gap), int(12 + gap)
        for i in range(width):
            im.put(left - i, y, shade(rgb("#9aa4ad"), 0.4 if i == width - 1 else 0))
            im.put(right + i, y, shade(rgb("#9aa4ad"), -0.3 if i == width - 1 else 0.12))
        if 0.34 < t < 0.56 and y % 3 == 0:
            for i in range(width):
                im.put(left - i, y, "#5d666f"); im.put(right + i, y, "#4b525b")
    im.rect(9, 1, 6, 8, "#868f98"); im.rect(9, 1, 1, 8, "#c3c9ce"); im.rect(9, 1, 6, 1, "#c3c9ce")
    im.outline("#33383f")
    return im


def draw_multimeter():
    im = Image(100, 160)
    im.box(2, 0, 96, 158, "#c98a1f")
    im.box(6, 5, 88, 148, "#33373d")
    im.box(8, 10, 84, 38, "#1f2226")
    im.rect(10, 12, 80, 34, "#9fb38a")
    im.rect(10, 12, 80, 2, "#7d9069"); im.rect(10, 12, 2, 34, "#7d9069"); im.rect(12, 44, 78, 2, "#b7c9a4")
    for i, color in enumerate(("#a67c09", "#797979", "#797979")):
        im.box(14 + i * 26, 54, 20, 9, color)
    im.disc(50, 92, 24, "#1f2226"); im.disc(50, 92, 22, "#4b525b"); im.disc(50, 92, 15, "#2a2e33"); im.disc(49, 91, 13, "#5d666f")
    for i in range(12):
        a = i * math.pi / 6
        im.rect(int(50 + 20 * math.cos(a)) - 1, int(92 + 20 * math.sin(a)) - 1, 2, 2, "#e8dcc8" if i % 3 else "#d2412f")
    for i in range(12):
        im.rect(49 - i // 2, 90 - i, 2, 2, "#e8dcc8")
    for x, color in ((24, "#a00a0a"), (50, "#1c1f22"), (76, "#1c1f22")):
        im.disc(x, 135, 8, "#1f2226"); im.disc(x, 135, 6.5, color); im.disc(x, 135, 3, "#0e1012"); im.put(x - 4, 131, "#e8dcc8")
    return im


# --- The ticket, things on the desk, and people ---

def draw_clipboard():
    im = Image(222, 340)
    im.box(0, 0, 222, 340, "#8a5a36")
    random.seed(4)
    for _ in range(26):
        x, y = random.randrange(4, 190), random.randrange(4, 334)
        im.rect(x, y, random.randrange(8, 28), 1, "#74482a")
    im.rect(12, 23, 202, 312, "#6b4327")                 # shadow under the paper
    im.rect(10, 20, 202, 312, "#f0e8d6")
    im.rect(10, 20, 202, 1, "#fffaf0"); im.rect(211, 20, 1, 312, "#cfc4ab"); im.rect(10, 331, 202, 1, "#cfc4ab")
    for i in range(12):                                   # a folded corner
        im.rect(211 - i, 320 + i, i + 1, 1, "#d8ccb2" if i else "#b9ad92")
    im.box(76, 0, 70, 17, "#9c9fa0"); im.box(94, 0, 34, 10, "#797f88"); im.disc(111, 5, 2, "#33383f")
    return im


def draw_sticky_notes():
    im = Image(66, 60)
    for x, y, color in ((22, 4, "#d99aa0"), (2, 14, "#e8d27a")):
        im.box(x, y, 42, 42, color)
        im.rect(x + 1, y + 1, 40, 6, shade(rgb(color), -0.14))
        for i, w in enumerate((28, 22, 30, 14)):
            im.rect(x + 6, y + 13 + i * 6, w, 1, "#5a4636")
    return im


PEOPLE = {
    "grandma_inga": dict(hair="#d9d6d2", shirt="#9b6a9e", skin="#e8b98f", bun=True, glasses="#8a5a36"),
    "sune": dict(hair="#6d6a66", shirt="#3d4a45", skin="#d8a67c", beard=True, back="#56606b"),
    "agneta": dict(hair="#c98a3f", shirt="#4f7cac", skin="#e8b98f", long=True),
    "mehmet": dict(hair="#2b2320", shirt="#5f8f5a", skin="#c98f63", mustache=True),
    "lisa": dict(hair="#8e3f2e", shirt="#e0b44f", skin="#e8b98f", long=True),
    "kevin": dict(hair="#e0c078", shirt="#c0504d", skin="#e8b98f", messy=True),
    "nilla": dict(hair="#b5532f", shirt="#3f7a6a", skin="#e8b98f", long=True, glasses="#33383f"),
    "your_own": dict(hair="#5a3a28", shirt="#d08a45", skin="#e8b98f", messy=True),
    # Everyday customers, see RepairJobGenerator.CustomerNames.
    "oskar": dict(hair="#b5653a", shirt="#3f6a8c", skin="#e8b98f", messy=True),
    "fatima": dict(hair="#2b2028", shirt="#8c4a6a", skin="#c48c60", long=True),
    "hugo": dict(hair="#5a4030", shirt="#6a8a4a", skin="#e8b98f", glasses="#2a2430"),
    "ellen": dict(hair="#d8b468", shirt="#5a8a8c", skin="#e8b98f", long=True),
    "goran": dict(hair="#8b8782", shirt="#6a4a3a", skin="#d49a70", mustache=True),
    "amina": dict(hair="#2a2026", shirt="#c88a3a", skin="#8a5a40", bun=True),
    "nils": dict(hair="#c8b070", shirt="#4a5a7c", skin="#e8b98f", beard=True),
    "maja": dict(hair="#6a3a2c", shirt="#a85a8c", skin="#e8b98f", bun=True),
    "tariq": dict(hair="#1f1a20", shirt="#7a3c3c", skin="#c48c60", beard=True),
    "sonja": dict(hair="#c4c0cc", shirt="#4a7a6a", skin="#e8b98f", bun=True, glasses="#5a3f52"),
    "axel": dict(hair="#3a2a26", shirt="#c8a03c", skin="#e8b98f", messy=True),
    "ines": dict(hair="#4a2a24", shirt="#c0584a", skin="#d49a70", long=True, glasses="#2a2430"),
    "bengt": dict(hair="#a8a4a8", shirt="#3c5a44", skin="#e8b98f", beard=True, glasses="#4a4048"),
    "linnea": dict(hair="#e0c484", shirt="#7a6aa8", skin="#e8b98f", long=True),
    "otto": dict(hair="#6d6a66", shirt="#4a4a6a", skin="#e8b98f", mustache=True, glasses="#2a2430"),
    "yasmin": dict(hair="#30202a", shirt="#3a8a7a", skin="#8a5a40", long=True),
}


def draw_portrait(hair, shirt, skin, long=False, bun=False, beard=False, mustache=False, glasses=None, messy=False, back="#a9b89c"):
    """36x44, a bust with the light from the left. Same colours as CharacterLook in CharacterArt.cs."""
    im = Image(36, 44)
    dark = "#261a0e"
    person = Image(36, 44)
    h, s, t = rgb(hair), rgb(skin), rgb(shirt)

    if bun:
        person.disc(18, 5, 4.5, shade(h, -0.12)); person.disc(17, 4, 2.5, shade(h, 0.2))
    person.disc(17.5, 16.5, 10.6, h)
    if long:
        person.rect(6, 15, 24, 17, shade(h, -0.12)); person.rect(7, 15, 3, 16, h)
    for y in range(32, 44):                              # shoulders
        half = min(15, 7 + (y - 32) * 2)
        person.rect(18 - half, y, half * 2, 1, t)
        person.put(18 - half, y, shade(t, 0.25)); person.rect(18 + half - 3, y, 3, 1, shade(t, -0.2))
    person.rect(15, 28, 7, 6, shade(s, -0.22))            # neck
    person.rect(14, 33, 9, 2, shade(t, -0.3))
    for y in range(11, 30):                               # face
        half = 8 if y < 24 else 8 - (y - 23)
        person.rect(18 - half, y, half * 2, 1, s)
        person.rect(18 + half - 2, y, 2, 1, shade(s, -0.14)); person.put(18 - half, y, shade(s, 0.2))
    person.rect(9, 18, 1, 4, s); person.rect(26, 18, 1, 4, shade(s, -0.2))
    for x in range(9, 27):                                # fringe
        length = 4 + (x * 5 % 3 if messy else max(0, 3 - (x - 9) // 4))
        person.rect(x, 9, 1, length, shade(h, 0.18) if x < 15 else h)
    if messy:
        for x, top in ((11, 5), (14, 3), (17, 4), (20, 2), (23, 5)):
            for i in range(5):                            # tufts that lean to the right
                person.rect(x + (1 if i < 2 else 0), top + i, 2 if i < 2 else 4, 1, shade(h, 0.12) if x < 16 else h)

    person.rect(13, 17, 3, 1, shade(h, -0.35)); person.rect(20, 17, 3, 1, shade(h, -0.35))
    for x in (13, 21):
        person.rect(x, 19, 2, 3, dark); person.put(x, 19, "#ffffff")
    person.rect(18, 21, 1, 3, shade(s, -0.25)); person.put(17, 24, shade(s, -0.25))
    person.rect(11, 23, 2, 2, shade(s, -0.08) if beard else (224, 150, 120)); person.rect(23, 23, 2, 2, (212, 138, 110))
    if beard:
        for y in range(24, 31):
            half = 8 if y < 26 else 7 - (y - 26)
            person.rect(18 - half, y, half * 2, 1, shade(h, -0.1 if y % 2 else 0))
    person.rect(15, 26, 6, 1, "#7a3b2c"); person.put(14, 25, "#7a3b2c"); person.put(21, 25, "#7a3b2c")
    if mustache:
        person.rect(13, 24, 10, 2, h); person.rect(12, 25, 2, 1, h); person.rect(22, 25, 2, 1, h)
    if glasses:
        for x in (11, 19):
            for i in range(6):
                person.put(x + i, 18, glasses); person.put(x + i, 23, glasses)
            for y in range(18, 24):
                person.put(x, y, glasses); person.put(x + 5, y, glasses)
        person.rect(17, 20, 2, 1, glasses)
    person.outline(dark)

    for y in range(44):
        for x in range(36):
            im.put(x, y, shade(rgb(back), 0.18 - y / 150 if x + y < 40 else -0.02 - y / 300))
            if person.get(x, y)[3]:
                im.put(x, y, person.get(x, y))
    return im


def draw_dads_note():
    im = Image(36, 44)
    im.rect(0, 0, 36, 44, "#8a5a36")
    im.box(4, 5, 28, 34, "#f0e2c2")
    for i, w in enumerate((18, 20, 14, 19, 8)):
        im.rect(8, 14 + i * 4, w, 1, "#5a4636")
    im.box(12, 2, 12, 7, "#e8d27a")
    return im


POLISH = {
    "screen": screen, "phone_outside": phone_outside, "phone_frame": phone_frame, "shield": shield,
    "motherboard": motherboard, "batteryv3": battery, "camera": camera, "charging_port": charging_port,
    "tools/heat_gun": heat_gun, "tools/pry_pick": pry_pick, "tools/spudger": spudger,
    "tools/screwdriver": screwdriver, "tools/glue": glue, "tools/brush": brush,
}
NEW = {"tools/tweezers": draw_tweezers, "tools/multimeter": draw_multimeter,
       "clipboard": draw_clipboard, "props/sticky_notes": draw_sticky_notes,
       "portraits/dads_note": draw_dads_note}


def main():
    if "--restore" in sys.argv:
        for original in ORIGINALS.rglob("*.png"):
            shutil.copy(original, SPRITES / original.relative_to(ORIGINALS))
        print("The originals are back. The new sprites that had no original are still there.")
        return

    for name, polish in POLISH.items():
        image = Image.load(ORIGINALS / f"{name}.png")
        visible = [[p[3] > 0 for p in row] for row in image.px]
        polish(image)
        assert visible == [[p[3] > 0 for p in row] for row in image.px], f"{name} changed its outline"
        image.save(SPRITES / f"{name}.png")

    for name, draw in NEW.items():
        draw().save(SPRITES / f"{name}.png")
    for name, look in PEOPLE.items():
        draw_portrait(**look).save(SPRITES / "portraits" / f"{name}.png")


if __name__ == "__main__":
    main()
