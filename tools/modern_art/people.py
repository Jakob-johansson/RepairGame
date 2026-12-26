"""The player, and how everybody looks from the side and the back. The three pictures in reference/ (front, side and back) are
about twice as big as the game's figures. Colours, hair and clothes are put on top of them. Everybody else is in townsfolk.py. A frame is 40x66 with the feet at the bottom."""
import math
from pathlib import Path

import walking
from canvas import LINE, OUT, Canvas, color, shade

W, H = 40, 66
REFERENCE = Path(__file__).resolve().parent / "reference"
HEAD_ROWS = 23

# The colours in the picture. The game has the same ones in PlayerLook.
HAIR, SKIN, TOP, PANTS, SHOES = "#6b423d", "#f8bd9b", "#3f384a", "#41425b", "#ebe1d7"


def light(p):
    return p[0] * 0.3 + p[1] * 0.59 + p[2] * 0.11


def kind(p, y):
    """What a pixel in the reference is a part of. The colours there are few and clear."""
    r, g, b = p[:3]
    if light(p) < 30:
        return "line"
    if r > 165 and r > b + 45:
        return "skin"
    if y < HEAD_ROWS:
        return "hair" if r > b + 6 else "eye"
    if y > 51:
        return "shoes"
    if light(p) > 90 and abs(r - b) < 45:
        return "string" if y < 40 else "shoes"
    if r > b + 30:
        return "skin"
    return "pants" if b > r + 17 and y > 30 or y > 38 else "top"


# The rows of the head, the body and the legs in the pictures, and in the game, where heads are bigger.
ROWS = ((0, 0), (43, HEAD_ROWS), (86, 38), (135, 56))
HEAD_SCALE, BODY_SCALE = 0.535, 0.47


def load(name, top, middle):
    """One of the pictures in the size of the game. A pixel gets the usual colour among the ones it covers, but thin dark lines win."""
    image = Canvas.load(REFERENCE / f"{name}.png")
    frame = Canvas(W, H)
    frame.shift = 9

    def source(row):
        for (a, x), (b, y) in zip(ROWS, ROWS[1:]):
            if row <= y:
                return a + (row - x) * (b - a) / (y - x)
        return ROWS[-1][0]

    for row in range(ROWS[-1][1]):
        ys = range(top + int(source(row)), top + max(int(source(row)) + 1, int(source(row + 1))))
        scale = HEAD_SCALE if row < HEAD_ROWS else BODY_SCALE
        for x in range(W):
            left = middle + (x - W / 2) / scale
            xs = range(int(left), max(int(left) + 1, int(left + 1 / scale)))
            found = [image.get(i, j) for j in ys for i in xs]
            solid = sorted((p for p in found if p[3] > 127), key=light)
            if len(solid) * 2 > len(found):
                dark = sum(light(p) < 30 for p in solid)
                p = solid[0] if dark >= len(solid) * (0.4 if row >= HEAD_ROWS else 0.55) else solid[(len(solid) + dark) // 2]
                frame.px[H - ROWS[-1][1] + row][x] = p[:3] + (255,)
    return outlined(frame)


def outlined(c):
    """The edge is one dark pixel."""
    filled = [[p[3] > 0 for p in row] for row in c.px]
    for y in range(H):
        for x in range(W):
            if filled[y][x] and any(not (0 <= x + dx < W and y + dy >= 0) or y + dy < H and not filled[y + dy][x + dx] for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))):
                c.px[y][x] = color(LINE) + (255,)
    return c


Canvas.shift, Canvas.is_sitting = 0, False
Canvas.copy = lambda self: _copy(self)


def _copy(source):
    c = Canvas(source.w, source.h)
    c.px = [row[:] for row in source.px]
    c.shift = source.shift
    return c


FRONT, STANDING, BACK = load("front", 101, 126), load("side", 104, 127), load("back", 103, 127.5)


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
        return _copy(source)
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
        spans = [(a, 5), (b - 4, 5)] if view == "front" else [(a, b - a + 1)] if view == "back" else [(a - 1, 10)]
        for x, k in spans:
            for y in range(off + 12, off + 34):
                for i in range(k):
                    # The locks end at different heights, and on the side the hair goes back a little on its way down.
                    end = off + 30 + (0, 2, 3, 2, 1, 3, 2)[(i + x) % 7] - (1 if i in (0, k - 1) else 0)
                    if y > end or view == "side" and (i == 0 and y < off + 17 or i > 7 - (y - off - 12) // 9 and y > off + 20):
                        continue
                    if view != "back" and y < off + 21 and (parts[y][x + i] in ("skin", "eye") or view == "side" and i > 5 and parts[y][x + i]):
                        continue
                    edge = i in (0, k - 1) or y == end or view == "side" and (i == 1 and y < off + 17 or i == 7 - (y - off - 12) // 9 and y > off + 20)
                    c.dot(x + i, y, LINE if edge else ink.shade("hair", (0.12, 0, -0.14, 0)[(i + y // 6) % 4] - (y - off - 12) * 0.008))
    if look.get("cut") == "buns":                                # one on each side, or just the one that can be seen
        head = [x for x in range(W) if c.px[off + 6][x][3]]
        for m in (min(head) + 2, max(head) - 2) if view != "side" else (min(head) + 3,):
            c.oval(m, off + 3, 5, 5, LINE).oval(m, off + 3, 4, 4, ink.shade("hair")).r(m - 2, off, 3, 1, ink.shade("hair", 0.2)).r(m - 1, off + 5, 3, 1, ink.shade("hair", -0.2))
    if look.get("mask") and view != "back":                     # over the nose and down into the collar
        for y in range(off + 18, off + 25):
            for x in range(W):
                if parts[y][x] == "skin" and x >= left + (3 if view == "side" else 1):
                    c.dot(x, y, shade(color(look["mask"]), 0.12 if y == off + 18 else -0.15 if y > off + 21 else 0))
    if look.get("cut") == "bun":
        head = [x for x in range(W) if c.px[off + 6][x][3]]
        m = (min(head) + max(head)) // 2 - (3 if view == "side" else 0)
        rows = [y for y in range(H) if c.px[y][m][3]]
        t = min(rows)
        c.oval(m, t - 1, 5, 4.5, LINE).oval(m, t - 1, 4, 3.5, ink.shade("hair")).r(m - 2, t - 4, 4, 1, ink.shade("hair", 0.22))
        c.r(m - 3, t - 3, 1, 2, ink.shade("hair", 0.16)).r(m - 1, t, 5, 1, ink.shade("hair", -0.2))

    hip = off + 38
    sits = source.is_sitting
    if look.get("coat") and not sits:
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
        for y in range(off + 28, off + (37 if sits else 46)):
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
    if look.get("skirt") and sits:
        for y in range(off + 31, hip + 1):
            for x in range(W):
                if parts[y][x] == "pants":
                    c.dot(x, y, ink.shade("top", -0.1))
    elif look.get("skirt"):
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
                    for i, tone in ((1, 0.14), (3, -0.2)):
                        if x + i <= b:
                            c.dot(x + i, y, ink.shade("top", tone))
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


SIDE_STEPS = walking.side_steps(STANDING, dict(skin=SKIN, top=TOP, pants=PANTS, shoes=SHOES))


REACHING = walking.reaching(STANDING, dict(skin=SKIN, top=TOP))
SITTING = [walking.sitting(STANDING, dict(skin=SKIN, top=TOP, pants=PANTS, shoes=SHOES), drinks) for drinks in (False, True)]
COLUMNS = walking.STEPS + 4


def adult(px, start, view, is_sitting=False):
    """The picture is of somebody with a big head and short legs. A grown-up gets a smaller head and a longer body, by leaving out
    rows and columns in the hair and repeating rows in the clothes, so every pixel stays as sharp as it was."""
    rows, narrow = [], (12, 17) if view == "side" else (19, 22)
    for y, row in enumerate(px):
        part = y - start
        if part in (3, 11, 13):
            continue
        if part < HEAD_ROWS:
            row = [(0, 0, 0, 0), *(p for x, p in enumerate(row) if x not in narrow), (0, 0, 0, 0)]
        rows.append(row)
        if part in (28, 33) or not is_sitting and part in (31, 36, 45, 49):   # on a chair the hands have to reach the table
            rows.append(row[:])
    return rows[len(rows) - H:] if len(rows) >= H else [[(0, 0, 0, 0)] * W for _ in range(H - len(rows))] + rows


def draw_sheet(look, ink=None):
    """Three rows: side, towards you, away from you. Standing still, then the steps, and in the first row also reaching, sitting and drinking."""
    big = Canvas(W * COLUMNS, H * 3)
    rows = (
        ([STANDING, *SIDE_STEPS, REACHING, *SITTING], "side"),
        ([FRONT, *walking.front_steps(FRONT)], "front"),
        ([BACK, *walking.front_steps(BACK)], "back"),
    )
    for row, (frames, view) in enumerate(rows):
        for column, frame in enumerate(frames):
            cell = dress(frame, look, view, ink)
            if frame in SITTING:
                walking.cup(cell, drinks=frame is SITTING[1])
            cell.px = adult(cell.px, frame.shift, view, is_sitting=frame in SITTING)
            big.paste(cell, W * column, H * row)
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
    sheet("player", {})
    player_layers()
