"""Kenney Pixel (CC0) shows its small letters with accents as capitals, so "för" becomes "fÖr".
This draws them again on top of the small letters: python tools/make_font.py"""
import struct
from pathlib import Path

FONTS = Path(__file__).resolve().parent.parent / "game/assets/fonts"
PIXEL = 64  # units in the font for one pixel

# The rows above a small letter, from the top. The last one lies right on it.
RING = [".#.", "#.#", ".#."]
DOTS = ["...", "#.#", "..."]
ACUTE = ["..#", ".#.", "..."]
GRAVE = ["#..", ".#.", "..."]
LETTERS = {"å": ("a", RING), "ä": ("a", DOTS), "ö": ("o", DOTS), "é": ("e", ACUTE), "è": ("e", GRAVE), "ü": ("u", DOTS)}


def read_tables(font):
    count = struct.unpack(">H", font[4:6])[0]
    records = [struct.unpack(">4s3L", font[12 + 16 * i:28 + 16 * i]) for i in range(count)]
    return {tag: font[at:at + length] for tag, _, at, length in records}


def find_glyph(cmap, letter):
    at = next(offset for platform, _, offset in (struct.unpack(">HHL", cmap[4 + 8 * i:12 + 8 * i]) for i in range(cmap[3])) if platform == 3)
    count = struct.unpack(">H", cmap[at + 6:at + 8])[0] // 2
    ends, starts, deltas, offsets = (at + 14, at + 16 + 2 * count, at + 16 + 4 * count, at + 16 + 6 * count)
    number = lambda place: struct.unpack(">H", cmap[place:place + 2])[0]
    for i in range(count):
        first, last, offset = number(starts + 2 * i), number(ends + 2 * i), number(offsets + 2 * i)
        if first <= ord(letter) <= last:
            glyph = number(offsets + 2 * i + offset + 2 * (ord(letter) - first)) if offset else ord(letter)
            return (glyph + number(deltas + 2 * i)) & 0xFFFF
    raise KeyError(letter)


def read_contours(glyph):
    contours = struct.unpack(">h", glyph[:2])[0]
    ends = struct.unpack(f">{contours}H", glyph[10:10 + 2 * contours])
    at = 12 + 2 * contours + struct.unpack(">H", glyph[10 + 2 * contours:12 + 2 * contours])[0]
    flags = []
    while len(flags) <= ends[-1]:
        flag, at = glyph[at], at + 1
        repeats, at = (glyph[at], at + 1) if flag & 8 else (0, at)
        flags += [flag] * (repeats + 1)

    def read_axis(short, same):
        nonlocal at
        values, value = [], 0
        for flag in flags:
            if flag & short:
                value += glyph[at] if flag & same else -glyph[at]
                at += 1
            elif not flag & same:
                value += struct.unpack(">h", glyph[at:at + 2])[0]
                at += 2
            values.append(value)
        return values

    xs, ys = read_axis(2, 16), read_axis(4, 32)
    points = list(zip(xs, ys))
    return [points[first:last + 1] for first, last in zip([0] + [end + 1 for end in ends], ends)]


def write_glyph(contours):
    points = [point for contour in contours for point in contour]
    xs, ys = zip(*points)
    ends, total = [], -1
    for contour in contours:
        total += len(contour)
        ends.append(total)
    steps = lambda values: b"".join(struct.pack(">h", b - a) for a, b in zip((0,) + values, values))
    data = struct.pack(">5h", len(contours), min(xs), min(ys), max(xs), max(ys)) + struct.pack(f">{len(ends)}HH", *ends, 0)
    data += bytes([1]) * len(points) + steps(xs) + steps(ys)
    return data + bytes(-len(data) % 4)


def draw_accent(rows, letter):
    left = (min(x for c in letter for x, _ in c) + max(x for c in letter for x, _ in c)) // 2 - PIXEL * 3 // 2
    top = max(y for c in letter for _, y in c) + PIXEL * len(rows)
    for row, pixels in enumerate(rows):
        for column, pixel in enumerate(pixels):
            if pixel == "#":
                x, y = left + column * PIXEL, top - row * PIXEL
                yield [(x, y - PIXEL), (x, y), (x + PIXEL, y), (x + PIXEL, y - PIXEL)]


def write_font(tables):
    checksum = lambda data: sum(struct.unpack(f">{len(data) // 4}L", data)) & 0xFFFFFFFF
    pad = lambda data: data + bytes(-len(data) % 4)
    tables[b"head"] = tables[b"head"][:8] + bytes(4) + tables[b"head"][12:]
    count, power = len(tables), 1
    while power * 2 <= count:
        power *= 2
    start = struct.pack(">LHHHH", 0x00010000, count, power * 16, power.bit_length() - 1, (count - power) * 16)
    at, body = 12 + 16 * count, b""
    for tag, data in sorted(tables.items()):
        start += struct.pack(">4s3L", tag, checksum(pad(data)), at + len(body), len(data))
        body += pad(data)
    font = start + body
    head = font.index(tables[b"head"][:8], len(start)) + 8
    return font[:head] + struct.pack(">L", (0xB1B0AFBA - checksum(font)) & 0xFFFFFFFF) + font[head + 4:]


def main():
    tables = read_tables((FONTS / "Kenney Pixel.ttf").read_bytes())
    places = struct.unpack(f">{len(tables[b'loca']) // 4}L", tables[b"loca"])
    glyphs = [tables[b"glyf"][a:b] for a, b in zip(places, places[1:])]
    for letter, (base, accent) in LETTERS.items():
        contours = read_contours(glyphs[find_glyph(tables[b"cmap"], base)])
        glyphs[find_glyph(tables[b"cmap"], letter)] = write_glyph(contours + list(draw_accent(accent, contours)))

    places = [0]
    for glyph in glyphs:
        places.append(places[-1] + len(glyph))
    tables[b"glyf"], tables[b"loca"] = b"".join(glyphs), struct.pack(f">{len(places)}L", *places)
    (FONTS / "Kenney Pixel Nordic.ttf").write_bytes(write_font({tag: data for tag, data in tables.items()}))


if __name__ == "__main__":
    main()
