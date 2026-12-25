"""Golfen and Balder the cats, Emelie's portrait from docs/concept-art/world-vision.png, and the repair bench in evening colours."""
import math
import sys
from pathlib import Path

from canvas import BAYER, LINE, OUT, ROOT, Canvas, color, mix, shade

FIRST_LOOK = ROOT / "docs" / "original-art" / "first-look"

# Golfen: B brown, G grey, K dark spot, L light, D shade, P pink, E eye. Balder: N black, M light on the fur, D shade, P nose, E eye. "." nothing
GOLFEN_SITTING = [
    "...............",
    "..B....G.......",
    ".BPB..GPG......",
    ".BBKBGKGG......",
    ".BBBKGGGG......",
    ".BEBLLGEG......",
    ".BLLPPLLG......",
    "..BLLLLG.......",
    "..BBLLBKBB.....",
    ".BKBLLBBBGG....",
    ".BBBLLBKGGGG...",
    ".BLDLLBBBKGG..K",
    ".BLDLLBKBBGB..B",
    ".GLDLLDBBBKB.KK",
    ".LLDLLDBKBBBBB.",
    "..LL.LLLBBBBB..",
]
GOLFEN_SLEEPING = [
    "....................",
    "..B...G.............",
    ".BPB.GPG...BBKBB....",
    ".BKBBGKG.BKBBBGGKG..",
    ".BBBGGGGBBBKBGGGGGG.",
    ".EEBLEEGBKBBBGKGGKG.",
    ".LLLPLLGBBBKBBGGGGG.",
    "..LLLLBDDBBBBKBBKGB.",
    "..BLLLBBBDDDBBBBBBB.",
    "...LLLBBKBBBBBKBBB..",
]
BALDER_SITTING = [
    "...............",
    "..N....N.......",
    ".NDN..NDM......",
    ".NNNNNNNM......",
    ".NNNNNNNM......",
    ".NENNNENM......",
    ".NNNPPNNM......",
    "..NNNNNM.......",
    "..NNNNNNMM.....",
    ".NNNNNNNNMM....",
    ".NNNNNNNNNMM...",
    ".NNDNNNNNNNM..M",
    ".NNDNNNNNNNM..N",
    ".NNDNNDNNNNN.NN",
    ".NNDNNDNNNNNNN.",
    "..NN.NNNNNNNN..",
]
BALDER_SLEEPING = [
    "....................",
    "..N...N.............",
    ".NDN.NDN...MMMMM....",
    ".NNNNNNN.MMNNNNNMM..",
    ".NNNNNNNNNNNNNNNNMM.",
    ".DDNNDDNNNNNNNNNNNM.",
    ".NNNPNNNNNNNNNNNNNM.",
    "..NNNNNDDNNNNNNNNNN.",
    "..NNNNNNNDDDNNNNNNN.",
    "...NNNNNNNNNNNNNNN..",
]
GOLFEN = {"B": "#8c6446", "G": "#8a8490", "K": "#4c3830", "L": "#b8a28c", "D": "#8a7664", "P": "#d88c8c", "E": "#2a2234"}
BALDER = {"N": "#332d42", "M": "#544c6c", "D": "#6e658a", "P": "#8c6878", "E": "#f0c850"}


def cat(name, rows, tones, is_mirrored=False):
    rows = [row[::-1] for row in rows] if is_mirrored else rows
    w, h = len(rows[0]) + 2, len(rows) + 2
    c = Canvas(w, h)
    filled = {(x + 1, y + 1): k for y, row in enumerate(rows) for x, k in enumerate(row) if k != "."}
    for (x, y) in filled:
        for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            if (x + dx, y + dy) not in filled:
                c.dot(x + dx, y + dy, LINE)
    for (x, y), k in filled.items():
        tone = color(tones[k])
        if k in "BGLN" and (x, y + 1) not in filled:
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


# The lamp above the bench, as a share of the desk. The desk and the mat are lit by the same one.
LAMP = (0.52, 0.30)


def lamp_light(x, y):
    """1 below the lamp and 0 far away, for a place on the desk."""
    dx, dy = (x - LAMP[0]) / 0.66, (y - LAMP[1]) / 0.85
    return max(0.0, 1 - math.hypot(dx, dy)) ** 0.8


def lit(c, light, x, y, strength=1.0, steps=7):
    """A colour in the light of the lamp, in steps that are blended with a dither pattern like in the rooms."""
    level = light * steps
    step = int(level) + (1 if (level % 1) * 16 > BAYER[y % 4][x % 4] else 0)
    light = step / steps
    warm = mix(c, "#f0a468", 0.24 * light * strength)
    return mix(warm, "#1e1630", 0.42 * (1 - light) * strength)


def desk():
    """The desk in the size of the rooms: one pixel here is two on the screen."""
    w, h, front = 576, 324, 12
    c = Canvas(w, h, seed=7)
    wood = color("#744a3e")
    top = 0
    for height in (30, 48, 44, 50, 46, 44, 50):
        tone = shade(wood, c.rnd.choice((-0.05, 0.0, 0.04)))
        height = min(height, h - front - top)
        c.r(0, top, w, height, tone).r(0, top, w, 1, shade(tone, 0.16)).r(0, top + height - 1, w, 1, shade(tone, -0.5))
        # The boards end at different places.
        for x in (c.rnd.randrange(40, 260), c.rnd.randrange(330, 540)):
            c.r(x, top, 1, height, shade(tone, -0.45)).r(x + 1, top + 1, 1, height - 2, shade(tone, 0.12))
            c.dot(x - 3, top + 4, shade(tone, -0.4)).dot(x + 4, top + 4, shade(tone, -0.4))
            c.dot(x - 3, top + height - 6, shade(tone, -0.4)).dot(x + 4, top + height - 6, shade(tone, -0.4))
        # Long, calm grain that waves a little.
        for _ in range(height // 2):
            x, y = c.rnd.randrange(-20, w), top + c.rnd.randrange(3, max(4, height - 3))
            length, grain = c.rnd.randrange(14, 90), shade(tone, c.rnd.choice((-0.13, -0.09, -0.09, 0.07)))
            c.r(x, y, length, 1, grain)
            if top + 3 < y < top + height - 4:
                c.r(x + length, y + c.rnd.choice((-1, 1)), length // 2, 1, grain)
        top += height

    for x, y in ((60, 140), (498, 232), (300, 298)):
        c.oval(x, y, 6, 2, shade(wood, -0.28)).oval(x, y, 3, 1, shade(wood, -0.42))
    for x, y, length in ((404, 214, 7), (416, 220, 5), (150, 262, 6), (520, 118, 5)):  # scratches from many years of repairs
        c.line([(x, y + length // 2), (x + length, y)], shade(wood, 0.3))

    for y in range(h - front):
        for x in range(w):
            c.px[y][x] = lit(c.px[y][x], lamp_light(x / w, y / h), x, y) + (255,)
    c.r(0, h - front, w, front, "#24161f").r(0, h - front, w, 1, "#8a5c4c").r(0, h - front + 1, w, 2, "#4a2e30").r(0, h - 1, w, 1, LINE)
    c.save(OUT / "desk.png")


# The colours of the original mat, and what they are in the evening.
MAT = {"#3b6e9e": "#37508a", "#18304a": "#1b1e3c", "#6296c4": "#6682bc", "#305e8a": "#2c4072", "#264a6d": "#243058"}


def repair_mat():
    """The same mat with every compartment where it was, but in the calm blue of the rooms and below the same lamp."""
    image = Canvas.load(FIRST_LOOK / "repair_mat.png")
    tones = {color(old): color(new) for old, new in MAT.items()}
    for y, row in enumerate(image.px):
        for x, p in enumerate(row):
            if p[3]:
                light = lamp_light((250 + x) / 960, (118 + y) / 540)
                row[x] = lit(tones[p[:3]], light, x // 2, y // 2, 0.45) + (p[3],)
    image.save(OUT / "repair_mat.png")


def clipboard():
    image = Canvas.load(FIRST_LOOK / "clipboard.png")
    for y, row in enumerate(image.px):
        for x, p in enumerate(row):
            if p[3]:
                row[x] = lit(p, lamp_light((18 + x) / 960, (60 + y) / 540), x // 2, y // 2, 0.4) + (p[3],)
    image.save(OUT / "clipboard.png")


def shadow(c, x, y, w, h):
    """Dithered, so it needs no half see-through pixels."""
    for yy in range(y, y + h):
        for xx in range(x, x + w):
            if 0 <= xx < c.w and 0 <= yy < c.h:
                c.px[yy][xx] = color("#1a1020") + (110,)


def tool_roll(name, is_for_hands):
    """A leather roll for the tools: a pocket with stitches for the long ones, and hollows for the brush and the heat gun.
    By hand there is no spudger and no tweezers, so that roll has no empty places for them."""
    c = Canvas(138, 180, seed=3)
    leather = color("#9a6a4c")
    shadow(c, 3, 4, 135, 176)
    c.b(0, 0, 135, 177, leather)
    for _ in range(350):
        c.r(c.rnd.randrange(3, 130), c.rnd.randrange(3, 172), c.rnd.randrange(1, 4), 1, shade(leather, c.rnd.choice((-0.06, 0.05))))

    def stitches(x, y, w, h):
        for xx in range(x, x + w, 4):
            c.r(xx, y, 2, 1, "#d8b088").r(xx, y + h - 1, 2, 1, "#d8b088")
        for yy in range(y + 2, y + h, 4):
            c.r(x, yy, 1, 2, "#d8b088").r(x + w - 1, yy, 1, 2, "#d8b088")

    stitches(4, 4, 127, 169)
    # A hollow for every tool, darker than the leather.
    others = () if is_for_hands else ((38, 7, 20, 92), (62, 7, 27, 92))
    for x, y, w, h in ((8, 7, 24, 92), *others, (95, 6, 36, 62), (95, 70, 36, 30), (31, 106, 76, 18), (21, 129, 93, 39)):
        c.r(x + 1, y, w - 2, h, shade(leather, -0.3)).r(x, y + 1, w, h - 2, shade(leather, -0.3))
        c.r(x + 1, y, w - 2, 1, shade(leather, -0.55)).r(x, y + 1, 1, h - 2, shade(leather, -0.45)).r(x + 1, y + h - 1, w - 2, 1, shade(leather, 0.15))
    # The pocket the long ones are pushed into.
    c.r(6, 62, 85, 40, shade(leather, 0.06)).r(6, 62, 85, 1, shade(leather, 0.3)).r(6, 63, 85, 1, shade(leather, -0.2)).r(6, 101, 85, 1, shade(leather, -0.4))
    if is_for_hands:                                            # the owner's name, pressed into the leather
        c.r(39, 20, 48, 26, shade(leather, -0.12)).r(40, 21, 46, 24, shade(leather, 0.04))
        c.text(57, 31, "DAD", shade(leather, 0.2)).text(56, 30, "DAD", shade(leather, -0.5))
    for x in (34,) if is_for_hands else (34, 59):
        c.r(x, 63, 1, 38, shade(leather, -0.35))
        for y in range(65, 100, 4):
            c.r(x + 1, y, 1, 2, "#d8b088")
    light_up(c, 870, 54)
    c.save(OUT / "bench" / f"{name}.png")


def light_up(c, left, top):
    """The lamp shines on things on the desk too. left and top are where they lie on the screen."""
    for y, row in enumerate(c.px):
        for x, p in enumerate(row):
            if p[3] == 255:
                row[x] = lit(p, lamp_light((left + x * 2) / 1152, (top + y * 2) / 648), x, y, 0.7) + (255,)


def small_things():
    c = Canvas(40, 40)                                          # a mug of coffee from above
    c.oval(20, 22, 17, 16, "#22141e")
    c.r(27, 14, 12, 11, LINE).r(28, 15, 10, 9, "#4f7f96").r(28, 17, 7, 5, "#3a2430")
    c.oval(17, 18, 16, 16, LINE).oval(17, 18, 15, 15, "#6fa3b4").oval(16, 17, 13, 13, "#8cc0c8").oval(17, 18, 12, 12, "#2a1820")
    c.oval(17, 19, 11, 11, "#6a3e2a").oval(15, 17, 6, 5, "#83523a").r(11, 14, 4, 1, "#b0825c").r(10, 15, 2, 1, "#b0825c").r(20, 23, 5, 1, "#54301f")
    light_up(c, 872, 426)
    c.save(OUT / "bench" / "mug.png")

    c = Canvas(34, 34)                                          # a magnetic dish that keeps the screws together
    c.oval(17, 18, 15, 14, "#22141e").oval(15, 15, 15, 15, LINE).oval(15, 15, 14, 14, "#a8a4c4").oval(16, 16, 12, 12, "#5c5878").oval(16, 17, 11, 11, "#716d90")
    for x, y in ((10, 11), (17, 9), (13, 17), (21, 15), (18, 21), (10, 22)):
        c.r(x - 1, y - 1, 4, 4, LINE).r(x, y - 1, 2, 4, "#dcd8f0").r(x - 1, y, 4, 2, "#dcd8f0").r(x, y, 2, 1, "#56526e")
    light_up(c, 946, 460)
    c.save(OUT / "bench" / "screw_tin.png")


if __name__ == "__main__":
    cat("golfen_sitting", GOLFEN_SITTING, GOLFEN)
    cat("golfen_sleeping", GOLFEN_SLEEPING, GOLFEN)
    cat("balder_sitting", BALDER_SITTING, BALDER, is_mirrored=True)
    cat("balder_sleeping", BALDER_SLEEPING, BALDER, is_mirrored=True)
    emelie()
    desk()
    repair_mat()
    clipboard()
    tool_roll("tool_roll", is_for_hands=False)
    tool_roll("tool_roll_hands", is_for_hands=True)
    small_things()
