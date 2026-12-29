"""Golfen and Balder: one sheet each, with everything they do. Run it with "python cats.py"."""
from canvas import LINE, OUT, Canvas, color, shade

# Golfen is drawn, and Balder has the same shapes in black.
# B brown, G grey, K dark spot, L light, D shade, F leg on the far side, P pink, E eye, C closed eye, "." nothing. They look to the left.
SITTING = [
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
SLEEPING = [
    "..B...G.............",
    ".BPB.GPG...BBKBB....",
    ".BKBBGKG.BKBBBGGKG..",
    ".BBBGGGGBBBKBGGGGGG.",
    ".CCBLCCGBKBBBGKGGKG.",
    ".LLLPLLGBBBKBBGGGGG.",
    "..LLLLBDDBBBBKBBKGB.",
    "..BLLLBBBDDDBBBBBBB.",
    "...LLLBBKBBBBBKBBB..",
]
HEAD = SITTING[:7]
TRUNK = [                                                       # the body from the side, without legs and tail
    "BBKBBGGGBB..",
    "BBKBBBGGGGB.",
    "BKBBBBGGKGGB",
    "BBBKBBBBGGGB",
    "LLBBBBBBBGGB",
    ".LLLLLLLBBB.",
]
TONES = {
    "golfen": {"B": "#8c6446", "G": "#8a8490", "K": "#4c3830", "L": "#b8a28c", "D": "#8a7664", "P": "#d88c8c", "E": "#2a2234", "C": "#4c3830", "F": "#6a4e3a"},
    "balder": {"B": "#332d42", "G": "#332d42", "K": "#332d42", "L": "#332d42", "D": "#6e658a", "P": "#8c6878", "E": "#f0c850", "C": "#6e658a", "F": "#282238", "M": "#544c6c"},
}
W, H = 28, 22                                                   # one picture in the sheet. The paws stand on the row above the last one.


def put(cells, rows, x, y):
    for j, row in enumerate(rows):
        for i, k in enumerate(row):
            if k != ".":
                cells[x + i, y + j] = k


def sitting(eyes=True, tail=0, paw=None):
    cells = {}
    put(cells, SITTING, 5, H - 1 - len(SITTING))
    top = H - 1 - len(SITTING)
    if not eyes:
        for x in (7, 12):
            cells[x, top + 4] = "C"
    if tail:                                                    # the tip of it goes up
        for y in (10, 11):
            cells.pop((19, top + y), None)
        put(cells, ["..K", ".KB", ".B."], 17 + tail, top + 9)
    if paw is not None:                                         # a paw to the mouth, up and down
        for y in range(10, 15):
            cells.pop((6, top + y), None)
            cells.pop((7, top + y), None)
        put(cells, ["LL", "LL", ".LB", "..B"], 7, top + 5 + paw)
    return cells


def sleeping(breath=0):
    cells = {}
    rows = SLEEPING
    top = H - 1 - len(rows)
    put(cells, rows, 3, top)
    if breath:                                                  # the back is a little higher
        put(cells, [rows[1]], 3, top + 1)
        for (x, y), k in list(cells.items()):
            if x >= 13 and (x, y - 1) not in cells and y < top + 4:
                cells[x, y - 1] = k
    return cells


def standing(legs, bob=0, tail="up", reach=0, nod=0):
    """From the side. A leg is (how far it is from its place, how high the paw is), first the two near ones."""
    cells = {}
    floor = H - 2
    back = floor - 8 + bob
    for x, (step, up), tone in ((10, legs[2], "F"), (19, legs[3], "F"), (8, legs[0], "L"), (17, legs[1], "B")):
        for i in range(4):
            shift = round(step * i / 3)
            if floor - i - up >= back + 4 or i:
                y = floor - up - (3 - i)
                cells[x + shift, y] = cells[x + shift + 1, y] = tone
    put(cells, TRUNK, 8 - reach, back)
    if reach:
        put(cells, [r[-6:] for r in TRUNK], 14 + reach, back)
    end = 20 + reach
    if tail == "up":
        put(cells, [".K", ".K", ".B", "BB", "B."], end - 1, back - 4)
    elif tail == "curl":
        put(cells, ["K..", ".KB", "..B", ".BB", "BB."], end - 1, back - 4)
    else:
        put(cells, ["...KK", "BBBB."], end - 1, back)
    put(cells, HEAD, 1 - reach, back - 5 + nod)
    return cells


def stretching(wiggle=0):
    """The front down and the rest up, like after a long sleep, or right before something is caught."""
    cells = {}
    floor = H - 2
    for x in (18, 20):
        for y in range(floor - 4, floor + 1):
            cells[x + wiggle, y] = cells[x + 1 + wiggle, y] = "B" if x == 18 else "F"
    slope = ["......BBGGB.", "....BKBBGGGB", "..BBKBBBGKGB", ".BKBBBBBGGGB", "BBBBKBBBBGB.", "LLBBBBBB....", "LLLLLB......"]
    put(cells, slope, 10 + wiggle, floor - 8)
    put(cells, [".LLLLLLL", "LLLLLLL."], 4, floor - 1)
    put(cells, [".K", ".K", "KB", "B.", "B."], 21 + wiggle * 2, floor - 13)
    put(cells, HEAD, 3, floor - 8)
    return cells


FRAMES = [
    sitting(), sitting(eyes=False), sitting(tail=1),
    sitting(eyes=False, paw=0), sitting(eyes=False, paw=1),
    sleeping(), sleeping(1),
    standing([(-2, 0), (2, 0), (2, 0), (-2, 0)]), standing([(0, 0), (0, 0), (0, 1), (0, 1)], bob=-1),
    standing([(2, 0), (-2, 0), (-2, 0), (2, 0)], tail="curl"), standing([(0, 1), (0, 1), (0, 0), (0, 0)], bob=-1, tail="curl"),
    standing([(-4, 1), (4, 1), (-3, 2), (3, 2)], bob=-1, tail="back"), standing([(3, 0), (-3, 0), (2, 1), (-2, 1)], tail="back"),
    stretching(), stretching(1),
]


def sheet(name):
    tones = TONES[name]
    c = Canvas(W * len(FRAMES), H)
    for n, cells in enumerate(FRAMES):
        for (x, y) in cells:
            assert 0 < x < W - 1 and 0 < y < H, (n, x, y)
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                if (x + dx, y + dy) not in cells and y + dy < H:
                    c.dot(n * W + x + dx, y + dy, LINE)
        for (x, y), k in cells.items():
            if name == "balder" and k in "BGK" and ((x, y - 1) not in cells or (x + 1, y) not in cells):
                k = "M"                                         # a black cat is only seen by the light on its fur
            tone = color(tones[k])
            if k in "BGLF" and (x, y + 1) not in cells:
                tone = shade(tone, -0.2)
            c.dot(n * W + x, y, tone)
    c.save(OUT / "characters" / f"{name}.png")


if __name__ == "__main__":
    for cat in TONES:
        sheet(cat)
