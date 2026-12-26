"""The lake, seen from the path: one picture for each season, by day and in the evening. People stand at y = 228."""
import math
import random
import sys
from multiprocessing import Pool

from canvas import LINE, OUT, Canvas, color, mix, shade
from town import AUTUMN_TREES, SEASONS, SNOW, Street, fallen

W, H = 576, 284

# The picture is painted as a summer evening. By day these colours are swapped: clouds, houses far away and windows without a light.
DAY = {color(a): color(b) for a, b in {
    "#dca8bc": "#bcd0ec", "#f2c8c8": "#e4edf8", "#ffe8dc": "#fbfcff", "#c4b4dc": "#d8e6f8",
    "#b493b4": "#a4b0d4", "#c8a8c0": "#bcc8e4", "#947ca4": "#8894c0", "#a688b4": "#98a4d0", "#9478a8": "#8894c4",
    "#ffdc90": "#a8c0e0", "#ffd68a": "#90a8d0", "#ffcf80": "#90a8d0", "#ffe49c": "#e4ecf4", "#fff0b0": "#e4ecf4",
    "#ffd880": "#d4dee8", "#fff6d0": "#f4f8fc", "#f4ccc8": "#e4f0fc"}.items()}


def lake(evening, season="spring"):
    c = Street(W, H, evening, 21, season)
    c.swaps = {} if evening else DAY
    winter = season == "winter"
    water = (["#c8b8d8", "#b0b4dc", "#98a8d4", "#8498c8", "#788cc0"] if evening else ["#e8f0f8", "#cfdff0", "#b8cfe6", "#a8c2de", "#98b4d4"]) if winter \
        else ["#a8a0cc", "#7a94cc", "#5380c0", "#3f6cb0", "#355c9c"] if evening else ["#b8d4f0", "#88b4e4", "#5a94d4", "#437cc0", "#386cac"]

    def bush(x, y, rx, ry, dark, mid, light, amount=1.0):
        if season == "spring":
            dark, mid, light = mix(dark, "#2c5438", 0.6), mix(mid, "#5c9448", 0.7), mix(light, "#b4d870", 0.7)
        elif season == "autumn":
            dark, mid, light = AUTUMN_TREES[int(x) % 3]
        elif winter:
            dark, mid, light = SEASONS["winter"][0]
        c.leaves(x, y, rx, ry, dark, mid, light, amount)

    def plants(*tones):
        """Grass and reeds: greener in the spring, dry in the autumn and winter."""
        to, much = {"spring": ("#6ca44c", 0.4), "summer": ("#000000", 0), "autumn": ("#b08c4c", 0.65), "winter": ("#c8c4bc", 0.75)}[season]
        return tuple(mix(t, to, much) for t in tones)

    def roofed(tone):
        return mix(tone, SNOW, 0.8) if winter else tone

    SHORE, RAIL, KERB = 118, 201, 236

    # --- Sky and clouds ---
    c.grad(0, 0, W, SHORE, ["#7f97d4", "#a3a6d8", "#d0b0d0", "#f2bcb4", "#fbd0a8"] if evening else ["#5c8cdc", "#80acea", "#a8cbf2", "#cfe0f6", "#ecebf2"])
    def cloud(x, y, w, h, seed, low="#dca8bc"):
        """Many round tops on a flat bottom, light from the left."""
        rnd = random.Random(seed)
        puffs = []
        for i in range(max(5, w // 7)):
            t = (i + 0.5) / max(5, w // 7)
            height = h * math.sin(math.pi * t) ** 0.7 * rnd.uniform(0.55, 1)
            r = max(2.5, h * rnd.uniform(0.16, 0.26))
            puffs += [(x + w * t, y - height + r, r), (x + w * t + rnd.uniform(-4, 4), y - height * 0.45, r * 1.2)]
            c.r(x + w * t - r, y - height + r, r * 2, height - r, low)
        for px, py, r in puffs: c.oval(px, min(py, y - r * 0.6), r * 1.25, r, low)
        for px, py, r in puffs: c.oval(px - 1, min(py, y - r) - 1, r * 1.05, r * 0.8, "#f2c8c8")
        for px, py, r in puffs[::2]: c.oval(px - 1.5, py - r * 0.35, r * 0.8, r * 0.5, "#ffe8dc")

    for a in ((92, 104, 130, 48, 3), (330, 112, 150, 50, 5), (420, 100, 120, 44, 8), (-10, 84, 90, 34, 2), (480, 80, 110, 34, 12)): cloud(*a)
    for a in ((140, 28, 56, 12, 4), (318, 34, 98, 20, 7), (222, 42, 22, 5, 9), (474, 34, 60, 10, 11)): cloud(*a)
    for x, y, w in ((34, 4, 52), (44, 7, 56), (440, 6, 46), (450, 9, 40), (350, 50, 50)): c.r(x, y, w, 2, "#c4b4dc")

    # --- The town on the other side ---
    def windows(x, y, w, h, dx, dy, tone, lit="#ffdc90", ww=2, wh=3, share=0.35):
        for wy in range(y, y + h - wh + 1, dy):
            for wx in range(x, x + w - ww + 1, dx): c.r(wx, wy, ww, wh, lit if c.rnd.random() < share else tone)
    for x, w, h in ((240, 14, 14), (252, 12, 20), (263, 16, 16), (277, 13, 24), (289, 15, 15), (302, 14, 19), (84, 30, 16), (0, 40, 15), (555, 30, 20)):
        c.r(x, SHORE - h, w, h, "#b493b4").r(x, SHORE - h, w, 1, "#c8a8c0"); windows(x + 2, SHORE - h + 3, w - 3, h - 5, 4, 5, "#947ca4", share=0.2)
    c.r(340, 72, 10, 46, "#a688b4").r(342, 62, 6, 10, "#a688b4").line([(345, 48), (345, 62)], "#9478a8", 1).r(344, 54, 3, 8, "#9478a8").r(343, 58, 5, 4, "#9478a8")
    for x in (112, 119): c.oval(x, 100, 3.5, 18, "#4a6a4c").oval(x - 1, 98, 1.6, 14, "#6c8a54")
    for x in (92, 101, 228, 238, 247, 318): c.oval(x, 111, 6, 5, "#46654a").oval(x - 1, 109, 4, 3, "#7a9450")

    # The big brick house with the tower
    RED, GREEN = "#a24e44", "#4c8c80"
    def pinnacle(x, base, size):
        c.r(x - 2, base - size, 5, size, RED).r(x + 2, base - size, 1, size, shade(color(RED), -0.25))
        c.r(x - 2, base - size - 3, 5, 3, GREEN).r(x - 1, base - size - 7, 3, 4, GREEN).r(x, base - size - 12, 1, 5, "#e0b850")
    c.b(132, 90, 66, 28, RED, "#4a2834").b(208, 90, 28, 28, RED, "#4a2834")
    for x, w in ((134, 62), (209, 26)):
        for i in range(9): c.r(x + i // 3, 90 - i, w - i // 3 * 2, 1, shade(color(roofed(GREEN)), i * 0.04 - 0.1))
        c.r(x, 91, w, 1, "#2e5a58")
        for xx in range(x + 4, x + w - 2, 6): c.r(xx, 83, 1, 7, "#3a706a")
    for x in range(136, 192, 6): c.r(x, 95, 2, 6, "#ffd68a" if x % 4 else "#5a2c38").r(x, 94, 2, 1, "#5a2c38")
    for x in range(136, 192, 5): c.r(x, 110, 3, 8, "#3a2030").r(x + 1, 109, 1, 1, "#3a2030")
    c.r(133, 105, 64, 1, shade(color(RED), 0.25))
    for x in (212, 217, 222, 227): c.r(x, 96, 2, 16, "#5a2c38").r(x, 95, 2, 1, "#5a2c38")
    pinnacle(134, 92, 12), pinnacle(162, 84, 3), pinnacle(233, 92, 16)
    c.b(191, 42, 24, 76, "#ac5448", "#4a2834").r(209, 44, 5, 73, "#8a4040").r(193, 44, 2, 73, "#c46a58")
    for y in range(47, 114, 5):
        for x in range(195 + y % 3, 208, 5): c.r(x, y, 2, 1, "#964640")
    for y in (52, 64, 76, 92): c.r(198, y, 2, 5, "#4a2434").r(204, y, 2, 5, "#ffd68a" if y in (64, 92) else "#4a2434")
    c.b(189, 39, 28, 5, "#5c9c8c", "#2e4a50").r(194, 24, 18, 15, "#2e4a50")
    for x in (195, 200, 205, 210): c.r(x, 25, 2, 14, "#5c9c8c")
    c.r(198, 27, 2, 11, "#d8c0c8").r(203, 27, 2, 11, "#d8c0c8").b(192, 21, 22, 4, "#5c9c8c", "#2e4a50").r(196, 17, 14, 4, "#4c8c80").r(196, 17, 3, 4, "#78b4a0")
    c.b(199, 9, 9, 9, "#e4b448", "#6a4a34").r(201, 11, 2, 4, "#fff0a8").r(203, 2, 1, 8, "#e4b448").r(200, 2, 3, 1, "#e4b448").r(204, 2, 3, 1, "#e4b448").r(199, 0, 1, 2, "#e4b448").r(207, 0, 1, 2, "#e4b448")

    # Bridge
    c.r(244, 109, 62, 3, "#8a7488").r(244, 109, 62, 1, "#c0a0a4").r(244, 112, 62, 6, "#6c5c78")
    for x in (250, 264, 278, 292): c.oval(x + 4, 118, 5, 5, "#8c84b8")
    for x in range(246, 306, 12): c.r(x, 101, 1, 8, "#4a3c50").r(x, 100, 1, 2, "#ffe49c")

    # The old town: one house at a time
    def house(x, w, top, tone, roof, kind=0):
        c.b(x, top, w, SHORE - top, tone, "#5a4058")
        r = 11 if kind != 1 else w // 3
        for i in range(r):
            inset = (r - i) * (0.35 if kind != 1 else 1.3)
            c.r(round(x + inset), top - r + i, round(w - inset * 2), 1, shade(color(roofed(roof)), 0.14 if i < 2 else -0.12 if i == r - 1 else 0))
        c.r(x + 2, top, w - 4, 1, shade(color(tone), 0.35))
        for wx in range(x + 7, x + w - 5, 9):
            if kind != 1: c.b(wx, top - 7, 4, 5, "#f0dcc0", "#5a4058").r(wx + 1, top - 5, 2, 2, "#ffdc90")
        windows(x + 4, top + 4, w - 7, SHORE - top - 12, 6, 8, "#5c5478", share=0.4, wh=4)
        for wx in range(x + 4, x + w - 5, 8): c.r(wx, SHORE - 6, 4, 5, "#6a4048" if wx % 3 else "#ffcf80")
    def chimney(x, y): c.b(x, y, 5, 9, "#a85c50", "#5a4058").r(x, y, 5, 1, "#5a4058")
    def smoke(x, y):
        for i in range(9): c.oval(x + i * 1.6, y - i * 2.4, 1.6 + i * 0.35, 1.2 + i * 0.2, mix("#b8a4bc", "#e8c4c0", i / 9))
    c.r(414, 70, 14, 40, "#9c5448").r(414, 70, 2, 40, "#b86a58").r(425, 70, 3, 40, "#7c4040").r(418, 78, 2, 7, "#3a2434").r(422, 78, 2, 7, "#3a2434")
    for i in range(32): c.r(round(421 - i * 0.24), 38 + i, round(i * 0.48) + 1, 1, "#4c8c80" if i % 9 else "#2e5a58").r(round(421 - i * 0.24), 38 + i, 1, 1, "#7cb8a4")
    c.r(420, 30, 1, 8, "#5a4a50").r(418, 32, 5, 1, "#5a4a50")
    for x, y in ((381, 77), (456, 74), (326, 74)): chimney(x, y)
    smoke(384, 74), smoke(459, 71)
    for a in ((308, 14, 92, "#b0685c", "#7a4858", 0), (320, 24, 86, "#c88468", "#8a4c48", 1), (424, 34, 88, "#b87c70", "#4a8078", 0), (460, 30, 82, "#b89aa0", "#7a4c58", 1), (322, 22, 98, "#ecc47c", "#a8503c", 0), (343, 36, 96, "#d8b8cc", "#b0584c", 0),
              (378, 28, 92, "#c8685a", "#5c5468", 0), (405, 34, 97, "#f0cc78", "#a8503c", 1), (438, 32, 90, "#dcd0d4", "#5c5870", 0), (469, 28, 95, "#dc9068", "#904848", 0), (496, 30, 92, "#c08078", "#5c5468", 0), (525, 40, 96, "#e0b888", "#a8503c", 0)): house(*a)
    c.r(0, SHORE - 3, W, 5, "#7c6c80").r(0, SHORE - 3, W, 1, "#b09ca4").r(0, SHORE + 1, W, 1, "#4c4460")
    for x in (128, 240, 316, 350, 376, 404, 437, 468): c.r(x, 107, 1, 9, "#3a3048").r(x - 1, 105, 3, 3, "#fff0b0")

    # --- Water with a mirror of the town in it ---
    top = SHORE + 2
    mirror = [row[:] for row in c.px]
    c.grad(0, top, W, RAIL - top, water)
    for y in range(top, top + 58):
        d = y - top
        src = SHORE - 3 - int(d * 1.55)
        if src < 0: break
        wave = (0, 1, 0, -1)[(d // 2) % 4] * (1 + d // 16)
        if d % 5 == 4: continue
        for x in range(W):
            p = mirror[src][min(W - 1, max(0, x + wave))]
            c.dot(x, y, mix(c.px[y][x], p, round((0.55 - d / 58 * 0.38) * (6 if winter else 10)) / 10))
    for _ in range(330):
        y = top + 4 + int((RAIL - top - 6) * c.rnd.random() ** 0.8)
        near = (y - top) / (RAIL - top)
        x, w = c.rnd.randrange(-10, W), int(c.rnd.randrange(3, 9) + near * c.rnd.randrange(4, 16))
        c.r(x, y, w, 1, c.rnd.choice(("#eef4fc", "#d8e2f2", mix(water[2], water[4], near)) if winter else (shade(color("#355c9c"), -0.1 + 0.25 * (1 - near)), mix("#5f92d4", "#c4b4dc" if evening else "#a8ccf0", 1 - near), "#a4c4ec" if near > 0.4 else "#f4ccc8")))
    for x in (128, 240, 316, 350, 404, 437, 468) if evening else ():
        for i in range(7): c.r(x - 1 + (i % 3 - 1), top + 2 + i * 3, 3, 1, mix("#ffe08c", "#8c94cc", i / 8))

    def boat(x, y, s, hull):
        c.r(x, y - s * 2, 1, s * 2, "#5a4048")
        for i in range(s * 2 - 3): c.r(x - round(i * 0.45) - 1, y - s * 2 + i, round(i * 0.45) + 1, 1, "#f8f0f4").r(x + 2, y - s * 2 + i + 2, round(i * 0.35), 1, "#dcc8dc")
        c.b(x - s, y - 3, s * 2 + 3, 5, hull).r(x - s + 2, y - 2, s * 2 - 1, 1, "#f4e4d4")
        for i in range(6): c.r(x - 4 + i % 2, y + 3 + i * 2, 8 - i, 1, "#d8d0ec")
    if not winter: boat(370, 130, 8, "#f0e4e0"), boat(500, 132, 11, "#a85848")
    def duck(x, y, flip=False, head="#2f7a54"):
        f = -1 if flip else 1
        def d(a, b, w, h, t): c.r(x + a if f > 0 else x - a - w, y + b, w, h, t)
        d(-7, -4, 13, 5, LINE), d(-9, -5, 4, 3, LINE), d(3, -10, 6, 7, LINE)
        d(-6, -4, 11, 3, "#a88468"), d(-8, -4, 3, 1, "#e4d8cc"), d(-3, -4, 6, 1, "#d8c0a4"), d(4, -9, 4, 5, head), d(3, -5, 5, 1, "#f4f0ec"), d(6, -8, 1, 1, "#ffffff"), d(9, -7, 3, 2, "#e8a83c")
        c.r(x - 12, y + 2, 24, 1, "#a4c4ec").r(x - 8, y + 4, 14, 1, "#6c9cd8")
    duck(206, 150), duck(226, 160), duck(402, 145, True, "#8a6448")

    # --- Railing, stone posts and flower beds ---
    c.r(0, RAIL - 1, W, 3, "#4a4658")
    def rail(x0, x1):
        c.r(x0, 179, x1 - x0, 3, LINE).r(x0, 180, x1 - x0, 1, "#5c5a78").r(x0, 197, x1 - x0, 2, LINE).r(x0, 185, x1 - x0, 1, LINE)
        for x in range(x0 + 2, x1, 5): c.r(x, 181, 1, 17, LINE).dot(x + 1, 183, "#5c5a78")
        for x in range(x0 + 1, x1, 40): c.r(x, 176, 3, 26, LINE).r(x + 1, 178, 1, 22, "#5c5a78").r(x, 174, 3, 2, "#5c5a78")
    rail(0, 152), rail(362, W)
    for a, b in ((162, 195), (195, 230), (230, 265), (265, 300), (300, 328), (328, 352)):
        for x in range(a, b):
            t = (x - a) / (b - a); y = 183 + round(math.sin(t * math.pi) * 7)
            c.r(x, y, 1, 2, LINE if x % 3 else "#8a88a0")
        if b < 352: c.r(b - 1, 181, 3, 21, LINE).r(b, 182, 1, 19, "#5c5a78")
    def bollard(x):
        c.b(x - 5, 181, 11, 23, "#a49c9c").b(x - 7, 201, 15, 5, "#8a8488").b(x - 6, 178, 13, 5, "#b8b0ac").oval(x, 176, 5, 3, LINE).oval(x, 176, 4, 2, "#c8c0b8")
        for y in (186, 193): c.r(x - 2, y, 3, 1, "#8a8488")

    # Pavement and road
    STONE = color("#c4c8d8" if winter else "#a89a94")
    c.r(0, 202, W, KERB - 202, shade(STONE, -0.32))
    for row, (y, h) in enumerate(((202, 5), (208, 6), (215, 8), (224, 11))):
        x = -(row * 13) % 30 - 30
        while x < W:
            w = 24 + row * 3 + c.rnd.randrange(8)
            tone = shade(mix(STONE, "#c4a88c", c.rnd.choice((0, 0.25, 0.5))), c.rnd.choice((0, -0.06, 0.06)))
            c.r(x, y, w - 1, h, tone).r(x, y, w - 1, 1, shade(tone, 0.16)).r(x + w - 2, y + 1, 1, h - 1, shade(tone, -0.12))
            if c.rnd.random() < 0.25: c.r(x + 4 + c.rnd.randrange(12), y + 3, 4, 1, shade(tone, -0.18))
            if c.rnd.random() < 0.13: c.r(x - 2, y + h - 2, 5, 3, "#5c7844").r(x - 1, y + h - 3, 1, 1, "#8aa458").r(x + 1, y + h - 4, 1, 2, "#8aa458")
            x += w
    c.r(0, KERB, W, 8, LINE)
    for x in range(-8, W, 34): c.r(x, KERB, 33, 4, "#bcb0a8").r(x, KERB, 33, 1, "#dccfc0").r(x, KERB + 4, 33, 3, "#8a8088")
    c.r(0, 244, W, 40, "#5c5864")
    for _ in range(200): c.r(c.rnd.randrange(W), 246 + c.rnd.randrange(38), c.rnd.randrange(1, 5), 1, c.rnd.choice(("#66626e", "#524e5a", "#6e6a74")))
    for pts in ([(200, 262), (214, 256), (222, 259), (240, 250), (252, 252)], [(300, 246), (308, 254), (326, 258), (332, 268)], [(326, 258), (344, 252), (362, 254)]): c.line(pts, "#3a3644")
    c.b(105, 246, 27, 9, "#3a3644")
    for x in range(108, 130, 3): c.r(x, 248, 1, 5, "#74707c")
    c.oval(516, 229, 12, 4, LINE).oval(516, 229, 11, 3, "#6a6470").r(508, 228, 16, 1, "#8a8490").r(510, 230, 12, 1, "#4a4654")

    def grass(x, w, y, tones, size):
        for i in range(w // 2):
            gx, h = x + c.rnd.randrange(w), c.rnd.randrange(size // 2, size)
            c.line([(gx, y), (gx + c.rnd.randrange(-4, 5), y - h)], c.rnd.choice(tones))
    def bed(x0, x1, base=212):
        c.r(x0, 201, x1 - x0, base - 201, "#4c3a3c"); grass(x0, x1 - x0, base - 2, plants("#3f6440", "#5c8448", "#7c9c50"), 9)
        c.b(x0 - 2, base - 2, x1 - x0 + 4, 6, "#b0a49c")
    OLIVE = ("#2c4438", "#4c6c3c", "#90a048")
    bush(14, 194, 18, 8, *OLIVE), bush(66, 196, 12, 6, "#3c4a38", "#6c8044", "#b0b058"), bush(528, 194, 14, 8, *OLIVE), bush(570, 190, 14, 9, "#6a3430", "#b45c3c", "#e89454")
    bed(-4, 78), bed(498, 580), bed(424, 460, 210)
    for x in (152, 357): bollard(x)

    fallen(c, 0, 206, W, KERB - 2, 90), fallen(c, 0, 248, W, H - 4, 120)
    if winter: c.snow(0, KERB, W, 2), c.snow(0, 245, W, 4), c.snow(0, 178, 152, 1), c.snow(362, 178, W - 362, 1)

    # --- Trees ---
    def bark(x, top, w, base):
        c.r(x - w // 2 - 1, top, w + 2, base - top, LINE).r(x - w // 2, top, w, base - top, "#7a5040").r(x - w // 2, top, 2, base - top, "#a06e50").r(x + w // 2 - 2, top, 2, base - top, "#583840")
        for y in range(top + 6, base - 3, 8): c.r(x - 1 + y % 3, y, 1, 5, "#583840")
        c.b(x - w // 2 - 3, base - 5, w + 6, 6, "#6a4438")
    def tree(x, cy, rx, ry, w, base, blossom=False):
        bark(x, cy + ry - 14, w, base)
        for s in (-1, 1): c.line([(x, cy + ry + 6), (x + s * rx * 0.35, cy + ry * 0.55)], LINE, 5); c.line([(x, cy + ry + 6), (x + s * rx * 0.35, cy + ry * 0.55)], "#7a5040", 3)
        if blossom: c.leaves(x, cy, rx, ry, "#6c4464", "#cc88ac", "#f8d0dc", 0.8)
        else: bush(x, cy, rx, ry, "#2b4437", "#4d6e3a", "#98a848", 0.8)
    tree(36, 72, 54, 44, 9, 212), tree(548, 66, 52, 46, 9, 212), tree(441, 148, 24, 19, 5, 210, blossom=season == "spring")

    # --- Lamps, bin, benches, sign and bicycle ---
    def lamp_post(x):
        c.r(x - 2, 122, 5, 92, LINE).r(x - 1, 122, 3, 92, "#3c3a50").r(x - 1, 122, 1, 92, "#6c6a88")
        for y in (124, 178): c.b(x - 4, y, 9, 5, "#4a4860")
        c.b(x - 4, 183, 9, 30, "#4a4860").b(x - 6, 212, 13, 8, "#4a4860").r(x - 2, 186, 1, 24, "#7c7a98")
        for i in range(18): c.r(x - 5 - i // 5, 122 - i, 11 + i // 5 * 2, 1, LINE)
        for i in range(15): c.r(x - 3 - i // 5, 120 - i, 7 + i // 5 * 2, 1, "#ffd880", True)
        c.r(x - 2, 108, 5, 10, "#fff6d0", True).r(x, 105, 1, 16, "#a8783c")
        for i, half in enumerate((3, 5, 7, 9)): c.r(x - half, 100 + i, half * 2 + 1, 1, LINE if i in (0, 3) else "#4a4860")
        c.r(x - 1, 95, 3, 5, LINE)
        if evening: c.light(x, 114, 46, "#ffc070", 0.55).light(x, 222, 60, "#ffc070", 0.55, 0.4)
        c.snow(x - 7, 102, 15, 1)
    lamp_post(121), lamp_post(471)
    c.b(166, 190, 15, 32, "#4a5058").b(164, 188, 19, 6, "#5c646c").r(168, 195, 11, 3, LINE).line([(171, 210), (174, 205), (177, 210), (171, 210)], "#8ad090")
    def bench(x, w):
        for lx in (x + 1, x + w - 4): c.r(lx, 184, 3, 38, LINE).r(lx + 1, 186, 1, 34, "#5c5a78").r(lx - 2, 206, 6, 2, LINE)
        for y in (186, 193, 200): c.wood(x, y, w, 6, "#b06c40")
        c.wood(x - 2, 209, w + 4, 5, "#c47c48").r(x + 3, 214, w - 6, 2, "#4a3038")
    bench(186, 64), bench(254, 72)
    c.snow(187, 184, 62, 2).snow(255, 184, 70, 2).snow(165, 187, 17, 2), c.snow(145, 174, 13, 1), c.snow(350, 174, 13, 1)
    for x in (384, 398, 412): c.r(x, 206, 4, 17, LINE).r(x + 1, 206, 2, 16, "#8a5a40")
    c.wood(381, 180, 38, 27, "#9a623e").r(384, 183, 32, 21, "#f0e4c8").text(386, 184, "THE LAKE"[4:], "#4a3038").r(385, 193, 18, 10, "#8ab868").r(389, 195, 9, 6, "#5a98cc").r(393, 193, 8, 4, "#5a98cc").r(387, 199, 1, 1, "#d0443c")
    c.snow(382, 178, 36, 2)
    for y in range(193, 203, 2): c.r(405, y, 9 - y % 3, 1, "#9a8c84")
    def ring(x, y, r, tone, w=1):
        for i in range(120):
            a = i / 120 * math.tau; c.r(round(x + math.cos(a) * r), round(y + math.sin(a) * r), w, w, tone)
    for x in (308, 340):
        ring(x, 216, 10, LINE, 2), ring(x, 216, 8.6, "#b8b4c0"), c.r(x - 1, 215, 3, 3, LINE)
        for i in range(8): a = i / 8 * math.tau; c.line([(x, 216), (round(x + math.cos(a) * 8), round(216 + math.sin(a) * 8))], "#7c788c")
    for w, t in ((4, LINE), (2, "#d8a848")):
        for pts in ([(308, 216), (315, 204), (332, 203), (322, 216), (308, 216)], [(315, 204), (322, 216)], [(340, 216), (333, 200)]): c.line(pts, t, w)
    c.b(309, 198, 11, 4, "#8a4c38").line([(330, 199), (336, 197), (339, 200)], LINE, 2).oval(322, 216, 3, 3, LINE).dot(322, 216, "#d8d4e0")

    # --- Close to us: bushes, reeds, flowers and a branch ---
    bush(24, 272, 44, 26, "#2c4a34", "#5c8438", "#b4c050", 0.8), bush(100, 278, 30, 16, "#74382c", "#c07034", "#f0b04c"), bush(468, 284, 34, 11, "#5a4430", "#a08038", "#d8b858")
    for x0, x1 in ((124, 240), (300, 400)):
        for i in range((x1 - x0)):
            gx = x0 + c.rnd.randrange(x1 - x0); mid = 1 - abs(gx - (x0 + x1) / 2) / (x1 - x0) * 1.5
            h = int(c.rnd.randrange(10, 20) * mid + 7); lean = c.rnd.randrange(-6, 7)
            c.line([(gx, 284), (gx + lean // 3, 284 - h // 2), (gx + lean, 284 - h)], c.rnd.choice(plants("#2c4a34", "#4a7038", "#7a9c44", "#a8b858")), 1 + (i % 3 == 0))
    for x, y in ((136, 251), (148, 256), (156, 249), (170, 257), (178, 254)): c.line([(x + 2, 284), (x, y + 10)], "#8ab050", 2).b(x - 2, y, 5, 13, "#9c5c38").r(x, y - 4, 1, 4, "#c8a868")
    for x, y in ((198, 254), (208, 250), (352, 250), (362, 247), (374, 252)):
        c.line([(x - 3, 284), (x, y + 8)], "#d0b868", 1)
        for i in range(9): c.r(x - 1 + i % 2 * 2 + i // 4, y + i, 2, 1, "#f4d490" if i % 2 else "#d0a45c")
    bush(414, 272, 36, 20, "#2c4a34", "#4c7840", "#88a850", 0.9)
    for i in range(17 if season in ("spring", "summer") else 0):
        a = i * 2.4; x, y = 412 + math.cos(a) * (6 + i * 1.7), 268 + math.sin(a) * (3 + i * 0.75)
        c.r(x - 2, y, 6, 2, LINE).r(x, y - 2, 2, 6, LINE).r(x - 1, y, 4, 2, "#fcd0d0").r(x, y - 1, 2, 4, "#fcd0d0").r(x, y, 2, 2, "#e87c7c")
    for w, t in ((8, LINE), (5, "#7a4c3c"), (1, "#b07c58")):
        c.line([(576, 268), (540, 258), (508, 254), (474, 256)], t, w); c.line([(540, 258), (520, 270), (500, 274)], t, max(1, w - 2)); c.line([(516, 254), (500, 242), (488, 238)], t, max(1, w - 2)); c.line([(552, 262), (540, 242), (546, 234)], t, max(1, w - 2))
    def leaf(x, y, dx, dy):
        """Widest in the middle, with a point at the end."""
        size = math.hypot(dx, dy); dx, dy = dx / size, dy / size
        for grow, tone in ((1.2, LINE), (0, mid)):
            for i in range(27):
                t = i / 26; half = 3.1 * math.sin(math.pi * t ** 0.8) + grow
                px, py = x + dx * 12 * t, y + dy * 12 * t
                for k in range(-9, 10):
                    if abs(k / 2) <= half: c.dot(round(px - dy * k / 2), round(py + dx * k / 2), light if tone != LINE and k * dx < 0 else tone)
        c.line([(x + dx * 2, y + dy * 2), (x + dx * 9, y + dy * 9)], dark)
    dark, mid, light = {"autumn": ("#7a3830", "#c8743c", "#f0b454"), "spring": ("#4c7c3c", "#78ac4c", "#a8d068")}.get(season, ("#3c6434", "#5c8c40", "#86b050"))
    for a in () if winter else ((476, 256, -1, 0.5), (482, 255, -0.7, -0.8), (490, 254, 0, 1), (490, 238, -1, -0.2), (494, 240, 0.3, -1), (501, 243, 0.9, -0.5), (506, 253, -0.8, 0.8), (502, 274, -1, 0.3), (510, 271, -0.2, 0.9), (522, 256, 0.5, -1), (546, 235, -0.7, -0.6), (545, 238, 0.9, -0.5), (541, 247, -1, 0), (556, 262, 0.6, -0.9), (550, 264, -0.2, 1), (566, 266, 0.4, 1)): leaf(*a)

    c.shine("#dcd4e4" if evening else "#f6f2f4", 8)
    suffix = "" if season == "spring" else f"_{season}"
    c.save(OUT / "town" / f"park_{'evening' if evening else 'day'}{suffix}.png")


DOG = """
...............##...
.##.##........#oo#..
#oo#oo#........#oo#.
#oooooo#........#oo#
#oo#ooo#........#oo#
##ooooo##########oo#
#wwoooorooooooooooo#
#wwooorooooooooooo#.
.###oorooooooooooo#.
...#ooooooooddoooo#.
...#wooo#####dooo##.
...#wo#oo#..#do#oo#.
...#wo#oo#..#do#oo#.
...#ww#ww#..#ww#ww#.
....##.##....##.##..
"""


def dog():
    """On a lead that goes up to the hand of whoever stands to the right."""
    c = Canvas(32, 24)
    for y, row in enumerate(DOG.split()):
        for x, k in enumerate(row):
            if k != ".":
                c.dot(x, 9 + y, {"#": LINE, "o": "#d08c4c", "w": "#f0dcc0", "r": "#c8443c", "d": "#a06434"}[k])
    c.line([(8, 15), (17, 11), (31, 1)], "#c8443c")
    c.save(OUT / "town" / "park_dog.png")


def run(job):
    job[0](*job[1:])


if __name__ == "__main__":
    wanted = sys.argv[1:] or list(SEASONS)
    with Pool(6) as pool:
        pool.map(run, [(lake, e, s) for e in (False, True) for s in wanted] + [(dog,)])
