"""Everybody except the player, and their portraits, from docs/concept-art/people-1.png and people-2.png. The pictures only show people
from the front. From the side and the back they are the figure in people.py, with their own hair, clothes and colours."""
import colorsys
import sys
from multiprocessing import Pool

import people
import walking
from canvas import LINE, OUT, Canvas, color, shade
from pictures import fewer_colors, picture, sample, sharpen

W, H, MIDDLE = 40, 66, 20

# Picture, column, row, and how tall the person is in the game, hair included.
FIRST, SECOND = "people-1", "people-2"
PLACES = {
    "grandma_inga": (FIRST, 1, 0, 56), "sune": (FIRST, 2, 0, 60), "nilla": (FIRST, 3, 0, 58), "emelie": (FIRST, 4, 0, 59),
    "ralf": (FIRST, 5, 0, 61), "viggo": (FIRST, 6, 0, 60),
    "agneta": (FIRST, 0, 1, 57), "mehmet": (FIRST, 1, 1, 60), "lisa": (FIRST, 2, 1, 57), "kevin": (FIRST, 3, 1, 60),
    "oskar": (FIRST, 4, 1, 60), "fatima": (FIRST, 5, 1, 57), "hugo": (FIRST, 6, 1, 59),
    "ellen": (SECOND, 0, 0, 57), "goran": (SECOND, 1, 0, 59), "amina": (SECOND, 2, 0, 60), "nils": (SECOND, 3, 0, 60),
    "maja": (SECOND, 4, 0, 60), "tariq": (SECOND, 5, 0, 60), "sonja": (SECOND, 6, 0, 57),
    "axel": (SECOND, 0, 1, 59), "ines": (SECOND, 1, 1, 58), "bengt": (SECOND, 2, 1, 59), "linnea": (SECOND, 3, 1, 57),
    "otto": (SECOND, 4, 1, 60), "yasmin": (SECOND, 5, 1, 57),
}
# People who aren't in the pictures: somebody else in other clothes. How far the colour of the clothes is turned, and how much of it is kept.
BORROWED = {"seller_1": ("goran", 0.52, 0.7), "seller_2": ("ines", 0.86, 0.7), "seller_3": ("mehmet", 0.72, 1.0), "stranger": ("hugo", 0.42, 0.6)}

# What the pictures say about people, for the views they don't show.
GREY, DARK = "#6a5a60", "#2a2430"
LOOKS = {
    "grandma_inga": dict(cut="bun", glasses=GREY, coat=True), "sune": dict(mask="#4a4a54", coat=True), "nilla": dict(cut="long", glasses=DARK, plain=True, pants="#4a3a3a"),
    "emelie": dict(cut="buns", apron="#6f528c", plain=True), "ralf": dict(mask="#2c2a34", plain=True), "viggo": {},
    "agneta": dict(cut="long", plain=True), "mehmet": dict(cut="neat", pants="#3e3c44", shoes="#5a4038"), "lisa": dict(cut="long", plain=True), "kevin": {}, "oskar": dict(plain=True, pants="#33344a"),
    "fatima": dict(cut="long"), "hugo": dict(glasses=DARK), "ellen": dict(cut="long", plain=True),
    "goran": dict(cut="neat", glasses=DARK, beard=True, plain=True), "amina": dict(cut="bun", plain=True), "nils": dict(shoes="#c4d2e2"), "maja": dict(cut="bun"),
    "tariq": dict(cut="neat", beard=True, plain=True, skin="#d49a70"), "sonja": dict(cut="bun", glasses=GREY, coat=True, pants="#3a3038"), "axel": {}, "ines": dict(cut="long", plain=True),
    "bengt": dict(cut="neat", beard=True, glasses=DARK, plain=True), "linnea": dict(cut="long", plain=True),
    "otto": dict(cut="neat", mustache=True, glasses=DARK, coat=True), "yasmin": dict(cut="long"),
}
# Pictures in the pictures: left edges, tops and heights of the portraits, and of the figures below them.
LAYOUT = {FIRST: ((18, 139.5), ((20, 155), (392, 155)), ((187, 143), (563, 141))),
          SECOND: ((14, 139.4), ((14, 172), (388, 172)), ((203, 126), (580, 120)))}


def light(p):
    return p[0] * 0.3 + p[1] * 0.59 + p[2] * 0.11


def cut_out(name):
    """The person without the dark background."""
    source, column, row, tall = PLACES[name]
    (left, step), _, figures = LAYOUT[source]
    top, height = figures[row]
    x0, big = round(left + column * step), picture(source)
    w = 121
    back = big.get(x0 + 2, top + height // 2)
    like = [[max(abs(a - b) for a, b in zip(big.get(x0 + x, top + y)[:3], back)) <= 9 for x in range(w)] for y in range(height)]

    # The background is filled with a wide brush, so it can't leak in through a thin spot in dark hair or trousers.
    def is_open(x, y, wide=2):
        return all(like[j][i] for j in range(max(0, y - wide), min(height, y + wide + 1)) for i in range(max(0, x - wide), min(w, x + wide + 1)))

    outside, todo = set(), [(x, y) for x in range(w) for y in (0, height - 1)] + [(x, y) for y in range(height) for x in (0, w - 1)]
    while todo:
        x, y = todo.pop()
        if (x, y) in outside or not (0 <= x < w and 0 <= y < height):
            continue
        if not is_open(x, y):
            continue
        outside.add((x, y))
        todo += [(x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)]
    for _ in range(2):                                         # and then the last bit up to the outline
        outside |= {(x + dx, y + dy) for x, y in outside for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))
                    if 0 <= x + dx < w and 0 <= y + dy < height and like[y + dy][x + dx]}

    # Only the biggest piece, without specks from the background.
    left_over, best = {(x, y) for y in range(height) for x in range(w)} - outside, set()
    while left_over:
        piece, todo = set(), [left_over.pop()]
        while todo:
            x, y = todo.pop()
            piece.add((x, y))
            for near in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)):
                if near in left_over:
                    left_over.discard(near)
                    todo.append(near)
        best = max(best, piece, key=len)
    xs, ys = [x for x, _ in best], [y for _, y in best]
    scale = tall / (max(ys) - min(ys) + 1)
    # The middle of the body, not of the hair.
    body = [x for x, y in best if y > min(ys) + (max(ys) - min(ys)) * 0.6]
    middle = (min(body) + max(body) + 1) / 2

    c = Canvas(W, H)
    c.shift = H - 1 - tall
    for y in range(tall):
        for x in range(W):
            a, b = middle + (x - MIDDLE) / scale, middle + (x + 1 - MIDDLE) / scale
            t, u = min(ys) + y / scale, min(ys) + (y + 1) / scale
            spots = [(i, j) for j in range(int(t), max(int(t) + 1, int(u))) for i in range(int(a), max(int(a) + 1, int(b)))]
            inside = [s for s in spots if s in best]
            if len(inside) * 2 <= len(spots):
                continue
            found = sorted((big.get(x0 + i, top + j) for i, j in inside), key=light)
            c.px[H - 1 - tall + y][x] = tuple(found[(len(found) - 1) // 2][:3]) + (255,)
    return outlined(fewer_colors(sharpen(c, 0.35), 26))


AROUND = ((1, 0), (-1, 0), (0, 1), (0, -1))


def outlined(c):
    """The edge is one dark pixel, in one colour. What is left of a blurry outline inside it gets the colour next to it."""
    def filled(x, y):
        return y >= H or 0 <= x < W and y >= 0 and px[y][x][3] > 0

    px = [row[:] for row in c.px]
    for y in range(H):                                         # single pixels that stick out
        for x in range(W):
            if px[y][x][3] and sum(filled(x + dx, y + dy) for dx, dy in AROUND) <= 1:
                c.px[y][x] = (0, 0, 0, 0)
    px = [row[:] for row in c.px]
    edge = {(x, y) for y in range(H) for x in range(W) if px[y][x][3] and any(not filled(x + dx, y + dy) for dx, dy in AROUND)}
    for x, y in edge:
        c.px[y][x] = color(LINE) + (255,)
    for y in range(H):
        for x in range(W):
            if not px[y][x][3] or (x, y) in edge:
                continue
            for dx, dy in AROUND:
                inner = (x - dx, y - dy)
                if (x + dx, y + dy) in edge and 0 <= inner[0] < W and 0 <= inner[1] < H and inner not in edge and px[inner[1]][inner[0]][3] \
                        and light(px[y][x]) < light(px[inner[1]][inner[0]]) * 0.72:
                    c.px[y][x] = shade(px[inner[1]][inner[0]], -0.14) + (255,)
                    break
    return c


def common(colors, fallback):
    """The usual colour among some pixels, when the outline and the brightest ones are left out."""
    kept = sorted((p[:3] for p in colors if p[3] and light(p) > 34), key=light)
    return kept[len(kept) // 2] if kept else color(fallback)


def is_skin(p):
    return p[0] > 90 and p[0] > p[1] + 18 and p[1] > p[2] + 8 and p[2] > p[0] * 0.38


class Person:
    def __init__(self, name):
        self.front = c = cut_out(name)
        top = c.shift + 1
        tall = H - top
        self.neck, self.hip = top + round(tall * 0.44), top + round(tall * 0.76)
        def area(x0, x1, y0, y1):
            return [c.px[y][x] for y in range(round(y0), round(y1)) for x in range(x0, x1)]
        self.pants = common(area(14, 26, self.hip + 1, H - 6), "#33344a")
        self.shoes = common(area(12, 28, H - 4, H - 1), "#6b4a44")
        rows = [[x for x in range(W) if c.px[y][x][3]] for y in range(self.neck + 5, self.neck + 12)]
        edges = [(min(r), max(r)) for r in rows if r]
        self.sleeve = common([c.px[y][x] for y, r in zip(range(self.neck + 5, self.neck + 12), rows) if r for i in (2, 3) for x in (min(r) + i, max(r) - i)
                              if not (is_skin(c.px[y][x]) and light(c.px[y][x]) > 125)], "#46649a")
        self.hands = common([p for p in area(MIDDLE - 5, MIDDLE + 5, self.neck - 9, self.neck - 2) if p[3] and is_skin(p)], "#d49a70")
        self.half = max(7, min(9, (max(b for _, b in edges) - min(a for a, _ in edges)) // 2 - 3))
        self.hair = common(area(MIDDLE - 5, MIDDLE + 5, top + 3, top + 9), "#54362f")


def repaint(person, turn, keep):
    """Other clothes: the colour is turned below the neck, but skin stays skin."""
    c = person.front
    def other(p):
        hue, value, saturation = colorsys.rgb_to_hls(*(v / 255 for v in p[:3]))
        return tuple(round(v * 255) for v in colorsys.hls_to_rgb((hue + turn) % 1, value, saturation * keep))
    for y in range(person.neck + 1, person.hip):
        for x in range(W):
            p = c.px[y][x]
            if p[3] and light(p) > 24 and not (p[0] > 130 and p[0] > p[2] + 35 and p[1] > p[2] and light(p) > 110):
                c.px[y][x] = other(p) + (255,)
    person.sleeve = other(person.sleeve)


def sheet(name):
    """Three rows: side, towards you, away from you. Standing still, then the steps, and in the first row also reaching."""
    source, *paint = BORROWED.get(name, (name,))
    person = Person(source)
    if paint:
        repaint(person, *paint)
    look = dict(hair=person.hair, skin=person.hands, top=person.sleeve, pants=person.pants, shoes=person.shoes) | LOOKS[source]
    big = people.draw_sheet(look)
    longer = PLACES[source][3] - 57                             # the legs are as long as they are from the front
    for row in (0, 2):
        for column in range(people.COLUMNS):
            left, top = column * W, row * H
            cell = [r[left:left + W] for r in big.px[top:top + H]]
            for _ in range(abs(longer)):
                if longer < 0:
                    cell.insert(0, [(0, 0, 0, 0)] * W)
                    cell.pop(9 + 49)
                else:
                    cell.insert(9 + 48, cell[9 + 48][:])
                    cell.pop(0)
            for y in range(H):
                big.px[top + y][left:left + W] = cell[y]
    for column, frame in enumerate([person.front, *walking.front_steps(person.front)]):
        cell = people.adult(frame.px, frame.shift, "front")
        for y in range(H):
            big.px[H + y][column * W:column * W + W] = cell[y]
    big.save(OUT / "characters" / f"{name}.png")


def portrait(name):
    source, column, row, _ = PLACES[name]
    (left, step), portraits, _ = LAYOUT[source]
    top, height = portraits[row]
    # The portraits in the second picture are taller, so the bottom is left out.
    c = sample(picture(source), left + column * step + 1, top + 1, 118, 153, 60, 78)
    fewer_colors(sharpen(c, 0.45), 40).save(OUT / "portraits" / f"{name}.png")


def telephones():
    """Dad's red one, and the same in another colour for those who only call."""
    red = fewer_colors(sharpen(sample(picture(FIRST), 19, 21, 118, 153, 60, 78), 0.45), 40)
    red.save(OUT / "portraits" / "dad.png")
    for y in range(red.h):
        for x in range(red.w):
            r, g, b = red.px[y][x][:3]
            if r > b + 30 and r > g + 40:
                red.px[y][x] = (int(r * 0.34), int(r * 0.66 + g * 0.2), int(r * 0.62 + b * 0.2), 255)
    for name in ("birgit", "unknown_number"):
        red.save(OUT / "portraits" / f"{name}.png")


NAMES = [*PLACES, *BORROWED]


def paint(name):
    sheet(name)
    if name in PLACES:
        portrait(name)


if __name__ == "__main__":
    telephones()
    with Pool(6) as pool:
        pool.map(paint, sys.argv[1:] or NAMES)
