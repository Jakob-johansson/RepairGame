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


if __name__ == "__main__":
    for key, value in PEOPLE.items():
        if not key.startswith("seller") and key not in ("stranger", "emelie"):
            portrait("your_own" if key == "player" else key, value)
