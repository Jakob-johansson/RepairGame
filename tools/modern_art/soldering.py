"""The soldering station: the desk with its drawers, a motherboard up close, the chips and the iron. The legs are drawn by the game."""
from bench import GOLD, finish, lay_down, rings, tone, turned
from canvas import LINE, OUT, Canvas, color, mix, shade
from extras import light_up, shadow

SILVER = "#b9b7cf"

# The boards up close have the same shape and colour as in the device (see bench.py), only thicker where the chips
# need more room. The strip and the L are lying the same way as in the phone when that fits on the mat.
# The chips are power, charging, memory and sound, and the numbers are their middles. BenchView.Station.cs has the same ones.
BOARDS = {
    None: ("#2f6a58", [(0, 0, 250, 196)], [(70, 56), (180, 56), (70, 148), (180, 148)]),
    "qelvo-3": ("#3f7a54", [(0, 0, 256, 112), (100, 104, 156, 90)], [(56, 58), (190, 58), (142, 150), (214, 150)]),
    "pomelo-x": ("#3c5c8c", [(0, 0, 256, 108), (156, 100, 100, 96)], [(46, 58), (124, 58), (206, 58), (206, 148)]),
    "qelvo-4-pro": ("#2c5a5c", [(0, 0, 134, 100), (126, 20, 136, 80)], [(34, 62), (99, 62), (164, 62), (229, 62)]),
    "pomelo-slate": ("#3c5c8c", [(0, 0, 152, 198)], [(40, 56), (112, 56), (40, 148), (112, 148)]),
    "pomelo-mini": ("#3c5c8c", [(0, 0, 252, 104), (0, 96, 132, 100)], [(56, 58), (192, 58), (40, 148), (100, 148)]),
    "lumo-kite": ("#5a4a86", [(140, 0, 116, 196), (0, 92, 152, 104)], [(198, 56), (198, 148), (46, 146), (116, 146)]),
    "pomelo-royal": ("#3a4a78", [(0, 0, 262, 104)], [(34, 62), (99, 62), (164, 62), (229, 62)]),
    "qelvo-tile": ("#3f7a54", [(0, 0, 152, 198)], [(40, 56), (112, 56), (40, 148), (112, 148)]),
    "lumo-sketch": ("#5a4a86", [(0, 0, 152, 198)], [(40, 56), (112, 56), (40, 148), (112, 148)]),
    "qelvo-brick": ("#8a5a2c", [(0, 0, 262, 172)], [(64, 58), (190, 58), (64, 134), (190, 134)]),
    "pomelo-leaf": ("#3c5c8c", [(0, 0, 262, 172)], [(64, 58), (190, 58), (64, 134), (190, 134)]),
    "pomelo-petal": ("#2c5a5c", [(0, 0, 152, 198)], [(40, 56), (112, 56), (40, 148), (112, 148)]),
    "lumo-quill": ("#5a4a86", [(0, 0, 262, 172)], [(64, 58), (190, 58), (64, 134), (190, 134)]),
    "qelvo-pip": ("#3f7a54", [(0, 0, 262, 190)], [(64, 58), (190, 58), (64, 146), (190, 146)]),
    "lumo-dash": ("#5a4a86", [(0, 0, 262, 190)], [(64, 58), (190, 58), (64, 146), (190, 146)]),
    "pomelo-hearth": ("#2c5a5c", [(0, 0, 262, 196)], [(64, 58), (190, 58), (64, 150), (190, 150)]),
    "qelvo-block": ("#6a4a34", [(0, 0, 262, 196)], [(64, 58), (190, 58), (64, 150), (190, 150)]),
    "lumo-crest": ("#33427a", [(0, 0, 262, 196)], [(64, 58), (190, 58), (64, 150), (190, 150)]),
    "lumo-book": ("#3f7a54", [(0, 0, 262, 172)], [(64, 58), (190, 58), (64, 134), (190, 134)]),
}


def closeup(model):
    """Two screen pixels per pixel, like the rooms."""
    fill, shape, places = BOARDS[model]
    w, h = max(x + a for x, _, a, _ in shape), max(y + b for _, y, _, b in shape)
    c = Canvas(w, h, seed=11)
    base = color(fill)
    copper, dark, edge = shade(base, 0.26), shade(base, -0.4), shade(base, 0.2)
    inside = lambda x, y, m=0: any(a + m <= x < a + k - m and b + m <= y < b + n - m for a, b, k, n in shape)
    for x, y, a, b in shape:
        c.r(x, y, a, b, LINE)
    for y in range(h):
        for x in range(w):
            if all(inside(x + i, y + j) for i in (-2, 0, 2) for j in (-2, 0, 2)):
                c.dot(x, y, shade(base, -0.07) if (x * 3 + y * 5) % 23 == 0 else base)
                if not inside(x, y - 3):
                    c.dot(x, y, edge)

    # The bare places where nothing is drawn: the chips, their legs, and what is printed above them.
    above = 52 if model in ("qelvo-4-pro", "pomelo-royal") else 41                             # two lines of text there, because it's narrow
    taken = [(x - 34, y - above, x + 34, y + 27) for x, y in places]
    free = lambda x, y, a, b: all(inside(i, j, 4) for i in (x, x + a) for j in (y, y + b)) and \
        not any(x < k and x + a > i and y < n and y + b > j for i, j, k, n in taken)

    # Copper lines from chip to chip, always with cut corners.
    for (x1, y1), (x2, y2) in zip(places, places[1:]):
        for i in range(4):
            if y1 == y2:
                points = [(x1 + 30, y1 - 7 + i * 5), (x2 - 30, y2 - 7 + i * 5)]
            else:
                middle = (y1 + 27 + y2 - 41) // 2 + i * 3 - 5
                points = [(x1 - 8 + i * 5, y1 + 26), (x1 - 8 + i * 5, middle), (x2 - 8 + i * 5, middle), (x2 - 8 + i * 5, y2 - 26)]
            for (ax, ay), (bx, by) in zip(points, points[1:]):
                for t in range(max(abs(bx - ax), abs(by - ay)) + 1):
                    n = max(abs(bx - ax), abs(by - ay)) or 1
                    px, py = round(ax + (bx - ax) * t / n), round(ay + (by - ay) * t / n)
                    if inside(px, py, 4) or all(inside(px + d, py) and inside(px, py + d) for d in (-5, 5)):
                        c.dot(px, py, copper)

    # Small parts that nobody has to repair, wherever there's room.
    for y in range(8, h - 14, 13):
        for x in range(9, w - 14, 15):
            if (x * 7 + y * 3) % 5 > 2 or not free(x - 1, y - 1, 12, 12) or \
                    any(c.get(i, j)[:3] == copper[:3] for i in range(x - 2, x + 11) for j in range(y - 2, y + 11)):
                continue
            tall = (x + y) % 2
            a, b = (4, 9) if tall else (9, 4)
            c.r(x, y, a + 1, b + 1, dark).r(x - 1, y - 1, a + 1, b + 1, LINE).r(x, y, a - 1, b - 1, "#c9a26a" if x % 4 else "#3a3450")
            c.r(x, y, a - 1, 1, SILVER).r(x, y + b - 2, a - 1, 1, SILVER) if tall else c.r(x, y, 1, b - 1, SILVER).r(x + a - 2, y, 1, b - 1, SILVER)
    x, y, a, b = shape[-1]
    for hx, hy in ((shape[0][0] + 8, 8), (x + a - 9, y + b - 9)):                          # holes for the screws, where the small picture has them too
        c.oval(hx, hy, 6, 6, GOLD).oval(hx, hy, 4, 4, dark).oval(hx, hy, 3, 3, "#1b1e3c")
    for x, y in places:                                                      # the empty places, seen when a chip is gone
        c.r(x - 30, y - 16, 60, 32, shade(base, -0.28)).r(x - 29, y - 15, 58, 30, shade(base, -0.14))
        for i in range(5):
            c.r(x - 22 + i * 10, y - 1, 4, 2, copper)
    light_up(c, 330, 84)
    c.save(OUT / ("bench/board_closeup.png" if model is None else f"phones/{model}/board_closeup.png"))


def chips():
    for i, (name, fill) in enumerate((("power", "#3d3860"), ("charging", "#4d3546"), ("memory", "#2f4256"), ("sound", "#46402f"))):
        c = Canvas(60, 32, seed=i)
        c.b(0, 0, 60, 32, fill)
        c.oval(7, 8, 3, 3, LINE).oval(7, 8, 2, 2, "#f4f0ff")                        # the mark that says how to turn it
        c.r(3, 29, 54, 1, shade(color(fill), -0.3))
        for x in range(4, 56):
            for y in range(3, 28):
                if (x + y * 2) % 17 == 0 and c.get(x, y)[:3] == color(fill):
                    c.dot(x, y, shade(color(fill), 0.07))
        light = shade(color(fill), 0.45)
        if name == "power":
            c.line([(33, 6), (26, 16), (34, 16), (27, 26)], light, 2)
        elif name == "charging":
            c.r(20, 11, 18, 11, light).r(22, 13, 14, 7, fill).r(38, 14, 2, 5, light).r(23, 14, 7, 5, light)
        elif name == "memory":
            for k in range(3):
                c.r(20 + k * 8, 10, 5, 12, light).r(21 + k * 8, 11, 3, 10, fill).r(21 + k * 8, 11 + k * 3, 3, 3, light)
        else:
            c.r(22, 13, 4, 7, light).line([(27, 13), (31, 9), (31, 23), (27, 19)], light).r(35, 13, 1, 7, light).r(38, 11, 1, 11, light)
        c.save(OUT / "bench" / f"chip_{name}.png")

    c = Canvas(76, 56, seed=5)                                               # a chip that has burnt
    for y in range(56):
        for x in range(76):
            far = ((x - 46) / 27) ** 2 + ((y - 24) / 21) ** 2
            if far < 0.35 or far < 1 and c.rnd.random() > far:
                c.px[y][x] = color("#120c14") + (215 if far < 0.35 else 150,)
    for x, y in ((44, 20), (47, 22), (42, 25), (49, 26), (45, 28)):
        c.dot(x, y, "#c8643a")
    c.save(OUT / "bench" / "soot.png")


def unit(c, x, y, small=False):
    """The box with the knob, and a holder for the iron."""
    w, h = (40, 30) if small else (76, 58)
    shadow(c, x + 3, y + 4, w, h)
    c.b(x, y, w, h, "#4a4476")
    c.r(x + 4, y + 4, w - 8, h // 3, LINE).r(x + 5, y + 5, w - 10, h // 3 - 2, "#3a1c22")
    if small:
        c.text(x + 11, y + 6, "350", "#ff8a4c")
    else:
        c.text(x + 13, y + 8, "350", "#ff8a4c", size=2).text(x + 50, y + 8, "C", "#ff8a4c", size=2)
    r = 5 if small else 9
    cx, cy = x + w // 4, y + h - r - 3
    c.oval(cx, cy, r, r, LINE).oval(cx, cy, r - 1, r - 1, "#8a84b0").oval(cx, cy, r - 3, r - 3, "#6a6490").r(cx, cy - r + 1, 1, r - 1, "#ffe6a4")
    c.r(x + w - r * 2, cy - 2, 5, 5, LINE).r(x + w - r * 2 + 1, cy - 1, 3, 3, "#8df0a8")


def station_on_the_bench():
    c = Canvas(70, 50)
    unit(c, 1, 1, small=True)
    shadow(c, 46, 14, 20, 32)
    c.b(46, 28, 20, 16, "#5a5470").r(49, 31, 14, 9, "#d8b45c").r(50, 32, 12, 1, "#f4dc94").r(51, 35, 9, 1, "#a8843c")   # brass wool
    for i in range(18):                                                      # the iron in its holder
        c.r(52 + i // 3, 28 - i, 4 if i > 4 else 2, 1, "#c84a54" if i > 7 else SILVER)
    c.line([(59, 10), (64, 6), (64, 2), (42, 2), (40, 8)], LINE, 2)
    light_up(c, 872, 424)
    c.save(OUT / "bench" / "solder_station.png")


def desk():
    c = Canvas(576, 324, seed=4)
    c.paste(Canvas.load(OUT / "desk.png"), 0, 0)

    things = Canvas(576, 324, seed=4)
    # A small chest with a drawer for every chip.
    shadow(things, 17, 38, 130, 210)
    things.b(12, 32, 130, 212, "#6a4a58")
    for i in range(4):
        y = 48 + i * 48
        things.r(17, y - 1, 120, 45, shade(color("#6a4a58"), -0.5)).b(18, y, 118, 43, "#46323f").r(20, y + 3, 114, 37, "#2c2a3a")

    # The mat the board lies on.
    shadow(things, 158, 40, 270, 224)
    things.b(154, 32, 272, 230, "#453f6c")
    for x in range(160, 422, 12):
        things.r(x, 34, 1, 226, "#3c3760")
    for y in range(40, 258, 12):
        things.r(156, y, 268, 1, "#3c3760")

    unit(things, 442, 38)
    # The coil the iron rests in, and a roll of solder.
    shadow(things, 446, 148, 100, 22)
    things.b(442, 146, 100, 20, "#5a5470").r(445, 149, 94, 14, "#3a3450")
    for i in range(6):
        things.oval(538, 60 + i, 16, 14, LINE if i in (0, 5) else "#c4c1da" if i % 2 else "#8f8bb0")
    things.oval(538, 60, 6, 5, LINE).line([(524, 70), (520, 84), (528, 92), (544, 94)], SILVER)
    # A tin for old chips.
    shadow(things, 445, 214, 54, 44)
    things.b(442, 210, 54, 44, "#8a84b0").r(445, 213, 48, 38, "#5c5878").r(446, 214, 46, 36, "#716d90")
    light_up(things, 0, 0)
    for y, row in enumerate(things.px):                                      # the shadows are half see-through
        for x, p in enumerate(row):
            if p[3]:
                c.px[y][x] = mix(c.px[y][x], p, p[3] / 255) + (255,)
    c.save(OUT / "bench" / "solder_desk.png")


def iron():
    c = Canvas(18, 100)
    turned(c, 9, [(3, 0.6), (8, 1.5), (14, 2.5), (24, 2.5)], "#d8b45c")
    turned(c, 9, [(24, 3), (40, 3)], SILVER)
    turned(c, 9, [(40, 6), (43, 6)], GOLD)
    turned(c, 9, [(43, 4), (50, 5.5), (76, 5.5), (90, 4), (92, 3)], "#c8404a")
    turned(c, 9, [(92, 2), (98, 1.5)], "#3d3860")
    rings(c, 9, 5, range(50, 66, 4), "#c8404a")
    c.r(6, 70, 1, 12, tone(color("#c8404a"), 0.5))
    finish(lay_down(c), "soldering_iron")


if __name__ == "__main__":
    for board in BOARDS:
        closeup(board)
    chips()
    station_on_the_bench()
    desk()
    iron()
