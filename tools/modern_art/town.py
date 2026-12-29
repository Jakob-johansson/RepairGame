"""Main Street and the market square. The lake is in lake.py. One picture per time of day; the street things are pictures of their own."""
import math
import random
import sys
from multiprocessing import Pool

from canvas import LINE, OUT, Canvas, color, mix, shade

WOOD, NAVY, NEON = "#96603f", "#2c2c48", "#8fd8ff"
FRONT = 200                    # where the houses meet the pavement

# Spring is how the pictures are painted. The other seasons swap exactly these colours: shadow, middle and light of the leaves, and the grass.
SHADOWS, MIDDLES, LIGHTS = ("#2a3c4a", "#263842"), ("#40604c", "#3c5a4c", "#3d5a48"), ("#789450", "#5c7a50", "#6a8a50", "#66824c")
SEASONS = {
    "spring": None,
    "summer": (("#2c4438", "#527040", "#a0ac50"), {"#46644e": "#5c7048", "#56784f": "#7a8c4c", "#3a5648": "#4c6440", "#6a8a54": "#98a454"}),
    "autumn": (("#4a2c3c", "#a04c38", "#e09a48"), {"#46644e": "#6c6448", "#56784f": "#94784a", "#3a5648": "#5a5444", "#6a8a54": "#c08a48"}),
    "winter": (("#48506c", "#8c9cba", "#eef2fa"), {"#46644e": "#c4d0e4", "#56784f": "#dce6f2", "#3a5648": "#a8b6d0", "#6a8a54": "#eef4fc", "#4a78a8": "#a8c4dc"})
}
AUTUMN_TREES = (("#4a2c3c", "#a04c38", "#e09a48"), ("#4a3038", "#b07838", "#ecc45c"), ("#442438", "#8a3438", "#cc6440"))
SNOW, SNOW_SHADE = "#eef2fa", "#b4c2dc"


def swaps(season):
    if not SEASONS[season]:
        return {}
    (dark, mid, light), others = SEASONS[season]
    table = {color(c): color(to) for names, to in ((SHADOWS, dark), (MIDDLES, mid), (LIGHTS, light)) for c in names}
    return table | {color(c): color(to) for c, to in others.items()}


class Street(Canvas):
    def __init__(self, w, h, evening, seed, season="spring"):
        super().__init__(w, h, seed)
        self.evening = evening
        self.season = season
        self.swaps = swaps(season)

    def r(self, x, y, w, h, c, glow=False):
        return super().r(x, y, w, h, self.swaps.get(color(c), c) if self.swaps else c, glow)

    def snow(self, x, y, w, depth=3):
        """A layer of snow on top of something, a bit uneven at the bottom. Nothing in the other seasons."""
        if self.season != "winter":
            return self
        for i in range(0, int(w), 3):
            deep = depth + (int(x) + i * 7) % 5 // 2
            self.r(x + i, y, min(3, w - i), deep, SNOW).r(x + i, y + deep - 1, min(3, w - i), 1, SNOW_SHADE)
        return self

    def sky(self, height):
        if self.evening:
            self.grad(0, 0, self.w, height, ["#34306a", "#6a4a8c", "#b8628c", "#ee9478", "#f8c08a"], True)
            for _ in range(40):
                self.dot(self.rnd.randrange(self.w), self.rnd.randrange(height // 3), "#f0e4f8", True)
        else:
            self.grad(0, 0, self.w, height, ["#5c8cdc", "#86b2ec", "#b8d4f4", "#e4dcea"], True)
        for i in range(self.w // 90):
            x, y = i * 90 + self.rnd.randrange(40), 18 + self.rnd.randrange(50)
            low, high = ("#a86090", "#e08a8c") if self.evening else ("#c8d8f0", "#f8f8ff")
            for dx, dy, r in ((0, 0, 14), (14, 3, 11), (-14, 4, 10), (6, -5, 10)):
                self.oval(x + dx, y + dy + 1, r, r * 0.5, low, True)
            for dx, dy, r in ((0, -1, 12), (12, 2, 8), (-13, 3, 7), (5, -6, 8)):
                self.oval(x + dx, y + dy, r, r * 0.42, high, True)

    def skyline(self, bottom):
        """Far-away houses and a church, washed out by the distance."""
        far, near = (("#7a5488", "#5c4476") if self.evening else ("#a8a4c8", "#9088ae"))
        x = 0
        while x < self.w:
            k, tall = 22 + self.rnd.randrange(24), 30 + self.rnd.randrange(34)
            self.r(x, bottom - tall, k, tall, far, True)
            for i in range(k // 4):
                self.r(x + i * 2, bottom - tall - i, k - i * 4, 1, shade(color("#a06070" if self.evening else "#b88a90"), 0), True)
            for wx in range(x + 4, x + k - 4, 7):
                for wy in range(bottom - tall + 6, bottom - 6, 10):
                    lit = self.evening and self.rnd.random() < 0.55
                    self.r(wx, wy, 3, 4, "#ffcf80" if lit else near, True)
            x += k + self.rnd.randrange(-2, 10)
        for cx in range(300, self.w, 520):
            self.r(cx, bottom - 92, 14, 92, near, True)
            for i in range(26):
                half = max(1, int(8 - i * 0.3))
                self.r(cx + 7 - half, bottom - 93 - i, half * 2, 1, shade(color(near), -0.2), True)
            self.r(cx + 5, bottom - 82, 4, 7, "#ffcf80" if self.evening else shade(color(near), -0.3), True)

    def lit(self, x, y, w, h, always=False):
        """Glass, warm when somebody is home."""
        if self.evening or always:
            self.r(x, y, w, h, "#f0a858", True).r(x, y, w, 2, "#c87848", True).r(x, y + h // 2, w, h - h // 2, "#ffc878", True)
            self.light(x + w / 2, y + h / 2, max(w, h) * 1.6 + 14, "#ffa858", 0.55)
        else:
            self.grad(x, y, w, h, ["#5a6a98", "#8aa0c8"])
            self.line([(x + 2, y + h - 3), (x + min(w, h) - 3, y + 2)], "#c0d0e8")

    def window(self, x, y, w, h, lit=True, tone="#4a3a4e"):
        self.b(x - 3, y - 3, w + 6, h + 6, tone)
        if lit:
            self.lit(x, y, w, h)
        else:
            self.grad(x, y, w, h, ["#3c4068", "#565a88"])
        self.r(x + w // 2, y, 1, h, tone).r(x, y + h // 2, w, 1, tone).b(x - 5, y + h + 2, w + 10, 4, shade(color(tone), 0.2))

    def block(self, x, w, tall, wall, roof, floors=1, base=FRONT, dark=(), roof_h=26, bricks=False, skip=()):
        """A house: roof with tiles, windows upstairs, the ground floor is left for a shop front."""
        wall, roof = color(wall), color(roof)
        top = base - tall
        self.b(x, top, w, tall, wall)
        if bricks:
            self.bricks(x + 1, top + 1, w - 2, tall - 2, wall)
        for _ in range(w * tall // 500):
            self.r(x + 3 + self.rnd.randrange(w - 14), top + 4 + self.rnd.randrange(tall - 8), self.rnd.randrange(3, 9), 1, shade(wall, self.rnd.choice((-0.07, 0.05))))
        self.r(x + w - 9, top + 1, 8, tall - 2, shade(wall, -0.14)) if not bricks else None
        for i in range(roof_h):                                       # the roof narrows upwards
            inset = (roof_h - i) // 2
            tone = shade(roof, -0.28 if i % 6 == 5 else 0.12 if i % 6 == 0 else 0)
            self.r(x - 4 + inset, top - roof_h + i, w + 8 - inset * 2, 1, tone)
            self.dot(x - 5 + inset, top - roof_h + i, LINE).dot(x + w + 4 - inset, top - roof_h + i, LINE)
            if i % 6 not in (0, 5):
                for t in range(x + inset + (i // 6 % 2) * 4, x + w - inset, 8):
                    self.dot(t, top - roof_h + i, shade(roof, -0.24))
        self.r(x - 4 + roof_h // 2, top - roof_h - 1, w + 8 - roof_h, 1, LINE).b(x - 5, top - 2, w + 10, 5, shade(wall, -0.3))
        self.r(x + 1, top + 3, w - 2, 4, shade(wall, -0.24))
        count = max(1, w // 38)
        gap = w / count
        for f in range(floors):
            for i in range(count):
                if f * 10 + i in skip:
                    continue
                self.window(round(x + gap * (i + 0.5) - 9), top + 14 + f * 44, 18, 24, (f * 10 + i) not in dark)
        if self.season == "winter":
            for i in range(roof_h * 2 // 3):                           # the lowest tiles stick out
                inset = (roof_h - i) // 2
                self.r(x - 3 + inset, top - roof_h + i, w + 6 - inset * 2, 1, SNOW if i % 6 else SNOW_SHADE)
            self.snow(x - 3 + roof_h // 6, top - roof_h + roof_h * 2 // 3, w + 6 - roof_h // 3, 3)
        cx = x + w - 34
        self.b(cx, top - roof_h - 12, 13, 24, shade(wall, -0.2)).b(cx - 2, top - roof_h - 14, 17, 5, "#5a5068").snow(cx - 1, top - roof_h - 15, 15, 2)

    def awning(self, x, y, w, tone, light="#e0d4d8"):
        for i in range(0, w, 8):
            c = color(tone if i // 8 % 2 == 0 else light)
            self.r(x + i, y, min(8, w - i), 11, c).r(x + i, y, min(8, w - i), 1, shade(c, 0.25)).r(x + i, y + 9, min(8, w - i), 2, shade(c, -0.2))
            self.r(x + i + 1, y + 11, min(6, w - i), 1, shade(c, -0.35))
        self.r(x, y - 1, w, 1, LINE).r(x, y + 12, w, 5, (30, 22, 44)).snow(x, y - 2, w, 3)

    def door(self, x, w, h, tone, base=FRONT, glass=True, always=False):
        self.b(x - 3, base - h - 3, w + 6, h + 3, shade(color(tone), -0.35)).b(x, base - h, w, h, tone)
        if glass:
            self.lit(x + 4, base - h + 5, w - 8, h * 3 // 5, always)
        else:
            self.b(x + 4, base - h + 5, w - 8, h // 3, shade(color(tone), -0.15)).b(x + 4, base - h // 2 + 4, w - 8, h // 3, shade(color(tone), -0.15))
        self.r(x + w - 5, base - h // 2 + 2, 2, 6, "#d8b060").b(x - 5, base - 3, w + 10, 5, "#8a8498")

    def neon(self, x, y, words, tone, size=2):
        dim = mix(tone, NAVY, 0.55 if self.evening else 0.75)
        for dx, dy in ((-1, 0), (1, 0), (0, -1), (0, 1)):
            self.text(x + dx, y + dy, words, dim, size, True)
        self.text(x, y, words, tone, size, True)
        self.light(x + len(words) * 2.5 * size, y + 4, len(words) * 4 * size + 14, tone, 0.7 if self.evening else 0.15)

    def paving(self, x, y, w, h, tone, bw=22, bh=10):
        tone = color(tone)
        self.r(x, y, w, h, tone)
        for row in range(0, h, bh):
            for col in range(-(row // bh % 2) * bw // 2, w, bw):
                x0, x1 = max(x, x + col), min(x + w, x + col + bw)
                if x1 <= x0:
                    continue
                s = shade(tone, self.rnd.choice((0, 0, 0, 0.05, -0.05, 0.03)))
                self.r(x0, y + row, x1 - x0, min(bh, h - row), s).r(x0, y + row, x1 - x0, 1, shade(tone, 0.12)).r(x0, y + row, 1, min(bh, h - row), shade(tone, -0.2))
                self.r(x0, y + row + min(bh, h - row) - 1, x1 - x0, 1, shade(tone, -0.2))

    def tree(self, x, base, size=30, trunk=34):
        self.oval(x, base, size * 0.8, 4, (32, 26, 48))
        self.b(x - 4, base - trunk - 8, 9, trunk + 9, "#5e4448").r(x - 2, base - trunk, 2, trunk, "#7a5a54")
        self.line([(x, base - trunk), (x - size // 2, base - trunk - size // 2)], "#5e4448", 3).line([(x, base - trunk), (x + size // 2, base - trunk - size // 2)], "#5e4448", 3)
        if self.season == "autumn":                                    # every tree in its own colour, and what has fallen off below
            old, self.swaps = self.swaps, self.swaps | dict(zip(map(color, ("#2a3c4a", "#40604c", "#789450")), map(color, AUTUMN_TREES[x // 10 % 3])))
        self.leaves(x, base - trunk - size * 0.7, size, size * 0.8, "#2a3c4a", "#40604c", "#789450")
        if self.season == "autumn":
            self.swaps = old
            for i in range(14):
                self.r(x - size + (i * 37 + x) % (size * 2), base - 2 + (i * 5) % 7, 2, 1, AUTUMN_TREES[(i + x) % 3][2])

    def pot(self, x, base, tone="#7a5a86", flowers=True):
        self.b(x - 8, base - 11, 17, 12, tone).b(x - 9, base - 13, 19, 4, tone).leaves(x, base - 18, 10, 6, amount=1.4)
        if flowers:
            for i in range(5):
                self.r(x - 7 + i * 3, base - 22 + (i * 5) % 7, 2, 2, ("#e08a9a", "#f0d090", "#e8e0f0")[i % 3])

    def finish(self, name):
        if self.evening:
            self.shine("#6c5e94")
        else:
            self.light(self.w * 0.2, 60, self.w, "#ffd0a0", 0.22)
            self.shine("#d8cede")
        suffix = "" if self.season == "spring" else f"_{self.season}"
        self.save(OUT / "town" / f"{name}_{'evening' if self.evening else 'day'}{suffix}.png")


def fallen(c, x0, y0, x1, y1, amount):
    """Leaves or snow on the ground. Uses its own dice, so the rest of the picture stays the same all year."""
    dice = random.Random(5)
    for _ in range(amount if c.season == "autumn" else amount // 2 if c.season == "winter" else 0):
        x, y = dice.randrange(x0, x1), dice.randrange(y0, y1)
        if c.season == "autumn":
            c.r(x, y, 2, 1, dice.choice(AUTUMN_TREES)[dice.choice((1, 2))])
        else:
            c.oval(x, y, dice.randrange(4, 14), dice.randrange(1, 3), dice.choice(("#dce4f0", SNOW)))


def sidewalk(c, road_top, road_bottom, fence):
    c.paving(0, FRONT, c.w, road_top - FRONT, "#b8a0a0")
    c.r(0, FRONT, c.w, 5, shade(color("#b8a0a0"), -0.3)).r(0, FRONT + 5, c.w, 3, shade(color("#b8a0a0"), -0.14))
    c.r(0, road_top, c.w, road_bottom - road_top, "#5a546c")
    for _ in range(c.w):
        c.r(c.rnd.randrange(c.w), road_top + c.rnd.randrange(road_bottom - road_top), c.rnd.randrange(1, 5), 1, c.rnd.choice(("#524c64", "#625c76")))
    for y, tone in ((road_top, "#d8c4c0"), (road_top + 1, "#a8949c"), (road_top + 4, "#403a54"), (road_bottom - 4, "#403a54"), (road_bottom - 3, "#a8949c")):
        c.r(0, y, c.w, 3 if tone == "#a8949c" else 1, tone)
    for x in range(12, c.w, 48):
        c.r(x, (road_top + road_bottom) // 2, 24, 2, "#d0c4b8")
    for x in range(520, 560, 8):                                       # a crossing to the park
        c.r(x + 90, road_top + 6, 5, road_bottom - road_top - 11, "#d0c4c8")
    c.paving(0, road_bottom, c.w, fence - road_bottom, "#b8a0a0")
    fallen(c, 0, FRONT + 6, c.w, road_top - 2, 90), fallen(c, 0, road_bottom + 3, c.w, fence - 3, 150)
    for y in (road_top + 5, road_bottom - 8):                         # ploughed to the sides
        c.snow(0, y, c.w, 3)


def repair_shop(c, stage):
    """The player's home and shop. Old and tired first, a proper RepairTech at the end."""
    wall = ("#8a6a70", "#a88a88", "#a88a88", "#b89c98")[stage]
    c.block(70, 190, 142, wall, ("#5a4a5e", "#7a4450", "#7a4450", "#8a4a50")[stage], 1, bricks=stage == 0)
    if stage >= 2:
        c.block(6, 64, 118, wall, "#7a4450" if stage == 2 else "#8a4a50", 1, roof_h=20)
        c.b(4, 128, 68, 22, NAVY), c.window(16, 156, 44, 32, True)
        c.r(20, 176, 8, 12, LINE).r(21, 177, 6, 9, "#6ab0f0", True).r(34, 176, 8, 12, LINE).r(35, 177, 6, 9, "#f08a98", True).r(48, 176, 8, 12, LINE).r(49, 177, 6, 9, "#90e0b0", True)
        c.neon(13, 135, "BUY SELL", "#f0d8a0", 1)

    c.r(72, 130, 186, 68, "#4a4260" if stage else "#5a4650")
    if stage == 0:
        c.wood(82, 112, 166, 22, "#7a5444").text(126, 119, "PHONE REPAIRS", "#e8d0a8").r(86, 116, 2, 2, "#d8b060").r(242, 116, 2, 2, "#d8b060")
        c.awning(78, 134, 174, "#4a6a98")
    else:
        c.b(66, 104, 198, 36, NAVY).r(68, 106, 194, 1, "#4a4a72")
        c.b(94, 109, 14, 25, NAVY, NEON).r(98, 113, 6, 15, "#4a90d8", True)
        c.neon(114, 109, "Repair", "#eef6ff"), c.neon(168, 109, "Tech", NEON)
        c.text(114, 127, "BUY - SELL - REPAIR", "#c8d4f0", 1, True)
        c.r(66, 140, 198, 3, (30, 22, 44))
    c.door(84, 28, 58, "#3c5488", always=True)
    shop_window(c, stage)
    if stage:
        c.b(223, 147, 32, 11, "#2a1c38").text(227, 149, "OPEN", "#ff6a80", 1, True)
        c.light(239, 153, 30, "#ff6a80", 0.5)
        c.line([(64, 104), (64, 96), (80, 96)], LINE, 2)


def shop_window(c, stage):
    """The same window as inside: two panes, an awning and a plant by the door. The game puts what is for sale on the sill."""
    wood, blue = ("#8a5c44", "#8a5c44", "#8a5c44", "#7a5a6c")[stage], "#4a6a98" if stage < 3 else "#7a5a9c"
    c.b(125, 143, 90, 48, wood).r(126, 144, 88, 1, shade(color(wood), 0.25))
    c.lit(129, 147, 82, 40, True)
    for x in (148, 192):                                               # the lamps in there
        c.r(x, 147, 1, 9, "#7a4a44", True).r(x - 5, 156, 11, 1, "#7a4a44", True).r(x - 3, 157, 7, 1, "#fffae0", True)
    for i, tone in enumerate(("#a8584c", "#5a7ca0", "#8a6040", "#5c8a70", "#a8584c")):   # the things on the wall behind the counter
        c.r(174 + i * 4, 164, 3, 4, tone, True)
    c.r(172, 168, 23, 1, "#a8683c", True)
    c.r(140, 172, 62, 15, "#b87848", True).r(138, 171, 66, 2, "#e0a870", True).r(143, 176, 56, 11, "#ffe4b0", True)  # the counter, with the light in it
    c.oval(136, 181, 5, 4, "#3c6a4c").oval(135, 180, 3, 2, "#6a9c54").r(133, 184, 7, 3, "#bd6a44")
    c.r(167, 147, 6, 40, wood).r(167, 147, 1, 40, shade(color(wood), 0.2)).r(172, 147, 1, 40, shade(color(wood), -0.3))
    if stage:
        c.awning(122, 143, 96, blue)
    c.b(121, 188, 98, 5, shade(color(wood), 0.12))


def main_street(evening, stage, season="spring"):
    c = Street(900, 500, evening, 7, season)
    c.sky(150), c.skyline(150)
    for x in range(-10, 910, 32):
        c.leaves(x + c.rnd.randrange(12), 156, 24, 20 + c.rnd.randrange(8), "#2a3c4a", "#3c5a4c", "#5c7a50")
    c.r(0, 168, 900, 40, "#2a3444")
    c.tree(38, 196, 34) if stage < 2 else None
    c.tree(806, 196, 32), c.tree(866, 198, 36)

    # The alley, with Sune's shop at the far end.
    c.paving(260, 60, 80, 140, "#6a6078", 16, 8)
    c.block(262, 76, 74, "#5c5068", "#3a3450", 0, base=106, bricks=True, roof_h=16)
    c.b(270, 44, 60, 14, "#2a2438"), c.neon(278, 48, "UMBRELLAS", "#f08aa8", 1)
    c.door(287, 26, 42, "#3f6058", base=106)
    for x in (267, 319):
        c.window(x, 72, 14, 20, evening)
        c.r(x + 3, 78, 8, 2, LINE).r(x + 5, 76, 4, 2, LINE).r(x + 6, 80, 1, 8, LINE)
    c.b(326, 178, 12, 20, "#4a5a5a").b(324, 174, 16, 6, "#5a6c6c").b(262, 184, 14, 14, "#a87850")

    repair_shop(c, stage)

    # The cafe.
    c.block(340, 200, 146, "#c09a8c", "#7a4a50", 1, dark=(3,))
    c.r(342, 130, 196, 68, "#6a4450")
    c.b(338, 106, 204, 22, "#7a3c44"), c.neon(406, 110, "CAFE", "#ffd0a0")
    c.awning(342, 129, 196, "#a8504a")
    c.door(425, 30, 54, "#a8504a", always=True)
    for x in (352, 466):
        c.b(x - 3, 148, 68, 48, "#4a2c38"), c.lit(x, 151, 62, 36, True)
        c.r(x, 178, 62, 2, "#a8683c", True)
        for i in range(6):
            c.r(x + 5 + i * 10, 172 + i % 2 * 2, 5, 6 - i % 2 * 2, ("#8a4a40", "#e8dcd8", "#c88a5a")[i % 3], True)
        c.line([(x + 4, 185), (x + 18, 153)], "#ffe8c0")
    for x in (352, 516):
        c.pot(x, 206)

    # The bar, a floor lower than the cafe but much louder.
    c.block(556, 210, 134, "#4c3c62", "#3a3050", 1, bricks=True, dark=(1, 4))
    c.r(558, 134, 206, 64, "#2e2240")
    c.b(596, 104, 128, 28, "#241a34"), c.neon(618, 108, "BAR", "#ff6a78", 3)
    for i in range(7):
        c.dot(676 + i, 110 + i, "#70e0f0", True).dot(690 - i, 110 + i, "#70e0f0", True)
    c.r(676, 110, 15, 1, "#70e0f0", True).r(683, 117, 1, 9, "#70e0f0", True).r(679, 126, 9, 1, "#70e0f0", True).light(683, 118, 36, "#50b8f0", 0.6)
    c.door(645, 30, 54, "#5a2c4c", always=evening)
    for x in (572, 690):
        c.b(x - 3, 146, 66, 46, "#1e1630")
        c.lit(x, 149, 60, 34, evening) if evening else c.grad(x, 149, 60, 34, ["#30305a", "#4a4470"])
        for i in range(7):
            c.r(x + 5 + i * 8, 172 - i % 3, 4, 11 + i % 3, ("#8a3c4a", "#3f6a5a", "#8a6030")[i % 3], evening)
    for i in range(10):
        c.r(564 + i * 21, 139 + (i % 2) * 2, 2, 2, "#ffd890", True)
    c.b(562, 178, 10, 20, "#5a4a78"), c.pot(752, 206, "#5a4a78", False)

    sidewalk(c, 235, 310, 365)

    # The park behind the fence, with a glimpse of the lake.
    c.r(0, 365, 900, 135, "#46644e")
    for _ in range(700):
        x, y = c.rnd.randrange(900), 368 + c.rnd.randrange(130)
        c.r(x, y, 1, 3, c.rnd.choice(("#56784f", "#3a5648", "#6a8a54")))
        if c.rnd.random() < 0.07:
            flower = c.rnd.choice(("#e08a9a", "#f0d090", "#e8e0f0"))
            if season in ("spring", "summer"):
                c.r(x + 2, y, 2, 2, flower)
    c.paving(600, 365, 50, 135, "#a8949c", 14, 8)
    c.oval(300, 470, 190, 44, "#3a4a60").oval(300, 471, 186, 41, "#4a78a8" if not evening else "#b098b8" if season == "winter" else "#8a5c94")
    for _ in range(60):
        c.r(130 + c.rnd.randrange(330), 438 + c.rnd.randrange(60), c.rnd.randrange(4, 16), 1, "#a8d0ec" if not evening else "#f0a088")
    for x, y in ((40, 452), (150, 420), (470, 424), (560, 470), (700, 452), (790, 430), (866, 478)):
        c.tree(x, y, 28, 22)
    for x in range(0, 900, 12):
        if x < 598 or x > 645:
            c.b(x, 353, 5, 21, "#3a3a54")
    c.r(0, 358, 600, 2, "#4c4c6c").r(650, 358, 250, 2, "#4c4c6c").r(0, 368, 600, 2, "#4c4c6c").r(650, 368, 250, 2, "#4c4c6c")
    c.snow(0, 356, 597, 1).snow(655, 356, 245, 1)
    for x in (597, 647):
        c.b(x, 340, 8, 36, "#5a5068").b(x - 1, 336, 10, 6, "#8a8498").r(x + 1, 331, 6, 5, "#ffd890", True).light(x + 4, 334, 46, "#ffb060", 0.8 if evening else 0.1)
    for x in range(20, 900, 64):
        if not 560 < x < 680:
            c.leaves(x, 377, 20, 7, "#2a3c4a", "#40604c", "#6a8a50")

    for x in (55, 350, 550, 745):
        c.light(x, 170, 120, "#ffb060", 1.0 if evening else 0)
        c.light(x, 232, 70, "#ffb060", 0.55 if evening else 0)
    c.finish(f"main_street_{stage}")


def fixitfast(evening, is_open, season="spring"):
    """The chain at the end of the street. A picture of its own, because it isn't there from the beginning."""
    c = Street(124, 208, evening, 23, season)
    c.b(6, 62, 112, 138, "#c8c4d4").r(7, 63, 110, 3, "#e8e4f0").r(109, 66, 8, 132, "#a8a4b8")
    c.b(2, 56, 120, 8, "#a8343a").snow(3, 53, 118, 4)
    for y in (70, 72):
        c.r(7, y, 110, 1, "#a8a4b8")
    if is_open:
        c.b(8, 82, 108, 30, "#b83238").r(9, 83, 106, 2, "#e0605c")
        c.neon(16, 88, "FIXITFAST", "#fff0e0", 2)
        c.text(38, 104, "NINE MINUTES", "#ffd890", 1, True)
        c.b(12, 122, 58, 72, "#54506a"), c.lit(15, 125, 52, 62, True)
        for i in range(3):                                            # white counters and a clock, everything the same
            c.b(18 + i * 17, 164, 14, 23, "#e8e4f0")
        c.oval(41, 140, 9, 9, LINE, True).oval(41, 140, 8, 8, "#fff8f0", True).line([(41, 140), (41, 134)], LINE).line([(41, 140), (45, 142)], "#b83238")
        c.door(80, 28, 66, "#b83238", always=True)
        for x, y in ((73, 140), (77, 132), (114, 138)):                # balloons, only red ones
            c.line([(x, y + 6), (75 if x < 90 else 113, 176)], "#8a8498").oval(x, y, 5, 6, LINE).oval(x, y, 4, 5, "#d8484a").dot(x - 1, y - 2, "#ffb0a8")
        c.light(62, 96, 70, "#ff8a78", 0.3 if evening else 0)
    else:
        c.b(8, 82, 108, 30, "#8a8498")
        c.b(12, 122, 58, 72, "#54506a").r(15, 125, 52, 62, "#d8c8a8")   # paper on the windows
        for x in (32, 50):
            c.r(x, 125, 1, 62, "#b8a888")
        c.b(18, 142, 46, 24, "#b83238").text(25, 146, "OPENING", "#fff0e0").text(33, 156, "SOON", "#ffd890")
        c.door(80, 28, 66, "#6a6680", glass=False)
        for x in (4, 60, 117):                                        # scaffolding
            c.b(x, 76, 3, 124, "#8a7a5a")
        c.b(2, 116, 120, 4, WOOD).b(2, 76, 120, 4, WOOD)
    c.finish(f"fixitfast_{'open' if is_open else 'soon'}")


def market(evening, season="spring"):
    c = Street(700, 450, evening, 17, season)
    c.sky(150), c.skyline(150)
    for x in range(-10, 710, 30):
        c.leaves(x, 156, 24, 20, "#2a3c4a", "#3c5a4c", "#5c7a50")
    c.r(0, 168, 700, 40, "#2a3444")
    c.tree(30, 196, 32)
    c.block(80, 170, 138, "#7f90a0", "#5a4a5e", 1)
    c.r(82, 134, 166, 64, "#3f4c5e").b(78, 108, 174, 22, NAVY), c.neon(100, 112, "NILLAS PARTS", "#a8e8d0")
    c.awning(82, 131, 166, "#a67c3c")
    c.door(96, 28, 54, "#3f6a58", always=True)
    c.b(137, 148, 104, 46, "#2a3444"), c.lit(140, 151, 98, 36, True)
    for i in range(9):
        c.b(144 + i * 10, 176 - i % 3 * 2, 9, 11 + i % 3 * 2, ("#3b5f8a", "#8a3c4a", "#a98a4a", "#4a6a55")[i % 4])
    c.block(285, 150, 168, "#c0966a", "#7a4450", 3, dark=(1, 10), skip=(21,))
    c.door(347, 26, 46, "#a8504a", glass=False)
    c.block(480, 170, 178, "#7a9080", "#5a4a5e", 3, dark=(0, 12), skip=(21, 22))
    c.door(552, 26, 46, "#7a5248", glass=False)
    c.tree(668, 196, 28)

    c.paving(0, FRONT, 700, 200, "#b09a9c")
    c.r(0, FRONT, 700, 5, "#7c6c78")
    c.paving(0, 250, 100, 60, "#8c7c8c", 16, 8)
    c.oval(340, 350, 150, 26, "#8c7c8c").oval(340, 350, 144, 23, "#c0a8a4").oval(340, 350, 110, 16, "#a08c94").oval(340, 350, 104, 13, "#b8a0a0")
    fallen(c, 0, FRONT + 6, 700, 396, 220)
    c.r(0, 400, 700, 50, "#46644e").r(0, 398, 700, 3, "#7c6c78")
    for x in range(10, 700, 40):
        c.leaves(x, 410 + x % 3 * 4, 24, 10, "#2a3c4a", "#40604c", "#6a8a50")
    for x, y in ((60, 440), (180, 448), (320, 442), (450, 448), (630, 440)):
        c.tree(x, y, 28, 22)
    for x in (90, 300, 424, 500, 632):
        c.pot(x, 212)
    if evening:                                                       # strings of lights over the square
        for x in range(0, 700, 14):
            y = 226 + int(16 * math.sin(x / 700 * math.pi * 4) ** 2)
            c.r(x, y, 14, 1, LINE).r(x + 5, y + 1, 3, 3, "#ffd890", True).light(x + 6, y + 6, 30, "#ffb060", 0.4)
    for x in (85, 265, 465, 665):
        c.light(x, 174, 120, "#ffb060", 1.0 if evening else 0)
    c.light(340, 330, 230, "#ffa070", 0.5 if evening else 0)
    c.finish("market")


def things():
    """Stand-alone pictures. Their bottom centre is where they stand, just like the drawn ones."""
    def make(name, w, h, paint, light=None):
        c = Canvas(w, h, 9)
        paint(c)
        if light:
            c.shine(light)
        c.save(OUT / "town" / f"{name}.png")

    def lamp(c):
        m = c.w // 2
        c.oval(m, 86, 11, 3, (32, 26, 48)).b(m - 5, 79, 11, 8, "#3a3a54").r(m - 2, 26, 4, 54, "#34344e").r(m - 2, 26, 1, 54, "#6a6a8c").b(m - 3, 44, 6, 4, "#3a3a54")
        c.r(m - 13, 24, 27, 3, "#34344e").r(m - 13, 22, 2, 4, "#34344e").r(m + 12, 22, 2, 4, "#34344e").r(m - 1, 8, 2, 18, "#34344e").r(m - 2, 5, 4, 4, "#6a6a8c")
        for x in (m - 18, m + 7):
            c.b(x, 10, 12, 14, "#34344e").r(x + 3, 12, 6, 9, "#ffdf98").r(x + 4, 13, 3, 5, "#fff6d8").b(x - 1, 7, 14, 4, "#34344e")

    def bench(c):
        c.oval(31, 30, 30, 3, (32, 26, 48))
        for x in (5, 52):
            c.b(x, 4, 5, 27, "#34344e")
        c.b(1, 5, 60, 6, WOOD).b(1, 12, 60, 6, "#8a5638").b(0, 20, 62, 7, "#a86c46")

    def bin_(c):
        c.oval(9, 22, 9, 3, (32, 26, 48)).b(2, 5, 14, 18, "#4a5a5e").b(0, 1, 18, 6, "#5a6e70").r(5, 9, 1, 11, "#36444a").r(9, 9, 1, 11, "#36444a").r(12, 9, 1, 11, "#36444a")

    def mailbox(c):
        c.r(7, 18, 4, 18, LINE).b(0, 1, 18, 21, "#d0a04c").r(3, 6, 12, 2, "#5a3f38").b(4, 11, 10, 6, "#3c5488")

    def notice_board(c):                                               # the notes that matter are drawn on top by the game
        c.oval(30, 64, 28, 3, (32, 26, 48))
        for x in (4, 52):
            c.b(x, 8, 5, 57, "#5e4448").r(x + 1, 12, 1, 52, "#8a6a5c")
        c.b(1, 12, 58, 42, WOOD).r(2, 13, 56, 1, "#c08a5c").r(4, 16, 52, 35, "#8a5e40").r(5, 17, 51, 34, "#b98a58")
        for i in range(46):                                            # cork
            c.r(6 + i * 17 % 48, 18 + i * 11 % 32, 1, 1, ("#a87848", "#cda06c")[i % 2])
        for x, y, w, h, tone in ((41, 19, 12, 12, "#d8d0cc"), (30, 35, 12, 13, "#c8d0e0"), (44, 34, 10, 11, "#e0c4c4"), (6, 36, 9, 11, "#d4dcc8")):
            c.r(x + 1, y + 1, w, h, "#7a5238").r(x, y, w, h, tone).r(x + w // 2, y - 1, 2, 2, "#5a7ca0")
            for line in range(3, h - 2, 3):
                c.r(x + 2, y + line, w - 4 - line % 2 * 2, 1, "#8a8090")
        for y in range(6):                                             # a small roof against the rain
            c.r(5 - y, 3 + y, 50 + y * 2, 1, "#4a6a98" if y % 3 else "#6a8ab8")
        c.r(5, 2, 50, 1, LINE).r(0, 9, 60, 2, LINE).r(1, 9, 58, 1, "#34486c")
        c.b(25, 10, 10, 4, "#34344e").r(27, 13, 6, 1, "#ffe8a0")

    def crates(c):
        for x, y, w, h in ((0, 13, 18, 17), (17, 16, 14, 14), (4, 0, 14, 14)):
            c.b(x, y, w, h, "#a87850").r(x + w // 2 - 2, y + 1, 4, h - 2, "#c89868")

    def road_block(c):
        for y in (0, 35, 70):
            c.r(9, y + 18, 4, 18, "#8a8498").b(0, y + 6, 22, 12, "#e8dcd8")
            for x in (2, 12):
                c.r(x, y + 8, 5, 8, "#d06a4a")
            c.oval(11, y + 4, 3, 3, "#f0a050")

    def stall(tone):
        def paint(c):
            c.oval(42, 74, 40, 3, (32, 26, 48))
            for x in (4, 75):
                c.b(x, 8, 5, 66, "#5e4448")
            c.r(9, 20, 66, 34, "#2e2640")
            c.b(1, 50, 82, 24, WOOD)
            for x in range(5, 78, 13):
                c.b(x, 56, 12, 15, "#8a5638")
            for i, x in enumerate(range(0, 84, 12)):
                t = color(tone if i % 2 == 0 else "#e0d4d8")
                c.r(x, 2, 12, 13, t).r(x, 1, 12, 1, shade(t, 0.3)).r(x, 13, 12, 2, shade(t, -0.25)).r(x + 1, 15, 10, 2, shade(t, -0.35))
            c.r(0, 0, 84, 1, LINE)
        return paint

    def flea_table(c):
        c.oval(33, 40, 32, 3, (32, 26, 48)).b(4, 24, 5, 17, "#5e4448").b(57, 24, 5, 17, "#5e4448").b(0, 20, 66, 8, WOOD).r(2, 28, 62, 6, "#7a3c5a").r(2, 33, 62, 1, "#b0688a")
        c.b(5, 9, 8, 12, "#2a2a3c").r(7, 11, 4, 7, "#6aa0e0").b(17, 11, 16, 10, "#a8a8bc").r(20, 10, 10, 2, LINE).b(36, 12, 11, 9, "#a83c40").r(56, 10, 2, 10, "#a8a8bc").b(51, 3, 12, 8, "#d0a04c")

    def bus_stop(c):
        c.oval(48, 62, 46, 3, (32, 26, 48)).b(6, 8, 4, 54, "#5a5a78").b(86, 8, 4, 54, "#5a5a78").b(0, 0, 96, 9, "#4a4a6a")
        c.grad(12, 10, 72, 34, ["#7a8cc0", "#a8b0d0"]).b(16, 13, 26, 30, "#e0dce8").b(64, 13, 16, 28, "#d07a5a")
        for i in range(6):
            c.line([(19 + i * 3, 17), (24 + i * 2, 26 + i), (20 + i * 3, 38)], ("#8aa870", "#6a9ad0", "#d08a6a")[i % 3])
        c.b(14, 48, 68, 5, WOOD).r(20, 53, 3, 8, LINE).r(74, 53, 3, 8, LINE)

    def christmas_tree(c):
        c.oval(40, 124, 26, 4, (32, 26, 48)).b(36, 108, 9, 17, "#5e4448")
        for i in range(5):                                             # five layers, the widest at the bottom
            half, y = 36 - i * 6, 84 - i * 18
            for row in range(26):
                k = max(1, half * (row + 3) // 28)
                c.r(40 - k - 1, y + row, k * 2 + 2, 1, LINE)
                c.r(40 - k, y + row, k * 2, 1, ("#2c4a48", "#38604e", "#4c7a56")[0 if row > 21 else 1 if row > 8 else 2])
            c.r(40 - half + 2, y + 24, half * 2 - 4, 1, SNOW)
        for i in range(26):
            y = 14 + i * 4
            k = max(2, (y - 6) // 4)
            c.r(40 - k + (i * 29) % (k * 2), y, 3, 3, ("#ffd890", "#ff8a78", "#90c8ff")[i % 3], True)
        c.r(38, 2, 5, 9, "#ffe8a0", True).r(36, 5, 9, 3, "#ffe8a0", True)

    def christmas_stall(c):
        stall("#a8343a")(c)
        for x in range(0, 84, 3):                                      # snow on the roof, and lights below it
            c.r(x, 0, 3, 3 + x % 5 // 2, SNOW)
        for i, x in enumerate(range(4, 82, 7)):
            c.r(x, 18 + (i % 2) * 2, 2, 2, ("#ffd890", "#ff8a78", "#90c8ff")[i % 3], True)
        c.b(14, 40, 9, 11, "#b8864c").b(27, 37, 5, 14, "#e8dcc8").r(29, 34, 1, 3, "#ffd890").b(37, 42, 12, 9, "#5a7a50").r(42, 42, 2, 9, "#e8c060").b(55, 40, 13, 11, "#a8343a").r(61, 40, 2, 11, "#e8dcc8")

    def fountain(c):                                                   # on the ring in the middle of the square
        stone, dark = "#9a90a8", "#6e6480"
        c.oval(38, 47, 37, 5, (32, 26, 48))
        c.oval(38, 38, 37, 11, LINE).oval(38, 37, 36, 10, stone).oval(38, 36, 31, 7, LINE).oval(38, 36, 30, 6, "#4a86c0")
        c.r(2, 38, 72, 6, LINE).r(3, 38, 70, 5, dark).oval(38, 43, 35, 5, dark).oval(38, 36, 36, 10, stone).oval(38, 35, 31, 7, LINE).oval(38, 35, 30, 6, "#4a86c0")
        for x in range(10, 68, 7):
            c.r(x, 45 - abs(x - 38) // 12, 1, 3, "#544c66")
        c.b(34, 16, 9, 20, stone).r(35, 17, 2, 18, "#b8b0c4")
        c.oval(38, 16, 16, 4, LINE).oval(38, 15, 15, 3, stone).oval(38, 15, 11, 2, "#7ab8e4")
        c.b(36, 6, 5, 9, stone).r(37, 7, 1, 7, "#b8b0c4")
        for side in (-1, 1):                                           # water over the edge, and from the top
            for i, (dx, y, h) in enumerate(((3, 4, 9), (13, 17, 16), (10, 18, 17))):
                c.r(38 + side * dx, y, 1, h, "#cfeaf8", True)
        c.r(37, 1, 3, 4, "#cfeaf8", True)
        for x, y in ((22, 36), (52, 37), (30, 39), (46, 34), (16, 34), (60, 35)):
            c.r(x, y, 4, 1, "#a8d8f0", True)

    def town_clock(c):                                                 # the hands are drawn by the game
        iron = "#2c4a48"
        c.oval(18, 91, 13, 3, (32, 26, 48)).b(15, 30, 7, 56, iron).r(16, 31, 2, 54, "#567a74")
        c.b(9, 84, 19, 6, iron).b(12, 78, 13, 7, iron).b(13, 44, 11, 4, iron)
        c.oval(18, 18, 17, 17, LINE).oval(18, 18, 16, 16, "#d0a04c").oval(18, 18, 14, 14, LINE).oval(18, 18, 13, 13, "#f4ead0", True)
        for x, y, w, h in ((18, 6, 1, 3), (18, 28, 1, 3), (6, 18, 3, 1), (28, 18, 3, 1)):
            c.r(x, y, w, h, "#5a3f38")

    def radio_mast(c):
        steel, light = "#8a8498", "#b8b2c4"
        for y in range(8, 52):                                         # two legs that lean towards each other
            half = 2 + (y - 8) * 7 // 44
            c.r(12 - half, y, 1, 1, light).r(12 + half, y, 1, 1, steel)
        for i, y in enumerate(range(12, 50, 6)):
            half, below = 2 + (y - 8) * 7 // 44, 2 + (y - 2) * 7 // 44
            c.r(12 - half, y, half * 2 + 1, 1, steel)
            c.line([(12 - half, y), (12 + min(below, 9), min(51, y + 6))] if i % 2 else [(12 + half, y), (12 - min(below, 9), min(51, y + 6))], steel)
        c.r(12, 1, 1, 9, light).r(9, 4, 7, 1, light).r(12, 0, 1, 2, "#ff6a5a", True)

    def rowboat(c):                                                    # on the lake, with the jetty behind it
        c.r(0, 6, 11, 24, LINE)
        for i, y in enumerate(range(7, 30, 4)):
            c.r(1, y, 9, 3, "#8a5638" if i % 2 else "#a86c46")
        c.oval(33, 18, 22, 3, "#3f6ea6")
        for row, (left, width) in enumerate(((11, 44), (12, 42), (13, 40), (14, 38), (16, 34), (18, 30), (21, 24))):
            c.r(left, 9 + row, width, 1, LINE).r(left + 1, 9 + row, width - 2, 1, ("#7a2c34", "#d0483e", "#d0483e", "#e8dcc8", "#c03c38", "#a8343a", LINE)[row])
        c.r(22, 7, 6, 2, "#a86c46").r(38, 7, 6, 2, "#a86c46").line([(26, 8), (47, 2)], "#c89868").b(46, 0, 6, 4, "#c89868").line([(8, 9), (13, 10)], "#e8dcc8")

    def radio_sign(is_on):                                             # above the door of the bar
        def paint(c):
            c.b(0, 0, 37, 12, "#3a2030" if is_on else "#34344e").text(4, 3, "RADIO", "#ff8a78" if is_on else "#6e6480", 1, is_on)
            c.r(30, 4, 4, 4, "#ff5a4a" if is_on else "#54506a", is_on)
        return paint

    make("radio_sign_on", 37, 12, radio_sign(True)), make("radio_sign_off", 37, 12, radio_sign(False))
    make("fountain", 76, 53, fountain), make("town_clock", 37, 95, town_clock), make("radio_mast", 25, 52, radio_mast), make("rowboat", 57, 30, rowboat)
    make("christmas_stall", 84, 77, christmas_stall)
    make("christmas_tree", 80, 129, christmas_tree)
    make("bus_stop", 96, 65, bus_stop)
    make("lamp", 40, 90, lamp), make("bench", 62, 34, bench), make("bin", 18, 25, bin_), make("mailbox", 18, 37, mailbox), make("notice_board", 60, 68, notice_board)
    make("crates", 32, 31, crates), make("road_block", 22, 106, road_block)
    make("your_stall", 84, 77, stall("#3c5488")), make("empty_stall", 84, 77, stall("#7a7488")), make("flea_table", 66, 43, flea_table)


JOBS = [(main_street, e, s) for e in (False, True) for s in range(4)] + [(fixitfast, e, o) for e in (False, True) for o in (False, True)] + [(market, False), (market, True), (things,)]
for name in ("summer", "autumn", "winter"):
    JOBS += [(main_street, e, s, name) for e in (False, True) for s in range(4)] + [(market, e, name) for e in (False, True)]
JOBS += [(fixitfast, e, True, "winter") for e in (False, True)]


def run(job):
    job[0](*job[1:])


if __name__ == "__main__":
    wanted = sys.argv[1:]
    with Pool(6) as pool:
        pool.map(run, [j for j in JOBS if not wanted or j[0].__name__ in wanted])
