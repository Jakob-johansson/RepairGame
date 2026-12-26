"""The portraits that aren't in the concept pictures (townsfolk.py makes the others): the wall behind the player, and the cake tin."""
from canvas import OUT, Canvas, color, mix, shade


def backdrop(base, w=56, h=56):
    c = Canvas(w, h)
    for y in range(h):
        for x in range(w):
            c.dot(x, y, shade(mix(color(base), "#2a2440", y / 90), 0.16 if x + y < 38 else 0.08 if x + y < 60 else 0))
    return c


def cake_tin():
    c = Canvas(56, 56)
    c.r(6, 45, 44, 3, "#2a2440")
    c.b(9, 22, 38, 24, "#a0432f")
    for x in range(12, 44, 6):
        c.r(x, 36, 3, 3, "#e6bd5a").r(x + 3, 39, 3, 3, "#e6bd5a")
    c.b(7, 15, 42, 9, "#c25a42")
    c.r(10, 17, 30, 1, "#e08a6a").r(24, 12, 8, 4, "#1a1426").r(25, 13, 6, 2, "#e6bd5a")
    c.r(18, 25, 20, 9, "#1a1426").r(19, 26, 18, 7, "#f0e2c2").r(21, 28, 14, 1, "#3a2c22").r(21, 30, 9, 1, "#3a2c22")
    wall = backdrop("#6a5878", 60, 78)
    wall.paste(c, 2, 16)
    return wall


def save(c, name):
    c.save(OUT / "portraits" / f"{name}.png")


if __name__ == "__main__":
    save(backdrop("#5a5878"), "backdrop")                   # the game puts the player in front of it
    save(cake_tin(), "cake_tin")
