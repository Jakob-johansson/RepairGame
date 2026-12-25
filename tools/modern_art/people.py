"""Everybody in town. The poses in reference/ are read from docs/concept-art/main-character.png, pixel by pixel,
and all other people are the same body with other colours, hair and clothes. A frame is 40x66 with the feet at the bottom."""
import math
import sys
from pathlib import Path

import walking
from canvas import LINE, OUT, Canvas, color, shade

W, H = 40, 66
REFERENCE = Path(__file__).resolve().parent / "reference"
HEAD_ROWS = 23

# The colours in the picture. The game has the same ones in PlayerLook.
HAIR, SKIN, TOP, PANTS, SHOES = "#54362f", "#e6a578", "#33323f", "#38498a", "#bcb8c2"

PEOPLE = {
    "player": {},
    "grandma_inga": dict(hair="#b9b6c4", top="#7d5488", pants="#4a3a62", shoes="#6b4a50", cut="bun", glasses="#5a3f52", coat=True, short=3),
    "sune": dict(hair="#77757f", top="#3a4a4c", pants="#2f2f42", shoes="#5a5058", skin="#d49a70", cut="neat", beard=True, coat=True),
    "agneta": dict(hair="#a8743c", top="#46649a", pants="#3a3854", shoes="#8a5a50", cut="long", plain=True, short=1),
    "mehmet": dict(hair="#2e2630", top="#4c7454", pants="#4a424e", shoes="#6b4a44", skin="#c48c60", cut="neat", mustache=True, plain=True),
    "lisa": dict(hair="#803832", top="#b88a40", pants="#3b4c7c", cut="long", plain=True, short=1),
    "kevin": dict(hair="#c8a45c", top="#9c4048", pants="#383e58"),
    "nilla": dict(hair="#a04630", top="#386a5e", pants="#4a424e", shoes="#6b4a44", cut="long", glasses="#2a2430", plain=True, short=1),
    "emelie": dict(hair="#965440", top="#45455a", pants="#363f60", cut="bun", apron="#6f528c", plain=True, short=1),
    "seller_1": dict(hair="#7f7c88", top="#74503c", pants="#3a3854", shoes="#6b4a44", cut="neat", coat=True),
    "seller_2": dict(hair="#54362f", top="#a06a84", pants="#3b4c7c", shoes="#8a5a50", cut="long", plain=True, short=1),
    "seller_3": dict(hair="#2e2630", top="#8f6c2c", pants="#38343f", shoes="#6b4a44", skin="#c48c60", plain=True),
    "ralf": dict(hair="#2e2630", top="#5a2f48", pants="#2f2f42", shoes="#5a5058", skin="#d49a70", cut="neat", beard=True, apron="#33324a", plain=True),
    "viggo": dict(hair="#c8a45c", top="#c8443c", pants="#2f2f42", shoes="#e0dce8", cut="neat", glasses="#2a2430", plain=True),
    # Everyday customers. They only come to the shop, and have no story.
    "oskar": dict(hair="#b5653a", top="#3f6a8c", pants="#3a3854", shoes="#6b4a44"),
    "fatima": dict(hair="#2b2028", top="#8c4a6a", pants="#33344a", shoes="#8a5a50", skin="#c48c60", cut="long", plain=True, short=1),
    "hugo": dict(hair="#5a4030", top="#6a8a4a", pants="#46424e", shoes="#bcb8c2", cut="neat", glasses="#2a2430", plain=True),
    "ellen": dict(hair="#d8b468", top="#5a8a8c", pants="#3b4c7c", shoes="#5a5058", cut="long", plain=True, short=1),
    "goran": dict(hair="#8b8782", top="#6a4a3a", pants="#3a3854", shoes="#6b4a44", skin="#d49a70", cut="neat", mustache=True, coat=True),
    "amina": dict(hair="#2a2026", top="#c88a3a", pants="#4a3a5a", shoes="#8a5a50", skin="#8a5a40", cut="bun", plain=True, short=1),
    "nils": dict(hair="#c8b070", top="#4a5a7c", pants="#2f2f42", shoes="#bcb8c2", cut="neat", beard=True),
    "maja": dict(hair="#6a3a2c", top="#a85a8c", pants="#38498a", shoes="#5a5058", cut="bun", short=2),
    "tariq": dict(hair="#1f1a20", top="#7a3c3c", pants="#383e58", shoes="#6b4a44", skin="#c48c60", cut="neat", beard=True, plain=True),
    "sonja": dict(hair="#c4c0cc", top="#4a7a6a", pants="#4a3a62", shoes="#8a5a50", cut="bun", glasses="#5a3f52", coat=True, short=3),
    "axel": dict(hair="#3a2a26", top="#c8a03c", pants="#38498a", shoes="#bcb8c2", short=2),
    "ines": dict(hair="#4a2a24", top="#c0584a", pants="#33344a", shoes="#5a5058", skin="#d49a70", cut="long", glasses="#2a2430", plain=True, short=1),
    "bengt": dict(hair="#a8a4a8", top="#3c5a44", pants="#4a424e", shoes="#6b4a44", cut="neat", beard=True, glasses="#4a4048", plain=True, short=1),
    "linnea": dict(hair="#e0c484", top="#7a6aa8", pants="#46597a", shoes="#8a5a50", cut="long", short=1),
    "otto": dict(hair="#6d6a66", top="#4a4a6a", pants="#3a3038", shoes="#bcb8c2", cut="neat", mustache=True, glasses="#2a2430", coat=True, short=1),
    "yasmin": dict(hair="#30202a", top="#3a8a7a", pants="#3b4c7c", shoes="#5a5058", skin="#8a5a40", cut="long", plain=True, short=2),
    "stranger": dict(hair="#4a3630", top="#5f5080", pants="#3a3854", shoes="#8a8494"),
}


def light(p):
    return p[0] * 0.3 + p[1] * 0.59 + p[2] * 0.11


def kind(p, y):
    """What a pixel in the reference is a part of."""
    r, g, b = p[:3]
    if light(p) < 34:
        return "line"
    if r > 140 and r > b + 35:
        return "skin"
    if light(p) > 100 and abs(r - b) < 45:
        return "shoes" if y > 42 else "string"
    if y < HEAD_ROWS + 1 and r >= b + 4:
        return "hair"
    if b > r + 24 and y > 34:
        return "pants"
    if y > 49 or y > 42 and light(p) > 55:
        return "shoes"
    return "skin" if r > b + 45 else "top"


def load(name):
    image = Canvas.load(REFERENCE / f"{name}.png")
    c = Canvas(image.w, image.h)
    c.px = image.px

    # The figures are small in the picture, so their outline got two pixels wide. One is enough.
    def dark(x, y):
        p = c.get(x, y)
        return p[3] > 0 and light(p) < 40

    for _ in range(2):
        gone = [(x, y) for y in range(c.h) for x in range(c.w) if dark(x, y)
                and any(c.get(x + dx, y + dy)[3] == 0 for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)))
                and all(c.get(x + dx, y + dy)[3] == 0 or dark(x + dx, y + dy) for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)))]
        for x, y in gone:
            c.px[y][x] = (0, 0, 0, 0)

    # Specks from the shadow on the ground.
    for _ in range(3):
        for y in range(c.h):
            for x in range(c.w):
                near = sum(c.get(x + dx, y + dy)[3] > 0 for dx in (-1, 0, 1) for dy in (-1, 0, 1)) - 1
                if c.px[y][x][3] and (near <= 2 or y > c.h - 12 and dark(x, y) and near <= 3):
                    c.px[y][x] = (0, 0, 0, 0)

    # A frame with the feet at the bottom and the body in the middle.
    ys = [y for y in range(c.h) if any(p[3] for p in c.px[y])]
    body = [x for y in range(24, 34) for x in range(c.w) if c.px[y][x][3]]
    middle = {"inter": 13}.get(name, (min(body) + max(body)) // 2)
    frame = Canvas(W, H)
    frame.paste(c, W // 2 - middle, H - 1 - max(ys))
    frame.shift = H - 1 - max(ys)
    return frame


POSES = {n: load(n) for n in ("idle", "inter", "w1", "w2", "w3", "w4")}


def back_view():
    """The picture has no back, so it's the front with hair instead of a face and a hood instead of strings."""
    c = POSES["idle"].copy()
    off = c.shift
    hair = [[c.get(x, y) for x in range(W)] for y in range(off, off + 15)]
    for y in range(off + 10, off + 24):
        for x in range(8, 33):
            p = c.get(x, y)
            if p[3] and (kind(p, y - off) in ("skin", "line")) and all(c.get(x + dx, y)[3] for dx in (-1, 1)):
                source = next((hair[r][x] for r in range(5 + (y + x) % 5, 15) if kind(hair[r][x], r) == "hair"), None)
                if source and y < off + 23:
                    c.dot(x, y, shade(source, -0.18 if y > off + 17 else -0.05))
    for y in range(off + 22, off + 34):
        for x in range(10, 31):
            if kind(c.get(x, y), y - off) in ("string", "skin") and c.get(x, y)[3] and 12 < x < 28:
                c.dot(x, y, TOP)
    m = W // 2
    for i, half in enumerate((7, 8, 8, 8, 7, 6, 4)):
        c.r(m - half, off + 23 + i, half * 2, 1, shade(color(TOP), 0.1 if i == 0 else 0.02))
        c.dot(m - half - 1, off + 23 + i, shade(color(TOP), -0.45)).dot(m + half, off + 23 + i, shade(color(TOP), -0.45))
    c.r(m - 4, off + 30, 8, 1, shade(color(TOP), -0.45))
    return c


Canvas.shift = 0
Canvas.copy = lambda self: _copy(self)


def _copy(source):
    c = Canvas(source.w, source.h)
    c.px = [row[:] for row in source.px]
    c.shift = source.shift
    return c


BACK = back_view()


class Ink:
    """The colours of one person. ColorCodes below has the same methods, but leaves the colours for later."""
    def __init__(self, look):
        self.colors = dict(hair=HAIR, skin=SKIN, top=TOP, pants=PANTS, shoes=SHOES, extra="#e8dcc8", hat="#a0432f") | look

    def shade(self, part, amount=0.0):
        return shade(color(self.colors[part]), amount)

    def like(self, part, ratio):
        """The same light as in the picture, where the ratio is 1 for the usual colour of that part."""
        return tuple(min(255, int(v * min(1.45, 0.25 + 0.75 * ratio))) for v in color(self.colors[part]))


def dress(source, look, view, ink=None):
    """The same pose with somebody else's colours, hair and clothes."""
    if not look:
        return source
    ink = ink or Ink(look)
    c, off = _copy(source), source.shift
    bases = dict(hair=HAIR, skin=SKIN, top=TOP, pants=PANTS, shoes=SHOES)
    parts = [[kind(p, y - off) if p[3] else None for p in row] for y, row in enumerate(source.px)]
    neat = look.get("cut", "messy") != "messy"

    if neat:                                                   # comb the hair: tufts that stick out are cut
        def filled(x, y):
            return 0 <= x < W and 0 <= y < H and source.px[y][x][3] > 0
        for y in range(off, off + 19):
            for x in range(W):
                if filled(x, y) and sum(filled(x + dx, y + dy) for dx in range(-2, 3) for dy in range(-2, 3)) < 15:
                    c.px[y][x], parts[y][x] = (0, 0, 0, 0), None

    for y in range(H):
        for x in range(W):
            part = parts[y][x]
            if part == "string":
                part = "top" if look.get("plain") or look.get("coat") else None
                if part:
                    c.dot(x, y, ink.shade("top"))
                continue
            if part in bases and part in look:
                c.dot(x, y, ink.like(part, light(source.px[y][x]) / light(color(bases[part]))))

    skin_rows = [y for y in range(off + 12, off + 24) if any(p == "skin" for p in parts[y])]
    face = [x for y in skin_rows for x in range(W) if parts[y][x] == "skin"] or [16, 24]
    chin, left, right = (max(skin_rows) if skin_rows else off + 21), min(face), max(face)

    if look.get("beard") and view != "back":
        for y in range(chin - 2, chin + 1):
            for x in range(left + (3 if view == "front" else 5), right + 1 - (3 if view == "front" else 0)):
                if parts[y][x] == "skin":
                    c.dot(x, y, ink.shade("hair", -0.08 if (x + y) % 2 else 0.05))
    if look.get("mustache") and view != "back":
        m = (left + right) // 2 + (3 if view == "side" else 0)
        for x, y in [(m + i, chin - 2) for i in range(-2, 4)] + [(m - 3, chin - 1), (m - 2, chin - 1), (m + 3, chin - 1), (m + 4, chin - 1)]:
            if parts[y][x] == "skin":
                c.dot(x, y, ink.shade("hair"))
    if look.get("glasses") and view != "back":
        # A rim under each eye and a bar between them. More than that hides the face.
        eyes = [(x, y) for y in range(off + 14, off + 19) for x in range(left + 3, right + 1) if parts[y][x] == "line"]
        if eyes:
            low = max(y for _, y in eyes)
            for x in sorted({x for x, _ in eyes}):
                if parts[low + 1][x] == "skin":
                    c.dot(x, low + 1, look["glasses"])
            for x in range(min(x for x, _ in eyes), max(x for x, _ in eyes) + 1):
                if parts[low - 2][x] == "skin":
                    c.dot(x, low - 2, look["glasses"])

    if look.get("cut") == "long":
        head = [x for y in range(off + 8, off + 16) for x in range(W) if c.px[y][x][3]]
        a, b = min(head), max(head)
        spans = [(a, 5), (b - 4, 5)] if view == "front" else [(a, b - a + 1)] if view == "back" else [(a, 8)]
        for x, k in spans:
            for y in range(off + 12, off + 33):
                w = k - (1 if y > off + 30 else 0) - (1 if y > off + 31 else 0)
                for i in range(w):
                    if y < off + 20 and parts[y][x + i] == "skin":
                        continue
                    edge = i in (0, w - 1) or y == off + 32
                    c.dot(x + i, y, LINE if edge else ink.shade("hair", (0.12, 0, -0.14, 0)[(i + y // 6) % 4] - (y - off - 12) * 0.008))
    if look.get("cut") == "bun":
        head = [x for x in range(W) if c.px[off + 6][x][3]]
        m = (min(head) + max(head)) // 2 - (3 if view == "side" else 0)
        rows = [y for y in range(H) if c.px[y][m][3]]
        t = min(rows)
        c.oval(m, t - 1, 5, 4.5, LINE).oval(m, t - 1, 4, 3.5, ink.shade("hair")).r(m - 2, t - 4, 4, 1, ink.shade("hair", 0.22))
        c.r(m - 3, t - 3, 1, 2, ink.shade("hair", 0.16)).r(m - 1, t, 5, 1, ink.shade("hair", -0.2))

    hip = off + 38
    if look.get("coat"):
        for y in range(hip - 1, hip + 8):
            torso = [x for x in range(W) if parts[y][x] == "pants"]
            if not torso:
                continue
            a, b = min(torso), max(torso)
            c.r(a, y, b - a + 1, 1, LINE if y == hip + 7 else ink.shade("top", -0.2 if y > hip + 4 else -0.04)).dot(a, y, ink.shade("top", 0.14))
        if True:
            a, b = W // 2 - 8, W // 2 + 8
            if view == "front":
                c.r((a + b) // 2, off + 27, 1, 19, ink.shade("top", -0.4))
                for y in range(off + 29, hip + 4, 5):
                    c.dot((a + b) // 2 + 2, y, "#d0b888")
    if look.get("apron") and view != "back":
        a = color(look["apron"])
        x, w = (W // 2 - 5, 11) if view == "front" else (W // 2 - 1, 9)
        for y in range(off + 28, off + 46):
            row = [i for i in range(x, x + w) if parts[y][i] in ("top", "pants", "line", "string")]
            if not row:
                continue
            tone = 0.2 if y == off + 28 else -0.3 if y in (off + 37, off + 45) else 0
            c.r(row[0], y, row[-1] - row[0] + 1, 1, shade(a, tone)).dot(row[0], y, shade(a, 0.12)).dot(row[-1], y, shade(a, -0.3))
        c.r(x + 2, off + 24, 1, 4, a).r(x + w - 3, off + 24, 1, 4, a)

    middle = W // 2
    if look.get("stripes"):
        for y in range(off + 24, hip + 1):
            for x in range(W):
                if parts[y][x] in ("top", "string") and (y - off) % 5 < 2:
                    c.dot(x, y, ink.like("extra", min(1.15, light(source.px[y][x]) / light(color(TOP))) if parts[y][x] == "top" else 1))
    if look.get("bib"):                                        # dungarees: the trousers go on up to the chest
        a, w = (middle - 5, 10) if view != "side" else (middle - 2, 8)
        for y in range(off + 23, hip + 1):
            is_strap = y < off + 28 or view == "back" and y < off + 34
            for x in range(a, a + w):
                if parts[y][x] in ("top", "string", "line") and (not is_strap or x - a in (0, 1, w - 2, w - 1) and (view != "side" or x - a < 2)):
                    c.dot(x, y, ink.shade("pants", 0.22 if y == off + 28 else 0.1 if x == a else -0.18 if x == a + w - 1 else 0.02))
        if view != "back":
            c.dot(a + 1, off + 29, "#f0c868").dot(a + w - 2, off + 29, "#f0c868")
    if look.get("skirt"):
        for y in range(hip - 2, hip + 11):
            torso = [x for x in range(W) if parts[y][x] == "pants" and abs(x - middle) < 9] if y < hip + 4 else []
            if y == hip - 2 or torso and y < hip:
                left_edge, right_edge = min(torso or [middle - 6]), max(torso or [middle + 5])
            flare = (y - hip + 2) // 4
            a, b = left_edge - flare, right_edge + flare
            c.r(a - 1, y, b - a + 3, 1, LINE)
            if y < hip + 10:
                c.r(a, y, b - a + 1, 1, ink.shade("top", -0.04 if y < hip + 7 else -0.16))
                for x in range(a, b + 1, 4):
                    c.dot(x + 1, y, ink.shade("top", 0.14)).dot(x + 3, y, ink.shade("top", -0.2))
    if look.get("lashes") and view != "back":
        eyes = [(x, y) for y in range(off + 14, off + 19) for x in range(left + 3, right + 1) if parts[y][x] == "line"]
        if eyes:
            high, first, last = min(y for _, y in eyes), min(x for x, _ in eyes), max(x for x, _ in eyes)
            for x in (first - 1, last + 1) if view == "front" else (first - 1,):
                if parts[high][x] == "skin":
                    c.dot(x, high, LINE)
    if look.get("headwear"):
        t = min(y for y in range(H) if sum(p[3] > 0 for p in source.px[y]) >= 6)
        head = [x for y in range(t + 4, t + 9) for x in range(W) if source.px[y][x][3]]
        a, b = min(head) + (1 if not neat else 0), max(head) - (1 if not neat else 0)
        m, half = (a + b + 1) / 2, (b - a + 1) / 2
        if look["headwear"] == "beanie":
            for y in range(t - 2, t + 6):
                reach = half * math.sqrt(max(0, 1 - ((t + 6 - y) / 8.6) ** 2))
                x0, x1 = round(m - reach), round(m + reach)
                c.r(x0 - 1, y, x1 - x0 + 2, 1, LINE)
                for x in range(x0, x1):
                    c.dot(x, y, ink.shade("hat", (0.14 if x < m - 2 else -0.05) - (0.13 if (x - x0) % 3 == 2 else 0)))
            c.r(round(m - 4), t - 3, 8, 1, LINE)
            c.r(a - 1, t + 5, b - a + 3, 5, LINE)
            for x in range(a, b + 1):
                c.r(x, t + 6, 1, 3, ink.shade("hat", 0.24 if x % 3 else 0.06)).dot(x, t + 8, ink.shade("hat", 0.02 if x % 3 else -0.1))
        else:
            for y in range(t - 1, t + 7):
                reach = half * math.sqrt(max(0, 1 - ((t + 7 - y) / 9) ** 2)) + 0.5
                x0, x1 = round(m - reach), round(m + reach)
                c.r(x0 - 1, y, x1 - x0 + 2, 1, LINE).r(x0, y, x1 - x0, 1, ink.shade("hat", 0.1 if y < t + 1 else 0)).dot(x0 + 1, y, ink.shade("hat", 0.2))
                c.dot(x1 - 1, y, ink.shade("hat", -0.2))
            c.r(round(m - 4), t - 2, 8, 1, LINE)
            if view == "side":
                c.r(round(m), t + 5, round(half) + 5, 4, LINE).r(round(m) + 1, t + 6, round(half) + 3, 1, ink.shade("hat", 0.16)).r(round(m) + 1, t + 7, round(half) + 3, 1, ink.shade("hat", -0.2))
                c.r(a - 1, t + 7, round(half) + 2, 1, LINE)
            elif view == "front":
                c.r(a, t + 5, b - a + 1, 4, LINE).r(a + 1, t + 6, b - a - 1, 1, ink.shade("hat", 0.2)).r(a + 1, t + 7, b - a - 1, 1, ink.shade("hat", -0.16))
                c.r(round(m) - 2, t + 1, 4, 3, "#f0e6d2")
            else:
                c.r(a - 1, t + 7, b - a + 3, 1, LINE).r(round(m) - 3, t + 5, 6, 1, LINE).r(round(m) - 2, t + 6, 4, 1, ink.shade("hair"))

    for _ in range(look.get("short", 0)):                      # shorter legs
        c.px.pop(off + 49)
        c.px.insert(0, [(0, 0, 0, 0)] * W)
    return c


STANDING = POSES["w4"]
SIDE_STEPS = walking.side_steps(STANDING, dict(skin=SKIN, top=TOP, pants=PANTS, shoes=SHOES))


def draw_sheet(look, ink=None):
    """Three rows: side, towards you, away from you. Standing still, then the steps, and in the first row also reaching."""
    big = Canvas(W * (walking.STEPS + 2), H * 3)
    rows = (
        ([STANDING, *SIDE_STEPS, POSES["inter"]], "side"),
        ([POSES["idle"], *walking.front_steps(POSES["idle"])], "front"),
        ([BACK, *walking.front_steps(BACK)], "back"),
    )
    for row, (frames, view) in enumerate(rows):
        for column, frame in enumerate(frames):
            big.paste(dress(frame, look, view, ink), W * column, H * row)
    return big


def sheet(name, look):
    draw_sheet(look).save(OUT / "characters" / f"{name}.png")


# --- The player, who chooses colours and clothes in the game ---

class ColorCodes:
    """Instead of a colour, a pixel says which part it belongs to and how light it is. PlayerPainter in the game reads them:
    red = the part, green = how light, blue = how it was made (0 like, 1 shade). Alpha 254 means that it is a code, and 255 a real colour."""
    PARTS = ("hair", "skin", "top", "pants", "shoes", "extra", "hat")

    def __init__(self):
        self.codes = {}

    def add(self, code):
        # The canvas only takes colours, so every code borrows one that nothing else has.
        borrowed = (255, len(self.codes) // 256, len(self.codes) % 256)
        return next((k for k, v in self.codes.items() if v == code), None) or self.codes.setdefault(borrowed, code) and borrowed

    def shade(self, part, amount=0.0):
        return self.add((self.PARTS.index(part), round((amount + 1) * 100), 1, 254))

    def like(self, part, ratio):
        return self.add((self.PARTS.index(part), min(255, round(ratio * 100)), 0, 254))


# What is drawn on top of the figure, in the order the game puts it there. The colours don't matter here.
LAYERS = {
    "lashes": dict(lashes=True), "beard": dict(beard=True), "mustache": dict(mustache=True), "glasses": dict(glasses="#2a2430"),
    "long": dict(cut="long"), "bun": dict(cut="bun"),
    "sweater": dict(plain=True), "stripes": dict(plain=True, stripes=True), "coat": dict(coat=True),
    "apron": dict(plain=True, apron="#8a5a44"), "dungarees": dict(plain=True, bib=True), "dress": dict(plain=True, skirt=True),
    "cap": dict(headwear="cap"), "beanie": dict(headwear="beanie"),
}


def player_layers():
    everything = dict(hair=HAIR, skin=SKIN, top=TOP, pants=PANTS, shoes=SHOES)

    def save(name, look, without=None):
        ink = ColorCodes()
        big = draw_sheet(everything | look, ink)
        under = draw_sheet(everything | without, ink).px if without is not None else None
        for y, row in enumerate(big.px):
            for x, p in enumerate(row):
                row[x] = (0, 0, 0, 0) if under and p == under[y][x] else ink.codes.get(p[:3], p)
        big.save(OUT / "player" / f"{name}.png")

    save("messy", {})
    save("neat", dict(cut="neat"))
    for name, look in LAYERS.items():
        save(name, look, dict(cut="neat") if "cut" in look else {})


if __name__ == "__main__":
    for key, value in PEOPLE.items():
        if not sys.argv[1:] or key in sys.argv[1:]:
            sheet(key, value)
    if not sys.argv[1:] or "player" in sys.argv[1:]:
        player_layers()
