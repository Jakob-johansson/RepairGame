"""Reads the pictures in docs/concept-art in the pixel size of the game."""
from canvas import ROOT, Canvas

FOLDER = ROOT / "docs" / "concept-art"
_loaded = {}


def picture(name):
    if name not in _loaded:
        _loaded[name] = Canvas.load(FOLDER / f"{name}.png")
    return _loaded[name]


def sample(source, x, y, w, h, width, height):
    """A part of a picture in another size. Every pixel is the middle colour of the ones it covers, which keeps edges sharp."""
    c = Canvas(width, height)
    for row in range(height):
        top = int(y + row * h / height)
        ys = range(top, max(top + 1, int(y + (row + 1) * h / height)))
        for column in range(width):
            left = int(x + column * w / width)
            xs = range(left, max(left + 1, int(x + (column + 1) * w / width)))
            found = sorted((source.get(i, j) for j in ys for i in xs), key=lambda p: p[0] * 3 + p[1] * 6 + p[2])
            c.px[row][column] = tuple(found[(len(found) - 1) // 2][:3]) + (255,)
    return c


def sharpen(c, amount=0.6):
    """Pushes every pixel away from the colours around it, since the pictures are a little blurry."""
    before = [row[:] for row in c.px]
    for y in range(c.h):
        for x in range(c.w):
            if not before[y][x][3]:
                continue
            near = [before[j][i] for j in range(max(0, y - 1), min(c.h, y + 2)) for i in range(max(0, x - 1), min(c.w, x + 2)) if before[j][i][3]]
            c.px[y][x] = tuple(max(0, min(255, round(before[y][x][k] + amount * (before[y][x][k] - sum(p[k] for p in near) / len(near))))) for k in range(3)) + (255,)
    return c


def fewer_colors(c, count):
    """Pixel art has few colours. The colours are split where they differ the most, and every group gets its average."""
    def distance(a, b):
        return 3 * (a[0] - b[0]) ** 2 + 6 * (a[1] - b[1]) ** 2 + 2 * (a[2] - b[2]) ** 2

    every = [p[:3] for row in c.px for p in row if p[3]]
    chosen = [max(set(every), key=every.count)]
    apart = [distance(p, chosen[0]) for p in every]
    while len(chosen) < count and max(apart) > 0:
        chosen.append(every[apart.index(max(apart))])
        apart = [min(d, distance(p, chosen[-1])) for d, p in zip(apart, every)]
    for _ in range(6):
        groups = [[] for _ in chosen]
        for p in every:
            groups[min(range(len(chosen)), key=lambda i: distance(p, chosen[i]))].append(p)
        chosen = [tuple(round(sum(p[k] for p in g) / len(g)) for k in range(3)) for g in groups if g]
    nearest = {p: min(chosen, key=lambda q: distance(p, q)) for p in set(every)}
    for row in c.px:
        row[:] = [nearest[p[:3]] + (255,) if p[3] else p for p in row]
    return c
