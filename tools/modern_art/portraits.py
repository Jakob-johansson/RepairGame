"""Portraits for the dialogue box, 56x56: the head from the same pixels as the figures, with a bust and a soft light behind."""
from canvas import OUT, Canvas, color, mix, shade
from people import PEOPLE, POSES, dress

BACK = {"sune": "#4a5a6c", "ralf": "#5a3c5c", "grandma_inga": "#7a6a8c", "nilla": "#4a6a6c", "viggo": "#8a4a50"}


def portrait(name, look):
    c = Canvas(56, 56)
    back = color(BACK.get(name, "#5a5878"))
    for y in range(56):
        for x in range(56):
            c.dot(x, y, shade(mix(back, "#2a2440", y / 90), 0.16 if x + y < 38 else 0.08 if x + y < 60 else 0))
    source = POSES["idle"]
    figure = dress(source, look, "front")
    top = min(y for y in range(figure.h) if any(p[3] for p in figure.px[y]))
    for y in range(28):
        for x in range(28):
            p = figure.get(x + 6, y + top)
            if p[3]:
                c.r(x * 2, y * 2 + 3, 2, 2, p)
    c.save(OUT / "portraits" / f"{name}.png")


# Things that speak. Both looks use them, so they are saved in the classic folder too.
CLASSIC = OUT.parent / "portraits"


def backdrop(base):
    c = Canvas(56, 56)
    for y in range(56):
        for x in range(56):
            c.dot(x, y, shade(mix(color(base), "#2a2440", y / 90), 0.16 if x + y < 38 else 0.08 if x + y < 60 else 0))
    return c


def cake_tin():
    c = backdrop("#6a5878")
    c.r(6, 45, 44, 3, "#2a2440")
    c.b(9, 22, 38, 24, "#a0432f")
    for x in range(12, 44, 6):
        c.r(x, 36, 3, 3, "#e6bd5a").r(x + 3, 39, 3, 3, "#e6bd5a")
    c.b(7, 15, 42, 9, "#c25a42")
    c.r(10, 17, 30, 1, "#e08a6a").r(24, 12, 8, 4, "#1a1426").r(25, 13, 6, 2, "#e6bd5a")
    c.r(18, 25, 20, 9, "#1a1426").r(19, 26, 18, 7, "#f0e2c2").r(21, 28, 14, 1, "#3a2c22").r(21, 30, 9, 1, "#3a2c22")
    return c


def telephone(base, body):
    c = backdrop(base)
    c.r(8, 45, 40, 3, "#2a2440")
    c.b(12, 28, 32, 18, body).b(16, 24, 24, 7, body)
    c.oval(28, 37, 8, 7, "#1a1426").oval(28, 37, 7, 6, "#e8dcc8").oval(28, 37, 2.5, 2.5, body)
    for x, y in ((28, 32), (32, 34), (33, 38), (24, 34), (23, 38), (26, 41), (30, 41)):
        c.r(x, y, 1, 1, "#3a2c22")
    c.b(8, 14, 40, 7, body).b(6, 15, 11, 10, body).b(39, 15, 11, 10, body)
    for x, y in ((4, 8), (9, 5), (51, 8), (46, 5)):
        c.r(x, y, 2, 2, "#ffe08a")
    return c


def save_everywhere(c, name):
    c.save(OUT / "portraits" / f"{name}.png")
    c.save(CLASSIC / f"{name}.png")


if __name__ == "__main__":
    save_everywhere(cake_tin(), "cake_tin")
    save_everywhere(telephone("#5a4a6c", "#a0432f"), "dad")
    save_everywhere(telephone("#4a6a6c", "#3f7f7a"), "birgit")
    save_everywhere(telephone("#4a6a6c", "#3f7f7a"), "unknown_number")
    for key, value in PEOPLE.items():
        if not key.startswith("seller") and key not in ("stranger", "emelie"):
            portrait("your_own" if key == "player" else key, value)
