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
    else:                                                      # a warning triangle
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


def small_phone(c, x, y, w, h, kind, body):
    """How the model looks in the shop window."""
    c.b(x, y, w, h, body)
    if kind == "qelvo-3":
        c.r(x + 2, y + 3, w - 4, h - 7, LINE).r(x + 2, y + 4, w - 4, h - 9, "#6aa4e0").r(x + w // 2 - 1, y + h - 3, 2, 1, "#d8e4f4")
    elif kind == "pomelo-x":
        c.r(x + 1, y + 1, w - 2, h - 2, body).r(x + 2, y + 2, w - 4, h - 4, "#8cc0e8").r(x + 4, y + 2, w - 8, 1, LINE)
        for cx, cy in ((x + 1, y + 1), (x + w - 2, y + 1), (x + 1, y + h - 2), (x + w - 2, y + h - 2)):
            c.dot(cx, cy, LINE)
        for cx, cy in ((x, y + 1), (x + w - 1, y + 1), (x, y + h - 2), (x + w - 1, y + h - 2), (x + 1, y), (x + w - 2, y), (x + 1, y + h - 1), (x + w - 2, y + h - 1)):
            c.px[cy][cx] = (0, 0, 0, 0)
    else:
        c.r(x + 1, y + 1, w - 2, h - 2, "#8a7ce0").r(x + 1, y + h // 2, w - 2, h // 2 - 1, "#6a5cb8").dot(x + w // 2, y + 2, LINE).r(x + w - 1, y + 5, 1, 4, GOLD)
    return c.line([(x + 3, y + h - 7), (x + w - 4, y + 5)], "#d8ecff")


def phones():
    for name, make in (("qelvo-3", qelvo_3), ("pomelo-x", pomelo_x), ("qelvo-4-pro", qelvo_4_pro)):
        parts, body = make()
        for part, c in parts.items():
            save(c, f"phones/{name}/{part}", 2)
        save(small_phone(Canvas(12, 21), 0, 0, 12, 21, name, body), f"phones/{name}/icon")

    tablet = Canvas(16, 21).b(0, 0, 16, 21, "#c8909c").r(2, 2, 12, 17, LINE).r(3, 3, 10, 15, "#8cc0e8").line([(4, 13), (11, 5)], "#d8ecff")
    save(tablet, "phones/pomelo-slate/icon")
    laptop = Canvas(20, 16).b(2, 0, 16, 12, "#5c5678").r(4, 2, 12, 8, "#8a7ce0").line([(6, 8), (12, 3)], "#d8ecff").b(0, 11, 20, 5, "#a09cba").r(4, 13, 12, 1, "#4a4668")
    save(laptop, "phones/lumo-book/icon")


# --- Tablets and laptops ---

def big_devices():
    def canvas(w, h):
        return Canvas(w // 2, h // 2)

    def out(name, c):
        save(c, f"devices/{name}", 2)

    body = "#c8909c"
    c = bevel(canvas(140, 204), 0, 0, 70, 102, 5, body)
    out("tablet_frame", frame(canvas(140, 204), 0, 0, 70, 102, 5, body, "#8a7c94", [(5, 26, 39, 63), (47, 7, 19, 38), (30, 94, 10, 6)]))
    slab(c, 3, 3, 64, 96, 3, LINE)
    slab(c, 6, 6, 58, 90, 1, GLASS)
    reflections(c, 6, 6, 58, 90, GLASS)
    c.dot(35, 4, "#6a9cdc")
    out("tablet_closed", c)
    out("tablet_screen", c)
    out("tablet_battery", battery(canvas(78, 126), 0, 0, 39, 63, "#3a344c", "#e07a6c", "fruit"))
    out("tablet_motherboard", board(canvas(38, 76), [(0, 0, 19, 38)], "#3c5c8c", [(4, 5, 11, 10), (4, 21, 6, 8), (12, 21, 4, 8)]))
    c = canvas(20, 12).b(0, 1, 10, 5, "#c0b8cc").r(2, 3, 6, 2, LINE).r(3, 3, 4, 1, GOLD)
    out("tablet_chargingport", c)
    out("tablet_shield", shield(canvas(128, 174), 0, 0, 64, 87, "#a89cb0", "#f0b8a0"))

    metal = "#a09cba"
    c = bevel(canvas(210, 126), 0, 0, 105, 63, 3, "#5c5678").r(4, 4, 97, 52, LINE).r(5, 5, 95, 50, GLASS)
    reflections(c, 5, 5, 95, 50, GLASS)
    c.dot(52, 2, "#6a9cdc").r(49, 58, 7, 1, "#8d8aa6")
    out("laptop_screen", c)

    # Two metal barrels on a dark bar. They hold the screen and the base together.
    c = canvas(210, 10).r(4, 1, 97, 4, LINE).r(4, 2, 97, 1, "#3e3858")
    for x in (14, 73):
        c.r(x, 0, 18, 5, LINE).r(x + 1, 0, 16, 4, "#77719a").r(x + 1, 1, 16, 1, "#b4b0cc").r(x + 5, 0, 1, 4, "#4a4668").r(x + 12, 0, 1, 4, "#4a4668")
    out("laptop_hinge", c)

    def keys(c, x, y, w, h):
        c.r(x, y, w, h, LINE)
        for row, yy in enumerate(range(y + 1, y + h - 3, 5)):
            xx = x + 1 + row % 2
            while xx + 4 <= x + w - 1:
                wide = 22 if row == (h - 4) // 5 and abs(xx - (x + w // 2 - 11)) < 3 else 4
                wide = min(wide, x + w - 1 - xx)
                c.r(xx, yy, wide, 4, "#4a4668").r(xx, yy, wide, 1, "#6d688c")
                xx += wide + 1
        return c

    c = keys(bevel(canvas(210, 138), 0, 0, 105, 69, 3, metal), 8, 8, 88, 33)
    c.r(34, 44, 37, 17, LINE).r(35, 45, 35, 15, shade(color(metal), -0.12)).r(35, 45, 35, 1, shade(color(metal), 0.2)).r(9, 57, 9, 2, "#e07a6c")
    out("laptop_closed", c)
    c = frame(canvas(210, 138), 0, 0, 105, 69, 3, metal, "#6a6484", [(6, 6, 60, 32), (70, 7, 27, 27), (6, 43, 72, 20), (91, 49, 13, 7)])
    c.r(66, 19, 5, 3, LINE).r(66, 20, 5, 1, "#d08a50")         # the heat goes from the board to the fan, and out through the side
    for y in range(8, 34, 2):
        c.r(98, y, 6, 1, "#1e1a32").r(98, y + 1, 6, 1, "#b4b0cc")
    out("laptop_frame", c)
    c = canvas(144, 40).b(0, 0, 72, 20, "#2c2840")
    for i in range(3):
        c.r(3 + i * 22, 5, 21, 12, LINE).r(4 + i * 22, 6, 19, 10, "#3e3858").r(4 + i * 22, 6, 19, 1, "#5c5678")
    c.r(3, 2, 14, 1, "#e07a6c").r(54, 0, 12, 3, GOLD).r(20, 2, 20, 1, "#8d8aa6")
    out("laptop_battery", c)
    out("laptop_motherboard", board(canvas(120, 64), [(0, 0, 60, 32)], "#3f7a54", [(5, 6, 15, 14), (25, 6, 9, 8), (39, 6, 15, 5), (39, 14, 15, 5), (25, 20, 8, 7), (39, 23, 11, 5)]))
    c = canvas(54, 54).b(0, 0, 27, 27, "#5c5678").oval(13.5, 13.5, 11.5, 11.5, LINE).oval(13.5, 13.5, 10.5, 10.5, "#262238")
    for i in range(9):
        a = i * math.tau / 9
        points = [(13 + math.cos(a + k * 0.09) * (3 + k * 1.15), 13 + math.sin(a + k * 0.09) * (3 + k * 1.15)) for k in range(7)]
        c.line(points, "#8d8aa6", 2)
    c.oval(13.5, 13.5, 4, 4, LINE).oval(13.5, 13.5, 3, 3, "#b4b0cc").dot(12, 12, "#f4eef8")
    out("laptop_fan", c)
    c = canvas(26, 14).b(0, 0, 13, 7, "#c0b8cc").r(4, 2, 9, 3, LINE).r(5, 3, 8, 1, GOLD)
    out("laptop_chargingport", c)
    out("laptop_keyboard", keys(canvas(176, 66), 0, 0, 88, 33).r(40, 0, 8, 1, GOLD))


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


def tools():
    for draw in (heat_gun, pry_pick, screwdriver, tweezers, multimeter, glue, brush):
        draw()


if __name__ == "__main__":
    phones()
    big_devices()
    tools()
