"""Drawing tools shared by the art. One pixel here is two screen pixels in the game."""
import math
import random
import struct
import time
import zlib
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent.parent
OUT = ROOT / "game" / "assets" / "sprites"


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
        data = (b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", self.w, self.h, 8, 6, 0, 0, 0))
                + chunk(b"IDAT", zlib.compress(raw, 9)) + chunk(b"IEND", b""))
        for _ in range(20):                                         # Godot reads new pictures at once, and locks them for a moment
            try:
                return path.write_bytes(data)
            except OSError:
                time.sleep(0.2)
        path.write_bytes(data)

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


LINE = rgb("#1a1426")
BAYER = ((0, 8, 2, 10), (12, 4, 14, 6), (3, 11, 1, 9), (15, 7, 13, 5))


def color(c):
    return rgb(c) if isinstance(c, str) else tuple(c[:3])


def mix(a, b, t):
    a, b = color(a), color(b)
    return tuple(int(x + (y - x) * t) for x, y in zip(a, b))


class Canvas(Image):
    def __init__(self, w, h, seed=1):
        super().__init__(w, h)
        self.glow = set()          # pixels that shine by themselves and ignore the light
        self.lights = []
        self.rnd = random.Random(seed)

    def r(self, x, y, w, h, c, glow=False):
        c = color(c) + (255,)
        x, y, w, h = int(x), int(y), int(w), int(h)
        x0, x1 = max(0, x), min(self.w, x + w)
        if x1 <= x0:
            return self
        for yy in range(max(0, y), min(self.h, y + h)):
            self.px[yy][x0:x1] = [c] * (x1 - x0)
            if glow:
                self.glow.update((xx, yy) for xx in range(x0, x1))
            elif self.glow:
                self.glow.difference_update((xx, yy) for xx in range(x0, x1))
        return self

    def b(self, x, y, w, h, c, line=LINE):
        """Box with a dark outline, cut corners and light from above."""
        c = color(c)
        x, y, w, h = int(x), int(y), int(w), int(h)
        self.r(x + 1, y, w - 2, h, line).r(x, y + 1, w, h - 2, line).r(x + 1, y + 1, w - 2, h - 2, c)
        self.r(x + 1, y + 1, w - 2, 1, shade(c, 0.22))
        return self.r(x + 1, y + h - 2, w - 2, 1, shade(c, -0.25)).r(x + w - 2, y + 2, 1, h - 3, shade(c, -0.15))

    def dot(self, x, y, c, glow=False):
        return self.r(x, y, 1, 1, c, glow)

    def oval(self, cx, cy, rx, ry, c, glow=False):
        for y in range(int(cy - ry), int(cy + ry) + 1):
            part = 1 - ((y + 0.5 - cy) / ry) ** 2
            if part > 0:
                half = rx * math.sqrt(part)
                self.r(round(cx - half), y, round(half * 2), 1, c, glow)
        return self

    def line(self, points, c, width=1):
        for (x0, y0), (x1, y1) in zip(points, points[1:]):
            n = int(max(abs(x1 - x0), abs(y1 - y0), 1))
            for i in range(n + 1):
                x, y = x0 + (x1 - x0) * i / n, y0 + (y1 - y0) * i / n
                self.r(round(x - (width - 1) / 2), round(y), width, 1, c)
        return self

    def grad(self, x, y, w, h, colors, glow=False):
        """Bands of colour from top to bottom, blended with a dither pattern."""
        colors = [color(c) for c in colors]
        for yy in range(h):
            t = yy / max(1, h - 1) * (len(colors) - 1)
            i = min(int(t), len(colors) - 2)
            part = t - i
            steps = [mix(colors[i], colors[i + 1], k / 5) for k in range(6)]
            for xx in range(w):
                level = part * 5
                k = min(5, int(level) + (1 if (level % 1) * 16 > BAYER[(y + yy) % 4][(x + xx) % 4] else 0))
                if 0 <= x + xx < self.w and 0 <= y + yy < self.h:
                    self.px[y + yy][x + xx] = steps[k] + (255,)
                    if glow:
                        self.glow.add((x + xx, y + yy))
        return self

    def paste(self, other, x, y, flip=False):
        for yy in range(other.h):
            for xx in range(other.w):
                p = other.px[yy][other.w - 1 - xx if flip else xx]
                if p[3] and 0 <= x + xx < self.w and 0 <= y + yy < self.h:
                    self.px[y + yy][x + xx] = p
        return self

    # --- Materials ---

    def wood(self, x, y, w, h, c, line=LINE):
        self.b(x, y, w, h, c, line)
        for _ in range(max(1, w * h // 90)):
            length = self.rnd.randrange(3, max(4, w // 3))
            gx, gy = x + 2 + self.rnd.randrange(max(1, w - length - 3)), y + 2 + self.rnd.randrange(max(1, h - 4))
            self.r(gx, gy, length, 1, shade(color(c), self.rnd.choice((-0.14, -0.1, 0.08))))
        return self

    def bricks(self, x, y, w, h, c, bw=10, bh=5):
        c = color(c)
        self.r(x, y, w, h, shade(c, -0.24))
        for row in range(0, h, bh):
            for col in range(-(row // bh % 2) * bw // 2, w, bw):
                x0, x1 = max(x, x + col), min(x + w, x + col + bw - 1)
                tone = self.rnd.choice((0, 0, 0, 0.05, -0.07, 0.03))
                self.r(x0, y + row, x1 - x0, min(bh - 1, h - row), shade(c, tone))
        return self

    def leaves(self, cx, cy, rx, ry, dark="#263842", mid="#3d5a48", light="#66824c", amount=1.0):
        """A bush or a treetop: dark at the bottom, clusters of light leaves at the top left."""
        n = int(rx * ry * 0.22 * amount) + 6
        spots = []
        for _ in range(n):
            a, d = self.rnd.random() * math.tau, math.sqrt(self.rnd.random())
            spots.append((cx + math.cos(a) * rx * d, cy + math.sin(a) * ry * d))
        for sx, sy in spots:
            self.oval(sx, sy, 5, 4, LINE)
        for sx, sy in spots:
            self.oval(sx, sy, 4, 3, dark)
        for sx, sy in sorted(spots, key=lambda s: -s[1]):
            height = (cy - sy) / ry * 0.6 + (cx - sx) / rx * 0.35
            if height > -0.35:
                self.oval(sx, sy - 0.5, 3, 2, mid)
            if height > 0.15:
                self.r(sx - 2, sy - 2, 3, 1, light).r(sx - 1, sy - 1, 3, 1, light)
            elif height > -0.2:
                self.r(sx - 1, sy - 1, 2, 1, light)
        return self

    def plant(self, x, floor, size=20, pot="#8a5a4a"):
        self.b(x - 5, floor - 10, 11, 10, pot).b(x - 6, floor - 12, 13, 4, pot)
        for i in range(9):
            a = math.pi * (0.08 + 0.84 * i / 8)
            length = size * (0.75 + 0.35 * math.sin(a)) * self.rnd.uniform(0.85, 1.1)
            tip = (x + math.cos(a) * length * 0.75, floor - 12 - math.sin(a) * length)
            tone = ("#33503f", "#476a47", "#5f8450")[i % 3]
            half = ((x + tip[0]) / 2 + math.cos(a) * 2, (floor - 12 + tip[1]) / 2 - 2)
            self.line([(x, floor - 12), half, tip], LINE, 4)
            self.line([(x, floor - 12), half, tip], tone, 2)
        return self

    # --- Text ---

    def text(self, x, y, words, c, size=1, glow=False):
        for ch in words:
            glyph = FONT.get(ch, FONT.get(ch.upper(), FONT[" "]))
            for row, bits in enumerate(glyph):
                for col, bit in enumerate(bits):
                    if bit == "#":
                        self.r(x + col * size, y + row * size, size, size, c, glow)
            x += (len(glyph[0]) + 1) * size
        return self

    # --- Light ---

    def light(self, x, y, radius, c="#ffb870", power=1.0, squash=1.0):
        self.lights.append((x, y, radius, color(c), power, squash))
        return self

    def shine(self, ambient, steps=7):
        """Multiplies everything with the light that falls on it. Shining pixels are left alone."""
        ambient = [v / 255 for v in color(ambient)]
        sums = [[None] * self.w for _ in range(self.h)]
        for lx, ly, radius, c, power, squash in self.lights:
            for y in range(max(0, int(ly - radius * squash)), min(self.h, int(ly + radius * squash) + 1)):
                for x in range(max(0, int(lx - radius)), min(self.w, int(lx + radius) + 1)):
                    d = math.hypot(x - lx, (y - ly) / squash) / radius
                    if d >= 1:
                        continue
                    level = (1 - d) ** 1.5 * steps
                    level = int(level + BAYER[y % 4][x % 4] / 16) / steps * power
                    if level > 0:
                        s = sums[y][x] or (0, 0, 0)
                        sums[y][x] = (s[0] + c[0] / 255 * level, s[1] + c[1] / 255 * level, s[2] + c[2] / 255 * level)
        for y in range(self.h):
            row = self.px[y]
            for x in range(self.w):
                p = row[x]
                if p[3] and (x, y) not in self.glow:
                    s = sums[y][x] or (0, 0, 0)
                    row[x] = tuple(min(255, int(p[i] * min(1.7, ambient[i] + s[i]))) for i in range(3)) + (p[3],)
        return self


def _font():
    rows = {
        "A": ".##. #..# #..# #### #..# #..# #..#", "l": "# # # # # # #", "t": "... .#. ### .#. .#. .#. .##", "B": "###. #..# #..# ###. #..# #..# ###.", "C": ".### #... #... #... #... #... .###",
        "D": "###. #..# #..# #..# #..# #..# ###.", "E": "#### #... #... ###. #... #... ####", "F": "#### #... #... ###. #... #... #...",
        "G": ".### #... #... #.## #..# #..# .###", "H": "#..# #..# #..# #### #..# #..# #..#", "I": "# # # # # # #",
        "J": "...# ...# ...# ...# ...# #..# .##.", "K": "#..# #..# #.#. ##.. #.#. #..# #..#", "L": "#... #... #... #... #... #... ####",
        "M": "#...# ##.## #.#.# #.#.# #...# #...# #...#", "N": "#..# ##.# ##.# #.## #.## #..# #..#", "O": ".##. #..# #..# #..# #..# #..# .##.",
        "P": "###. #..# #..# ###. #... #... #...", "Q": ".##. #..# #..# #..# #..# #.## .###", "R": "###. #..# #..# ###. #.#. #..# #..#",
        "S": ".### #... #... .##. ...# ...# ###.", "T": "##### ..#.. ..#.. ..#.. ..#.. ..#.. ..#..", "U": "#..# #..# #..# #..# #..# #..# .##.",
        "V": "#...# #...# #...# #...# .#.#. .#.#. ..#..", "W": "#...# #...# #...# #.#.# #.#.# ##.## #...#", "X": "#..# #..# .##. .##. .##. #..# #..#",
        "Y": "#...# #...# .#.#. ..#.. ..#.. ..#.. ..#..", "Z": "#### ...# ..#. .#.. .#.. #... ####",
        "a": ".... .... .### #..# #..# #..# .###", "c": "... ... .## #.. #.. #.. .##", "e": ".... .... .##. #..# #### #... .###",
        "h": "#... #... ###. #..# #..# #..# #..#", "i": "# . # # # # #", "p": ".... .... ###. #..# #..# ###. #...", "r": "... ... #.# ##. #.. #.. #..",
        "f": ".## #.. ### #.. #.. #.. #..", "s": "... ... .## #.. .#. ..# ##.", "o": ".... .... .##. #..# #..# #..# .##.",
        "0": ".##. #..# #..# #..# #..# #..# .##.", "1": ".# ## .# .# .# .# .#", "2": "###. ...# ...# .##. #... #... ####",
        "3": "###. ...# ...# .##. ...# ...# ###.", "4": "#..# #..# #..# #### ...# ...# ...#", "5": "#### #... ###. ...# ...# ...# ###.",
        "6": ".### #... #... ###. #..# #..# .##.", "7": "#### ...# ...# ..#. ..#. .#.. .#..", "8": ".##. #..# #..# .##. #..# #..# .##.", "9": ".##. #..# #..# .### ...# ...# ###.",
        " ": ".. .. .. .. .. .. ..", "-": "... ... ... ### ... ... ...", "'": "# # . . . . .", ".": ". . . . . . #",
    }
    return {k: v.split(" ") for k, v in rows.items()}


FONT = _font()
