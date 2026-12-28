"""The walk, taken apart. reference/walk/0-7.png is Mehmet walking, and front_* and back_* are player_2, made by PixelLab. Every pixel of
their legs (and the arms, from the side) gets a letter for what it is, so the same steps can be painted in anybody's colours:
    1 outline   t T sleeve and its shadow   s S hand and its shadow   p P trousers and their shadow   c C the rolled up edge, on the near and the far leg
    h H shoe and its shadow   w W sole of the near and the far shoe
Rows and columns are those of the 64x64 pictures of people who stand still."""
from pathlib import Path

from canvas import Canvas, color

REFERENCE = Path(__file__).parent / "reference"

DX, DY = -12, -13                        # from the bigger pictures of the walk
GROUND, HEM = 62, 42                     # where he stands, and the last row of his hoodie
ORDER = (7, 0, 1, 2, 3, 4, 5, 6)         # starts when the near foot is put down
RISE = (0, 1, 2, 1, 0, 1, 2, 1)          # how much higher the body is in each picture

COLORS = {letter: {color("#" + c)[:3] for c in colors.split()} for letter, colors in {
    "1": "0d001f 120222 14022b 110126 130521 160727 1c082e 000000", "t": "466a4a 446548", "T": "294247 263c42 2c4847 345546",
    "s": "f6ae6a eb925a ccbead dba27a", "S": "c6603e 82462c af7039 be9a71", "p": "4e4b5f", "P": "2e2743", "C": "646376 637571 73756f",
    "e": "9b9ba1", "h": "673026 9e372d", "H": "44192b 6f2841 731030 830e28 b84243", "w": "e7e6e0 e4d4b4 d9dfa1"}.items()}

# The arms: row, and the first and last column in it. The far arm is only what sticks out in front of or behind the body.
NEAR_ARM = (
    "37 12 17 38 12 18 39 11 19 40 11 20 41 10 19 42 10 18 43 9 18 44 9 17 45 8 16 46 8 15 47 7 15 48 7 14 49 6 14 50 6 13 51 6 12 52 6 12 53 5 11 54 4 10 55 4 10 56 4 10 57 5 9 58 6 8",
    "36 12 18 37 12 19 38 12 18 39 11 18 40 11 19 41 11 18 42 11 17 43 11 17 44 11 17 45 10 17 46 10 17 47 10 17 48 10 17 49 10 17 50 10 17 51 10 16 52 11 16 53 11 16 54 11 15 55 10 15 56 10 15 57 10 15 58 11 15 59 12 14",
    "36 12 19 37 12 20 38 12 20 39 12 20 40 12 19 41 12 19 42 12 19 43 12 19 44 12 19 45 13 20 46 13 20 47 13 20 48 14 20 49 14 20 50 15 21 51 16 21 52 16 21 53 17 22 54 17 23 55 17 23 56 18 23 57 19 22",
    "36 12 19 37 12 19 38 12 20 39 12 21 40 13 21 41 13 21 42 13 21 43 14 21 44 14 22 45 15 23 46 15 23 47 16 24 48 17 25 49 17 26 50 18 26 51 20 27 52 22 28 53 22 29 54 22 29 55 23 29 56 24 28",
    "36 12 19 37 12 19 38 12 20 39 12 20 40 13 21 41 13 21 42 13 21 43 13 21 44 14 21 45 14 22 46 15 24 47 15 25 48 16 26 49 17 27 50 18 28 51 20 29 52 23 30 53 24 31 54 25 31 55 26 30 56 27 29",
    "36 12 19 37 12 20 38 12 20 39 12 20 40 12 20 41 12 20 42 12 20 43 12 20 44 13 20 45 13 21 46 14 21 47 14 22 48 15 23 49 16 24 50 16 25 51 18 25 52 21 26 53 21 27 54 22 28 55 22 28 56 23 27 57 23 25",
    "36 12 19 37 12 19 38 12 19 39 11 19 40 11 19 41 11 19 42 11 18 43 11 18 44 11 18 45 11 19 46 12 19 47 12 19 48 12 19 49 12 19 50 13 20 51 14 20 52 15 20 53 15 21 54 15 21 55 15 21 56 16 21 57 17 21 58 18 20",
    "36 12 19 37 12 19 38 11 19 39 11 19 40 11 19 41 10 18 42 10 18 43 10 17 44 10 17 45 10 17 46 10 17 47 10 17 48 10 17 49 10 17 50 10 16 51 11 16 52 11 16 53 11 16 54 11 16 55 10 16 56 10 16 57 11 16 58 12 15")
FAR_ARM = (
    "45 24 26 46 24 26 47 24 27 48 24 28 49 24 28 50 24 28 51 24 29 52 24 30 53 24 30 54 24 30 55 26 30 56 27 29",
    "51 24 25 52 24 26 53 24 26 54 24 26 55 24 26 56 24 25", "",
    "42 11 13 43 10 13 44 10 13 45 10 13 46 10 13 47 10 13 48 9 12 49 9 12 50 9 12 51 9 12 52 8 13 53 8 13 54 8 12 55 9 12 56 10 12",
    "42 10 13 43 10 13 44 8 13 45 8 13 46 8 13 47 7 13 48 7 13 49 6 12 50 6 12 51 5 11 52 5 10 53 4 10 54 5 10 55 5 9 56 6 8",
    "47 11 13 48 11 13 49 10 13 50 10 13 51 10 13 52 10 13 53 9 13 54 9 13 55 9 13 56 9 13 57 11 13", "", "")
# Light grey is both the rolled up edge near us and the sole of the shoe further away. Here it's the sole.
FAR_SOLE = (lambda x, y: x < 14, lambda x, y: x < 15, lambda x, y: x > 19, lambda x, y: x > 19, lambda x, y: x > 17 and y > 69,
            lambda x, y: x > 18 and y > 69, lambda x, y: x < 13 or y > 71, lambda x, y: x < 15)


def spans(text):
    numbers = [int(n) for n in text.split()]
    return {(x, y) for y, first, last in zip(numbers[::3], numbers[1::3], numbers[2::3]) for x in range(first, last + 1)}


def letter(p):
    return next((name for name, colors in COLORS.items() if p[:3] in colors), "1")


def moved(dots):
    return {(x + 24 + DX, y + DY): what for (x, y), what in dots.items()}


def step(number):
    """The legs, the near arm and the far arm in one of the pictures, as dots with letters, and how much the body is lifted."""
    picture, rise = Canvas.load(REFERENCE / "walk" / f"{number}.png"), RISE[number]
    dots = {(x - 24, y): letter(p) for y, row in enumerate(picture.px) for x, p in enumerate(row) if p[3]}
    for (x, y), what in list(dots.items()):
        if what == "e":
            dots[x, y] = "W" if y > 63 and FAR_SOLE[number](x, y) else "c"
    near, far = spans(NEAR_ARM[number]), spans(FAR_ARM[number])
    arm = {dot: dots[dot] for dot in near if dot in dots}
    other = {dot: dots[dot] for dot in far - near if dot in dots}

    # What the hands hide of the legs is trousers, and those go on up below the clothes.
    top = HEM - DY - rise + 1
    legs = {(x, y): what for (x, y), what in dots.items() if y >= top and (x, y) not in near | far}
    for x, y in near | far:
        beside = [i for i, j in legs if j == y]
        if y >= top and beside and min(beside) - 1 <= x <= max(beside):
            legs[x, y] = "p"
    legs = {dot: ("h" if dot[1] > 63 else "p") if what in "sS" else what for dot, what in legs.items()}      # a few pixels in the shoes look like skin
    first = {x: what for (x, y), what in legs.items() if y == top + 1}
    for y in range(top - 14, top + 1):
        legs |= {(x, y): what for x, what in first.items()}
    return moved(legs), moved(arm), moved(other), rise


STEPS = [step(number) for number in ORDER]


# --- From the front and the back: half of the walk, and the other half is the same in a mirror. It starts when one foot is put down ---

TURNED_RISE = (1, 0, 1, 2)
TURNED_MIDDLE, HIP = 41, 52              # in the bigger pictures: the column in the middle, and the first row below the belt
TURNED_COLORS = {letter: {color("#" + c)[:3] for c in colors.split()} for letter, colors in {
    "p": "596a45 88947b 949783", "P": "2e4032 3a4d39 29282e", "h": "985625 7a3d21", "H": "69351e 3a1c1a 50241a"}.items()}


def turned_letter(p):
    return next((name for name, colors in TURNED_COLORS.items() if p[:3] in colors), "1")


def half_step(view, number):
    """The legs with the ground at row 0 and the middle at column 0."""
    picture = Canvas.load(REFERENCE / "walk" / f"{view}_{number}.png")
    dots = {(x - TURNED_MIDDLE, y): turned_letter(p) for y, row in enumerate(picture.px) for x, p in enumerate(row)
            if p[3] and y >= HIP and abs(x - TURNED_MIDDLE) < 10}
    dots = {(x, y): "P" if what in "hH" and y < HIP + 6 else what for (x, y), what in dots.items()}     # the hands have a little brown too
    for is_right in (False, True):
        leg = {dot: what for dot, what in dots.items() if (dot[0] >= 0) == is_right}
        shoe = [y for (x, y), what in leg.items() if what in "hH"]
        first, last = min(shoe), max(shoe)
        for (x, y), what in leg.items():
            if what in "pP" and y > first - 4:
                dots[x, y] = "c" if what == "p" else "C"
            elif what in "hH" and y == last > first:
                dots[x, y] = "w"
            elif what == "1" and y > last and all(dot in dots for dot in ((x - 1, y), (x + 1, y), (x, y + 1))):
                dots[x, y] = "W"                    # the sole, when the foot is lifted
    dots = {(x, y): what for (x, y), what in dots.items() if abs(x) < 9 or what != "1" or dots.get((8 if x > 0 else -8, y)) != "1"}
    waist = {x: dots[(5 if x > 0 else -5) if 0 < abs(x) < 4 else x, HIP] for x in range(-9, 10) if (x, HIP) in dots}
    for y in range(HIP - 16, HIP + 1):                              # no gap between the legs up here, only the seam
        dots |= {(x, y): what for x, what in waist.items()}
    if view == "back":
        dots = thicker(dots)
    ground = max(y for _, y in dots)
    return {(x, y - ground): what for (x, y), what in dots.items()}


def thicker(legs):
    """One more column in the middle of both legs, so they grow inwards. From behind they are thinner in the pictures than on somebody who stands still."""
    wide = dict(legs)
    for y in {y for _, y in legs if y > HIP}:
        for side in (-1, 1):
            inside = min((abs(x) for x, j in legs if j == y and x * side > 0), default=0)
            if 1 < inside < 5:
                wide |= {(side * (x - 1), y): legs[side * x, y] for x in range(inside, 6) if (side * x, y) in legs}
    return wide


def turned_steps(view):
    half = [(half_step(view, number), rise) for number, rise in enumerate(TURNED_RISE)]
    return half + [({(-x, y): what for (x, y), what in legs.items()}, rise) for legs, rise in half]


FRONT, BACK = turned_steps("front"), turned_steps("back")
