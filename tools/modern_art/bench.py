"""Tools and devices for the bench in the evening style.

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
    out("tablet_frame", frame(canvas(140, 204), 0, 0, 70, 102, 5, body, "#8a7c94", [(5, 26, 39, 63), (47, 7, 19, 38), (28, 93, 14, 7)]))
    slab(c, 3, 3, 64, 96, 3, LINE)
    slab(c, 6, 6, 58, 90, 1, GLASS)
    reflections(c, 6, 6, 58, 90, GLASS)
    c.dot(35, 4, "#6a9cdc")
    out("tablet_closed", c)
    out("tablet_screen", c)
    out("tablet_battery", battery(canvas(78, 126), 0, 0, 39, 63, "#3a344c", "#e07a6c", "fruit"))
    out("tablet_motherboard", board(canvas(38, 76), [(0, 0, 19, 38)], "#3c5c8c", [(4, 5, 11, 10), (4, 21, 6, 8), (12, 21, 4, 8)]))
    c = canvas(28, 14).b(0, 1, 14, 6, "#c0b8cc").r(3, 3, 8, 2, LINE).r(4, 4, 6, 1, GOLD)
    out("tablet_chargingport", c)
    out("tablet_shield", shield(canvas(128, 174), 0, 0, 64, 87, "#a89cb0", "#f0b8a0"))

    metal = "#a09cba"
    c = bevel(canvas(210, 92), 0, 0, 105, 46, 3, "#5c5678").r(3, 3, 99, 39, LINE).r(4, 4, 97, 37, GLASS)
    reflections(c, 4, 4, 97, 37, GLASS)
    c.dot(52, 2, "#6a9cdc")
    out("laptop_screen", c)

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

    c = keys(bevel(canvas(210, 114), 0, 0, 105, 57, 3, metal), 5, 4, 77, 29)
    c.r(34, 37, 34, 16, LINE).r(35, 38, 32, 14, shade(color(metal), -0.12)).r(35, 38, 32, 1, shade(color(metal), 0.2)).r(4, 51, 9, 2, "#e07a6c")
    out("laptop_closed", c)
    out("laptop_frame", frame(canvas(210, 114), 0, 0, 105, 57, 3, metal, "#6a6484", [(6, 5, 56, 27), (67, 5, 27, 27), (6, 35, 65, 18), (86, 38, 15, 8)]))
    c = canvas(130, 36).b(0, 0, 65, 18, "#2c2840")
    for i in range(3):
        c.r(3 + i * 20, 5, 18, 10, LINE).r(4 + i * 20, 6, 16, 8, "#3e3858").r(4 + i * 20, 6, 16, 1, "#5c5678")
    c.r(3, 2, 14, 1, "#e07a6c").r(47, 0, 12, 3, GOLD).r(20, 2, 20, 1, "#8d8aa6")
    out("laptop_battery", c)
    out("laptop_motherboard", board(canvas(112, 54), [(0, 0, 56, 27)], "#3f7a54", [(5, 5, 14, 13), (24, 5, 9, 7), (37, 5, 14, 5), (37, 13, 14, 5), (24, 17, 7, 6)]))
    c = canvas(54, 54).b(0, 0, 27, 27, "#5c5678").oval(13.5, 13.5, 11.5, 11.5, LINE).oval(13.5, 13.5, 10.5, 10.5, "#262238")
    for i in range(9):
        a = i * math.tau / 9
        points = [(13 + math.cos(a + k * 0.09) * (3 + k * 1.15), 13 + math.sin(a + k * 0.09) * (3 + k * 1.15)) for k in range(7)]
        c.line(points, "#8d8aa6", 2)
    c.oval(13.5, 13.5, 4, 4, LINE).oval(13.5, 13.5, 3, 3, "#b4b0cc").dot(12, 12, "#f4eef8")
    out("laptop_fan", c)
    c = canvas(30, 16).b(0, 1, 15, 7, "#c0b8cc").r(3, 3, 9, 3, LINE).r(4, 4, 7, 1, GOLD)
    out("laptop_chargingport", c)
    out("laptop_keyboard", keys(canvas(150, 58), 0, 0, 75, 29).r(34, 0, 8, 1, GOLD))


# --- Tools. The same sizes as the old ones, because the desk is laid out for them. ---

RED, DARK = "#c0505c", "#3a3556"


def rod(c, x, y, h, widths, fill):
    """Something round and upright. widths is the thickness from top to bottom, the light comes from the left."""
    fill = color(fill)
    for i in range(h):
        w = widths[min(len(widths) - 1, i * len(widths) // h)]
        a = x - w // 2
        c.r(a - 1, y + i, w + 2, 1, LINE)
        for k in range(w):
            t = k / max(1, w - 1)
            c.dot(a + k, y + i, shade(fill, 0.34 if 0.12 < t < 0.38 else 0.05 if t <= 0.62 else -0.22 if t < 0.85 else -0.38))
    return c


def cap(c):
    """Closes the outline at the top and bottom."""
    c.outline(LINE)
    return c


def tools():
    c = Canvas(24, 110)
    rod(c, 11, 3, 6, (1, 2, 3), "#b8b4d0"), rod(c, 11, 9, 32, (3,), "#b8b4d0"), rod(c, 11, 41, 5, (6, 8), "#d8a850")
    rod(c, 11, 46, 10, (10, 11), RED), rod(c, 11, 56, 36, (11, 10, 10, 11), DARK), rod(c, 11, 92, 13, (12, 13, 13, 11), RED)
    for y in range(60, 90, 4):
        c.r(7, y, 9, 1, shade(color(DARK), -0.35))
    c.r(5, 97, 2, 4, shade(color(RED), 0.6))
    save(cap(c), "tools/screwdriver")

    c = Canvas(16, 110)
    rod(c, 8, 4, 5, (11, 11, 10), "#5a5480"), rod(c, 8, 9, 20, (8, 7, 6), "#5a5480"), rod(c, 8, 29, 60, (7,), "#4a4470"), rod(c, 8, 89, 16, (7, 6, 5, 3), "#5a5480")
    for y in range(48, 70, 3):
        c.r(5, y, 6, 1, "#2a2644")
    c.r(5, 40, 6, 3, "#8f7ad0")
    save(cap(c), "tools/spudger")

    c = Canvas(24, 110)
    for side in (-1, 1):
        points = [(12 + side * 2, 10), (12 + side * 7, 44), (12 + side * 7, 60), (12 + side * 1.5, 103)]
        c.line(points, LINE, 5)
    for side in (-1, 1):
        points = [(12 + side * 2, 10), (12 + side * 7, 44), (12 + side * 7, 60), (12 + side * 1.5, 103)]
        c.line(points, "#a8a4c4" if side < 0 else "#837ea4", 3).line([(x - 1, y) for x, y in points], "#dcd8f0" if side < 0 else "#a8a4c4", 1)
        for y in range(40, 64, 3):
            c.r(12 + side * 7 - 1, y, 3, 1, "#56526e")
    c.b(8, 2, 9, 12, "#8f7ad0")
    save(cap(c), "tools/tweezers")

    c = Canvas(32, 40)                                          # a pick, like the ones guitar players lose
    for i in range(22):
        half = 11 - max(0, 3 - i) * 1.5 - max(0, i - 6) * 0.62
        c.r(round(16 - half), 9 + i, round(half * 2), 1, shade(color("#58a8a4"), 0.3 if i < 2 else -0.012 * i))
    c.line([(9, 13), (12, 21)], "#c0f0e4", 2).oval(17, 17, 3.5, 3.5, "#3c7c84")
    save(cap(c), "tools/pry_pick")

    c = Canvas(36, 70)
    rod(c, 18, 2, 8, (2, 3), "#d8d4ec"), rod(c, 18, 10, 6, (7, 11), "#d8d4ec")
    for i in range(38):
        w = 20 + i * 8 // 37
        c.r(18 - w // 2 - 1, 16 + i, w + 2, 1, LINE)
        for k in range(w):
            t = k / w
            c.dot(18 - w // 2 + k, 16 + i, shade(color("#d8a040"), 0.35 if 0.1 < t < 0.25 else 0 if t < 0.75 else -0.24))
    c.b(10, 22, 16, 24, "#2c2840")
    for i, word in enumerate(("GL", "UE")):
        c.text(13, 26 + i * 9, word, "#f4e8d0")
    c.r(4, 49, 28, 5, RED).r(4, 49, 28, 1, shade(color(RED), 0.3)).b(2, 55, 32, 9, "#a8a4c4")
    for x in range(5, 32, 3):
        c.r(x, 58, 1, 5, "#6d688c")
    save(cap(c), "tools/glue")

    def lying(w, h, parts):
        """Drawn upright and laid down, with the light still from above."""
        tall = Canvas(h, w)
        for part in parts:
            rod(tall, h // 2, *part)
        flat = Canvas(w, h)
        for y in range(w):
            for x in range(h):
                flat.px[x][y] = tall.px[y][x]
        return flat

    c = lying(76, 22, [(12, 11, (5, 7, 8), "#a8a4c4"), (23, 11, (9,), "#d8a850"), (34, 38, (8, 9, 9, 8, 7), "#a86848")])
    for i, y in enumerate(range(7, 16)):
        c.r(2 + (i * 5) % 3, y, 11, 1, "#e8dcc4" if i % 2 else "#b8a48c")
    c.r(26, 7, 1, 9, "#8a6430").r(29, 7, 1, 9, "#8a6430").r(66, 10, 2, 2, LINE)
    save(cap(c), "tools/brush")

    c = lying(96, 40, [(10, 6, (9, 10), "#f0a050"), (16, 10, (12, 13), "#c86a48"), (26, 60, (15, 17, 17, 17, 16, 15, 14), DARK), (86, 5, (10, 8), "#5a5480")])
    c.r(8, 17, 3, 6, "#ffe0a0")
    for x in range(30, 40, 3):
        c.r(x, 14, 1, 12, LINE)
    c.b(46, 16, 14, 8, RED).r(49, 18, 6, 1, "#f4c0b0").r(66, 18, 3, 3, "#80e0a0").r(72, 18, 3, 3, "#56526e")
    save(cap(c), "tools/heat_gun")

    c = Canvas(100, 160)
    slab(c, 1, 1, 98, 158, 8, LINE)
    slab(c, 2, 2, 96, 156, 7, "#f0b85c")
    slab(c, 3, 4, 95, 154, 7, "#a86a34")
    slab(c, 3, 3, 93, 153, 7, "#d89040")
    slab(c, 7, 7, 86, 146, 4, LINE)
    slab(c, 8, 8, 84, 144, 3, "#3a3556")
    c.r(9, 9, 82, 1, "#5c5678")
    c.r(9, 11, 82, 36, LINE).r(10, 12, 80, 34, "#a8c49a").r(10, 12, 80, 2, "#7c9878").r(10, 12, 2, 34, "#7c9878").r(12, 44, 78, 2, "#c4dcb0")
    for x, fill in ((14, "#e0a848"), (40, "#6d688c"), (66, "#6d688c")):
        c.b(x, 53, 20, 9, fill)
    c.oval(50, 92, 25, 25, LINE).oval(50, 92, 24, 24, "#4a4470")
    for i in range(12):
        a = i * math.tau / 12
        c.r(round(50 + math.cos(a) * 20) - 1, round(92 + math.sin(a) * 20) - 1, 2, 2, "#f07a6c" if i % 3 == 0 else "#d8d4ec")
    c.oval(50, 92, 15, 15, LINE).oval(50, 92, 14, 14, "#6d688c").oval(49, 90, 11, 10, "#7e789e")
    c.line([(50, 92), (43, 80)], "#f4eef8", 2)
    for x, fill in ((24, RED), (50, "#2a2644"), (76, "#2a2644")):
        c.oval(x, 135, 8, 8, LINE).oval(x, 135, 7, 7, fill).oval(x, 135, 3.5, 3.5, LINE).r(x - 4, 130, 2, 2, shade(color(fill), 0.5))
    save(c, "tools/multimeter")


if __name__ == "__main__":
    phones()
    big_devices()
    tools()
