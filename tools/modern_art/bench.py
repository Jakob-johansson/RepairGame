"""Tools and devices for the bench.

Every phone model has its own folder, phones/<model id>/, where all parts share a 100x200 canvas. The game reads the
place of each part from its picture, so a part can be moved or reshaped here without changing any code.
Phones, tablets and laptops are drawn at half size, because the bench shows them with small pixels."""
import math

from canvas import LINE, OUT, Canvas, color, mix, shade

STEEL, GOLD, GLASS = "#8d8aa6", "#d9a850", "#17142a"


def save(c, path, zoom=1):
    big = Canvas(c.w * zoom, c.h * zoom)
    big.px = [[p for p in row for _ in range(zoom)] for row in c.px for _ in range(zoom)]
    big.save(OUT / f"{path}.png")


def slab(c, x, y, w, h, radius, fill):
    """A rectangle with round corners."""
    for i in range(h):
        d = max(radius - i, radius - (h - 1 - i), 0)
        cut = round(radius - math.sqrt(max(0, radius ** 2 - d ** 2))) if d else 0
        c.r(x + cut, y + i, w - 2 * cut, 1, fill)
    return c


def bevel(c, x, y, w, h, radius, fill):
    slab(c, x, y, w, h, radius, LINE)
    slab(c, x + 1, y + 1, w - 2, h - 2, max(0, radius - 1), shade(color(fill), 0.28))
    slab(c, x + 2, y + 2, w - 3, h - 3, max(0, radius - 1), shade(color(fill), -0.25))
    return slab(c, x + 2, y + 2, w - 4, h - 4, max(0, radius - 2), fill)


def reflections(c, x, y, w, h, inside):
    """Evening light in the glass: two slanted bands, and a warm glow from the lamp at the bottom."""
    for yy in range(y, y + h):
        for xx in range(x, x + w):
            if c.get(xx, yy)[:3] != color(inside):
                continue
            line = (xx - x) + (yy - y) * 0.55
            tone = 0.17 if w * 0.45 < line < w * 0.8 else 0.1 if w * 0.9 < line < w else 0
            if tone:
                c.dot(xx, yy, mix(inside, "#8a7cc8", tone))
            elif yy - y > h * 0.8 and (xx + yy) % 2 == 0:
                c.dot(xx, yy, mix(inside, "#c07860", 0.1))


def chip(c, x, y, w, h, fill="#2a2740"):
    for i in range(x + 1, x + w - 1, 2):
        c.dot(i, y - 1, STEEL).dot(i, y + h, STEEL)
    c.r(x, y, w, h, LINE).r(x + 1, y + 1, w - 2, h - 2, fill).r(x + 1, y + 1, w - 2, 1, shade(color(fill), 0.25))
    return c.r(x + 2, y + 3, max(1, w - 5), 1, "#6d688c") if h > 5 else c


def board(c, shape, fill, chips):
    """A circuit board made of rectangles, with gold in the corners and copper lines."""
    for x, y, w, h in shape:
        c.r(x, y, w, h, LINE)
    for x, y, w, h in shape:
        c.r(x + 1, y + 1, w - 2, h - 2, fill)
    # Where two rectangles meet there must be no line.
    for x, y, w, h in shape:
        for x2, y2, w2, h2 in shape:
            a, b = max(x, x2) + 1, min(x + w, x2 + w2) - 1
            if y2 > y and y2 <= y + h and b > a:
                c.r(a, y2 - 1, b - a, 3, fill)
    base, light, dark = color(fill), shade(color(fill), 0.18), shade(color(fill), -0.2)
    for y in range(c.h):
        for x in range(c.w):
            if c.get(x, y)[:3] == base and c.get(x, y)[3]:
                if c.get(x, y - 1)[:3] == LINE:
                    c.dot(x, y, light)
                elif (x * 3 + y) % 11 == 0 or y % 7 == 0 and x % 5 < 3:
                    c.dot(x, y, dark)
    for part in chips:
        chip(c, *part)
    for x, y, w, h in shape:
        c.r(x + 2, y + 2, 2, 2, GOLD).r(x + w - 4, y + h - 4, 2, 2, GOLD)
    return c


def battery(c, x, y, w, h, fill, label, sign=None):
    c.b(x, y, w, h, fill).r(x + 1, y + 1, 2, h - 2, shade(color(fill), 0.14))
    c.r(x + 1, y + 1, w - 2, 3, shade(color(fill), -0.3)).r(x + w // 2 - 3, y + 1, 6, 2, GOLD)
    band = y + int(h * 0.56)
    c.r(x + 1, band, w - 2, 9, label).r(x + 1, band, w - 2, 1, shade(color(label), 0.3)).r(x + 1, band + 8, w - 2, 1, shade(color(label), -0.3))
    c.r(x + 4, band + 4, 5, 1, "#f4eef8").r(x + 6, band + 2, 1, 5, "#f4eef8").r(x + 12, band + 3, w - 16, 1, "#f4eef8").r(x + 12, band + 5, (w - 16) // 2, 1, "#f4eef8")
    pale = shade(color(fill), 0.4)
    m, top = x + w // 2, y + int(h * 0.2)
    if sign == "fruit":
        c.oval(m, top + 5, 5, 5, label).oval(m - 1, top + 4, 2, 2, shade(color(label), 0.3)).r(m, top - 2, 1, 3, "#5f8450").r(m + 1, top - 2, 3, 1, "#7ca45c")
    elif sign == "q":
        for i, row in enumerate((".####..", "#....#.", "#....#.", "#..#.#.", ".####..", ".....##")):
            for j, bit in enumerate(row):
                if bit == "#":
                    c.dot(m - 3 + j, top + i, pale)
    elif sign != "plain":                                      # a warning triangle
        for i in range(8):
            c.dot(m - i // 2 - 1, top + i, "#e8c050").dot(m + i // 2, top + i, "#e8c050")
        c.r(m - 4, top + 8, 9, 1, "#e8c050").r(m - 1, top + 3, 1, 3, "#e8c050")
    for i, part in enumerate((0.6, 0.4)):
        c.r(x + 4, y + h - 9 + i * 3, int((w - 8) * part), 1, pale)
    return c


def lens(c, x, y, r=4):
    c.oval(x, y, r, r, LINE).oval(x, y, r - 1, r - 1, "#4a4668").oval(x, y, r - 2, r - 2, "#1c2c50")
    return c.dot(x - 1, y - 1, "#9cc4f0")


def port(c, x, bottom, w, metal):
    c.r(x + w // 2 - 3, bottom - 10, 6, 5, LINE).r(x + w // 2 - 2, bottom - 9, 4, 4, "#d08a50").r(x + w // 2 - 2, bottom - 7, 4, 1, "#a8643c")
    return c.b(x, bottom - 6, w, 6, metal).r(x + 3, bottom - 4, w - 6, 2, LINE).r(x + 4, bottom - 3, w - 8, 1, GOLD)


def frame(c, x, y, w, h, radius, body, floor, wells):
    """The open phone: the edge of the case, a metal plate, and a dark hole for every part."""
    bevel(c, x, y, w, h, radius, body)
    slab(c, x + 3, y + 3, w - 6, h - 6, max(0, radius - 2), LINE)
    slab(c, x + 4, y + 4, w - 8, h - 8, max(0, radius - 3), floor)
    c.r(x + 5, y + 4, w - 10, 1, shade(color(floor), 0.25))
    for yy in range(y + 6, y + h - 5, 4):
        for xx in range(x + 5 + yy // 4 % 2 * 3, x + w - 5, 6):
            c.dot(xx, yy, shade(color(floor), 0.08))
    for wx, wy, ww, wh in wells:
        c.r(wx - 1, wy - 1, ww + 2, wh + 2, shade(color(floor), -0.4)).r(wx, wy, ww, wh, "#1e1a32")
        c.r(wx, wy, ww, 1, "#120e20").r(wx - 1, wy + wh + 1, ww + 2, 1, shade(color(floor), 0.28))
    for sx, sy in ((x + 5, y + 5), (x + w - 7, y + 5), (x + 5, y + h - 7), (x + w - 7, y + h - 7)):
        c.r(sx, sy, 2, 2, "#cfcbe4").dot(sx + 1, sy + 1, "#6d688c")
    return c


def shield(c, x, y, w, h, metal, sticker):
    c.b(x, y, w, h, metal)
    for yy in range(y + 2, y + h - 2):
        for xx in range(x + 2, x + w - 2):
            line = (xx - x) + (yy - y) * 0.4
            if w * 0.5 < line < w * 0.85:
                c.dot(xx, yy, shade(color(metal), 0.16))
            elif (yy * 5 + xx // 7) % 9 == 0:
                c.dot(xx, yy, shade(color(metal), -0.07))
    a, b = shade(color(metal), -0.32), shade(color(metal), 0.32)
    for i, j, k, l in ((x + 5, y + 8, w - 10, 1), (x + 5, y + 8, 1, h - 16)):
        c.r(i, j, k, l, a).r(i + 1, j + 1, k - (k > 1), l - (l > 1), b)
    c.r(x + 5, y + h - 9, w - 10, 1, b).r(x + w - 6, y + 8, 1, h - 16, b)
    m, n = x + w // 2, y + h // 2
    c.b(m - 8, n - 6, 16, 12, sticker).r(m - 1, n - 4, 2, 5, LINE).r(m - 1, n + 2, 2, 2, LINE)
    for sx, sy in ((x + 1, y + 1), (x + w - 5, y + 1), (x + 1, y + h - 5), (x + w - 5, y + h - 5)):
        c.r(sx, sy, 4, 4, LINE).r(sx + 1, sy + 1, 2, 2, "#d8d4ec").dot(sx + 1, sy + 1, "#6d688c")
    return c


def cells(work):
    """Every part on its own empty canvas."""
    return {name: Canvas(50, 100) for name in work}


draw_shield = shield                                            # the tablets have a parameter with that name

PARTS = ("phone_outside", "phone_frame", "screen", "battery", "motherboard", "charging_port", "charging_port_outside", "shield")


def qelvo_3():
    """Cheap and cheerful: thick blue plastic, a home button and a battery that nearly falls out by itself."""
    p = cells(PARTS)
    x, y, w, h, body = 3, 3, 44, 94, "#4a7ab4"
    bevel(p["phone_outside"], x, y, w, h, 5, body)
    for name in ("screen",):
        c = bevel(p[name], x, y, w, h, 5, body)
        c.r(x + 4, y + 11, w - 8, h - 25, LINE).r(x + 5, y + 12, w - 10, h - 27, GLASS)
        reflections(c, x + 5, y + 12, w - 10, h - 27, GLASS)
        c.r(19, y + 5, 10, 2, LINE).r(20, y + 5, 8, 1, "#2a3a5c").r(34, y + 5, 2, 2, "#1c2c50")
        c.oval(25, y + h - 7, 4, 4, LINE).oval(25, y + h - 7, 3, 3, shade(color(body), -0.18)).r(24, y + h - 8, 2, 2, shade(color(body), 0.3))
    wells = [(8, 40, 29, 41), (8, 10, 34, 26), (15, 87, 18, 8)]
    frame(p["phone_frame"], x, y, w, h, 5, body, "#6c7a96", wells)
    battery(p["battery"], 9, 41, 27, 39, "#48704c", "#d8b440")
    board(p["motherboard"], [(9, 11, 32, 14), (22, 23, 19, 12)], "#3f7a54", [(13, 15, 10, 7), (29, 15, 7, 6), (27, 27, 9, 5)])
    port(p["charging_port"], 18, 95, 13, STEEL)
    p["charging_port_outside"].r(19, 94, 12, 3, LINE).r(20, 95, 10, 1, "#56536e")
    shield(p["shield"], 7, 9, 36, 73, "#8f9cb4", "#e0b848")
    return p, body


def pomelo_x():
    """Soft and friendly: rose metal, very round corners and a notch."""
    p = cells(PARTS)
    x, y, w, h, body = 1, 1, 48, 98, "#d08a8c"
    bevel(p["phone_outside"], x, y, w, h, 9, body)
    c = bevel(p["screen"], x, y, w, h, 9, body)
    slab(c, x + 3, y + 3, w - 6, h - 6, 7, LINE)
    slab(c, x + 4, y + 4, w - 8, h - 8, 6, GLASS)
    reflections(c, x + 4, y + 4, w - 8, h - 8, GLASS)
    c.r(16, y + 3, 18, 5, LINE).r(17, y + 8, 16, 1, LINE).r(21, y + 5, 7, 1, "#4a4668").r(30, y + 5, 2, 2, "#3a5c98")
    c.r(18, y + h - 8, 14, 1, "#6d688c")
    wells = [(7, 32, 25, 52), (7, 9, 36, 19), (35, 28, 8, 36), (17, 88, 16, 9)]
    frame(p["phone_frame"], x, y, w, h, 9, body, "#8a7c94", wells)
    battery(p["battery"], 8, 33, 23, 50, "#3a344c", "#e07a6c", "fruit")
    board(p["motherboard"], [(8, 10, 34, 17), (34, 25, 8, 38)], "#3c5c8c", [(12, 14, 11, 9), (27, 14, 9, 6), (36, 33, 4, 9), (36, 47, 4, 9)])
    port(p["charging_port"], 18, 97, 14, "#c0b8cc")
    p["charging_port_outside"].r(19, 96, 12, 3, LINE).r(20, 97, 10, 1, "#7a5a68")
    shield(p["shield"], 6, 8, 38, 77, "#a89cb0", "#f0b8a0")
    return p, body


def qelvo_4_pro():
    """The expensive one: black and gold with sharp corners, an edge-to-edge screen and three cameras."""
    p = cells((*PARTS, "camera"))
    x, y, w, h, body = 0, 0, 50, 100, "#4c4070"
    bevel(p["phone_outside"], x, y, w, h, 3, body)
    c = bevel(p["screen"], x, y, w, h, 3, body)
    slab(c, x + 2, y + 2, w - 4, h - 4, 2, LINE)
    slab(c, x + 3, y + 3, w - 6, h - 6, 1, GLASS)
    reflections(c, x + 3, y + 3, w - 6, h - 6, GLASS)
    c.oval(25, y + 7, 2, 2, LINE).dot(24, y + 6, "#6a9cdc")
    c.r(x + w - 1, 26, 1, 12, GOLD).r(x + w - 1, 42, 1, 6, GOLD)
    wells = [(6, 6, 16, 27), (25, 6, 19, 32), (29, 36, 15, 35), (6, 37, 20, 47), (24, 74, 20, 10), (17, 89, 16, 10)]
    frame(p["phone_frame"], x, y, w, h, 3, body, "#544c70", wells)
    c = p["battery"]                                            # an L, to use every corner
    battery(c, 7, 38, 18, 45, "#514a78", "#7a5ab0", "q")
    c.b(23, 75, 20, 8, "#514a78").r(22, 76, 3, 6, "#514a78").r(28, 78, 10, 1, GOLD)
    board(p["motherboard"], [(26, 7, 17, 31), (30, 35, 13, 35)], "#2c5a5c", [(29, 12, 11, 11), (29, 27, 9, 6), (33, 42, 7, 10), (33, 57, 7, 7)])
    c = p["camera"].b(7, 7, 14, 25, "#383450")
    lens(lens(lens(c, 12, 12), 12, 20), 12, 28 - 1).r(17, 10, 2, 2, "#f4e8b0").r(17, 18, 2, 1, "#6d688c")
    port(p["charging_port"], 18, 99, 14, GOLD)
    p["charging_port_outside"].r(18, 97, 14, 3, LINE).r(19, 98, 12, 1, GOLD)
    shield(p["shield"], 4, 4, 42, 82, "#77709a", "#d9a850")
    return p, body


def pomelo_mini():
    """The little one: sunny yellow, fits in a child's pocket, and in a washing machine."""
    p = cells(PARTS)
    x, y, w, h, body = 5, 9, 40, 88, "#dca83c"
    bevel(p["phone_outside"], x, y, w, h, 8, body)
    c = bevel(p["screen"], x, y, w, h, 8, body)
    slab(c, x + 4, y + 8, w - 8, h - 18, 3, LINE)
    slab(c, x + 5, y + 9, w - 10, h - 20, 2, GLASS)
    reflections(c, x + 5, y + 9, w - 10, h - 20, GLASS)
    c.r(21, y + 4, 8, 1, LINE).r(32, y + 4, 2, 2, "#5c3c1c").r(20, y + h - 6, 10, 2, shade(color(body), -0.3))
    wells = [(10, 47, 30, 34), (10, 15, 30, 28), (17, 88, 16, 7)]
    frame(p["phone_frame"], x, y, w, h, 8, body, "#94866c", wells)
    battery(p["battery"], 11, 48, 28, 32, "#3a344c", "#e07a6c", "fruit")
    board(p["motherboard"], [(11, 16, 28, 14), (11, 28, 13, 14)], "#3c5c8c", [(14, 19, 8, 7), (27, 19, 9, 7), (13, 32, 9, 7)])
    port(p["charging_port"], 18, 95, 13, "#c0b8cc")
    p["charging_port_outside"].r(19, 94, 12, 3, LINE).r(20, 95, 10, 1, "#8a6a2c")
    shield(p["shield"], 9, 14, 32, 68, "#b0a48c", "#e07a6c")
    return p, body


def lumo_kite():
    """Light and clean: sea green metal, one big camera, and nothing anywhere that doesn't have to be there."""
    p = cells((*PARTS, "camera"))
    x, y, w, h, body = 2, 2, 46, 96, "#4f9c8c"
    bevel(p["phone_outside"], x, y, w, h, 5, body)
    c = bevel(p["screen"], x, y, w, h, 5, body)
    slab(c, x + 3, y + 3, w - 6, h - 6, 4, LINE)
    slab(c, x + 4, y + 4, w - 8, h - 8, 3, GLASS)
    reflections(c, x + 4, y + 4, w - 8, h - 8, GLASS)
    c.oval(10, 10, 2, 2, LINE).dot(9, 9, "#8ce0d0").r(x, 30, 1, 10, "#d8f0e8")
    wells = [(7, 7, 17, 17), (27, 7, 16, 48), (7, 28, 17, 27), (7, 59, 36, 25), (17, 88, 16, 8)]
    frame(p["phone_frame"], x, y, w, h, 5, body, "#6c8a8c", wells)
    battery(p["battery"], 8, 60, 34, 23, "#e4e0ea", "#4f9c8c", "plain")
    board(p["motherboard"], [(28, 8, 14, 46), (8, 29, 22, 25)], "#5a4a86", [(31, 12, 8, 9), (31, 26, 8, 6), (11, 33, 12, 8), (31, 41, 8, 8)])
    c = p["camera"].b(8, 8, 15, 15, "#2c4a50")
    lens(c, 15, 15, 6).r(20, 9, 2, 2, "#f4e8b0")
    port(p["charging_port"], 18, 96, 14, "#c4dcd8")
    p["charging_port_outside"].r(18, 95, 14, 3, LINE).r(19, 96, 12, 1, "#2f6a60")
    shield(p["shield"], 6, 6, 38, 79, "#a0bcb8", "#f4f0e0")
    return p, body


def pomelo_royal():
    """For people who want everybody to see what it cost: wine red, a band of gold and two cameras."""
    p = cells((*PARTS, "camera"))
    x, y, w, h, body = 0, 0, 50, 100, "#8c3350"
    bevel(p["phone_outside"], x, y, w, h, 7, body)
    c = bevel(p["screen"], x, y, w, h, 7, body)
    slab(c, x + 2, y + 2, w - 4, h - 4, 6, GOLD)
    slab(c, x + 3, y + 3, w - 6, h - 6, 5, LINE)
    slab(c, x + 4, y + 4, w - 8, h - 8, 5, GLASS)
    reflections(c, x + 4, y + 4, w - 8, h - 8, GLASS)
    slab(c, 19, 6, 12, 4, 2, LINE)
    c.dot(28, 7, "#e07a9c").r(18, y + h - 7, 14, 1, "#c8a870")
    wells = [(6, 6, 24, 13), (33, 6, 11, 64), (6, 23, 24, 47), (6, 74, 38, 11), (17, 88, 16, 10)]
    frame(p["phone_frame"], x, y, w, h, 7, body, "#74566c", wells)
    c = p["battery"]                                            # two cells, one of them along the bottom
    battery(c, 7, 24, 22, 45, "#4a2a3c", "#d9a850", "fruit")
    c.b(7, 75, 36, 9, "#4a2a3c").r(9, 68, 9, 9, "#4a2a3c").r(21, 78, 18, 2, GOLD)
    board(p["motherboard"], [(34, 7, 9, 62)], "#3a4a78", [(35, 14, 7, 9), (35, 28, 7, 6), (35, 40, 7, 9), (35, 55, 7, 7)])
    c = p["camera"].b(7, 7, 22, 11, "#3c2434")
    lens(lens(c, 12, 12), 21, 12).r(26, 9, 2, 2, "#f4e8b0")
    port(p["charging_port"], 18, 98, 14, GOLD)
    p["charging_port_outside"].r(18, 97, 14, 3, LINE).r(19, 98, 12, 1, GOLD)
    shield(p["shield"], 4, 4, 42, 82, "#c0a090", "#8c3350")
    return p, body


def small_phone(c, x, y, w, h, kind, body):
    """How the model looks in the shop window."""
    c.b(x, y, w, h, body)
    if kind == "qelvo-3":
        c.r(x + 2, y + 3, w - 4, h - 7, LINE).r(x + 2, y + 4, w - 4, h - 9, "#6aa4e0").r(x + w // 2 - 1, y + h - 3, 2, 1, "#d8e4f4")
    elif kind == "pomelo-mini":                                 # shorter than the others
        c = Canvas(w, h).b(x + 1, y + 4, w - 2, h - 4, body).r(x + 3, y + 7, w - 6, h - 11, "#8cc0e8").r(x + 5, y + h - 3, 2, 1, "#8a6420")
        return c.line([(x + 4, y + h - 7), (x + w - 5, y + 9)], "#d8ecff")
    elif kind == "lumo-kite":
        c.r(x + 1, y + 1, w - 2, h - 2, "#7ad0c0").r(x + 1, y + 1, w - 2, 7, "#a4e4d4").dot(x + 2, y + 2, LINE)
    elif kind == "pomelo-royal":
        c.r(x + 1, y + 1, w - 2, h - 2, GOLD).r(x + 2, y + 2, w - 4, h - 4, "#c87a9c").r(x + 2, y + 2, w - 4, 7, "#e0a0b4").r(x + 4, y + 3, 4, 1, LINE)
        for cx, cy in ((x, y), (x + w - 1, y), (x, y + h - 1), (x + w - 1, y + h - 1)):
            c.px[cy][cx] = (0, 0, 0, 0)
    elif kind == "pomelo-x":
        c.r(x + 1, y + 1, w - 2, h - 2, body).r(x + 2, y + 2, w - 4, h - 4, "#8cc0e8").r(x + 4, y + 2, w - 8, 1, LINE)
        for cx, cy in ((x + 1, y + 1), (x + w - 2, y + 1), (x + 1, y + h - 2), (x + w - 2, y + h - 2)):
            c.dot(cx, cy, LINE)
        for cx, cy in ((x, y + 1), (x + w - 1, y + 1), (x, y + h - 2), (x + w - 1, y + h - 2), (x + 1, y), (x + w - 2, y), (x + 1, y + h - 1), (x + w - 2, y + h - 1)):
            c.px[cy][cx] = (0, 0, 0, 0)
    else:
        c.r(x + 1, y + 1, w - 2, h - 2, "#8a7ce0").r(x + 1, y + h // 2, w - 2, h // 2 - 1, "#6a5cb8").dot(x + w // 2, y + 2, LINE).r(x + w - 1, y + 5, 1, 4, GOLD)
    return c.line([(x + 3, y + h - 7), (x + w - 4, y + 5)], "#d8ecff")


def tiny_device(name, w, body, glass):
    """For the window of the shop, where everything is further away."""
    c = Canvas(w, 14).b(0, 0, w, 14, body).r(1, 1, w - 2, 12, glass).r(1, 1, w - 2, 1, shade(color(glass), 0.35)).r(1, 12, w - 2, 1, body)
    save(c.line([(2, 8), (w - 3, 4)], "#eaf4ff"), f"phones/{name}/icon_small")


def phones():
    for name, make in (("qelvo-3", qelvo_3), ("pomelo-x", pomelo_x), ("qelvo-4-pro", qelvo_4_pro),
                       ("pomelo-mini", pomelo_mini), ("lumo-kite", lumo_kite), ("pomelo-royal", pomelo_royal)):
        parts, body = make()
        for part, c in parts.items():
            save(c, f"phones/{name}/{part}", 2)
        save(small_phone(Canvas(12, 21), 0, 0, 12, 21, name, body), f"phones/{name}/icon")
        tiny_device(name, 8, body, small_phone(Canvas(12, 21), 0, 0, 12, 21, name, body).px[10][6])

    def tablet_icon(body, glass, shine):
        return Canvas(16, 21).b(0, 0, 16, 21, body).r(2, 2, 12, 17, LINE).r(3, 3, 10, 15, glass).line([(4, 13), (11, 5)], shine)

    def laptop_icon(lid, glass, base):
        return Canvas(20, 16).b(2, 0, 16, 12, lid).r(4, 2, 12, 8, glass).line([(6, 8), (12, 3)], "#d8ecff").b(0, 11, 20, 5, base).r(4, 13, 12, 1, "#4a4668")

    save(tablet_icon("#4a7ab4", "#6aa4e0", "#d8ecff").r(7, 19, 2, 1, "#d8e4f4"), "phones/qelvo-tile/icon")
    save(tablet_icon("#3f4a5c", "#e8e4dc", "#c0503f").r(14, 5, 1, 9, GOLD), "phones/lumo-sketch/icon")
    save(tablet_icon("#a88ccc", "#d8c0ec", "#ffffff"), "phones/pomelo-petal/icon")
    save(laptop_icon("#33405e", "#7ad0c0", "#44567c"), "phones/lumo-quill/icon")
    save(laptop_icon("#5f6a58", "#8cc0a0", "#7c8a70").r(8, 11, 4, 2, "#e08a3c"), "phones/qelvo-brick/icon")
    save(laptop_icon("#d08a8c", "#8cc0e8", "#ecd4cc"), "phones/pomelo-leaf/icon")
    for name, body, glass in (("qelvo-tile", "#4a7ab4", "#6aa4e0"), ("lumo-sketch", "#3f4a5c", "#e8e4dc"), ("pomelo-petal", "#a88ccc", "#d8c0ec"), ("pomelo-slate", "#c8909c", "#8cc0e8")):
        tiny_device(name, 11, body, glass)
    tablet = Canvas(16, 21).b(0, 0, 16, 21, "#c8909c").r(2, 2, 12, 17, LINE).r(3, 3, 10, 15, "#8cc0e8").line([(4, 13), (11, 5)], "#d8ecff")
    save(tablet, "phones/pomelo-slate/icon")
    laptop = Canvas(20, 16).b(2, 0, 16, 12, "#5c5678").r(4, 2, 12, 8, "#8a7ce0").line([(6, 8), (12, 3)], "#d8ecff").b(0, 11, 20, 5, "#a09cba").r(4, 13, 12, 1, "#4a4668")
    save(laptop, "phones/lumo-book/icon")


# --- Tablets and laptops ---

TABLETS = {                                                     # None = the Pomelo Slate, which the others fall back on
    None: dict(body="#c8909c", floor="#8a7c94", cell=("#3a344c", "#e07a6c", "fruit"), pcb="#3c5c8c", port="#c0b8cc", shield=("#a89cb0", "#f0b8a0"),
               chips=[(4, 5, 11, 10), (4, 21, 6, 8), (12, 21, 4, 8)]),
    "qelvo-tile": dict(body="#4a7ab4", floor="#6c7a96", cell=("#48704c", "#d8b440", None), pcb="#3f7a54", port=STEEL, shield=("#8f9cb4", "#e0b848"),
                       chips=[(4, 4, 11, 7), (4, 15, 11, 7), (4, 26, 7, 8)], edge=8),
    "lumo-sketch": dict(body="#3f4a5c", floor="#56606c", cell=("#e4e0ea", "#4f9c8c", None), pcb="#5a4a86", port=GOLD, shield=("#9aa4b4", "#f4f0e0"),
                        chips=[(3, 4, 6, 14), (11, 4, 5, 8), (4, 23, 11, 10)], edge=3, pen=True),
    "pomelo-petal": dict(body="#a88ccc", floor="#80749a", cell=("#3a344c", "#c87ab0", "fruit"), pcb="#2c5a5c", port="#d8d0e8", shield=("#b4a8c8", "#f4c8dc"),
                         chips=[(4, 4, 6, 8), (12, 4, 4, 8), (4, 17, 11, 12)], edge=5),
}

LAPTOPS = {
    None: dict(metal="#a09cba", lid="#5c5678", keys=("#4a4668", "#6d688c"), floor="#6a6484", cell="#2c2840", cells="#3e3858", mark="#e07a6c", pcb="#3f7a54"),
    "qelvo-brick": dict(metal="#7c8a70", lid="#5f6a58", keys=("#33382f", "#5c6454"), floor="#56604e", cell="#3c3420", cells="#5c5030", mark="#e08a3c", pcb="#8a5a2c", sturdy=True),
    "pomelo-leaf": dict(metal="#ecd4cc", lid="#d08a8c", keys=("#fbf2ec", "#ffffff"), floor="#a08890", cell="#3a344c", cells="#54486a", mark="#e07a6c", pcb="#3c5c8c"),
    "lumo-quill": dict(metal="#44567c", lid="#33405e", keys=("#1f2740", "#5a6c98"), floor="#3a4766", cell="#e4e0ea", cells="#c8c4d4", mark="#4f9c8c", pcb="#5a4a86"),
}


def big_devices():
    for model, look in TABLETS.items():
        draw_tablet(model, **look)
    for model, look in LAPTOPS.items():
        draw_laptop(model, **look)


def canvas(w, h):
    return Canvas(w // 2, h // 2)


def writer(model):
    return lambda name, c: save(c, f"devices/{name}" if model is None else f"devices/{model}/{name}", 2)


def draw_tablet(model, body, floor, cell, pcb, port, shield, chips, edge=6, pen=False):
    out, metal, sticker = writer(model), *shield
    c = bevel(canvas(140, 204), 0, 0, 70, 102, 5, body)
    out("tablet_frame", frame(canvas(140, 204), 0, 0, 70, 102, 5, body, floor, [(5, 26, 39, 63), (47, 7, 19, 38), (30, 94, 10, 6)]))
    slab(c, 3, 3, 64, 96, 3, LINE)
    slab(c, edge, edge, 70 - edge * 2, 102 - edge * 2, 1, GLASS)
    reflections(c, edge, edge, 70 - edge * 2, 102 - edge * 2, GLASS)
    c.dot(35, 4, "#6a9cdc")
    if edge > 6:                                                # thick plastic around the glass, and a button
        for x, y, w, h in ((3, 3, 64, 4), (3, 95, 64, 4), (3, 3, 4, 96), (63, 3, 4, 96)):
            c.r(x, y, w, h, body)
        c.r(32, 96, 6, 2, LINE).r(33, 96, 4, 1, shade(color(body), 0.3)).r(34, 4, 2, 2, "#1c2c50")
    if pen:                                                     # held by a magnet along the side
        c.r(67, 26, 3, 40, LINE).r(68, 27, 1, 34, "#f0ece4").r(68, 61, 1, 4, GOLD)
    out("tablet_closed", c)
    out("tablet_screen", c)
    out("tablet_battery", battery(canvas(78, 126), 0, 0, 39, 63, *cell))
    out("tablet_motherboard", board(canvas(38, 76), [(0, 0, 19, 38)], pcb, chips))
    c = canvas(20, 12).b(0, 1, 10, 5, port).r(2, 3, 6, 2, LINE).r(3, 3, 4, 1, GOLD)
    out("tablet_chargingport", c)
    out("tablet_shield", draw_shield(canvas(128, 174), 0, 0, 64, 87, metal, sticker))


def draw_laptop(model, metal, lid, keys, floor, cell, cells, mark, pcb, sturdy=False):
    out, (key, key_light) = writer(model), keys
    c = bevel(canvas(210, 126), 0, 0, 105, 63, 3, lid).r(4, 4, 97, 52, LINE).r(5, 5, 95, 50, GLASS)
    reflections(c, 5, 5, 95, 50, GLASS)
    c.dot(52, 2, "#6a9cdc").r(49, 58, 7, 1, "#8d8aa6")
    if sturdy:                                                  # rubber corners, for people who drop things
        for x, y in ((0, 0), (97, 0), (0, 55), (97, 55)):
            c.r(x, y, 8, 8, LINE).r(x + 1, y + 1, 6, 6, mark).r(x + 1, y + 1, 6, 1, shade(color(mark), 0.3))
    out("laptop_screen", c)

    # Two metal barrels on a dark bar. They hold the screen and the base together.
    c = canvas(210, 10).r(4, 1, 97, 4, LINE).r(4, 2, 97, 1, "#3e3858")
    for x in (14, 73):
        c.r(x, 0, 18, 5, LINE).r(x + 1, 0, 16, 4, "#77719a").r(x + 1, 1, 16, 1, "#b4b0cc").r(x + 5, 0, 1, 4, "#4a4668").r(x + 12, 0, 1, 4, "#4a4668")
    out("laptop_hinge", c)

    def draw_keys(c, x, y, w, h):
        c.r(x, y, w, h, LINE)
        for row, yy in enumerate(range(y + 1, y + h - 3, 5)):
            xx = x + 1 + row % 2
            while xx + 4 <= x + w - 1:
                wide = 22 if row == (h - 4) // 5 and abs(xx - (x + w // 2 - 11)) < 3 else 4
                wide = min(wide, x + w - 1 - xx)
                c.r(xx, yy, wide, 4, key).r(xx, yy, wide, 1, key_light)
                xx += wide + 1
        return c

    c = draw_keys(bevel(canvas(210, 138), 0, 0, 105, 69, 3, metal), 8, 8, 88, 33)
    c.r(34, 44, 37, 17, LINE).r(35, 45, 35, 15, shade(color(metal), -0.12)).r(35, 45, 35, 1, shade(color(metal), 0.2)).r(9, 57, 9, 2, mark)
    if sturdy:
        for x in (0, 97):
            c.r(x, 61, 8, 8, LINE).r(x + 1, 62, 6, 6, mark).r(x + 1, 62, 6, 1, shade(color(mark), 0.3))
    out("laptop_closed", c)
    c = frame(canvas(210, 138), 0, 0, 105, 69, 3, metal, floor, [(6, 6, 60, 32), (70, 7, 27, 27), (6, 43, 72, 20), (91, 49, 13, 7)])
    c.r(66, 19, 5, 3, LINE).r(66, 20, 5, 1, "#d08a50")         # the heat goes from the board to the fan, and out through the side
    for y in range(8, 34, 2):
        c.r(98, y, 6, 1, "#1e1a32").r(98, y + 1, 6, 1, "#b4b0cc")
    out("laptop_frame", c)
    c = canvas(144, 40).b(0, 0, 72, 20, cell)
    for i in range(3):
        c.r(3 + i * 22, 5, 21, 12, LINE).r(4 + i * 22, 6, 19, 10, cells).r(4 + i * 22, 6, 19, 1, "#5c5678" if model is None else shade(color(cells), 0.25))
    c.r(3, 2, 14, 1, mark).r(54, 0, 12, 3, GOLD).r(20, 2, 20, 1, "#8d8aa6")
    out("laptop_battery", c)
    out("laptop_motherboard", board(canvas(120, 64), [(0, 0, 60, 32)], pcb, [(5, 6, 15, 14), (25, 6, 9, 8), (39, 6, 15, 5), (39, 14, 15, 5), (25, 20, 8, 7), (39, 23, 11, 5)]))
    c = canvas(54, 54).b(0, 0, 27, 27, "#5c5678").oval(13.5, 13.5, 11.5, 11.5, LINE).oval(13.5, 13.5, 10.5, 10.5, "#262238")
    for i in range(9):
        a = i * math.tau / 9
        points = [(13 + math.cos(a + k * 0.09) * (3 + k * 1.15), 13 + math.sin(a + k * 0.09) * (3 + k * 1.15)) for k in range(7)]
        c.line(points, "#8d8aa6", 2)
    c.oval(13.5, 13.5, 4, 4, LINE).oval(13.5, 13.5, 3, 3, "#b4b0cc").dot(12, 12, "#f4eef8")
    out("laptop_fan", c)
    c = canvas(26, 14).b(0, 0, 13, 7, "#c0b8cc").r(4, 2, 9, 3, LINE).r(5, 3, 8, 1, GOLD)
    out("laptop_chargingport", c)
    out("laptop_keyboard", draw_keys(canvas(176, 66), 0, 0, 88, 33).r(40, 0, 8, 1, GOLD))


# --- Game consoles ---

# The handhelds have shapes and buttons of their own, so they don't look like anybody's real console.
def pip_controls(c, body, buttons):
    """A cat's paw to press on, a wheel for the other thumb, and a small paw print to listen through."""
    pad, toe = buttons
    slab(c, 81, 23, 14, 12, 5, LINE)
    slab(c, 82, 24, 12, 10, 4, pad)
    slab(c, 84, 27, 8, 5, 2, shade(color(pad), -0.14))
    c.r(86, 24, 4, 1, shade(color(pad), 0.5))
    for x, y in ((79, 18), (85, 14), (91, 18)):
        c.b(x, y, 6, 6, toe).dot(x + 1, y + 1, shade(color(toe), 0.55))
    c.r(7, 37, 13, 9, LINE).r(8, 38, 11, 7, "#2a2540")
    for x in range(8, 19, 2):
        c.r(x, 38, 1, 7, shade(color(pad), -0.1 - abs(x - 13) * 0.07))
    dark = shade(color(body), -0.5)
    c.r(85, 43, 4, 2, dark).r(86, 42, 2, 1, dark).dot(84, 41, dark).dot(86, 40, dark).dot(88, 40, dark).dot(90, 41, dark)


def dash_controls(c, body, buttons):
    """Two slanted bars, like stripes on a racing car, and a strip to slide the other thumb along."""
    for top, fill in ((11, buttons[0]), (22, buttons[1])):
        for i in range(7):
            c.r(82 + (6 - i) // 2, top + i, 10, 1, LINE)
            if 0 < i < 6:
                c.r(83 + (6 - i) // 2, top + i, 8, 1, shade(color(fill), 0.35) if i == 1 else fill)
    c.r(10, 34, 7, 16, LINE).r(11, 35, 5, 14, "#2a3a50")
    for i, y in enumerate(range(37, 48, 3)):
        c.r(12, y, 3, 1, buttons[1] if i == 1 else shade(color(body), 0.3))
    for i in range(3):
        c.line([(82 + i * 4, 46), (85 + i * 4, 39)], shade(color(body), -0.45))


def dent(c, body, x, w, depth):
    """The edge at the top is lower in the middle, so the two ends stand up like ears."""
    for i in range(w):
        d = min(depth, i, w - 1 - i)
        for y in range(d):
            c.px[y][x + i] = (0, 0, 0, 0)
        c.dot(x + i, d, LINE).dot(x + i, d + 1, shade(color(body), 0.28))
    return c


HANDHELDS = {
    "qelvo-pip": dict(body="#8c4a70", floor="#6e5068", buttons=("#f0dcc0", "#7cc4a4"), cap="#f0dcc0", cell=("#48704c", "#d8b440", None), pcb="#3f7a54",
                      chips=[(5, 6, 13, 9), (24, 5, 13, 8), (5, 20, 10, 6), (22, 19, 14, 7)], radius=11, controls=pip_controls, ears=3),
    "lumo-dash": dict(body="#33465e", floor="#4c5c74", buttons=("#e8823c", "#7ad0c0"), cap="#e8823c", cell=("#e4e0ea", "#4f9c8c", None), pcb="#5a4a86",
                      chips=[(4, 5, 16, 14), (25, 5, 13, 6), (25, 15, 13, 6), (5, 23, 20, 4)], radius=5, controls=dash_controls),
}


def hearth_top(c, body, light):
    """Wood and brick red, with a grille shaped like the opening of a fireplace."""
    for y in range(8, 46, 4):
        half = 20 if y > 20 else 20 - (20 - y) // 2
        c.r(40 - half, y, half * 2, 2, shade(color(body), -0.5)).r(40 - half, y + 2, half * 2, 1, shade(color(body), 0.2))
    c.oval(78, 22, 8, 8, LINE).oval(78, 22, 7, 7, "#a85a50").oval(78, 24, 4, 4, light).r(78, 15, 1, 5, light).oval(78, 25, 2, 2, "#ffe6a4")
    c.r(66, 40, 24, 1, shade(color(body), 0.35)).r(70, 43, 16, 1, shade(color(body), 0.35))


def crest_top(c, body, light):
    """Two pale shells, like sails, with a dark wave between them and a thin light along its edge."""
    for y in range(2, 53):
        middle = 58 - 0.42 * y + 7 * math.sin(y / 9)
        left, right = round(middle - 6 - y / 8), round(middle + 7 + y / 11)
        c.r(left, y, right - left, 1, "#1e2440").dot(left - 1, y, LINE).dot(right, y, light).dot(right + 1, y, LINE)
        c.dot(left - 2, y, shade(color(body), -0.22)).dot(left - 3, y, shade(color(body), -0.1)).dot(right + 2, y, "#ffffff")
        if y % 4 == 2:
            c.r(left + 2, y, right - left - 4, 1, "#3a4468")
    for i in range(3):                                          # soft folds in the shells
        c.line([(6 + i * 7, 50), (10 + i * 8, 28), (20 + i * 9, 6)], shade(color(body), -0.07))
        c.line([(76 + i * 8, 50), (82 + i * 7, 28), (84 + i * 6, 6)], shade(color(body), -0.07))


def block_top(c, body, light):
    """A heavy block, with slats that go slantwise and something warm glowing far down between them."""
    c.r(8, 6, 66, 44, LINE).r(9, 7, 64, 42, "#17141f")
    for y in range(7, 49):
        for x in range(9, 73):
            if (x + y) % 8 < 4:
                c.dot(x, y, shade(color(body), 0.22 if (x + y) % 8 == 0 else 0.06))
            elif (x + y) % 8 == 5 and math.hypot(x - 41, (y - 28) * 1.3) < 21:
                c.dot(x, y, light if math.hypot(x - 41, (y - 28) * 1.3) < 12 else shade(color(light), -0.45))
    c.r(80, 8, 18, 2, light).r(80, 12, 10, 1, shade(color(body), 0.35)).r(80, 40, 16, 8, LINE).r(81, 41, 14, 6, shade(color(body), -0.2))
    c.r(83, 43, 4, 2, light).r(89, 43, 4, 2, shade(color(body), 0.35))


TV_CONSOLES = {
    "pomelo-hearth": dict(body="#8c4a44", front="#c08a5c", light="#ffa04c", floor="#75605f", pcb="#2c5a5c", top=hearth_top, grain=True),
    "qelvo-block": dict(body="#3c3a48", front="#2c2a38", light="#e8743c", floor="#5a5668", pcb="#6a4a34", top=block_top),
    "lumo-crest": dict(body="#dcdcec", front="#1e2440", light="#58d0d8", floor="#8c90a8", pcb="#33427a", top=crest_top),
}


def consoles():
    for model, look in HANDHELDS.items():
        draw_handheld(model, **look)
    for model, look in TV_CONSOLES.items():
        draw_tv_console(model, **look)
    test_corner()


def stick_top(c, x, y, r, cap):
    """The part the thumb is on: a ring with a dent in the middle."""
    c.oval(x, y, r, r, LINE).oval(x, y, r - 1, r - 1, shade(color(cap), -0.2)).oval(x - 0.4, y - 0.4, r - 1.6, r - 1.6, cap)
    c.oval(x, y, r - 3, r - 3, shade(color(cap), -0.3)).oval(x + 0.3, y + 0.3, r - 3.8, r - 3.8, shade(color(cap), -0.12))
    return c.r(round(x) - 2, round(y - r) + 2, 4, 1, shade(color(cap), 0.45))


def draw_handheld(model, body, floor, buttons, cap, cell, pcb, chips, radius, controls, ears=0):
    out = writer(model)

    # The front: glass in the middle, thumbs to the left and right. The stick is a hole here, because it sits on the inside.
    c = bevel(canvas(200, 112), 0, 0, 100, 56, radius, body)
    if ears:
        dent(c, body, 20, 60, ears)
    top = 5 if ears else 4
    slab(c, 23, top, 54, 51 - top, 3, LINE)
    slab(c, 24, top + 1, 52, 49 - top, 2, "#262238")
    c.r(27, 8, 46, 37, GLASS)
    reflections(c, 27, 8, 46, 37, GLASS)
    c.r(46, 47, 8, 1, "#6d688c")
    c.oval(13, 20, 8, 8, LINE).oval(13, 20, 7, 7, "#1e1a32")
    controls(c, body, buttons)
    out("handheld_screen", c)

    c = canvas(200, 112)
    frame(c, 0, 0, 100, 56, radius, body, floor, [(4, 11, 18, 18), (26, 5, 43, 31), (73, 6, 22, 36), (36, 41, 28, 14)])
    if ears:
        dent(c, body, 20, 60, ears)
    c.line([(22, 20), (26, 20)], "#d08a50").line([(69, 14), (73, 14)], "#c8503c").line([(69, 16), (73, 16)], "#1e1a32")
    c.b(8, 38, 14, 10, "#5a5470").r(10, 40, 10, 1, "#77719a").r(10, 42, 10, 1, "#77719a").r(10, 44, 10, 1, "#77719a")
    out("handheld_frame", c)

    c = battery(canvas(44, 72), 0, 0, 22, 36, *cell)
    out("handheld_battery", c)
    out("handheld_motherboard", board(canvas(86, 62), [(0, 0, 43, 31)], pcb, chips))
    c = canvas(36, 36).b(0, 0, 18, 18, "#77719a").r(2, 2, 2, 2, GOLD).r(14, 14, 2, 2, GOLD).r(14, 2, 2, 2, GOLD).r(2, 14, 2, 2, GOLD)
    out("handheld_stick", stick_top(c, 9, 9, 7, cap))
    out("handheld_cap", stick_top(canvas(36, 36), 9, 9, 7, cap))
    c = canvas(56, 28).b(0, 0, 28, 14, "#a09cba").r(3, 5, 22, 9, LINE).r(4, 6, 20, 8, "#262238").r(2, 2, 24, 1, "#d8d4ea")
    for x in range(5, 23, 2):
        c.r(x, 7, 1, 4, GOLD)
    out("handheld_cartridgeslot", c)
    c = canvas(56, 8).r(0, 0, 28, 4, LINE).r(1, 1, 26, 3, "#120e20").r(2, 0, 24, 1, shade(color(body), -0.4))
    out("handheld_slot_outside", c)

    c = Canvas(24, 15)
    slab(c, 0, 0, 24, 15, 4, LINE)
    slab(c, 1, 1, 22, 13, 3, body)
    c.r(3, 1, 18, 1, shade(color(body), 0.3)).r(7, 3, 10, 8, LINE).r(8, 4, 8, 6, "#8cc0e8").line([(9, 9), (13, 4)], "#d8ecff")
    c.r(3, 4, 3, 3, LINE).dot(4, 5, cap).r(18, 5, 3, 2, buttons[1]).r(18, 8, 3, 3, buttons[0]).r(3, 9, 3, 1, LINE)
    save(c, f"phones/{model}/icon")


def draw_tv_console(model, body, front, light, floor, pcb, top, grain=False):
    out = writer(model)

    def add_front(c, has_slot):
        """The edge towards the player: a slot, a light and two sockets for controllers."""
        c.r(1, 55, 104, 14, front).r(1, 55, 104, 1, shade(color(front), 0.35)).r(1, 68, 104, 1, shade(color(front), -0.35)).r(0, 54, 106, 1, LINE)
        if grain:
            for i in range(14):
                c.r(4 + i * 23 % 96, 58 + i * 5 % 10, 6, 1, shade(color(front), -0.12))
        if has_slot:
            c.r(20, 59, 46, 5, LINE).r(21, 60, 44, 3, "#120e20").r(21, 63, 44, 1, shade(color(front), 0.3))
        c.oval(74, 62, 3, 3, LINE).oval(74, 62, 2, 2, light).dot(73, 61, shade(color(light), 0.6))
        for x in (82, 93):
            c.r(x, 58, 9, 7, shade(color(front), 0.25)).r(x + 1, 59, 7, 5, "#1a1728").r(x + 2, 61, 5, 1, GOLD)
        return c

    c = bevel(canvas(212, 140), 0, 0, 106, 70, 5, body)
    top(c, body, light)
    out("console_closed", add_front(c, True))

    c = frame(canvas(212, 140), 0, 0, 106, 70, 5, body, floor, [(5, 7, 30, 46), (39, 7, 61, 46)])
    c.line([(35, 14), (39, 14)], "#c8503c", 2).line([(35, 20), (39, 20)], "#e0b848", 2).line([(35, 26), (39, 26)], "#1e1a32", 2)
    out("console_frame", add_front(c, False))
    vents = canvas(16, 56)
    for y in range(0, 26, 4):
        vents.r(1, y, 7, 2, "#1e1a32").r(1, y + 2, 7, 1, shade(color(body), 0.35))
    out("console_vents", vents)

    c = canvas(60, 92).b(0, 0, 30, 46, "#a09cba")
    for y in range(26, 40, 3):
        c.r(5, y, 20, 1, LINE).r(5, y + 1, 20, 1, "#c4c1da")
    c.r(4, 5, 22, 16, LINE).r(5, 6, 20, 14, "#e8c050").r(5, 6, 20, 1, "#fff0b0").line([(16, 7), (12, 13), (17, 13), (13, 19)], LINE, 2)
    c.r(22, 1, 7, 3, GOLD).r(24, 42, 3, 2, "#c8503c")
    out("console_powersupply", c)

    c = board(canvas(122, 92), [(0, 0, 61, 46)], pcb, [(4, 5, 9, 12), (4, 22, 8, 7), (4, 33, 12, 8), (50, 6, 7, 10), (50, 20, 7, 10), (44, 37, 12, 5), (22, 39, 14, 4)])
    c.r(20, 13, 21, 21, LINE).r(21, 14, 19, 19, shade(color(pcb), 0.2)).r(24, 17, 13, 13, LINE).r(25, 18, 11, 11, "#c4c1da").r(25, 18, 11, 1, "#f4eef8").r(27, 21, 6, 1, "#8d8aa6").r(27, 23, 4, 1, "#8d8aa6")
    out("console_motherboard", c)

    c = canvas(62, 62).b(0, 0, 31, 31, "#4a4668").oval(15.5, 15.5, 14, 14, LINE).oval(15.5, 15.5, 13, 13, "#262238")
    for i in range(7):
        a = i * math.tau / 7
        c.line([(15 + math.cos(a + k * 0.12) * (4 + k * 1.3), 15 + math.sin(a + k * 0.12) * (4 + k * 1.3)) for k in range(7)], "#d08a68", 3)
    c.oval(15.5, 15.5, 5, 5, LINE).oval(15.5, 15.5, 4, 4, "#e8b088").oval(15, 15, 2, 2, "#fff0dc")
    for x, y in ((2, 2), (27, 2), (2, 27), (27, 27)):
        c.r(x, y, 2, 2, "#cfcbe4")
    out("console_fan", c)

    # The lid from below, with the drive hanging in it.
    c = bevel(canvas(212, 140), 0, 0, 106, 70, 5, shade(color(body), -0.22))
    slab(c, 4, 4, 98, 62, 3, LINE)
    slab(c, 5, 5, 96, 60, 3, shade(color(floor), -0.35))
    for x in range(12, 100, 12):
        c.r(x, 6, 1, 58, shade(color(floor), -0.5))
    c.b(16, 9, 74, 52, "#b4b0cc").oval(53, 34, 23, 23, LINE).oval(53, 34, 22, 22, "#5a5470").oval(53, 34, 21, 21, "#6d688c")
    c.r(56, 31, 24, 7, LINE).r(57, 32, 22, 5, "#3a3556").b(64, 29, 9, 11, "#8d8aa6").oval(68, 34, 2, 2, "#8fd0ff").dot(67, 33, "#ffffff")
    c.oval(53, 34, 6, 6, LINE).oval(53, 34, 5, 5, "#d8d4ea").oval(53, 34, 2, 2, "#3a3556")
    c.r(20, 13, 14, 6, "#f4eef8").r(22, 15, 9, 1, "#8d8aa6").r(22, 17, 6, 1, "#8d8aa6").r(18, 56, 14, 3, GOLD)
    for x, y in ((18, 11), (86, 11), (86, 57)):
        c.r(x, y, 2, 2, "#4a4668")
    out("console_discdrive", c)

    c = Canvas(24, 15).b(0, 0, 24, 15, body).r(1, 9, 22, 5, front).r(1, 9, 22, 1, shade(color(front), 0.35)).r(3, 11, 11, 1, "#120e20")
    c.r(16, 11, 2, 2, light).r(19, 11, 3, 2, "#3a3556")
    if model == "lumo-crest":
        c.line([(13, 1), (10, 8)], "#1e2440", 3).line([(15, 1), (12, 8)], light)
    elif model == "qelvo-block":
        for x in range(3, 15, 3):
            c.line([(x + 3, 2), (x, 7)], "#17141f").dot(x + 2, 4, light)
    else:
        c.r(4, 3, 9, 1, LINE).r(4, 5, 9, 1, LINE).r(17, 3, 3, 4, light)
    save(c, f"phones/{model}/icon")


def round_shape(c, w, h, is_inside, fill, light=0.3):
    """Fills a shape, with an outline, light from above and a darker edge at the bottom."""
    for y in range(h):
        for x in range(w):
            if not is_inside(x, y):
                continue
            if not all(is_inside(x + dx, y + dy) for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))):
                c.dot(x, y, LINE)
            elif not is_inside(x, y - 2):
                c.dot(x, y, shade(color(fill), light))
            elif not is_inside(x, y + 3) or not is_inside(x + 3, y + 1):
                c.dot(x, y, shade(color(fill), -0.2))
            else:
                c.dot(x, y, fill)
    return c


def mug(c, x, y):
    """Seen from the same height as the table: a round opening with coffee in it. x, y = the middle of the opening."""
    blue = "#4f7cac"
    for r, t in ((7, LINE), (6, blue)):                         # the ear
        c.oval(x + 12, y + 9, r - 1, r, t)
    c.oval(x + 12, y + 9, 3, 3.6, LINE).oval(x + 12, y + 9, 2, 2.6, "#7a4e3c")
    c.oval(x + 3, y + 20, 13, 3, "#5c3a30")
    for row in range(20):
        half = 11 if row < 14 else 11 - (row - 13) // 2
        c.r(x - half, y + row, half * 2 + 1, 1, LINE).r(x - half + 1, y + row, half * 2 - 1, 1, blue)
        c.r(x - half + 2, y + row, 3, 1, shade(color(blue), 0.28)).r(x + half - 4, y + row, 4, 1, shade(color(blue), -0.25))
    c.r(x - 7, y + 20, 15, 1, LINE)
    c.oval(x, y, 11, 4.4, LINE).oval(x, y, 10, 3.6, "#e4ecf4").oval(x, y + 0.6, 8.6, 2.6, "#4a2a22").oval(x - 1, y + 1, 6, 1.4, "#7a4a34").r(x - 5, y, 3, 1, "#b07a54")
    for dx, dy in ((-3, 9), (-1, 8), (1, 8), (3, 9)):           # a paw, because of the cats
        c.r(x + dx, y + dy, 1, 2, "#e4ecf4")
    return c.r(x - 1, y + 11, 3, 3, "#e4ecf4").r(x - 2, y + 12, 5, 2, "#e4ecf4")


def gamepad():
    """Pale, with dark grips. Three long buttons in a row and a dial instead of a cross, so it isn't anybody's in particular."""
    c = Canvas(56, 36)

    def is_inside(x, y):
        x = min(x, 55 - x)                                      # the same on both sides
        top = 4 + max(0, 10 - x) ** 2 / 14
        bottom = 23 if x > 17 else 23 + 11 * math.sin(min(1, max(0, 18 - x) / 11) * math.pi / 2) - max(0, 7 - x) ** 2 / 5
        return 1 <= x and top <= y <= bottom
    c.b(11, 1, 11, 5, "#4a4866").b(34, 1, 11, 5, "#4a4866")
    round_shape(c, 56, 36, is_inside, "#dcd8ea")
    for y in range(36):                                         # the grips
        for x in range(56):
            side = min(x, 55 - x)
            if is_inside(x, y) and c.px[y][x][:3] != color(LINE) and side < 13 and y > 15 + side * 0.55:
                c.dot(x, y, "#3c3a54" if side > 3 else "#5c5a7a" if x < 28 else "#2c2a3e")
    for x in (20, 35):                                          # the sticks
        c.oval(x, 18, 5.4, 5.4, LINE).oval(x, 18, 4.4, 4.4, "#4a4866").oval(x, 17.6, 3, 3, "#6d6a90").r(x - 1, 16, 2, 1, "#a8a4c8")
    c.oval(10, 12, 4, 4, LINE).oval(10, 12, 3, 3, "#8d8aa6").oval(10, 12, 1, 1, LINE).r(10, 9, 1, 2, "#ffffff")
    for i, tone in enumerate(("#e8785c", "#e8b84c", "#4fb0a0")):
        c.r(41 + i * 3, 9 + i, 3, 6, LINE).r(41 + i * 3, 10 + i, 2, 4, tone)
    c.r(23, 8, 10, 5, LINE).r(24, 9, 8, 3, "#3a5a88").r(24, 9, 8, 1, "#7ad0f0")
    return c.r(26, 21, 4, 1, "#8fe0ff")


def tv_corner():
    """Beside the shelf at the bench. The game draws what is on the TV, and puts the console in front of it."""
    w, h, table = 322, 233, 140
    c = Canvas(w, h, seed=9).b(0, 0, w, h, "#7d5148").r(1, 1, w - 2, 1, shade(color("#7d5148"), 0.25))
    wall, wood = "#4e4468", "#8a5a44"
    c.r(5, 5, w - 10, table - 5, wall)
    for x in range(8, w - 8, 14):                               # wallpaper with small sails on it
        c.r(x, 5, 1, table - 5, shade(color(wall), -0.1))
        for y in range(12 + x // 14 % 2 * 9, table - 8, 18):
            c.dot(x + 7, y, shade(color(wall), 0.2)).r(x + 6, y + 1, 2, 1, shade(color(wall), 0.2)).r(x + 5, y + 3, 5, 1, shade(color(wall), 0.12))
    for r, k in ((92, 0.05), (74, 0.05), (56, 0.06)):           # the light of the screen on the wall
        for y in range(max(5, 80 - r), min(table, 80 + r)):
            for x in range(max(5, 162 - int(r * 1.6)), min(w - 5, 162 + int(r * 1.6))):
                if ((x - 162) / 1.6) ** 2 + (y - 80) ** 2 < r * r and (x + y) % 2 == 0: c.dot(x, y, mix(c.px[y][x][:3], "#c8a0d8", k * 3))
    c.r(5, table - 3, w - 10, 3, shade(color(wall), -0.4))

    # A poster with a fish, and a shelf with games.
    c.b(12, 22, 38, 50, "#e8d8c0").r(14, 24, 34, 46, "#3a5a88").r(14, 56, 34, 14, "#2c4570").oval(30, 44, 10, 6, "#f0a050").oval(30, 43, 8, 4, "#ffc078")
    c.line([(40, 44), (46, 38)], "#f0a050", 2).line([(40, 44), (46, 50)], "#f0a050", 2).r(24, 42, 2, 2, LINE).r(18, 28, 26, 2, "#ffe6b0").r(22, 32, 18, 1, "#ffe6b0")
    c.b(272, 58, 42, 5, "#a06a4c").r(274, 63, 38, 2, shade(color(wall), -0.35))
    x = 275
    for bw, bh, t in ((5, 22, "#b8504a"), (4, 20, "#4f9c8c"), (6, 24, "#e0b050"), (5, 21, "#5a7cc0"), (4, 23, "#8a5a9c"), (5, 19, "#d8d0e0")):
        c.b(x, 58 - bh, bw, bh, t).r(x + 1, 58 - bh + 4, bw - 2, 2, shade(color(t), 0.45))
        x += bw
    c.b(304, 48, 9, 10, "#a85a50").oval(308, 43, 6, 6, "#3c6a4c").oval(306, 41, 3, 3, "#5c8f5c")

    # The table, seen a little from above.
    c.r(5, table, w - 10, h - table - 5, wood).r(5, table, w - 10, 1, shade(color(wood), 0.3))
    for i, y in enumerate(range(table + 14, h - 8, 18)):
        c.r(5, y, w - 10, 1, shade(color(wood), -0.35)).r(5, y + 1, w - 10, 1, shade(color(wood), 0.1))
    for _ in range(60):
        x, y = c.rnd.randrange(8, w - 60), c.rnd.randrange(table + 3, h - 8)
        c.r(x, y, c.rnd.randrange(12, 48), 1, shade(color(wood), c.rnd.choice((-0.12, -0.08, 0.08))))
    c.r(76, 150, 170, 4, shade(color(wood), -0.4)).r(86, 154, 150, 2, shade(color(wood), -0.22))
    mug(c, 262, 186)

    # A flat TV with a thin frame, on two feet. Its glass is 196 x 110 at (63, 26).
    c.b(92, 139, 5, 9, "#3a3850").b(225, 139, 5, 9, "#3a3850").b(82, 147, 25, 4, "#4a4866").b(215, 147, 25, 4, "#4a4866").r(84, 148, 21, 1, "#7a789c").r(217, 148, 21, 1, "#7a789c")
    slab(c, 59, 22, 204, 119, 3, LINE), slab(c, 60, 23, 202, 117, 2, "#2c2a3e")
    c.r(61, 23, 200, 1, "#5c5a7a").r(63, 26, 196, 110, "#12101e").r(60, 137, 202, 2, "#3c3a54").r(156, 138, 10, 1, "#8d8aa6").r(252, 138, 3, 1, "#7ad0c0")
    return c


def test_corner():
    """What belongs to the Console corner: a table with a TV, a controller, and the disc that somebody forgot."""
    save(tv_corner(), "bench/tv_corner")

    c = gamepad()
    save(c, "devices/test_pad", 2)

    c = Canvas(38, 38).oval(18.5, 18.5, 18.5, 18.5, LINE).oval(18.5, 18.5, 17.5, 17.5, "#c4c1da")
    for y in range(38):
        for x in range(38):
            far = math.hypot(x - 18.5, y - 18.5)
            if 7 < far < 16.5:
                turn = math.atan2(y - 18.5, x - 18.5) % math.pi
                c.dot(x, y, "#8fd0c0" if 0.5 < turn < 0.8 else "#e8b0c8" if 0.8 <= turn < 1.1 else "#f4eef8" if 1.1 <= turn < 1.4 else "#aaa6c6")
    c.oval(18.5, 18.5, 11, 11, "#4f9c5c").oval(18.5, 18.5, 5, 5, "#d8d4ea").oval(18.5, 18.5, 2.5, 2.5, LINE)
    c.r(14, 9, 3, 3, "#f4eef8").r(20, 9, 3, 3, "#f4eef8").dot(15, 10, LINE).dot(21, 10, LINE).r(15, 28, 7, 1, "#f4eef8")   # a frog, with a helmet on the inside
    save(c, "devices/disc", 2)


# --- Watches. They lie on their glass below a magnifying glass, so everything in them is drawn big. ---

WATCHES = {
    "qelvo-dot": dict(corners=0, metal="#4f7fb0", strap="#33405e", cell=("#3a3556", "#c8583e"), dial="#8cc0e8", hand="#ffc25a"),
    "pomelo-wink": dict(corners=8, metal="#d0a0a8", strap="#a85a6c", cell=("#4a4668", "#d9a850"), dial="#f0c0c8", hand="#ffffff"),
    "lumo-orbit": dict(corners=0, metal="#8f8aa8", strap="#6a4434", cell=("#2f3a50", "#4f9c8c"), dial="#7ad0c0", hand="#ffe6b0", bezel=GOLD),
}


def reach(corners, turn):
    """How far out the edge is in this direction. 1 for a round watch, a little less between the corners of the others."""
    if not corners:
        return 1
    part = math.tau / corners
    return min(1, 1.03 * math.cos(part / 2) / math.cos(turn % part - part / 2))


def plate(c, x, y, radius, fill, corners=0):
    """A round thing, or one with corners."""
    for yy in range(int(y - radius) - 1, int(y + radius) + 2):
        for xx in range(int(x - radius) - 1, int(x + radius) + 2):
            dx, dy = xx + 0.5 - x, yy + 0.5 - y
            if math.hypot(dx, dy) <= radius * reach(corners, math.atan2(dy, dx) + (math.pi / corners if corners else 0)):
                c.dot(xx, yy, fill(dx, dy) if callable(fill) else fill)
    return c


def raised(c, x, y, radius, fill, corners=0):
    """With a dark line around it, light from the top left and a shadow at the bottom right."""
    base = color(fill)
    plate(c, x, y, radius, LINE, corners)
    plate(c, x, y, radius - 1, lambda dx, dy: shade(base, 0.32) if dx + dy < 0 else shade(base, -0.28), corners)
    return plate(c, x, y, radius - 2, base, corners)


def brushed(fill):
    """Metal that has been polished in circles."""
    base = color(fill)
    return lambda dx, dy: shade(base, 0.09 * math.cos(2 * math.atan2(dy, dx) + 0.9) + (0.05 if int(math.hypot(dx, dy)) % 3 == 0 else 0))


def watches():
    for model, look in WATCHES.items():
        draw_watch(model, **look)
    watch_corner()


def draw_watch(model, corners, metal, strap, cell, dial, hand, bezel=None):
    out, dark = writer(model), shade(color(metal), -0.3)

    # The strap, seen through the glass. Nothing outside of the glass is drawn.
    c = canvas(224, 224)
    for y in range(112):
        half = 23 - max(0, 20 - abs(y - 56)) // 7
        c.r(56 - half, y, half * 2, 1, LINE).r(57 - half, y, half * 2 - 2, 1, strap)
        c.r(57 - half, y, 2, 1, shade(color(strap), 0.22)).r(54 + half, y, 1, 1, shade(color(strap), -0.25))
        if y % 4 < 2:
            c.r(60 - half, y, 1, 1, shade(color(strap), 0.35)).r(51 + half, y, 1, 1, shade(color(strap), 0.35))
    for y in (8, 15, 97, 104):
        c.oval(56, y, 2.5, 2, LINE).oval(56, y + 0.6, 1.5, 1, shade(color(strap), -0.5))
    for y in range(112):
        for x in range(112):
            if math.hypot(x + 0.5 - 56, y + 0.5 - 56) > 55:
                c.px[y][x] = (0, 0, 0, 0)
    out("watch_strap", c)

    # The back from the outside. The holes for the screws are drawn by the game.
    c = canvas(136, 136)
    raised(c, 34, 34, 34, metal, corners)
    plate(c, 34, 34, 30.5, dark, corners)
    plate(c, 34, 34, 29.5, shade(color(metal), 0.28), corners)
    plate(c, 34, 34, 28.5, brushed(shade(color(metal), 0.12)), corners)
    for i in range(26):                                         # letters too small to read, in a half circle
        turn = math.pi * (0.62 + i * 0.0295)
        for r in (22, 23) if i % 5 != 4 else ():
            c.dot(round(34 + math.cos(turn) * r), round(34 + math.sin(turn) * r), dark)
    plate(c, 34, 34, 14, LINE).oval(34, 34, 13, 13, "#262238").oval(34, 34, 12, 12, "#17142a")
    for dx, dy, light in ((-5, 0, "#5fd08a"), (5, 0, "#5fd08a"), (0, -5, "#c8503c"), (0, 5, "#4a4668")):
        c.oval(34 + dx, 34 + dy, 2.5, 2.5, LINE).oval(34 + dx, 34 + dy, 1.5, 1.5, light)
    c.line([(27, 27), (30, 24)], "#6a6494").line([(28, 29), (32, 25)], "#4a4668")
    out("watch_closed", c)

    # Open: a wall, the groove where the seal lies, and a hole for everything.
    c = canvas(136, 136)
    raised(c, 34, 34, 34, metal, corners)
    plate(c, 34, 34, 31.5, shade(color(metal), 0.2), corners)
    plate(c, 34, 34, 31, shade(color(metal), -0.45), corners)
    plate(c, 34, 34, 27.5, shade(color(metal), 0.12), corners)
    plate(c, 34, 34, 26.5, "#120e20", corners)
    plate(c, 34, 35, 25.5, "#1e1a32", corners)
    c.r(58, 31, 8, 6, "#120e20")
    for i in range(4):
        turn = math.pi / 4 + i * math.pi / 2
        x, y = 34 + math.cos(turn) * 24, 34 + math.sin(turn) * 24
        c.oval(x, y, 2.6, 2.6, dark).oval(x, y, 1.6, 1.6, LINE)
    out("watch_frame", c)

    # The screen, first from the inside and then the glass itself.
    c = canvas(104, 104)
    raised(c, 26, 26, 25.5, "#3a3556", corners)
    plate(c, 26, 26, 22, lambda dx, dy: "#4a4668" if int(dx - dy) % 6 < 3 else "#443f62", corners)
    c.b(20, 1, 12, 8, "#c07a48").r(22, 3, 8, 1, GOLD).r(22, 5, 8, 1, GOLD)
    c.r(8, 24, 5, 6, "#f4eef8").r(9, 26, 3, 1, "#8d8aa6").r(9, 28, 2, 1, "#8d8aa6")
    chip(c, 39, 22, 6, 9)
    out("watch_screen_inside", c)
    c = canvas(104, 104)
    raised(c, 26, 26, 25.5, "#262238", corners)
    plate(c, 26, 26, 21, GLASS, corners)
    reflections(c, 4, 4, 44, 44, GLASS)
    out("watch_screen", c)

    c = canvas(64, 64)
    raised(c, 16, 16, 15.5, cell[0], corners)
    plate(c, 16, 16, 11, shade(color(cell[0]), 0.12), corners)
    c.r(5, 13, 22, 8, cell[1]).r(5, 13, 22, 1, shade(color(cell[1]), 0.3)).r(5, 20, 22, 1, shade(color(cell[1]), -0.3))
    c.r(8, 16, 4, 1, "#f4eef8").r(20, 16, 4, 1, "#f4eef8").r(22, 14, 1, 5, "#f4eef8").r(12, 25, 8, 1, shade(color(cell[0]), 0.4))
    c.r(13, 1, 6, 3, GOLD).r(13, 3, 6, 1, shade(color(GOLD), -0.3))
    out("watch_battery", c)

    # The little wheel: a stem on the inside, and grooves for the finger on the outside.
    c = canvas(28, 28).r(0, 5, 8, 4, LINE).r(0, 6, 8, 2, "#cfcbe4").r(2, 4, 2, 6, LINE).r(3, 5, 1, 4, GOLD)
    c.b(7, 1, 7, 12, bezel or metal)
    for y in range(3, 12, 2):
        c.r(8, y, 5, 1, shade(color(bezel or metal), -0.4))
    out("watch_crown", c)

    # The back from the inside, with the sensor and its board on it.
    c = canvas(124, 124)
    raised(c, 31, 31, 31, shade(color(metal), 0.12), corners)
    plate(c, 31, 31, 28, dark, corners)
    plate(c, 31, 31, 27, brushed(shade(color(metal), -0.08)), corners)
    c.oval(31, 31, 19, 19, LINE).oval(31, 31, 18, 18, "#c07a48")
    for r in (16, 13.5):                                        # the coil it is charged with
        c.oval(31, 31, r, r, "#8a5034").oval(31, 31, r - 1, r - 1, "#c07a48")
    c.oval(31, 31, 11, 11, LINE).oval(31, 31, 10, 10, "#3a8a6a").oval(31, 31, 9.5, 9.5, "#2f7258")
    chip(c, 27, 26, 8, 6).r(24, 34, 3, 3, GOLD).r(30, 35, 3, 3, GOLD).r(36, 34, 3, 3, GOLD)
    c.r(29, 41, 4, 9, "#c07a48").r(27, 49, 8, 5, LINE).r(28, 50, 6, 3, GOLD)
    for i in range(4):
        turn = math.pi / 4 + i * math.pi / 2
        c.oval(31 + math.cos(turn) * 23.5, 31 + math.sin(turn) * 23.5, 1.8, 1.8, LINE)
    out("watch_sensor", c)

    # The front, for the mirror.
    def face(is_on):
        c = Canvas(28, 28)
        raised(c, 14, 14, 14, metal, corners)
        if bezel:
            for i in range(12):
                c.dot(round(13.5 + math.cos(i * math.tau / 12) * 12), round(13.5 + math.sin(i * math.tau / 12) * 12), bezel)
        plate(c, 14, 14, 11, LINE, corners)
        plate(c, 14, 14, 10, GLASS, corners)
        if not is_on:
            reflections(c, 4, 4, 20, 20, GLASS)
            return c
        for i in range(12):
            c.dot(round(13.5 + math.cos(i * math.tau / 12) * 8.6), round(13.5 + math.sin(i * math.tau / 12) * 8.6), dial if i % 3 else "#ffffff")
        c.line([(14, 14), (14, 8)], hand).line([(14, 14), (18, 16)], hand).dot(14, 14, "#ffffff")
        for x, y in ((9, 17), (11, 17), (9, 18), (10, 18), (11, 18), (10, 19)):   # a tiny heart
            c.dot(x, y, "#e8606c")
        return c

    out("watch_face", face(False))
    out("watch_face_on", face(True))

    # In its real size: what is dipped in the water, and what lies in the shop window.
    c = Canvas(22, 50)
    for y in range(50):
        half = 5 if 4 < y < 45 else 4
        c.r(11 - half, y, half * 2, 1, LINE).r(12 - half, y, half * 2 - 2, 1, strap).r(12 - half, y, 1, 1, shade(color(strap), 0.25))
    for y in (3, 6, 9, 40, 43):
        c.r(10, y, 2, 1, LINE)
    c.r(20, 23, 2, 4, bezel or metal)
    raised(c, 11, 25, 10, metal, corners)
    plate(c, 11, 25, 7.5, LINE, corners)
    plate(c, 11, 25, 6.5, GLASS, corners).line([(8, 27), (12, 21)], "#3a3560")
    save(c, f"devices/{model}/watch_small", 2)

    c = Canvas(13, 21)
    c.r(4, 0, 5, 21, LINE).r(5, 0, 3, 21, strap).dot(12, 10, bezel or metal)
    raised(c, 6.5, 10.5, 6.2, metal, corners)
    plate(c, 6.5, 10.5, 4, GLASS, corners)
    c.r(6, 8, 1, 3, hand).r(7, 10, 2, 1, dial)
    save(c, f"phones/{model}/icon")


def watch_corner():
    """What belongs to the Watchmaker's kit: the magnifying glass, a mirror, a glass of water and a tin with seals."""
    c = canvas(252, 268)                                        # the glass is at 68, 58
    for i in range(40):                                         # a wooden handle towards the bottom left
        x, y, half = 27 - i * 0.62, 99 + i * 0.72, 5 if i > 8 else 3
        fill = "#8a5034" if i > 8 else GOLD
        c.oval(x, y, half + 1, half + 1, LINE)
    for i in range(40):
        x, y, half = 27 - i * 0.62, 99 + i * 0.72, 5 if i > 8 else 3
        fill = "#8a5034" if i > 8 else GOLD
        c.oval(x, y, half, half, fill).dot(round(x - 2), round(y - 2), shade(color(fill), 0.35))
    for y in range(134):
        for x in range(126):
            far = math.hypot(x + 0.5 - 68, y + 0.5 - 58)
            if far <= 57.5:
                light = (x - 68 + y - 58) / 80
                fill = LINE if far > 56.5 or 52 < far <= 53 else shade(color(GOLD), 0.3 - light * 0.45) if far > 53 else None
                if fill:
                    c.dot(x, y, fill)
                elif 44 < far < 49 and 3.6 < math.atan2(y - 58, x - 68) % math.tau < 4.35:
                    c.px[y][x] = (255, 255, 255, 90)
                else:
                    c.px[y][x] = (200, 225, 255, 14)
    save(c, "devices/watch_loupe", 2)

    # The bottom of what is seen through it: the mat, a little lighter.
    c = canvas(224, 224)
    plate(c, 56, 56, 55, lambda dx, dy: "#5a8ab8" if (int(dx + 200) // 4 + int(dy + 200) // 4) % 2 else "#5686b4")
    save(c, "devices/watch_glass", 2)

    c = canvas(84, 124)                                         # water, with a line that says how deep
    c.r(1, 0, 40, 62, LINE)
    for y in range(62):
        for x in range(2, 40):
            c.px[y][x] = (190, 220, 240, 60) if y < 12 else (70, 140, 200, 150)
    c.r(2, 12, 38, 1, "#c8ecff").r(2, 13, 38, 1, "#7ab8e0").r(2, 58, 38, 3, "#a8c8dc").r(1, 0, 40, 1, "#e8f6ff")
    for y in range(3, 56):
        c.dot(4, y, "#d8f0ff").dot(5, y, "#a8d0e8")
    for y in range(20, 56, 9):
        c.r(33, y, 5, 1, "#e8f6ff")
    save(c, "devices/watch_water", 2)

    c = canvas(84, 124)                                         # a shaving mirror on a foot
    c.r(20, 40, 3, 16, LINE).r(21, 40, 1, 16, GOLD)
    slab(c, 8, 54, 27, 8, 3, LINE)
    slab(c, 9, 55, 25, 6, 2, GOLD).r(11, 55, 21, 1, "#ffe6b0")
    raised(c, 21, 21, 21, GOLD)
    plate(c, 21, 21, 18.5, LINE)
    plate(c, 21, 21, 17.5, lambda dx, dy: "#a8c0dc" if -6 < dx + dy < 2 else "#8aa6c8")
    save(c, "devices/watch_mirror", 2)

    c = canvas(64, 52)
    slab(c, 0, 0, 32, 26, 4, LINE)
    slab(c, 1, 1, 30, 24, 3, "#b4b0cc").r(3, 1, 26, 1, "#f4eef8")
    slab(c, 3, 3, 26, 20, 3, "#3a3556")
    for x, y in ((11, 11), (20, 12), (15, 15)):
        c.oval(x, y, 7, 7, "#2f8f84").oval(x, y, 6.4, 6.4, "#7ad0c0").oval(x, y, 5, 5, "#2f8f84").oval(x, y, 4.4, 4.4, "#3a3556")
    save(c, "devices/watch_seals", 2)


# --- Tools. The same sizes as the old ones, because the desk is laid out for them. ---

RED, DARK = "#c0505c", "#3a3556"


def tone(fill, level):
    """Lighter tones go towards the warm lamp and darker ones towards the purple of the shadows."""
    return mix(fill, "#ffeed2", min(level, 0.9)) if level > 0 else mix(fill, "#191230", min(-level, 0.9))


def round_tone(fill, t, gloss):
    """The colour across something round, where t goes from the lit side (0) to the dark side (1)."""
    steps = ((0.10, -0.12), (0.20, 0.16), (0.36, 0.34 * gloss + 0.12), (0.52, 0.10), (0.68, -0.06), (0.82, -0.26), (0.93, -0.44), (2, -0.28))
    return tone(fill, next(level for end, level in steps if t < end))


def turned(c, x, profile, fill, gloss=1.0):
    """Something round and upright, like from a lathe. profile is (y, half the width) from top to bottom."""
    fill = color(fill)
    for (y0, r0), (y1, r1) in zip(profile, profile[1:]):
        for y in range(y0, y1):
            r = r0 + (r1 - r0) * (y - y0) / (y1 - y0)
            a, b = round(x - r), round(x + r)
            for xx in range(a, b):
                c.dot(xx, y, round_tone(fill, (xx - a + 0.5) / max(1, b - a), gloss))
    return c


def rings(c, x, half, ys, fill):
    """Grooves in a grip: a dark line with a light edge below it."""
    for y in ys:
        for xx in range(round(x - half), round(x + half)):
            old = c.px[y][xx][:3]
            c.dot(xx, y, tone(color(fill), -0.6))
            c.dot(xx, y + 1, tone(old, 0.16))
    return c


def lay_down(tall):
    """Drawn upright and laid down with the top to the left. The light still comes from above."""
    flat = Canvas(tall.h, tall.w)
    for y in range(tall.h):
        for x in range(tall.w):
            flat.px[x][y] = tall.px[y][x]
    return flat


def finish(c, name):
    c.outline(LINE)
    save(c, f"tools/{name}")


def pry_pick():
    """An opening pick: a rounded triangle of hard plastic with a thin, worn edge at the tip."""
    c = Canvas(32, 40)
    corners, radius = ((8.5, 9.5), (23.5, 9.5), (16, 32)), 5.2

    def depth(x, y):
        """How far inside the edge a point is. The corners are round because the edge is moved out from a small triangle."""
        inside, nearest = True, 99.0
        for (ax, ay), (bx, by) in zip(corners, corners[1:] + corners[:1]):
            dx, dy = bx - ax, by - ay
            if dx * (y - ay) - dy * (x - ax) < 0:
                inside = False
            t = max(0, min(1, ((x - ax) * dx + (y - ay) * dy) / (dx * dx + dy * dy)))
            nearest = min(nearest, math.hypot(x - ax - t * dx, y - ay - t * dy))
        return radius + nearest if inside else radius - nearest

    body = color("#2fa99b")
    for y in range(40):
        for x in range(32):
            d = depth(x + 0.5, y + 0.5)
            if d <= 0:
                continue
            slope = (depth(x + 1.5, y + 1.5) - depth(x - 0.5, y - 0.5)) / 2.9    # above 0 at the edges that face the lamp
            if d < 2.2:
                level = 0.5 * slope if slope > 0 else 0.42 * slope
            else:
                level = 0.16 - y * 0.009 + (0.10 if slope > 0.3 else 0)
            c.dot(x, y, tone(body, level))

    # The grip that is pressed into it, and a reflection across the plastic.
    for row, y in enumerate((12, 15, 18, 21)):
        half = 6 - row * 1.5
        for x in range(round(16 - half), round(16 + half) + 1, 3):
            c.dot(x, y, tone(body, -0.45)).dot(x, y + 1, tone(body, 0.42))
    c.line([(7, 8), (11, 6)], "#d4fff0").line([(6, 11), (9, 19)], tone(body, 0.62)).line([(14, 32), (15, 34)], tone(body, 0.7))
    finish(c, "pry_pick")


def screwdriver():
    c = Canvas(24, 110)
    turned(c, 12, [(3, 1), (6, 1.5), (9, 1.5), (42, 1.5)], "#b9b7cf")
    turned(c, 12, [(40, 2.5), (43, 4), (47, 4)], GOLD)
    turned(c, 12, [(47, 5), (50, 7), (54, 7), (57, 5.5), (60, 5.5)], RED)
    turned(c, 12, [(60, 5.5), (64, 6.5), (80, 7), (92, 6.5), (94, 6)], "#3d3860", 0.6)
    turned(c, 12, [(94, 6), (97, 8), (103, 8), (106, 6.5), (107, 5)], RED)
    rings(c, 12, 6, range(65, 91, 4), "#3d3860")
    c.r(5, 98, 1, 4, "#ffd0c4").r(6, 49, 1, 3, "#ffd0c4")
    finish(c, "screwdriver")


def tweezers():
    c = Canvas(24, 110)

    def bow(y):
        """How far each arm is from the middle: together at the top, wide at the grip and a fine point at the end."""
        return 1.5 + 5.8 * math.sin(math.pi * min(1, max(0, (y - 12) / 94))) ** 0.8

    steel = color("#aaa7c6")
    for y in range(12, 107):
        middle, half = bow(y), 2.0 if y < 78 else max(0.6, 2.0 - (y - 78) * 0.05)
        for side in (-1, 1):
            a, b = round(12 + side * middle - half), round(12 + side * middle + half)
            for x in range(a, max(a + 1, b)):
                t = (x - a + 0.5) / max(1, b - a)
                c.dot(x, y, tone(steel, (0.5 if t < 0.35 else 0.12 if t < 0.7 else -0.25) - (0.24 if side > 0 else 0)))
            if 46 <= y < 68:                                    # soft grips
                for x in range(a, b):
                    c.dot(x, y, tone(color("#7a5fc0"), (0.3 if x == a else -0.1) - (0.35 if y % 4 == 0 else 0)))
    turned(c, 12, [(3, 3), (5, 4), (16, 4), (19, 3)], "#7a5fc0")
    c.r(9, 9, 7, 1, tone(color("#7a5fc0"), -0.45)).r(9, 12, 7, 1, tone(color("#7a5fc0"), -0.45))
    finish(c, "tweezers")


def glue():
    c = Canvas(36, 70)
    turned(c, 18, [(2, 1), (4, 1.5), (9, 2.5), (12, 3)], "#e4e0f0")
    turned(c, 18, [(12, 6), (13, 7), (18, 7)], "#c9c5dc")
    for x in range(12, 25, 2):
        c.r(x, 13, 1, 4, "#8d88a8")
    tube = color("#e2a63e")
    for y in range(18, 60):                                     # round at the shoulders and flat at the fold
        part = (y - 18) / 41
        half = 8 + 6.5 * min(1, part * 1.5) - max(0, 2 - (y - 18)) * 1.5
        a, b = round(18 - half), round(18 + half)
        for x in range(a, b):
            t = (x - a + 0.5) / (b - a)
            c.dot(x, y, tone(round_tone(tube, t, 0.8), 0 if t < 0.5 else -0.1 * part))
    for y in range(50, 56):
        for x in range(4, 32):
            c.dot(x, y, round_tone(color(RED), (x - 4) / 28, 0.8))
    c.b(9, 24, 18, 23, "#2a2542")
    for i, word in enumerate(("GL", "UE")):
        c.text(14, 27 + i * 9, word, "#f8ecd4")
    c.r(3, 60, 30, 7, "#a9a6c4").r(3, 60, 30, 1, "#dcd9ee").r(3, 63, 30, 1, "#77738f").r(3, 64, 30, 1, "#c4c1da")
    for x in range(5, 32, 4):
        c.r(x, 65, 2, 2, "#77738f")
    c.r(6, 34, 1, 12, "#fff0c0").r(7, 28, 1, 4, "#fff0c0")
    finish(c, "glue")


def brush():
    """A thin one for small places. The hairs have to fit in a charging port, which is about 10 pixels wide here."""
    c = Canvas(22, 76)
    for x, top in ((9, 5), (10, 2), (11, 1), (12, 3), (13, 6)):  # every hair has its own length
        c.r(x, top, 1, 14 - top, ("#ecdcba", "#fff2d4", "#ecdcba", "#cdb88e")[(x - 9) % 4])
        c.dot(x, 13, "#a88e66")
    turned(c, 11, [(14, 2.5), (18, 3), (27, 4), (30, 4)], GOLD)
    rings(c, 11, 4, (24, 27), "#7a5228")
    turned(c, 11, [(30, 3.5), (35, 4.5), (44, 5), (62, 4), (70, 3.5), (73, 2.5), (74, 2)], "#b0643e")
    for x, y, length in ((9, 38, 8), (12, 44, 10), (10, 52, 6), (13, 58, 6)):
        c.r(x, y, 1, length, tone(color("#b0643e"), -0.2))
    c.r(10, 67, 2, 2, LINE)
    c = lay_down(c)
    finish(c, "brush")


def heat_gun():
    """The handle of a hot air station: a steel nozzle that has turned blue and gold from the heat, and a soft grip."""
    c = Canvas(40, 96)
    body, steel = "#443e6c", color("#b4b0c8")
    turned(c, 20, [(3, 5), (5, 5.5), (18, 5.5)], steel)
    for y in range(3, 18):                                      # colours of heated steel
        heat = ("#ffd27a", "#ff9c50", "#d06a5c", "#8a62a8", "#6c86c0")[min(4, (y - 3) // 3)]
        for x in range(40):
            if c.px[y][x][3]:
                c.dot(x, y, mix(c.px[y][x], heat, 0.62 - (y - 3) * 0.022))
    c.r(16, 3, 8, 1, "#fff0c0")
    turned(c, 20, [(18, 7), (20, 8.5), (25, 8.5), (27, 8)], "#8e8aa8")
    for x in range(13, 28, 3):
        c.r(x, 21, 1, 4, LINE)
    turned(c, 20, [(27, 8), (31, 10), (48, 10.5), (70, 9.5), (84, 8), (87, 6)], body, 0.7)
    rings(c, 20, 9, range(66, 82, 4), body)
    turned(c, 20, [(87, 4), (90, 3.5), (93, 3)], "#2c2848", 0.5)
    turned(c, 20, [(33, 10), (36, 10.4)], "#e0a848")
    c = lay_down(c)
    c.b(43, 15, 14, 9, RED).r(45, 17, 8, 1, "#ffc4b4").r(45, 21, 10, 1, tone(color(RED), -0.4))
    c.r(61, 17, 4, 4, LINE).r(62, 18, 2, 2, "#8df0a8")
    finish(c, "heat_gun")


def multimeter():
    """The game writes on the display, so its place must stay the same, see MeterDisplayArea."""
    c = Canvas(100, 160)
    rubber = color("#e0953c")
    slab(c, 1, 1, 98, 158, 10, LINE)
    slab(c, 2, 2, 96, 156, 9, tone(rubber, -0.42))
    slab(c, 2, 2, 95, 154, 9, tone(rubber, 0.42))
    slab(c, 3, 3, 94, 153, 8, rubber)
    c.r(94, 14, 2, 132, tone(rubber, -0.2))
    for y in (26, 32, 38, 112, 118, 124):                       # ribs to hold it by
        for x in (3, 93):
            c.r(x, y, 4, 2, tone(rubber, -0.34)).r(x, y + 2, 4, 1, tone(rubber, 0.3))
    slab(c, 7, 6, 86, 148, 6, LINE)
    slab(c, 8, 7, 84, 146, 5, "#5b5485")
    slab(c, 8, 8, 84, 145, 5, "#37325a")
    for x, y in ((12, 148), (86, 148)):
        c.r(x, y, 3, 3, LINE).r(x, y, 2, 2, "#8d88a8")

    c.r(9, 10, 82, 38, LINE).grad(10, 12, 80, 34, ("#a2c094", "#b6d0a4"))
    c.r(10, 11, 80, 2, "#6d8a6c").r(10, 12, 2, 34, "#86a47e").r(12, 45, 78, 2, "#d6e8c0")
    c.r(14, 41, 1, 3, "#7f9c78")
    for i in range(18):                                         # the small scale below the numbers
        c.r(14 + i * 4, 42 if i % 3 else 41, 1, 2 if i % 3 else 3, "#7f9c78")
    for x, fill in ((14, "#e8b048"), (40, "#77719a"), (66, "#77719a")):
        c.b(x, 53, 20, 9, fill).r(x + 7, 57, 6, 1, tone(color(fill), -0.5))

    c.oval(50, 93, 27, 27, "#241f42").oval(50, 92, 26, 26, LINE).oval(50, 92, 25, 25, "#4a4476")
    for i in range(24):
        a = i * math.tau / 24
        x, y = round(50 + math.cos(a) * 21.5), round(92 + math.sin(a) * 21.5)
        if i % 2:
            c.dot(x, y, "#8d88b0")
        else:
            c.r(x - 1, y - 1, 2, 2, "#ff8a72" if i % 6 == 0 else "#ece8f8")
    c.oval(51, 94, 16, 16, "#2a2548").oval(50, 92, 16, 16, LINE)
    for r, level in ((15, -0.25), (14, 0.22), (13, 0.02)):
        c.oval(50, 92, r, r, tone(color("#77719a"), level))
    for i in range(20):                                         # the edge of the knob is ribbed
        a = i * math.tau / 20
        c.dot(round(50 + math.cos(a) * 14), round(92 + math.sin(a) * 14), tone(color("#77719a"), -0.4))
    c.oval(49, 91, 9, 9, tone(color("#77719a"), 0.12))
    c.line([(50, 92), (43, 80)], LINE, 4).line([(50, 92), (43, 80)], "#fff4e4", 2)

    for x, fill in ((24, RED), (50, "#4a4476"), (76, "#4a4476")):
        c.oval(x, 136, 9, 9, "#241f42").oval(x, 135, 8.5, 8.5, LINE).oval(x, 135, 7.5, 7.5, fill)
        c.oval(x, 135, 5.5, 5.5, tone(color(fill), -0.3)).oval(x, 135, 3.5, 3.5, LINE)
        c.r(x - 5, 130, 3, 1, tone(color(fill), 0.6)).r(x - 6, 131, 1, 2, tone(color(fill), 0.6))
    save(c, "tools/multimeter")


def paste():
    """A syringe with thermal paste. As big as the tube of glue, because it lies in the same place."""
    c = Canvas(18, 35).r(8, 0, 2, 4, LINE).r(8, 1, 1, 3, "#e8e4f4").b(6, 4, 6, 3, "#4a7ab4")
    c.b(3, 7, 12, 20, "#d8dcee").r(5, 9, 8, 13, "#a9a7bc").r(5, 9, 2, 13, "#c9c7da").r(5, 22, 8, 2, LINE)
    for y in range(10, 22, 3):
        c.r(11, y, 3, 1, LINE)
    c.b(1, 26, 16, 3, "#4a7ab4").r(7, 29, 4, 4, LINE).r(8, 29, 2, 4, "#d8dcee").b(4, 32, 10, 3, "#4a7ab4")
    save(c, "tools/paste", 2)


def tiny_screwdriver():
    """For screws that are smaller than a crumb. The top stands still against a finger, and the rest is turned."""
    c = Canvas(24, 110)
    turned(c, 12, [(3, 0.7), (8, 1), (34, 1)], "#cfcbe4")
    turned(c, 12, [(32, 2), (36, 3.5), (40, 3.5)], GOLD)
    turned(c, 12, [(40, 3), (92, 3)], "#6d8cae", 0.8)
    rings(c, 12, 3, range(44, 66, 3), "#6d8cae")
    turned(c, 12, [(92, 2), (97, 2), (98, 5), (105, 5), (107, 4)], GOLD)
    finish(c, "tiny_screwdriver")


def tools():
    for draw in (heat_gun, pry_pick, screwdriver, tiny_screwdriver, tweezers, multimeter, glue, paste, brush):
        draw()


if __name__ == "__main__":
    phones()
    big_devices()
    consoles()
    watches()
    tools()
