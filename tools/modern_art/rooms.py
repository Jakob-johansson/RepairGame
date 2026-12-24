"""The rooms, 576x284. Screen position = pixel * 2, plus 80 at the top. People stand at y = 220."""
import random
import sys
from multiprocessing import Pool

from canvas import LINE, OUT, Canvas, color, mix, shade

W, H, FLOOR = 576, 284, 220
WOOD, DARKWOOD, NAVY, NEON = "#96603f", "#5e3d3c", "#34344e", "#8fd8ff"
SHADOW = "#857b9e"


# --- Things that are in more than one room ---

def shell(c, wall, panel, floor, x0=0, x1=W, stripes=False):
    wall, panel = color(wall), color(panel)
    c.r(x0, 0, x1 - x0, FLOOR, wall)
    for _ in range((x1 - x0) // 8):
        x, y = x0 + c.rnd.randrange(x1 - x0 - 16), 12 + c.rnd.randrange(140)
        c.r(x, y, c.rnd.randrange(4, 16), 1, shade(wall, c.rnd.choice((-0.06, 0.06, 0.04))))
    if stripes:
        for x in range(x0, x1, 14):
            c.r(x, 8, 5, 156, shade(wall, 0.05))
    c.r(x0, 0, x1 - x0, 8, shade(panel, -0.3)).r(x0, 7, x1 - x0, 1, LINE).r(x0, 8, x1 - x0, 3, shade(wall, -0.3))

    top = 168
    c.r(x0, top, x1 - x0, FLOOR - top, panel)
    for x in range(x0, x1, 16):
        c.r(x, top, 1, FLOOR - top, shade(panel, -0.42)).r(x + 1, top, 1, FLOOR - top, shade(panel, 0.1))
        c.r(x + 4 + c.rnd.randrange(8), top + 8 + c.rnd.randrange(20), 1, 14, shade(panel, -0.12))
    c.b(x0 - 2, top - 3, x1 - x0 + 4, 6, shade(panel, 0.1)).b(x0 - 2, FLOOR - 7, x1 - x0 + 4, 8, shade(panel, -0.05))

    floor = color(floor)
    for i, y in enumerate(range(FLOOR, H, 7)):
        # The boards closest to us have their own dice, so the rest of the room stays the same.
        rnd = c.rnd if i < 3 else random.Random(i)
        c.r(x0, y, x1 - x0, 7, shade(floor, -0.06 * min(i, 6))).r(x0, y, x1 - x0, 1, shade(floor, 0.18)).r(x0, y + 6, x1 - x0, 1, shade(floor, -0.42))
        for x in range(x0 + 20 + i * 27 % 74, x1, 74):
            c.r(x, y, 1, 7, shade(floor, -0.42))
        for _ in range((x1 - x0) // 24):
            c.r(x0 + rnd.randrange(x1 - x0 - 20), y + 2 + rnd.randrange(4), rnd.randrange(6, 20), 1, shade(floor, rnd.choice((-0.12, 0.08))))


def pendant(c, x, tone=NAVY, power=0.95, radius=130):
    c.r(x, 0, 1, 18, LINE).b(x - 4, 16, 9, 5, "#565470")
    for i in range(7):
        c.r(x - 7 - i * 2, 20 + i, 15 + i * 4, 1, shade(color(tone), 0.18 if i == 0 else 0))
        c.r(x - 8 - i * 2, 20 + i, 1, 1, LINE).r(x + 8 + i * 2, 20 + i, 1, 1, LINE)
    c.r(x - 20, 27, 41, 1, LINE).r(x - 13, 28, 27, 2, "#ffe2a0", True).r(x - 7, 30, 15, 1, "#fff3cc", True)
    c.light(x, 34, radius, "#ffb56b", power, 1.75)


def frame(c, x, y, w, h, kind=0):
    c.b(x, y, w, h, DARKWOOD).r(x + 2, y + 2, w - 4, h - 4, "#d8c8c0")
    x, y, w, h = x + 3, y + 3, w - 6, h - 6
    if kind == 0:
        c.grad(x, y, w, h, ["#5a4a8a", "#d0788a", "#f0b078"]).r(x, y + h - 4, w, 4, "#3a3558").r(x + 2, y + h - 7, 5, 4, "#3a3558").r(x + w - 8, y + h - 6, 6, 3, "#3a3558")
    elif kind == 1:
        c.r(x, y, w, h, "#2c2c4a").oval(x + w / 2, y + h / 2, w / 3, h / 3, "#d07a5a").oval(x + w / 2, y + h / 2, w / 5, h / 5, "#f0c078")
    elif kind == 2:
        c.r(x, y, w, h, "#3d5a68").b(x + w // 2 - 3, y + 2, 7, h - 4, "#d8dce8").r(x + w // 2 - 2, y + 4, 5, h - 9, "#4a78c0")
    else:
        c.r(x, y, w, h, "#e6dccf")
        for i in range(2, h - 2, 3):
            c.r(x + 2, y + i, w - 4 - i % 4, 1, "#8a7f90")


def wall_shelf(c, x, y, w, items):
    """items: letters. p plant, b books, c box, m mug, h phone, r radio."""
    for i in (x + 4, x + w - 6):
        c.r(i, y + 3, 2, 5, LINE)
    c.b(x, y, w, 5, WOOD)
    at = x + 3
    for item in items:
        if item == "p":
            c.leaves(at + 5, y - 10, 6, 5, amount=1.2).b(at + 1, y - 7, 9, 8, "#a86a50")
            for i in range(3):
                c.r(at - 1 + i, y - 4 + i * 3, 2, 4, "#476a47")
            at += 14
        elif item == "b":
            for tone, h in (("#7a3c4a", 12), ("#3b5f8a", 10), ("#a98a4a", 13), ("#4a6a55", 11)):
                c.b(at, y - h + 1, 4, h, tone)
                at += 3
            at += 5
        elif item == "c":
            c.b(at, y - 9, 13, 10, "#a87850").r(at + 5, y - 8, 3, 8, "#c89868")
            at += 16
        elif item == "m":
            c.b(at, y - 6, 7, 7, "#d8c8c0").r(at + 7, y - 4, 1, 3, "#d8c8c0")
            at += 11
        elif item == "h":
            c.b(at, y - 12, 8, 13, "#2a2a3c").r(at + 2, y - 10, 4, 8, "#6aa0e0", True)
            at += 11
        elif item == "r":
            c.b(at, y - 10, 17, 11, "#8a4a50").r(at + 3, y - 7, 5, 5, "#3a2a3a").r(at + 10, y - 7, 4, 1, "#f0d090").r(at + 10, y - 4, 4, 1, "#d8c8c0")
            at += 20


def door(c, x, y, w, h, tone, glass=True):
    c.b(x - 5, y - 5, w + 10, h + 5, DARKWOOD).b(x, y, w, h, tone)
    if glass:
        c.b(x + 5, y + 6, w - 10, h * 2 // 5, shade(color(tone), -0.2))
        c.grad(x + 7, y + 8, w - 14, h * 2 // 5 - 4, ["#7f9ad0", "#c8a8c0"]).line([(x + 10, y + h // 3), (x + w - 12, y + 10)], "#d8dcf0")
    else:
        c.b(x + 6, y + 7, w - 12, h * 2 // 5, shade(color(tone), -0.12))
    c.b(x + 6, y + h * 3 // 5, w - 12, h // 3, shade(color(tone), -0.12)).b(x + w - 7, y + h // 2, 4, 8, "#c8a050")


def monitor(c, x, y, w=28, h=20, lines=True):
    c.r(x + w // 2 - 2, y + h, 4, 4, LINE).b(x + w // 2 - 7, y + h + 3, 14, 3, "#3a3a50")
    c.b(x, y, w, h, "#2a2a3c").r(x + 2, y + 2, w - 4, h - 5, "#2f5a88", True).r(x + 2, y + 2, w - 4, 2, "#5a9ad0", True)
    if lines:
        for i, k in enumerate((10, 15, 7)):
            c.r(x + 5, y + 6 + i * 3, k, 1, "#a8dcf8", True)
    c.light(x + w // 2, y + h // 2, 30, "#5a90d8", 0.5)


def carton(c, x, y, w, h):
    c.b(x, y, w, h, "#a87850").r(x + w // 2 - 2, y + 1, 4, h - 2, "#c89868").r(x + 3, y + h - 6, 5, 3, "#d8c8c0")


def rug(c, x, w, tone="#6a4a78"):
    c.r(x, FLOOR + 2, w, 9, tone).r(x + 3, FLOOR + 4, w - 6, 1, "#c08a90").r(x + 3, FLOOR + 8, w - 6, 1, "#c08a90")
    for i in range(0, 9, 2):
        c.r(x - 2, FLOOR + 2 + i, 2, 1, "#c08a90").r(x + w, FLOOR + 2 + i, 2, 1, "#c08a90")


def neon(c, x, y, words, tone, size=2, box=True):
    """Glowing letters with a soft halo."""
    width = sum(len((__import__("canvas").FONT.get(ch) or ["...."])[0]) + 1 for ch in words) * size
    if box:
        c.b(x - 6, y - 6, width + 11, 7 * size + 12, "#2a2a42")
    dim = mix(tone, "#2a2a42", 0.6)
    for dx, dy in ((-1, 0), (1, 0), (0, -1), (0, 1)):
        c.text(x + dx, y + dy, words, dim, size, True)
    c.text(x, y, words, tone, size, True)
    c.light(x + width // 2, y + 6, width * 0.75, tone, 0.6)
    return width


def finish(c, name, ambient, steps=8):
    c.shine(ambient, steps)
    c.save(OUT / "rooms" / f"{name}.png")


# --- Rooms ---

def window(night):
    """The view. Placed on top of the room by the game, so it can change when the day is over."""
    c = Canvas(120, 90, 5)
    x, y, w, h = 12, 12, 90, 64
    c.b(x - 6, y - 6, w + 12, h + 12, DARKWOOD)
    if night:
        c.grad(x, y, w, h, ["#282a58", "#54407c", "#a85c84", "#e89070"])
        for sx, sy in ((8, 6), (22, 13), (37, 5), (55, 16), (70, 9), (80, 20)):
            c.dot(x + sx, y + sy, "#f0e8f8")
        c.oval(x + 72, y + 14, 6, 6, "#f8ecc8").oval(x + 70, y + 12, 4, 4, "#54407c")
    else:
        c.grad(x, y, w, h, ["#6a96dc", "#94bcec", "#c8dcf0"])
        for sx, sy, k in ((10, 12, 20), (50, 22, 26)):
            c.oval(x + sx + k / 2, y + sy, k / 2, 4, "#eef2fa").oval(x + sx + k / 2 - 3, y + sy - 3, k / 4, 4, "#ffffff")
    houses = ("#4a3a62", "#5c4570") if night else ("#8a7a98", "#a08a9c")
    for i, (sx, k, tall) in enumerate(((0, 20, 26), (18, 16, 18), (33, 22, 31), (54, 18, 21), (71, 20, 28))):
        c.r(x + sx, y + h - tall, min(k, w - sx), tall, houses[i % 2]).r(x + sx, y + h - tall, min(k, w - sx), 2, shade(color(houses[i % 2]), -0.25))
        for wx in range(sx + 3, sx + k - 4, 6):
            for wy in range(5, tall - 3, 8):
                lit = night and (wx + wy) % 3
                c.r(x + wx, y + h - tall + wy, 3, 4, "#ffd080" if lit else shade(color(houses[i % 2]), -0.3))
    c.leaves(x + 8, y + h - 3, 12, 7).leaves(x + 80, y + h - 2, 13, 7)
    for bx, by, bw, bh in ((x + w // 2 - 2, y, 4, h), (x, y + h // 2 - 2, w, 4)):
        c.r(bx - 1, by, bw + 2, bh, LINE) if bw < bh else c.r(bx, by - 1, bw, bh + 2, LINE)
        c.r(bx, by, bw, bh, WOOD)
    c.b(x - 10, y + h + 3, w + 20, 7, WOOD)
    c.save(OUT / "rooms" / f"window_{'night' if night else 'day'}.png")


def shop(stage):
    c = Canvas(W, H, 11 + stage)
    wall, panel, floor = [("#a08a86", "#66484a", "#8a5c48"), ("#c4a89c", "#7a5248", "#9c6a4c"),
                          ("#a89cb4", "#5e4358", "#96603f"), ("#7c80a8", "#46405f", "#a06c4a")][stage]
    shell(c, wall, panel, floor)
    if stage == 0:
        for x, y, w, h in ((4, 36, 44, 30), (538, 44, 38, 30), (198, 128, 34, 20)):
            c.bricks(x, y, w, h, "#94564c")
            c.r(x - 1, y - 1, w + 2, 1, shade(color(wall), -0.3)).r(x - 1, y - 1, 1, h + 2, shade(color(wall), -0.3))
        c.line([(262, 12), (268, 26), (264, 38), (270, 52)], shade(color(wall), -0.35))
        c.line([(420, 14), (416, 30), (422, 44)], shade(color(wall), -0.35))
    if stage >= 2:                                                   # a dark wall behind the counter
        c.r(204, 11, 148, 154, NAVY)
        for y in range(24, 164, 13):
            c.r(204, y, 148, 1, shade(color(NAVY), -0.25))
        c.r(203, 11, 1, 154, LINE).r(352, 11, 1, 154, LINE)

    door(c, 28, 128, 38, 92, "#3c5488")
    c.b(8, 120, 13, 18, "#3a2a3a").r(10, 123, 9, 1, "#f0d090").r(10, 127, 7, 1, "#d8c8c0").r(10, 131, 8, 1, "#d8c8c0")
    c.b(12, 190, 14, 30, "#5a5a78").line([(16, 192), (14, 172)], LINE, 3).line([(20, 192), (23, 170)], "#8a4a58", 2)
    c.r(24, FLOOR + 1, 46, 4, "#5a4458").r(24, FLOOR + 1, 46, 1, "#8a6a78")

    # The sign on the wall: a tired old board first, neon after the renovation.
    if stage == 0:
        c.wood(216, 44, 124, 30, "#7a5444").text(248, 55, "PHONE REPAIRS", "#e0c8a0", 1).r(222, 48, 3, 3, "#c8a050").r(331, 48, 3, 3, "#c8a050")
        c.line([(226, 0), (224, 44)], LINE).line([(328, 0), (332, 44)], LINE)
    else:
        c.b(214, 44, 126, 30, "#2a2a42").b(220, 47, 14, 24, "#2a2a42", NEON).r(224, 50, 6, 15, "#4a90d8", True).r(226, 67, 2, 1, NEON, True)
        neon(c, 239, 53, "Repair", "#eef6ff", 2, False)
        neon(c, 239 + 54, 53, "Tech", NEON, 2, False)
        c.light(276, 58, 90, "#6ab0f0", 0.6)

    wall_shelf(c, 212, 104, 60, "phb")
    wall_shelf(c, 288, 104, 56, "hcp" if stage else "cb")
    if stage >= 1:
        wall_shelf(c, 212, 136, 60, "chh")
        wall_shelf(c, 288, 136, 56, "mbh")
    frame(c, 360, 30, 24, 32, 2)
    frame(c, 392, 34, 20, 26, 1)

    # Shelf with parts.
    c.b(374, 106, 44, 114, DARKWOOD)
    for i, y in enumerate(range(112, 212, 21)):
        c.r(377, y, 38, 17, "#2e2436").r(377, y + 17, 38, 1, shade(color(WOOD), 0.1)).r(377, y + 18, 38, 2, WOOD)
        for k in range(3):
            tone = ("#3b5f8a", "#a87850", "#7a3c4a", "#5a6a78", "#a98a4a")[(i * 2 + k) % 5]
            h = 9 + (i + k * 3) % 5
            c.b(379 + k * 12, y + 17 - h, 11, h, tone).r(382 + k * 12, y + 21 - h, 5, 2, "#e0d4d0")
    carton(c, 378, 92, 20, 15), carton(c, 400, 96, 15, 11)

    # Computer desk.
    c.b(418, 190, 36, 30, DARKWOOD).b(422, 196, 28, 9, shade(color(DARKWOOD), 0.12)).b(422, 207, 28, 9, shade(color(DARKWOOD), 0.12))
    c.r(434, 200, 4, 1, "#c8a050").r(434, 211, 4, 1, "#c8a050").b(415, 186, 42, 6, WOOD)
    monitor(c, 421, 160)

    # The bench, with tools on a pegboard.
    c.b(452, 92, 62, 52, "#b08a6c")
    for y in range(97, 142, 5):
        for x in range(456, 512, 5):
            c.dot(x, y, "#7a5a50")
    for i, tone in enumerate(("#a83c40", "#d0a04c", "#3b6ea8", "#4a8060", "#a83c40")):
        c.r(458 + i * 7, 98, 1, 12, "#c8c8d8").b(456 + i * 7, 109, 5, 14, tone)
    c.b(494, 98, 16, 20, "#2a2a3c").r(497, 101, 10, 6, "#9ab890", True).oval(502, 112, 3, 3, "#d0a04c")
    c.line([(458, 130), (470, 128), (470, 134), (458, 132)], "#b0b0c4").line([(478, 128), (490, 136)], "#b0b0c4", 2).b(496, 126, 12, 12, "#7a3c4a")
    c.b(460, 184, 46, 36, DARKWOOD).b(464, 192, 17, 24, shade(color(DARKWOOD), 0.12)).b(485, 192, 17, 24, shade(color(DARKWOOD), 0.12))
    c.b(455, 178, 56, 7, WOOD).b(462, 174, 32, 5, "#3b6ea8").b(472, 168, 7, 8, "#2a2a3c")
    c.r(503, 156, 2, 22, LINE).r(492, 155, 12, 2, LINE).b(485, 154, 13, 7, "#a83c40").r(487, 161, 9, 1, "#fff0c0", True)
    c.light(491, 168, 40, "#ffd090", 0.8)

    # Doorway to the storage room.
    c.b(513, 122, 48, 98, DARKWOOD).r(518, 127, 38, 93, "#1e1828")
    carton(c, 524, 182, 24, 18), carton(c, 520, 200, 34, 20)
    c.r(518, 127, 38, 40, "#1e1828").b(520, 109, 39, 11, "#2a2a42").text(523, 111, "STORAGE", "#c8d8f0")

    c.plant(82, FLOOR, 26, "#7a5a86")
    if stage < 2:
        c.plant(200, FLOOR, 24)
        c.b(112, 196, 28, 5, "#7a4a58").r(114, 201, 2, 19, LINE).r(136, 201, 2, 19, LINE).b(112, 176, 28, 14, "#8a5868")
        c.b(146, 196, 28, 5, "#7a4a58").r(148, 201, 2, 19, LINE).r(170, 201, 2, 19, LINE).b(146, 176, 28, 14, "#8a5868")
    else:
        c.b(199, 196, 52, 24, DARKWOOD).b(201, 163, 48, 34, "#8aa8d0").r(204, 166, 42, 28, "#a8c8e8").r(207, 169, 1, 18, "#e8f0fa").r(203, 193, 44, 3, WOOD)
        c.light(225, 178, 34, "#a8d0ff", 0.5)
        for x in (100, 144):                                         # a sofa for those who wait
            c.b(x, 178, 44, 24, "#4a4a78")
        c.b(94, 196, 100, 16, "#5a5a90").b(92, 186, 10, 26, "#5a5a90").b(186, 186, 10, 26, "#5a5a90").r(98, 212, 4, 8, LINE).r(186, 212, 4, 8, LINE)
        c.b(112, 184, 14, 12, "#c8788a").b(162, 184, 14, 12, "#8fb8d8")
    if stage >= 3:
        c.r(0, 9, W, 2, "#8a78e0", True)
        for x in range(30, W, 90):
            c.light(x, 14, 70, "#7a68e0", 0.45)
        c.r(70, FLOOR + 2, 186, 9, "#5a3c78").r(70, FLOOR + 3, 186, 1, "#c8a050").r(70, FLOOR + 9, 186, 1, "#c8a050")
        c.plant(192, 163, 14, "#7a5a86") if False else None
        frame(c, 60 - 48, 60, 30, 38, 0)

    for x in (150, 305, 482):
        pendant(c, x)
    c.light(145, 90, 90, "#a8b8f0", 0.35)
    finish(c, f"shop_{stage}", SHADOW if stage else "#7b7492")


def counter(stage):
    """Stands in front of the player's side of the room, so it's a picture of its own."""
    c = Canvas(112, 62, 3)
    front = "#6e4840" if stage == 0 else "#7a5044" if stage == 1 else "#4a4468"
    c.b(8, 26, 94, 36, front)
    for x in range(12, 100, 15):
        c.b(x, 31, 13, 27, shade(color(front), 0.07))
    c.b(2, 18, 106, 9, WOOD if stage < 3 else "#b8784c").r(4, 20, 98, 1, "#d09868")
    c.b(74, 2, 26, 17, "#3a3a54").r(77, 5, 18, 6, "#5a9ad0", True).r(77, 13, 3, 2, "#d8c8c0").r(82, 13, 3, 2, "#d8c8c0").r(87, 13, 3, 2, "#a83c40")
    c.b(48, 6, 9, 13, "#d8dce8").r(50, 8, 5, 8, "#4a90d8", True).r(46, 17, 13, 2, LINE)
    c.b(61, 8, 8, 11, "#2a2a3c").r(63, 10, 4, 6, "#8fd8ff", True)
    c.oval(18, 16, 5, 4, "#c8a050").r(12, 17, 13, 2, LINE).dot(18, 11, LINE).r(15, 13, 3, 1, "#ffe8b0")
    c.r(28, 16, 14, 2, "#e8dcd8").r(29, 15, 14, 1, "#ffffff")
    c.b(16, 35, 9, 10, "#e8c870").b(80, 36, 9, 9, "#d08a98")
    c.light(52, 0, 90, "#ffb56b", 0.7)
    c.shine("#9c92b0")
    c.save(OUT / "rooms" / f"counter_{stage}.png")


def apartment():
    c = Canvas(W, H, 21)
    shell(c, "#9a8898", "#5e4358", "#8a5c48", stripes=True)
    door(c, 53, 130, 40, 90, "#7a5248", glass=False)
    wall_shelf(c, 14, 84, 60, "bpc")
    wall_shelf(c, 120, 60, 66, "prb")
    wall_shelf(c, 128, 96, 52, "cmp")
    frame(c, 200, 40, 26, 34, 1), frame(c, 206, 84, 32, 24, 0)
    frame(c, 392, 36, 28, 38, 2), frame(c, 428, 44, 34, 26, 0), frame(c, 474, 34, 26, 34, 3)
    wall_shelf(c, 508, 84, 56, "bph")

    # The armchair, for evenings with a game console.
    c.b(106, 166, 46, 46, "#3c4a86").b(110, 170, 38, 24, "#4a5a9c").b(100, 184, 12, 30, "#4a5a9c").b(146, 184, 12, 30, "#4a5a9c")
    c.b(110, 192, 38, 12, "#5a6cb0").r(104, 214, 4, 6, LINE).r(150, 214, 4, 6, LINE).b(126, 182, 14, 12, "#c8788a")

    # Dad's notebook on the little shelf.
    c.b(184, 180, 58, 40, DARKWOOD)
    for y in (185, 202):
        c.r(187, y, 52, 14, "#2e2436")
    for i, (tone, h) in enumerate((("#7a3c4a", 12), ("#3b5f8a", 11), ("#a98a4a", 13), ("#4a6a55", 11), ("#6a4a78", 12), ("#a87850", 10))):
        c.b(189 + i * 5, 199 - h, 5, h, tone)
    carton(c, 222, 206, 15, 10)
    c.b(190, 204, 26, 12, "#4a4468").b(202, 173, 22, 8, "#b8904c").r(206, 175, 14, 2, "#f0e0c0")
    c.b(228, 164, 9, 16, "#a86a50").leaves(232, 160, 8, 6)

    c.b(298, 192, 50, 28, DARKWOOD).b(302, 197, 18, 20, shade(color(DARKWOOD), 0.12)).b(326, 197, 18, 20, shade(color(DARKWOOD), 0.12))
    c.r(316, 206, 2, 4, "#c8a050").r(328, 206, 2, 4, "#c8a050").b(293, 186, 60, 7, WOOD)
    monitor(c, 306, 159)
    c.b(340, 179, 7, 8, "#d8c8c0").r(296, 184, 12, 2, "#d8dce8")

    # The bed.
    c.b(506, 156, 10, 64, DARKWOOD).b(410, 178, 9, 42, DARKWOOD).b(416, 200, 94, 14, WOOD)
    c.b(416, 184, 94, 18, "#d8c8d0").b(416, 182, 66, 22, "#3f5a9c").r(420, 186, 58, 2, "#5a78bc")
    for i in range(4):
        c.r(424 + i * 15, 192, 7, 2, "#2f4680").r(430 + i * 15, 197, 7, 1, "#5a78bc")
    c.b(480, 176, 26, 12, "#eee4ea").r(484, 179, 16, 1, "#ffffff")
    c.b(524, 192, 26, 28, DARKWOOD).b(527, 198, 20, 9, shade(color(DARKWOOD), 0.12)).b(527, 208, 20, 9, shade(color(DARKWOOD), 0.12))
    c.r(536, 178, 2, 14, LINE).b(529, 168, 17, 12, "#e0a868").r(531, 178, 13, 2, "#fff0c0", True).light(537, 180, 80, "#ffb060", 0.9)
    rug(c, 336, 72), rug(c, 100, 62, "#3f4a78")
    c.plant(270, FLOOR, 26, "#7a5a86"), c.plant(376, FLOOR, 18)
    pendant(c, 215), pendant(c, 445)
    c.light(300, 90, 110, "#a8b8f0", 0.45)
    finish(c, "apartment", "#7b7298")


def storage():
    c = Canvas(W, H, 31)
    shell(c, "#7a7488", "#4c3c4e", "#6e4c48")
    c.bricks(100, 24, 66, 44, "#7c4a4c"), c.bricks(430, 46, 48, 40, "#7c4a4c")
    door(c, 53, 130, 40, 90, "#7a5248", glass=False)
    c.b(56, 108, 34, 11, "#2a2a42").text(65, 110, "SHOP", "#c8d8f0")
    for n, x in enumerate((145, 210, 275)):
        for px in (x, x + 46):
            c.b(px, 88, 5, 132, "#5a5a78")
        for i, y in enumerate((116, 148, 180, 212)):
            c.b(x - 1, y, 53, 6, "#7a7a98")
            carton(c, x + 6, y - 17, 19, 17)
            tone = ("#3b5f8a", "#7a3c4a", "#4a6a55", "#a98a4a")[(i + n) % 4]
            c.b(x + 27, y - 13, 17, 13, tone).r(x + 30, y - 9, 8, 3, "#e0d4d0")
    c.r(336, 210, 88, 5, "#8a6a50").r(336, 210, 88, 1, "#b08a68")
    for x in (340, 376, 412):
        c.r(x, 215, 8, 5, "#5a4440")
    for i in range(8):                                               # stairs up
        x, y = 466 + i * 16, 204 - i * 16
        c.r(x, y, W - x, 16, "#6a4a4c").r(x, y, 1, 16, LINE).b(x - 3, y - 1, 21, 5, WOOD)
    c.line([(466, 166), (576, 56)], LINE, 5).line([(466, 166), (576, 56)], WOOD, 3)
    for i in range(7):
        c.r(470 + i * 16, 162 - i * 16, 2, 40, LINE)
    c.b(354, 60, 60, 44, "#b08a6c")
    for i, tone in enumerate(("#a83c40", "#d0a04c", "#3b6ea8", "#4a8060")):
        c.r(364 + i * 12, 66, 2, 14, "#c8c8d8").b(362 + i * 12, 79, 6, 17, tone)
    pendant(c, 240, "#5a4a5e"), pendant(c, 380, "#5a4a5e")
    c.light(560, 40, 90, "#ffb56b", 0.7)
    finish(c, "storage", "#6e678c")


def sune():
    c = Canvas(W, H, 41)
    x0, x1 = 130, 450
    shell(c, "#5c6a78", "#46384e", "#6e4c48", x0, x1)
    door(c, 145, 130, 40, 90, "#3f6058")
    c.r(208, 58, 164, 4, LINE).r(208, 58, 164, 1, "#7a7a98")
    for i, x in enumerate(range(218, 366, 21)):
        c.r(x, 62, 2, 9, "#a8a8bc").b(x - 4, 70, 11, 30, "#30303f").b(x - 3, 98, 9, 14, "#30303f").b(x - 2, 110, 7, 9, "#30303f")
        c.r(x + 1, 73, 1, 40, "#56566e").r(x, 119, 2, 5, "#a8a8bc")
    c.bricks(388, 48, 44, 40, "#7c4a4c")
    neon(c, 214, 26, "UMBRELLAS", "#f08aa8", 1)
    wall_shelf(c, 392, 122, 50, "rh")
    for x, y, w, h in ((414, 190, 32, 30), (418, 166, 25, 25)):
        carton(c, x, y, w, h)
    c.b(424, 154, 8, 13, "#2a2a3c").r(426, 156, 4, 8, "#6aa0e0", True)
    c.b(194, 196, 16, 24, "#5a5a78")
    for i in range(4):
        c.line([(197 + i * 3, 196), (194 + i * 5, 172)], "#30303f", 2)
    pendant(c, 360, "#4a5a52"), pendant(c, 190, "#4a5a52", 0.6)
    finish(c, "sune", "#6c6a90")

    f = Canvas(72, 60, 3)                                            # the counter, in front of Sune
    f.b(5, 20, 60, 40, DARKWOOD).b(11, 27, 48, 28, shade(color(DARKWOOD), 0.12)).b(1, 14, 68, 8, WOOD).r(4, 16, 60, 1, "#c08a60")
    f.b(12, 1, 17, 14, "#3a3a54").r(15, 4, 10, 4, "#5a9ad0", True).b(44, 6, 7, 9, "#d8c8c0")
    f.light(30, 0, 70, "#ffb56b", 0.8).shine("#7a7294")
    f.save(OUT / "rooms" / "sune_counter.png")


def cafe(evening):
    c = Canvas(W, H, 51)
    shell(c, "#c09a8c", "#5e4a58", "#9c6a4c")
    door(c, 53, 130, 40, 90, "#a8504a")
    c.b(106, 40, 92, 72, DARKWOOD).grad(110, 44, 84, 64, ["#54407c", "#b0648a", "#f0a070"] if evening else ["#6a98dc", "#a8ccec", "#d8e4f4"])
    roof, light = ("#3a3558", "#ffd080") if evening else ("#8a84a8", "#6a6488")
    c.r(110, 90, 84, 18, roof)
    for x in range(112, 190, 9):
        c.r(x, 84 + x % 7, 7, 24, roof).r(x + 2, 92 + x % 5, 2, 3, light)
    c.r(151, 44, 2, 64, WOOD).b(102, 110, 100, 6, WOOD)
    for i in range(10):
        c.r(106 + i * 9, 36, 9, 10, "#a8504a" if i % 2 == 0 else "#e8d8d0")

    # The counter with cakes, and the big machine behind it.
    neon(c, 306, 30, "FIKA", "#ffb070", 3)
    c.b(404, 22, 96, 66, "#2f3a44").text(416, 29, "COFFEE", "#f0e4d8").text(416, 42, "TEA", "#f0e4d8").text(416, 55, "BUNS", "#f0e4d8").text(416, 68, "THERMOS", "#f0e4d8")
    for y, k in ((29, 25), (42, 15), (55, 20), (68, 40)):
        c.text(466, y, str(k) + " KR", "#f0c878")
    wall_shelf(c, 292, 112, 88, "mmpmcm")
    wall_shelf(c, 392, 112, 92, "bmmrp")
    c.b(420, 136, 56, 34, "#8a4a50").r(424, 140, 48, 4, "#c87878").b(428, 146, 14, 14, "#3a2a3a").b(452, 146, 14, 14, "#3a2a3a")
    c.r(433, 160, 4, 4, "#d8c8c0").r(457, 160, 4, 4, "#d8c8c0").r(446, 142, 3, 2, "#90f0a0", True)

    # Tables by the window.
    for x in (120, 206):
        c.b(x, 184, 44, 6, WOOD).r(x + 20, 190, 4, 27, LINE).r(x + 12, 217, 20, 3, LINE)
        c.b(x + 8, 177, 8, 8, "#e8dcd8").r(x + 10, 174, 1, 2, "#d8c8d0").b(x + 26, 178, 7, 7, "#a86a50").leaves(x + 29, 175, 5, 4)
        for sx in (x - 14, x + 44):
            c.b(sx, 196, 14, 5, "#6a4a78").r(sx + 2, 201, 2, 19, LINE).r(sx + 10, 201, 2, 19, LINE)
    c.plant(268, FLOOR, 28, "#7a5a86"), c.plant(560, FLOOR, 30)
    frame(c, 218, 48, 28, 36, 1), frame(c, 252, 56, 24, 30, 3), frame(c, 514, 40, 30, 40, 0), frame(c, 518, 92, 26, 26, 2)
    c.light(150, 80, 120, "#ff9a78", 0.6).light(490, 90, 130, "#ffb56b", 0.8)
    for x in (240, 384):
        pendant(c, x, "#a8504a")
    finish(c, "cafe_evening" if evening else "cafe_day", "#857696")

    f = Canvas(180, 62, 3)
    f.b(4, 20, 172, 42, "#6a4450")
    for x in range(10, 172, 18):
        f.b(x, 32, 16, 26, "#7a5058")
    f.b(0, 14, 180, 8, WOOD).r(4, 16, 170, 1, "#d09868")
    f.b(14, 0, 62, 16, "#9ab8d8").r(17, 3, 56, 10, "#d0e0ee")
    for i, tone in enumerate(("#c87848", "#e8b0b8", "#c87848", "#8a5040", "#e8d090")):
        f.b(19 + i * 11, 7, 10, 7, tone).r(21 + i * 11, 8, 5, 1, "#fff0e0")
    f.b(100, 4, 8, 11, "#e8dcd8").b(110, 6, 8, 9, "#e8dcd8").b(146, 2, 22, 13, "#3a3a54").r(149, 5, 14, 5, "#5a9ad0", True)
    f.light(50, 0, 80, "#ffc080", 0.9).light(140, 0, 80, "#ffb56b", 0.7).shine("#8a7c98")
    f.save(OUT / "rooms" / "cafe_counter.png")


def bar():
    c = Canvas(W, H, 61)
    shell(c, "#4c3c62", "#38284a", "#5a3c48")
    c.bricks(0, 11, W, 154, "#5a3c5c", 12, 6)
    c.b(-2, 164, W + 4, 6, "#4c3650")
    door(c, 53, 130, 40, 90, "#4a2c50")
    neon(c, 270, 26, "BAR", "#ff6a78", 4)
    # A cocktail glass in neon.
    for i in range(9):
        c.r(362 + i, 30 + i, 19 - i * 2, 1, "#70e0f0" if i in (0, 8) else "#3a6a90", True)
        c.dot(362 + i, 30 + i, "#70e0f0", True), c.dot(380 - i, 30 + i, "#70e0f0", True)
    c.r(371, 39, 1, 13, "#70e0f0", True).r(366, 52, 11, 1, "#70e0f0", True).light(371, 42, 60, "#50b8f0", 0.7)

    c.b(396, 40, 140, 104, "#2a1f3a")
    for i, y in enumerate((66, 92, 118, 140)):
        c.r(398, y, 136, 2, WOOD)
        for k in range(12 if i < 3 else 0):
            tone = ("#d07a4a", "#5a9a70", "#a83c50", "#e0b060", "#4a7ab8", "#9a6ac0")[(k * 5 + i * 2) % 6]
            tall = 13 + (k * 7 + i) % 6
            c.b(402 + k * 11, y - tall + 5, 7, tall - 5, tone).b(404 + k * 11, y - tall, 3, 6, tone).r(403 + k * 11, y - tall + 8, 1, 5, shade(color(tone), 0.5))
    c.light(466, 90, 100, "#ff9a60", 0.7)

    # The quiz board, a dartboard and a stage with a microphone.
    c.b(112, 34, 92, 58, "#2f3a44").text(122, 42, "FRIDAY", "#f0e4d8").text(122, 56, "QUIZ NIGHT", "#ffc070").text(122, 72, "3 RIGHT WINS", "#a8c8d8")
    c.oval(232, 60, 16, 16, LINE).oval(232, 60, 14, 14, "#d8c8b0").oval(232, 60, 10, 10, "#a83c50").oval(232, 60, 6, 6, "#d8c8b0").oval(232, 60, 2.5, 2.5, "#a83c50")
    c.line([(236, 56), (244, 50)], "#e8dcd8", 2)
    for x in (128, 214):
        c.b(x, 180, 46, 6, WOOD).r(x + 21, 186, 4, 31, LINE).r(x + 13, 217, 20, 3, LINE)
        c.b(x + 8, 170, 8, 11, "#e0a040").r(x + 9, 170, 6, 2, "#fff0d8").b(x + 28, 170, 8, 11, "#e0a040").r(x + 29, 170, 6, 2, "#fff0d8")
        c.r(x + 21, 175, 3, 3, "#ffd080", True).b(x + 19, 177, 7, 4, "#a83c50").light(x + 22, 174, 46, "#ff9a50", 0.8)
        for sx in (x - 13, x + 46):
            c.b(sx, 192, 13, 5, "#7a3c5a").r(sx + 5, 197, 3, 23, LINE)
    c.b(546, 150, 24, 70, "#3a2a4a").r(550, 156, 16, 16, "#f0a050", True).r(552, 178, 12, 2, "#70e0f0", True).r(552, 184, 12, 2, "#ff6a78", True).light(558, 164, 50, "#f0a050", 0.6)
    for x in range(110, 400, 24):                                    # fairy lights
        c.dot(x, 14 + (x // 24) % 2 * 2, "#ffd890", True).dot(x + 1, 14 + (x // 24) % 2 * 2, "#ffd890", True)
    pendant(c, 88, "#7a3c5a", 0.8, 110), pendant(c, 556, "#7a3c5a", 0.7, 110)
    c.light(170, 60, 90, "#ffb070", 0.9).light(330, 150, 150, "#ff8a70", 0.7)
    finish(c, "bar", "#8272a6")

    f = Canvas(180, 62, 3)
    f.b(4, 20, 172, 42, "#4a2c44")
    for x in range(10, 172, 27):
        f.b(x, 28, 25, 30, "#5a3850")
    f.b(0, 14, 180, 8, "#a8643c").r(4, 16, 170, 1, "#e0a068")
    for x in (24, 60, 128):
        f.b(x, 3, 9, 12, "#e0a040").r(x + 1, 3, 7, 3, "#fff0d8")
    f.b(90, 5, 12, 10, "#7a4a50").r(92, 3, 8, 3, "#e8c890")
    f.light(60, 0, 80, "#ff9a60", 0.8).light(140, 0, 70, "#ff7a90", 0.6).shine("#7c6c98")
    f.save(OUT / "rooms" / "bar_counter.png")


JOBS = [(shop, i) for i in range(4)] + [(counter, i) for i in range(4)] + [(window, 0), (window, 1), (apartment,), (storage,), (sune,), (cafe, True), (cafe, False), (bar,)]


def run(job):
    job[0](*job[1:])


if __name__ == "__main__":
    wanted = sys.argv[1:]
    with Pool(6) as pool:
        pool.map(run, [j for j in JOBS if not wanted or j[0].__name__ in wanted])
