"""What the player can hang on the wall in the shop: posters of 22x28 pixels, and empty signs of 100x24."""
from canvas import OUT
from soft import Soft, ell, poly, rect, stroke, tone

W, H = 22, 28


def poster(name, back, draw, frame="#6a3f2f"):
    c = Soft(W, H, 3)
    c.box(0, 0, W, H, frame, light=0.3).r(3, 3, W - 6, H - 6, back)
    inside = rect(3, 3, W - 6, H - 6, 0)
    before = [row[:] for row in c.px]
    draw(c)
    for y in range(H):
        for x in range(W):
            if (x, y) not in inside: c.px[y][x] = before[y][x]
    c.save(OUT / "posters" / f"{name}.png")


def flat(c, shape, color): return c.paint(shape, color, None, 0, 0)


def cats(c):                                                         # Golfen the tabby and Balder the black one, like two directors
    for x, fur, light in ((8, "#8a7258", "#c8ac88"), (15, "#2c2834", "#4c465a")):
        flat(c, ell(x, 21, 3.6, 6), fur); flat(c, ell(x, 13, 3.4, 3), fur)
        flat(c, poly([(x - 3, 13), (x - 3, 8), (x, 11)]) | poly([(x + 3, 13), (x + 3, 8), (x, 11)]), fur)
        c.r(x - 2, 12, 1, 1, "#d8e070").r(x + 1, 12, 1, 1, "#d8e070").r(x, 14, 1, 1, "#e0a0a0").r(x - 1, 17, 3, 4, light)
        c.r(x, 17, 1, 3, "#c0503f")
    c.r(4, 5, 14, 1, "#b0884a")


def catfish(c):
    c.r(3, 16, 16, 9, "#2f6a94").r(3, 16, 16, 1, "#8ad0e0")
    flat(c, ell(10, 19, 5, 3), "#f0a050"); flat(c, poly([(14, 19), (18, 16), (18, 22)]), "#d88038")
    flat(c, poly([(6, 17), (6, 13), (9, 16)]) | poly([(9, 17), (10, 13), (12, 16)]), "#f0a050")
    c.r(7, 18, 1, 1, "#241a2c").r(3, 20, 3, 1, "#f8e0c0").r(4, 22, 2, 1, "#f8e0c0")
    for x, t in ((4, "#ffe070"), (7, "#ff9a6a"), (10, "#ffe070"), (13, "#ff9a6a"), (16, "#ffe070")): c.r(x, 6, 2, 4, t).r(x, 11, 2, 1, tone(t, -0.4))


def blueprint(c):
    line = "#a8d0f0"
    for y, h in ((5, 3), (10, 4), (16, 3), (21, 3)):
        c.r(7, y, 8, 1, line).r(7, y + h - 1, 8, 1, line).r(7, y, 1, h, line).r(14, y, 1, h, line)
    for y in (8, 14, 19): c.r(7, y, 1, 2, "#5a88b8").r(14, y, 1, 2, "#5a88b8")
    c.r(16, 11, 2, 1, "#f0e0a0").r(4, 17, 2, 1, "#f0e0a0").r(9, 12, 4, 1, "#5a88b8")


def town_map(c):
    c.r(3, 3, 16, 7, "#8cb070").r(3, 19, 16, 6, "#8cb070").r(3, 13, 16, 3, "#c8b8a0").r(9, 3, 2, 22, "#c8b8a0")
    flat(c, ell(15, 21, 3.4, 2.6), "#6aa8cc")
    for x, y, t in ((4, 9, "#b05a48"), (6, 6, "#5a78a0"), (13, 9, "#c89048"), (16, 6, "#b05a48"), (5, 18, "#7a6a9c")): c.r(x, y, 3, 3, t).r(x, y, 3, 1, tone(t, -0.3))
    c.r(6, 11, 2, 2, "#d03838").r(6, 13, 1, 1, "#d03838")


def band(c):
    flat(c, poly([(12, 3), (6, 14), (10, 14), (8, 24), (16, 11), (12, 11), (15, 3)]), "#ffd84a")
    for y in (6, 20): c.r(4, y, 2, 1, "#ff7a9a").r(16, y + 1, 2, 1, "#ff7a9a")
    c.r(4, 23, 14, 1, "#f4eef8")


def coffee(c):
    c.box(6, 14, 9, 8, "#b05a48", 1).r(8, 15, 5, 1, "#4a2e28").r(15, 16, 2, 1, "#b05a48").r(16, 17, 1, 2, "#b05a48").r(15, 19, 2, 1, "#b05a48")
    for x, y in ((8, 11), (9, 9), (8, 7), (12, 11), (13, 9), (12, 7)): c.r(x, y, 1, 2, "#c0a890")
    c.r(5, 23, 12, 1, "#8a6a50")


def rocket(c):
    for x, y in ((5, 6), (16, 5), (17, 13), (4, 15), (6, 20)): c.r(x, y, 1, 1, "#fff4c0")
    flat(c, ell(16, 8, 3, 3), "#f0e4c0")
    flat(c, poly([(10, 6), (13, 11), (13, 19), (7, 19), (7, 11)]), "#e8e4ec"); c.r(9, 11, 3, 3, "#5a9ac8")
    flat(c, poly([(7, 15), (4, 20), (7, 19)]) | poly([(13, 15), (16, 20), (13, 19)]), "#d05048")
    c.r(8, 20, 5, 2, "#ffb040").r(9, 22, 3, 2, "#ff7a3a").r(10, 24, 1, 1, "#ff7a3a")


def lighthouse(c):
    c.r(3, 3, 16, 9, "#5a6aa0").r(3, 12, 16, 5, "#d8889a").r(3, 17, 16, 8, "#3a5a80")
    flat(c, poly([(12, 8), (3, 4), (3, 11)]), "#f8e8a8"); flat(c, ell(12, 24, 7, 4), "#4a4456")
    flat(c, poly([(11, 10), (14, 10), (15, 22), (10, 22)]), "#f0ece8"); c.r(10, 13, 5, 2, "#c04a48").r(10, 18, 5, 2, "#c04a48").r(11, 7, 3, 3, "#ffe890").r(11, 6, 3, 1, "#c04a48")


def sign(name, draw):
    c = Soft(100, 24, 4)
    draw(c)
    c.save(OUT / "posters" / f"sign_{name}.png")


def wood(c): c.box(0, 0, 100, 24, "#a4643a", 2, light=0.28).box(3, 3, 94, 18, "#96592f", 1, line=-0.3, light=0).grain(6, 4, 88, 15, "#96592f", 6)


def enamel(c):
    c.box(0, 0, 100, 24, "#e8e4dc", 3, light=0.2).box(3, 3, 94, 18, "#34508a", 1, line=None, light=0, dark=0).box(4, 4, 92, 16, "#f0ece2", 1, line=None, light=0, dark=0)
    for x, y in ((5, 11), (93, 11)): c.r(x, y, 2, 2, "#8a8894")
    c.r(2, 18, 2, 3, "#a86a48").r(95, 2, 2, 2, "#a86a48")            # a little rust


def chalk(c):
    c.box(0, 0, 100, 24, "#a3663f", 1, light=0.3).r(3, 3, 94, 18, "#38463f")
    for x, y, w in ((8, 6, 20), (40, 17, 30), (74, 7, 16), (22, 14, 14)): c.r(x, y, w, 1, "#46564e")
    c.r(80, 21, 8, 1, "#f4f0e4").r(70, 21, 5, 1, "#f0c0c8")


def neon(c): c.box(0, 0, 100, 24, "#2a2438", 2)


if __name__ == "__main__":
    (OUT / "posters").mkdir(exist_ok=True)
    poster("cats", "#e8d0a0", cats, "#8a6a30"), poster("catfish", "#243a6a", catfish), poster("blueprint", "#2c5080", blueprint, "#3a3a50"), poster("map", "#e4d8b8", town_map)
    poster("band", "#3a2450", band, "#241a30"), poster("coffee", "#efe2cc", coffee), poster("rocket", "#242850", rocket, "#3a3a50"), poster("lighthouse", "#5a6aa0", lighthouse)
    sign("wood", wood), sign("enamel", enamel), sign("chalk", chalk), sign("neon", neon)
