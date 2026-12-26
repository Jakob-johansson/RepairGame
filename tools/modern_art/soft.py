"""A calmer way to draw: whole shapes with rounded corners, an outline in a dark version of their own colour,
and smooth light without any dots. Everything is seen straight from the front."""
import math

from canvas import Canvas, mix

DARK, WARM = "#26141f", "#ffdca4"


def tone(c, t):
    """Darker goes towards a warm purple, lighter towards yellow. That is what makes the colours feel soft."""
    return mix(c, DARK, -t) if t < 0 else mix(c, WARM, t)


def rect(x, y, w, h, r=1):
    out = set()
    for yy in range(h):
        d = min(yy, h - 1 - yy)
        cut = (0, 0) if r == 0 else (max(0, r - d) if r < 3 else (3, 1, 1, 0)[d] if d < 4 else 0, 0)
        for xx in range(cut[0], w - cut[0]): out.add((x + xx, y + yy))
    return out


def poly(points):
    out, ys = set(), [p[1] for p in points]
    for y in range(math.floor(min(ys)), math.ceil(max(ys)) + 1):
        xs = []
        for (x0, y0), (x1, y1) in zip(points, points[1:] + points[:1]):
            if min(y0, y1) <= y + 0.5 < max(y0, y1): xs.append(x0 + (x1 - x0) * (y + 0.5 - y0) / (y1 - y0))
        xs.sort()
        for a, b in zip(xs[::2], xs[1::2]): out.update((x, y) for x in range(round(a), round(b)))
    return out


def ell(cx, cy, rx, ry):
    return {(x, y) for y in range(int(cy - ry) - 1, int(cy + ry) + 2) for x in range(int(cx - rx) - 1, int(cx + rx) + 2)
            if ((x + 0.5 - cx) / rx) ** 2 + ((y + 0.5 - cy) / ry) ** 2 <= 1}


def stroke(points, w=2, end=None):
    """A bent line. end = the width at the last point."""
    end = w if end is None else end
    total = sum(math.dist(a, b) for a, b in zip(points, points[1:])); out, gone = set(), 0
    for a, b in zip(points, points[1:]):
        n = max(1, int(math.dist(a, b) * 3))
        for i in range(n + 1):
            t = i / n; k = (gone + math.dist(a, b) * t) / max(0.01, total); r = (w + (end - w) * k) / 2
            x, y = a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t
            out.update((xx, yy) for yy in range(math.floor(y - r), math.ceil(y + r) + 1) for xx in range(math.floor(x - r), math.ceil(x + r) + 1)
                       if (xx + 0.5 - x) ** 2 + (yy + 0.5 - y) ** 2 <= r * r + 0.15)
        gone += math.dist(a, b)
    return out


class Soft(Canvas):
    def paint(self, m, c, line=-0.62, light=0.2, dark=0.2, glow=False):
        """Fills a shape. The edge at the top is lit and the one at the bottom is in shadow."""
        if line is not None:
            edge = {(x + dx, y + dy) for x, y in m for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))} - m
            for x, y in edge: self.dot(x, y, tone(c, line))
        for x, y in m:
            t = 0
            if (x, y - 1) not in m: t = light
            elif (x, y + 1) not in m: t = -dark
            elif (x - 1, y) not in m: t = light * 0.4
            elif (x + 1, y) not in m: t = -dark * 0.6
            self.dot(x, y, tone(c, t) if t else c, glow)
        return self

    def box(self, x, y, w, h, c, r=1, **k): return self.paint(rect(x + 1, y + 1, w - 2, h - 2, r), c, **k)

    def grain(self, x, y, w, h, c, n=None):
        for _ in range(n if n is not None else max(1, w * h // 260)):
            l = self.rnd.randrange(max(4, w // 8), max(6, w // 3)); gx, gy = x + self.rnd.randrange(max(1, w - l)), y + self.rnd.randrange(max(1, h))
            self.r(gx, gy, l, 1, tone(c, -0.13)); self.r(gx + 2, gy + 1, l // 2, 1, tone(c, 0.05)) if gy + 1 < y + h else None
        return self

    def dim(self, m, power, to=DARK):
        for x, y in m:
            if 0 <= x < self.w and 0 <= y < self.h: self.dot(x, y, mix(self.px[y][x], to, power))
        return self

    def cast(self, x, y, w, h, d=2):
        """A soft shadow on the wall, a little down and to the right."""
        self.dim(rect(x + d, y + d, w, h, 1), 0.13).dim(rect(x + d + 1, y + d + 1, w, h, 2), 0.1)
        return self

    def ground(self, x, w, y, deep=4):
        """Under something that stands on the floor."""
        return self.dim(ell(x + w / 2, y + 1, w / 2 + 4, deep), 0.2).dim(ell(x + w / 2, y, w / 2 + 1, deep * 0.6), 0.28)

    def light_up(self, at):
        """at(x, y) gives how bright it is, and how warm."""
        for y in range(self.h):
            for x in range(self.w):
                if (x, y) in self.glow: continue
                p = self.px[y][x]; k, warm = at(x, y)
                self.px[y][x] = (min(255, int(p[0] * k * (1 + warm * 0.07))), min(255, int(p[1] * k)), min(255, int(p[2] * k * (1 - warm * 0.12))), 255)
