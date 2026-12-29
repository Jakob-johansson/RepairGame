"""The portraits, made from the figures themselves (run pixellab.py first), so everybody looks the same in the street and close up.
There are two of each: portraits/<name>.png is the figure pixel for pixel in daylight, for cards and lists, and
portraits/talking/<name>.png has finer pixels and lamplight from the side, for the dialogue box."""
import sys
from multiprocessing import Pool

from canvas import BAYER, OUT, Image, mix
from pictures import fewer_colors, picture, sample, sharpen

W, H = 30, 39                       # what is seen of a figure, in its own pixels. A portrait has four for each of them.
ABOVE = 4                           # free space over the hair
CELL_W, CELL_H = 40, 66             # one figure in a sheet

LAMP, SHADOW = "#ffb070", "#3a1f5c"
OUTLINE = 42                        # darker than this is outline, which takes no light

# The wall behind them in daylight: at the top and at the bottom. In the evening it's the same wall, darker.
WALLS = {
    "grandma_inga": ("#6a4a5c", "#e0b088"), "sune": ("#3a4a5a", "#8a8a7a"), "nilla": ("#5a5a7a", "#d8b098"),
    "emelie": ("#4a6a5c", "#d8c090"), "ralf": ("#4a3a5a", "#a87868"), "viggo": ("#4a5a7a", "#c8a8a0"),
    "agneta": ("#7a5a68", "#e0c0a0"), "mehmet": ("#2c4a5a", "#8a6a5c"), "lisa": ("#5a7aa0", "#d8b8a0"),
    "kevin": ("#5a4a78", "#c890a0"), "oskar": ("#4a6a5a", "#c8c098"), "fatima": ("#a06a5a", "#e8c890"),
    "hugo": ("#6a5a88", "#c8a0b0"), "ellen": ("#7a5a78", "#e0b0a0"), "goran": ("#5a6a6a", "#c8b8a0"),
    "amina": ("#3a6a78", "#98c0b0"), "nils": ("#6a5a4a", "#c8b088"), "maja": ("#4a7a88", "#d0c8a8"),
    "tariq": ("#4a5a6a", "#b8a890"), "sonja": ("#6a6a90", "#d8b8b0"), "elliot": ("#4a5a88", "#a8a8c0"),
    "ines": ("#4a6a88", "#c0c8c0"), "bengt": ("#4a5a78", "#d0b090"), "linnea": ("#4a6a70", "#a8b8a0"),
    "otto": ("#4a6a78", "#d0b898"), "yasmin": ("#8a5a68", "#e0b898"),
    "backdrop": ("#4a5a70", "#c8a890"),   # the game puts the player in front of this one
}
FIRST = "people-1"                  # the picture with Dad's telephone


def wall(top, bottom, width, height, lamp=None):
    """From one colour to the other in six steps, with dots in between. The lamp is out of sight at the top right."""
    c = Image(width, height)
    for y in range(height):
        for x in range(width):
            dots = BAYER[y % 4][x % 4] / 16
            tone = mix(top, bottom, min(5, int(y / (height - 1) * 5 + dots)) / 5)
            if lamp:
                far = ((x - width) ** 2 + (y - 14) ** 2) ** 0.5 / 40
                tone = mix(tone, lamp, min(1, int(max(0, 1 - far) * 4 + dots) / 4) * 0.75)
            c.put(x, y, tone)
    return c


def bust(name):
    """Head and shoulders of the figure that looks at us."""
    sheet = Image.load(OUT / "characters" / f"{name}.png")
    top = next(y for y in range(CELL_H, 2 * CELL_H) if any(sheet.px[y][x][3] for x in range(CELL_W))) - ABOVE
    c = Image(W, H)
    left = (CELL_W - W) // 2
    for y in range(max(top, CELL_H), top + H):       # nothing from the figure above in the sheet
        c.px[y - top] = [p if p[3] else (0, 0, 0, 0) for p in sheet.px[y][left:left + W]]
    return c


def twice(c):
    """Every pixel becomes four of the same."""
    big = Image(c.w * 2, c.h * 2)
    big.px = [[c.px[y // 2][x // 2] for x in range(big.w)] for y in range(big.h)]
    return big


def finer(c):
    """Twice the size too, but corners between two colours are cut (Scale2x), so stairs become slopes without any blur."""
    big = twice(c)
    at = lambda x, y: c.px[min(max(y, 0), c.h - 1)][min(max(x, 0), c.w - 1)]
    for y in range(c.h):
        for x in range(c.w):
            up, right, left, down = at(x, y - 1), at(x + 1, y), at(x - 1, y), at(x, y + 1)
            if left == up and left != down and up != right:
                big.px[2 * y][2 * x] = up
            if up == right and up != left and right != down:
                big.px[2 * y][2 * x + 1] = right
            if down == left and down != right and left != up:
                big.px[2 * y + 1][2 * x] = left
            if right == down and right != up and down != left:
                big.px[2 * y + 1][2 * x + 1] = down
    return big


def lamplight(c):
    """Warm light on the side of the lamp, and shadow on the other one. Flat areas, no smooth shading."""
    lit = Image(c.w, c.h)

    def to_edge(x, y, dx, dy):
        for step in range(1, 9):
            x, y = x + dx, y + dy
            if not (0 <= x < c.w and 0 <= y < c.h):
                return 99           # they go on outside the picture
            if not c.px[y][x][3]:
                return step
        return 99

    for y in range(c.h):
        for x in range(c.w):
            p = c.px[y][x]
            if p[3] and p[0] * 0.3 + p[1] * 0.59 + p[2] * 0.11 >= OUTLINE:
                right = to_edge(x, y, 1, 0)
                tone, amount = ((LAMP, 0.62) if right <= 4 else
                                (LAMP, 0.3) if right <= 6 or x > c.w / 2 and to_edge(x, y, 0, -1) <= 4 else
                                (SHADOW, 0.4) if to_edge(x, y, -1, 0) <= 8 else
                                (SHADOW, 0.18) if x < c.w * 0.42 else (LAMP, 0))
                p = mix(p, tone, amount) + (255,)
            lit.px[y][x] = p
    return lit


def in_front_of(back, c):
    back.px = [[p if p[3] else q for p, q in zip(front, behind)] for front, behind in zip(c.px, back.px)]
    return back


def portrait(name):
    top, bottom = WALLS[name]
    if name == "backdrop":
        twice(wall(top, bottom, W, H)).save(OUT / "portraits" / "backdrop.png")
        return

    figure = bust(name)
    twice(in_front_of(wall(top, bottom, W, H), figure)).save(OUT / "portraits" / f"{name}.png")
    evening = wall(mix(top, "#141038", 0.7), mix(bottom, "#4a2058", 0.62), 2 * W, 2 * H, lamp=LAMP)
    in_front_of(evening, lamplight(finer(figure))).save(OUT / "portraits" / "talking" / f"{name}.png")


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


if __name__ == "__main__":
    if not sys.argv[1:]:
        telephones()
    with Pool(6) as pool:
        pool.map(portrait, sys.argv[1:] or WALLS)
