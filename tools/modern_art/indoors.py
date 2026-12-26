"""What the rooms are built from: walls, floor, doors, windows, furniture, and the light from the lamps.
A room is 384x190, and one pixel is three on the screen. Everything is seen straight from the front, in the scale of the people."""
import copy
import math

from canvas import BAYER, FONT, OUT, Image, mix
from soft import Soft, ell, poly, rect, stroke, tone

W, H, B = 384, 190, 146                                              # B = where the wall meets the floor
GLASS = (53, 33, 68, 47)                                             # the panes of the window in the shop
PINE, MID, DARKWOOD = "#bb7c4a", "#a3663f", "#8f5638"
SEASONS = ("spring", "summer", "autumn", "winter")
DAY = ((0.50, 0.43, 0.56), (1.03, 0.89, 0.80))                       # the colours in the shadows, and right below a lamp
EVENING = ((0.40, 0.335, 0.47), (1.02, 0.86, 0.76))

# Sky from the top and down, clouds, hills, their light side, grass, water, and three greens for the trees.
VIEWS = {
    "spring": ("#82bae6", "#d8ebf0", "#ffffff", "#86aa8a", "#9cbc94", "#83ad63", "#74acd4", "#4c8250", "#6a9c56", "#8cb866"),
    "summer": ("#62aae8", "#cfe8f4", "#ffffff", "#74a078", "#8ab482", "#72a44e", "#5ca4d8", "#3a7444", "#549048", "#74ac54"),
    "autumn": ("#8fb0cc", "#eee0cc", "#f4ece4", "#a89a78", "#bcae84", "#a89c58", "#7c9cb4", "#a4502c", "#cc7434", "#e8a044"),
    "winter": ("#a4b8d0", "#e4e8f0", "#f4f6fa", "#b4c0d0", "#ccd6e2", "#e6ecf4", "#b4cce0", "#8c9cb0", "#c4d0de", "#f2f6fa"),
}


class Room(Soft):
    def __init__(self, seed, evening=False, season="spring"):
        super().__init__(W, H, seed)
        self.evening, self.season = evening, season
        self.lamps, self.shine, self.sun = [], [], []
        self.glass = None                                            # x, y, w, h of what is seen through the window
        self.pane = set()                                            # other glass, that only gets a bit darker
        self.front = set()                                           # what stands in front of the glass

    @property
    def time(self):
        """The end of the file name. Rooms without a window look the same all day."""
        return "_evening" if self.evening and self.glass else ""

    # --- Walls and floor ---

    def bricks(self, x0, x1, y0, y1, c):
        self.r(x0, y0, x1 - x0, y1 - y0, tone(c, 0.13))
        for row, y in enumerate(range(y0 + 1, y1, 6)):
            for x in range(x0 - (row % 2) * 8, x1, 16):
                a, b = max(x, x0), min(x + 15, x1)
                if b > a: self.r(a, y, b - a, min(5, y1 - y), tone(c, self.rnd.choice((0, 0, -0.05, 0.05, -0.08))))
        return self

    def shell(self, wall, brick, wood=DARKWOOD, floor="#9c6340", beam="#6b3f33", rail=108, x0=0, x1=W):
        w = x1 - x0
        self.r(x0, 0, w, B, wall).r(x0, 0, w, 7, beam).grain(x0, 1, w, 5, beam, 10).r(x0, 7, w, 1, tone(beam, -0.55)).r(x0, 8, w, 2, tone(wall, -0.2))
        for _ in range(w // 60):
            x, y = x0 + self.rnd.randrange(w - 8), 12 + self.rnd.randrange(88)
            self.r(x, y, 4, 1, tone(wall, -0.12)).r(x + 2, y + 1, 3, 1, tone(wall, -0.09))
        self.bricks(x0, x1, rail + 5, B, brick)
        self.r(x0, rail, w, 5, wood).r(x0, rail, w, 1, tone(wood, 0.28)).r(x0, rail - 1, w, 1, tone(wood, -0.5)).r(x0, rail + 5, w, 1, tone(wood, -0.5))
        self.dim(rect(x0, rail + 6, w, 2, 0), 0.22)
        skirt = tone(wood, -0.12)
        self.r(x0, B - 5, w, 5, skirt).r(x0, B - 5, w, 1, tone(skirt, 0.22)).r(x0, B - 6, w, 1, tone(skirt, -0.5))
        y, i = B, 0
        while y < H:
            h, base = 6 + i, tone(floor, self.rnd.choice((0, 0.03, -0.04)))
            self.r(x0, y, w, h, base).r(x0, y, w, 1, tone(base, 0.12)).r(x0, y + h - 1, w, 1, tone(base, -0.42))
            for x in range(x0 + 30 + (i * 67) % 110, x1 - 8, 128): self.line([(x + h // 2, y), (x, y + h - 2)], tone(base, -0.36))
            for _ in range(w // 64):
                l = self.rnd.randrange(6, 22)
                self.r(x0 + self.rnd.randrange(w - l), y + 2 + self.rnd.randrange(max(1, h - 4)), l, 1, tone(base, self.rnd.choice((-0.1, -0.07, 0.05))))
            y += h; i += 1
        return self.r(x0, B, w, 1, tone(floor, -0.6)).dim(rect(x0, B + 1, w, 2, 0), 0.2)

    def bare(self, x, y, rows, wall, c="#a86450"):
        """Bricks where the plaster has fallen off. rows = (how far in, how wide)."""
        m = set()
        for i, (l, w) in enumerate(rows): m |= rect(x + l, y + i * 6, w, 6, 0)
        for p in {(px + dx, py + dy) for px, py in m for dx in (-1, 0, 1) for dy in (-1, 0, 1)} - m: self.dot(*p, tone(wall, -0.22))
        for i, (l, w) in enumerate(rows):
            self.r(x + l, y + i * 6, w, 6, tone(c, 0.2))
            for bx in range(x - (i % 2) * 7, x + l + w, 14):
                a, b = max(bx, x + l), min(bx + 13, x + l + w)
                if b - a > 1: self.r(a, y + i * 6, b - a, 5, tone(c, self.rnd.choice((0, -0.06, 0.05))))
        return self

    # --- Small things ---

    def board(self, x, y, w, h, t=PINE, r=1):
        self.box(x, y, w, h, t, r, light=0.24)
        return self.grain(x + 3, y + 2, w - 6, h - 4, t) if h > 6 and w > 12 else self

    def potted(self, x, y, r=6, pot="#bd6a44"):
        self.paint(ell(x, y - 9, r, r * 0.8) | ell(x - r * 0.7, y - 8, r * 0.6, r * 0.5) | ell(x + r * 0.7, y - 8, r * 0.6, r * 0.5), "#4a7f45", light=0.25)
        for dx, dy in ((-3, -11), (0, -12), (3, -10), (-2, -8), (4, -8)): self.paint({(x + dx, y + dy), (x + dx + 1, y + dy)}, "#79ab52", None, 0.2, 0)
        return self.paint(poly([(x - 4, y - 5), (x + 5, y - 5), (x + 3, y), (x - 2, y)]), pot).box(x - 5, y - 7, 11, 4, tone(pot, 0.12))

    def big_plant(self, x, y, pot="#7c6a8c"):
        """Stands on the floor, up to the waist of a person or a bit more."""
        self.ground(x - 9, 18, y - 1, 3)
        for dx, dy, w in ((-13, -34, 5), (12, -36, 5), (-7, -44, 5), (7, -46, 5), (0, -50, 5), (-15, -24, 4), (15, -25, 4)):
            self.paint(stroke([(x, y - 14), (x + dx * 0.6, y + dy * 0.75), (x + dx, y + dy)], 2, w), "#467a48" if dx % 2 else "#5a9250", light=0.25)
        return self.paint(poly([(x - 9, y - 16), (x + 10, y - 16), (x + 7, y), (x - 6, y)]), pot).box(x - 11, y - 18, 23, 5, tone(pot, 0.1))

    def books(self, x, y, sizes):
        for i, (h, t) in enumerate(sizes): self.box(x + i * 4, y - h, 5, h + 1, t, 0)
        return self

    def shelf(self, x, y, w):
        self.cast(x + 1, y + 1, w - 1, 4)
        for i in (x + 5, x + w - 9): self.box(i, y + 4, 4, 6, "#7d4a30", 0)
        return self.box(x, y, w, 5, MID, 1, light=0.3)

    def picture(self, x, y, w, h, kind=0):
        self.cast(x, y, w, h).box(x, y, w, h, "#6a3f2f", light=0.3)
        x, y, w, h = x + 3, y + 3, w - 6, h - 6
        if kind == 0:                                                # a phone
            self.r(x, y, w, h, "#3a7290").r(x + w // 2 - 3, y + 3, 6, h - 7, "#a8d8e0").r(x + w // 2 - 1, y + 5, 2, h - 13, "#3a7290")
        elif kind == 1:                                              # the lake in the evening
            self.r(x, y, w, h, "#d0887c").r(x, y + h // 3, w, h // 3, "#eab080").r(x, y + h * 2 // 3, w, h - h * 2 // 3, "#4a6a94").paint(ell(x + w / 2, y + h * 2 // 3, 3, 3) & rect(x, y, w, h * 2 // 3, 0), "#fff0c0", None, 0, 0)
        else:                                                        # a cup
            self.r(x, y, w, h, "#efe2cc").box(x + w // 2 - 4, y + h // 2 - 2, 8, 7, "#b05a48").r(x + w // 2 - 1, y + h // 2 - 6, 1, 3, "#c0a890")
        return self

    def notes(self, x, y):
        self.cast(x, y, 44, 34).box(x, y, 44, 34, MID, light=0.3).r(x + 3, y + 3, 38, 28, "#d8a268")
        for nx, ny, nw, nh, t, pin in ((6, 6, 9, 11, "#f3e8d6", "#c0503f"), (19, 8, 10, 15, "#f3e8d6", "#4a7ca8"), (32, 6, 7, 8, "#f0d272", "#c0503f"), (32, 19, 7, 9, "#e8c8b4", "#5a9458")):
            nx, ny = x + nx, y + ny
            self.dim(rect(nx + 1, ny + 1, nw, nh, 0), 0.2).r(nx, ny, nw, nh, t)
            for i in range(3, nh - 1, 3): self.r(nx + 2, ny + i, nw - 4, 1, tone(t, -0.32))
            self.r(nx + nw // 2, ny - 1, 1, 2, pin)
        return self

    def tools(self, x, y):
        """A board with screwdrivers, pliers and tape."""
        self.cast(x, y, 40, 34).box(x, y, 40, 34, "#cf9660", 1, light=0.25)
        for yy in range(y + 4, y + 32, 4):
            for xx in range(x + 4, x + 38, 4): self.dot(xx, yy, tone("#cf9660", -0.22))
        for i, t in ((5, "#4a7ca8"), (11, "#c0503f")): self.box(x + i - 1, y + 4, 5, 10, t, 1).box(x + i, y + 13, 3, 10, "#c8ccd4", 0)
        self.paint(stroke([(x + 20, y + 5), (x + 23, y + 12)], 2.6) | stroke([(x + 26, y + 5), (x + 23, y + 12)], 2.6), "#c0c6d0")
        for i in (20, 27): self.paint(stroke([(x + 23, y + 14), (x + i, y + 24)], 2.6), "#c0503f")
        return self.paint(ell(x + 33, y + 10, 4, 4) - ell(x + 33, y + 10, 1.6, 1.6), "#e2bc4e")

    def carton(self, x, y, w, h):
        return self.box(x, y, w, h, "#c08a54", 1, light=0.3).r(x + w // 2 - 2, y + 1, 4, 5, "#dcb27c").r(x + 3, y + h - 7, 5, 4, "#f0e4d0")

    def sign(self, x, y, words, w, c="#454064", ink="#f2e8da"):
        return self.box(x, y, w, 13, c, 2, light=0.2).text(x + 4, y + 3, words, ink)

    def neon(self, x, y, words, c, size=1, back="#2a2438"):
        """Glowing letters on a dark board."""
        w = sum(len((FONT.get(ch) or ["...."])[0]) + 1 for ch in words) * size - size
        self.cast(x - 7, y - 6, w + 14, 7 * size + 12, 3).box(x - 7, y - 6, w + 14, 7 * size + 12, back, 2)
        at = x
        for ch in words:
            rows = FONT.get(ch) or ["...."]
            for j, row in enumerate(rows):
                for i, on in enumerate(row):
                    if on not in " .": self.r(at + i * size, y + j * size, size, size, c, True)
            at += (len(rows[0]) + 1) * size
        lit = [(px, py) for py in range(y - 1, y + 7 * size + 1) for px in range(x - 1, x + w + 1) if (px, py) not in self.glow
               and any((px + dx, py + dy) in self.glow for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)))]
        for p in lit: self.dot(*p, mix(back, c, 0.35))
        self.glow.update(lit)
        self.shine.append((x + w / 2, y + 4 * size, w * 0.8 + 14, 0.5))
        return self

    # --- Furniture ---

    def chair(self, x, c="#b96a5b", metal="#6c7080"):
        """From the front."""
        self.ground(x, 25, B + 4, 3)
        for lx in (x + 3, x + 19): self.box(lx, 118, 3, 16, metal, 0)
        self.box(x, 112, 25, 13, c, 2, light=0.25)
        for lx in (x + 1, x + 20): self.box(lx, 133, 4, B - 129, metal, 0)
        return self.paint(poly([(x + 2, 128), (x + 23, 128), (x + 25, 133), (x, 133)]), tone(c, 0.12), light=0.3).box(x - 1, 132, 27, 4, tone(c, -0.12), 1)

    def side_chair(self, x, side, y, c):
        """From the side, below somebody who sits at x. The seat is 11 pixels up, and side is where the back is: -1 left, 1 right."""
        back = x - 11 if side < 0 else x + 7
        self.ground(x - 9, 18, y - 1, 2)
        for lx in (x - 8, x + 6): self.box(lx, y - 10, 3, 10, "#5a3a34", 0)
        return self.box(back, y - 36, 4, 28, tone(c, -0.12), 1).box(x - 10, y - 12, 21, 5, c, 1, light=0.3)

    def table(self, x, y, c=PINE):
        """A small round one, seen from the front."""
        self.ground(x - 9, 18, y - 1, 3).box(x - 2, y - 19, 4, 17, "#5a3a34", 0).box(x - 8, y - 4, 16, 4, "#5a3a34", 1)
        return self.box(x - 17, y - 23, 34, 5, c, 2, light=0.3)

    def door(self, x, c="#44689e", glass=True, frame=DARKWOOD):
        """42 wide. A grown-up reaches a bit above four fifths of it."""
        self.cast(x + 3, 71, 40, 75).box(x, 70, 42, 77, frame).box(x + 4, 74, 34, 73, c, 0).box(x + 9, 80, 24, 27, tone(c, -0.2), 0)
        if glass:
            self.r(x + 12, 83, 18, 21, "#b7d6e4", True)
            self.pane |= rect(x + 12, 83, 18, 21, 0)
            for px, py in poly([(x + 12, 99), (x + 12, 92), (x + 21, 83), (x + 27, 83)]) | poly([(x + 15, 104), (x + 30, 89), (x + 30, 93), (x + 19, 104)]): self.dot(px, py, "#e4f1f4", True)
        else:
            self.r(x + 11, 82, 20, 1, tone(c, -0.4)).r(x + 11, 104, 20, 1, tone(c, 0.25))
        self.box(x + 9, 113, 24, 28, tone(c, -0.09), 0).r(x + 11, 115, 20, 1, tone(c, -0.4)).r(x + 11, 138, 20, 1, tone(c, 0.25))
        self.box(x + 32, 108, 5, 10, "#c9ccd2").box(x + 28, 110, 7, 4, "#dfe2e6")
        mat = "#bf8a4e"
        self.dim(poly([(x - 1, 154), (x + 44, 154), (x + 48, 162), (x - 5, 162)]), 0.22).paint(poly([(x + 2, 152), (x + 42, 152), (x + 46, 160), (x - 2, 160)]), mat)
        return self.r(x + 4, 154, 36, 1, tone(mat, -0.25)).r(x + 2, 157, 40, 1, tone(mat, -0.25))

    def rug(self, x, w, c="#96483f", line="#dba36a"):
        def shape(d): return poly([(x + 12 + d, 163 + d * 0.5), (x + w - 12 - d, 163 + d * 0.5), (x + w - d, 181 - d * 0.6), (x + d, 181 - d * 0.6)])
        self.dim(poly([(x + 10, 165), (x + w - 9, 165), (x + w + 3, 183), (x - 1, 183)]), 0.2)
        return self.paint(shape(0), c, light=0.12).paint(shape(3), line, None, 0, 0).paint(shape(5), tone(c, 0.12), None, 0, 0)

    def monitor(self, x, y, h=24):
        """x, y = the top left corner. It stands 5 pixels below the screen."""
        self.dim(ell(x + 18, y + h + 6, 11, 2), 0.25).paint(ell(x + 18, y + h + 5, 7, 1.8), "#4a4a58").box(x + 15, y + h - 2, 6, 7, "#4a4a58", 0)
        self.box(x, y, 37, h, "#3c3c4a", 1, light=0.25).r(x + 2, y + 2, 33, h - 4, "#2f5a88", True).r(x + 2, y + 2, 33, 2, "#5a9ad0", True)
        for i, k in enumerate((15, 21, 11, 18)[:(h - 9) // 3]): self.r(x + 5, y + 7 + i * 3, k, 1, "#a8dcf8", True)
        self.r(x + 27, y + 8, 5, h - 15, "#f0b878", True)
        self.shine.append((x + 18, y + h * 2 // 3, 28, 0.22))
        return self

    def keyboard(self, x, y):
        t = "#d8d0c8"
        return self.paint(poly([(x + 2, y), (x + 23, y), (x + 24, y + 3), (x, y + 3)]), t, -0.45, 0.1, 0.1).r(x + 3, y + 1, 18, 1, "#a8a0a4").box(x + 26, y, 4, 3, t, 0, line=-0.45)

    # --- The window ---

    def window(self, ox=0, wood=MID, awning="#5f82b4", up=0, sill=True, size=GLASS[2:]):
        """Towards the road, the fence and the park. ox = how far to the right of the one in the shop, up = how much higher above the street.
        size = how big the glass is. The game has to know it too, see RoomPicture."""
        x0, y0, (w, h) = GLASS[0] + ox, GLASS[1], size
        bar = x0 + (w - 6) // 2
        x1, y1 = x0 + w, y0 + h
        self.glass = (x0, y0, w, h)
        self.cast(x0 - 4, 29, w + 8, h + 9).board(x0 - 5, 28, w + 10, h + 9, wood).r(x0 - 1, y0 - 1, w + 2, h + 1, tone(wood, -0.6))
        high, low, cloud, hill, hill_light, grass, water, tree, tree_mid, tree_light = VIEWS[self.season]

        def out(m, t):
            for x, y in m:
                if x0 <= x < x1 and y0 <= y < y1: self.dot(x, y, t, True)
        for y in range(y0, 62 + up): out(rect(x0, y, w, 1, 0), mix(high, low, min(1, (y - y0) // 4 * 4 / (28 + up))))
        for x, y in ((5, 47), (46, 44)):
            x += x0
            out(ell(x + 8, y, 8, 3) | ell(x + 6, y - 2, 4, 4) | ell(x + 11, y - 1, 4, 3), cloud); out(rect(x + 1, y + 2, 14, 1, 0), tone(cloud, -0.12))
        for x, r in ((1, 9), (17, 7), (33, 10), (49, 8), (65, 9), (80, 7)): out(ell(x0 + x, 62 + up, r, 7), hill); out(ell(x0 + x - 1, 60 + up, r * 0.6, 4), hill_light)
        out(rect(x0, 62 + up, w, 20, 0), grass); out(ell(x0 + 27, 65 + up, 12, 2.2), water); out(rect(x0 + 21, 64 + up, 8, 1, 0), tone(water, 0.5))
        for x, y, r in ((11, 55, 9), (w - 13, 53, 10)):
            x, y = x + x0, y + up
            out(rect(x - 1, y + 6, 3, 9, 0), "#7c5a48"); out(ell(x, y, r, r * 0.8), tree); out(ell(x - 1, y - 2, r * 0.75, r * 0.5), tree_mid); out(ell(x - 3, y - 4, r * 0.4, r * 0.25), tree_light)
        for x in range(x0 + 1, x1, 5): out(rect(x, 65 + up, 1, 6, 0), "#5a5266")
        out(rect(x0, 67 + up, w, 1, 0), "#5a5266"); out(rect(x0, 71 + up, w, 2, 0), "#eef2f8" if self.season == "winter" else "#d6b8ae"); out(rect(x0, 73 + up, w, 20, 0), "#7c7488")
        for x in range(x0 + 4, x1, 15): out(rect(x, 76 + up, 7, 1, 0), "#efe2c4")
        if self.evening: self._sunset(up)
        if awning:
            for i in range(w // 9 + 1):
                t = awning if i % 2 == 0 else "#f6f0ea"
                out(rect(x0 + i * 9, y0, 9, 5, 0) | ell(x0 + 4.5 + i * 9, 38, 4.3, 2.4), mix(t, "#4a3a64", 0.55) if self.evening else t)
        self.board(bar, 30, 6, h + 6, wood)
        self.front |= rect(bar, 30, 6, h + 6, 0)
        if sill: self.board(x0 - 10, y1 + 3, w + 20, 7, wood).dim(rect(x0 - 7, y1 + 10, w + 15, 2, 0), 0.16)
        if not self.evening: self.sun += [(x0 + 1, bar), (bar + 6, x1)]
        return self

    def _sunset(self, up):
        x0, y0, w, h = self.glass
        for y in range(y0, y0 + h):
            t = (y - y0) / h
            for x in range(x0, x0 + w):
                self.px[y][x] = tuple(min(255, int(v * q)) for v, q in zip(self.px[y][x][:3], (0.50 + 0.42 * t, 0.36 + 0.2 * t, 0.62 + 0.02 * t))) + (255,)
        for x in (x0 + 22, x0 + 65):                                 # lamps along the road
            for y in range(63 + up, min(73 + up, y0 + h)): self.px[y][x] = (52, 40, 62, 255)
            for dx, dy in ((0, 0), (1, 0), (0, 1), (1, 1), (-1, 0), (0, -1)):
                if x + dx < x0 + w: self.px[62 + up + dy][x + dx] = (255, 220, 140, 255)

    # --- Light ---

    def lamp(self, x, c="#564852", power=1.0):
        self.lamps.append((x, power))
        self.r(x, 0, 1, 11, "#33242c").box(x - 3, 9, 7, 5, "#4c4048", 2)
        self.paint({(px, py) for px, py in ell(x + 0.5, 20, 15, 8.5) if py < 19}, c, light=0.25)
        return self.paint(ell(x + 0.5, 19, 13.5, 1.8), "#ffd284", None, 0, 0, True).paint(ell(x + 0.5, 20, 3, 2.2), "#fff6d2", None, 0, 0, True)

    def light_at(self, x, y):
        """0 = the purple dusk of the room, 1 = right below a lamp."""
        k = 0.0
        for lx, power in self.lamps:                                 # a cone that gets wider and weaker on its way down
            wide = 20 + max(0, y - 18) * 0.5
            k = max(k, k * 0.55 + power * math.exp(-((x - lx) / wide) ** 2 - (max(0, y - 22) / 98) ** 2) * min(1, max(0, (y - 12) / 9)))
        for sx, sy, r, power in self.shine:
            if abs(x - sx) < r and abs(y - sy) < r: k += power * max(0, 1 - math.hypot(x - sx, (y - sy) * 1.15) / r)
        if y >= B:
            for lx, power in self.lamps: k += 0.34 * power * math.exp(-((x - lx) / 46) ** 2 - ((y - 164) / 15) ** 2)
        for a, b in self.sun:                                        # the light from the window, on the wall and on the floor
            if self.glass[1] + self.glass[3] + 12 <= y < B and a <= x + (y - 90) * 0.3 < b: k += 0.13
            if B + 6 <= y < B + 22 and a + 22 <= x + (y - 90) * 0.55 < b + 20: k += 0.34
        return min(1, k)

    def mood(self, colors=None, x0=0, x1=W, dust=12):
        """Puts the room in the light of its lamps, in few steps with soft dots between them."""
        cold, warm = colors or (EVENING if self.evening else DAY)
        middle, half = (x0 + x1) / 2, (x1 - x0) / 2
        for y in range(H):
            down = 1 - (0.12 + 0.2 * (y - B) / (H - B) if y >= B else 0) - (0.1 if y < 9 else 0)
            for x in range(x0, x1):
                p = self.px[y][x]
                if (x, y) in self.glow:
                    if (x, y) in self.pane:
                        q = (0.46, 0.38, 0.62) if self.evening else (0.8, 0.8, 0.88)
                        self.px[y][x] = tuple(int(v * k) for v, k in zip(p[:3], q)) + (255,)
                    continue
                l = max(0, self.light_at(x, y) - max(0, abs(x - middle) / half - 0.62) * 0.55)
                l = min(9, int(l * 9 + (BAYER[y % 4][x % 4] + 0.5) / 16)) / 9
                self.px[y][x] = tuple(min(255, int(v * (a + (b - a) * l) * down)) for v, a, b in zip(p[:3], cold, warm)) + (255,)
        for _ in range(dust):
            x, y = self.rnd.randrange(x0 + 8, x1 - 8), self.rnd.randrange(34, 118)
            if (x, y) not in self.glow: self.px[y][x] = mix(self.px[y][x], "#ffe9b0", 0.5) + (255,)
        return self

    # --- Saving ---

    def save_room(self, name):
        self.save(OUT / "rooms" / f"{name}{self.time}.png")

    def save_window(self, name):
        """The view in another season is laid on top of the room, and then comes the snow, and what stands in front of the glass."""
        x0, y0, w, h = self.glass
        if self.season == "spring":
            front = Image(w, h)
            for x, y in self.front:
                if x0 <= x < x0 + w and y0 <= y < y0 + h: front.px[y - y0][x - x0] = self.px[y][x]
            front.save(OUT / "rooms" / f"{name}_front{self.time}.png")
        else:
            view = Image(w, h)
            for y in range(h): view.px[y] = self.px[y0 + y][x0:x0 + w]
            view.save(OUT / "rooms" / f"{name}_window{self.time}_{self.season}.png")

    def save_piece(self, name, draw, x, y, w, h, colors=None):
        """Something that stands in front of a person, like a counter. It is drawn on a copy of the room, so it gets the same light,
        and only what changed is saved. Call it before mood()."""
        room = copy.deepcopy(self)
        before = [row[:] for row in room.px]
        draw(room)
        after = [row[:] for row in room.px]
        room.mood(colors, dust=0)
        part = Image(w, h)
        for yy in range(y, y + h):
            for xx in range(x, x + w):
                if after[yy][xx] != before[yy][xx]: part.px[yy - y][xx - x] = room.px[yy][xx]
        part.save(OUT / "rooms" / f"{name}{self.time}.png")
