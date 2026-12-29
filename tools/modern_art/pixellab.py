"""People in town who are drawn by PixelLab: reference/people/<name>/{south,east,north}.png, 64x64, standing still. The pixels are
used as they are. The walk, the chair and the arm that reaches for something are made here, in the same sheet as everybody else's.
"python pixellab.py grandma_inga" makes one of them, and without a name it makes them all."""
import colorsys
import math
import sys
from collections import Counter
from dataclasses import dataclass, field, replace
from functools import cached_property, partial

import player
import walk_reference
from canvas import OUT, Canvas, color
from walk_reference import REFERENCE

W, H, STEPS, GROUND = 40, 66, 8, 65
OUTLINE = color("#040116")
BOB = (1, 1, 0, 0)                       # the body is lowest when both feet are down
LIFT = (0, 2, 3, 2, 0, 0, 0, 0)          # how high a foot is, from the front and the back


class Frame(player.Frame):
    """The same as the player's, but with real colours instead of letters."""
    OUTLINE = OUTLINE

    def lay(self, dots, dx=0, dy=0):
        self.dots |= {(x + dx, y + dy): p for (x, y), p in dots.items()}
        return self

    def sprite(self, x, y, picture, colors):
        return self.lay({(x + i, y + j): colors[p] for j, line in enumerate(picture) for i, p in enumerate(line) if p != "."})


def standing(name, view, middle, skipped):
    """The picture as dots in the frame, with the feet on the ground. Rows that look like the next one can be left out, to make somebody shorter."""
    picture = Canvas.load(REFERENCE / "people" / name / f"{view}.png")
    rows = [row for y, row in enumerate(picture.px) if y not in skipped]
    bottom = max(y for y, row in enumerate(rows) if any(p[3] for p in row))
    return {(x - middle + W // 2, y - bottom + GROUND): p[:3] for y, row in enumerate(rows) for x, p in enumerate(row) if p[3]}


def part(dots, test):
    return {dot: p for dot, p in dots.items() if test(*dot)}


# --- Grandma Inga: a long coat that hides the legs, and a cane ---

COAT, FOLD, DARK, SKIN, SKIN_SHADOW, WOOD, SOCK = (color(c) for c in ("#914d88", "#682867", "#441934", "#fac797", "#ec9469", "#a05a3a", "#554576"))
SHOE = dict(zip("18pn", (OUTLINE, DARK, color("#813a35"), color("#a05a3a"))))
FAR_SHOE = SHOE | {"p": color("#522135"), "n": color("#7a2f31"), "8": color("#2d223e")}
SHOE_PICTURE = (".111111...", ".1888881..", ".1888ppnp1", ".1111pppp1", "....111111")
HEM = 60                                 # the last row of the coat, when she stands still


def inga():
    front, back = standing("grandma_inga", "south", 31, {36, 49, 50, 52}), standing("grandma_inga", "north", 31, {50, 52})
    side = standing("grandma_inga", "east", 31, {35, 49, 51, 52})
    return [inga_from_the_side(side), inga_turned(front, cane=lambda x, y: x < 9 and y > 50), inga_turned(back, cane=lambda x, y: x > 31 and y > 50)]


def inga_turned(still, cane):
    """The feet take turns below the coat, and the cane is lifted together with the foot on the other side."""
    stick = part(still, cane)
    rest = {dot: p for dot, p in still.items() if dot not in stick}
    coat, feet = part(rest, lambda x, y: y < HEM), part(rest, lambda x, y: y >= HEM - 1)
    is_left = min(x for x, _ in stick) < W // 2
    frames = [Frame().lay(still)]
    for step in range(STEPS):
        left, right, frame = LIFT[step], LIFT[(step + 4) % STEPS], Frame()
        frame.lay(stick, dy=-min(2, right if is_left else left))
        frame.lay(part(feet, lambda x, y: x < W // 2), dy=-left).lay(part(feet, lambda x, y: x >= W // 2), dy=-right)
        frames.append(frame.lay(coat, dy=BOB[step % 4]))
    return frames


def inga_from_the_side(still):
    hand = (24, 47)
    coat = part(still, lambda x, y: y < HEM)
    for x, y in list(coat):                                     # what the cane hides
        if y > hand[1] + 1 and 21 < x < 27:
            coat[x, y] = OUTLINE if y == HEM - 1 else FOLD if y == HEM - 2 else COAT
    fist = part(still, lambda x, y: 22 < x < 28 and 44 < y < 49)

    def shoe(frame, x, lift, is_far):
        colors = FAR_SHOE if is_far else SHOE
        frame.limb([(x + 3, HEM - 4), (x + 3, GROUND - 4 - lift)], 4, SOCK if not is_far else DARK, DARK)
        frame.sprite(x, GROUND - 4 - lift, SHOE_PICTURE, colors)

    def walk(near, far, stick, bob=0):
        frame = Frame()
        for (dx, lift), is_far in ((far, True), (near, False)):
            shoe(frame, 14 + round(dx), round(lift), is_far)
        frame.lay(coat, dy=bob)
        dx, lift = stick
        frame.limb([(hand[0], hand[1] + bob), (hand[0] + 1 + dx, GROUND - 1 - lift)], 1, WOOD, WOOD)
        return frame.lay(fist, dy=bob)

    def foot_at(phase):
        if phase < 0.5:
            return 4.5 * (1 - 4 * phase), 0
        t = (phase - 0.5) * 2
        return -4.5 * math.cos(t * math.pi), 2.4 * math.sin(math.pi * t)

    frames = [walk((-1, 0), (3, 0), (0, 0))]
    for step in range(STEPS):
        near, far = foot_at(step / STEPS), foot_at((step / STEPS + 0.5) % 1)
        frames.append(walk(near, far, (far[0] * 0.9, far[1]), BOB[step % 4]))

    reach = walk((-1, 0), (3, 0), (0, 0))
    reach.limb([(31, 40), (35, 40)], 3, SKIN, SKIN_SHADOW)
    reach.limb([(25, 39), (32, 40)], 5, COAT, FOLD)
    frames += [reach, inga_sitting(coat, drinks=False), inga_sitting(coat, drinks=True)]
    return frames


def inga_sitting(coat, drinks):
    frame, down, seat = Frame(), 5, 55
    for x, is_far in ((29, True), (27, False)):
        frame.limb([(x + 3, 54), (x + 3, 61)], 4, DARK if is_far else SOCK, DARK)
        frame.sprite(x, GROUND - 4, SHOE_PICTURE, FAR_SHOE if is_far else SHOE)
    frame.lay(part(coat, lambda x, y: y < seat - down and not (x > 25 and y > 42)), dy=down)
    for x, y in list(frame.dots):                               # the arm that held the cane isn't there
        if 14 < x < 26 and 42 < y < seat:
            frame.dots[x, y] = COAT
    for x in range(W):
        if (x, seat - 1) in frame.dots:
            frame.dots[x, seat] = OUTLINE
    frame.limb([(21, 51), (30, 51), (31, 56)], 7, COAT, FOLD)
    for x in range(17, 24):                                     # no line between the coat and the knees
        for y in range(47, seat):
            frame.dots[x, y] = COAT
    shoulder, elbow, wrist, hand = (19, 41), *(((23, 46), (27, 41), (28, 38)) if drinks else ((21, 46), (27, 45), (30, 44)))
    frame.limb([wrist, hand], 3, SKIN, SKIN_SHADOW)
    frame.limb([shoulder, elbow, wrist], 5, COAT, FOLD)
    cup = dict(zip("1aoO", (OUTLINE, color("#7a4a34"), color("#e8dcc8"), color("#c4b8a8"))))
    return frame.sprite(*((28, 32) if drinks else (31, 41)), (".1111.", "1aaaa1", "1oooO1", "1oooO1", ".1111."), cup)


# --- Everybody else. The steps from the side come from walk_reference.py ---

@dataclass
class Person:
    """Where things are in the pictures from PixelLab, 64x64. The colours are read from the pictures."""
    name: str
    hem: int                             # the last row of the clothes, where the legs begin
    arm: tuple                           # from the side, the arm that hangs down: its first and last column, and the row in the middle of the hand
    middle: tuple = (30, 30, 30)         # the column in the middle of the body, from the side, the front and the back
    cuff: int = 0                        # a row of the edge, if the trousers are rolled up
    has_boots: bool = False
    has_coat: bool = False               # it goes down to the knees
    short_sleeves: bool = False
    flap: tuple = ()                     # an apron from the side: (first column, last row)
    hem_in_front: int = 0                # when it isn't the same from the front and the back
    mouth: int = 18                      # the row where the cup goes, from the side
    skipped: tuple = ()                  # rows to leave out, or to have twice, so everybody gets a height of their own
    twice: tuple = ()
    lower: tuple = ()                    # rows to leave out of the head and the clothes. The legs stay where they are, so no other row changes
    neck: int = 23                       # the first row of the body, for the two below
    slim_head: tuple = ((), (), ())      # columns to leave out, from the side, the front and the back
    slim_body: tuple = ((), (), ())
    arms: tuple = ()                     # from the front: the last column of one arm and the first of the other, from the middle. Found by itself if there's a gap
    own: str = ""                        # colours that are hard to find in the picture: "h9056a8 w..."
    like: str = ""                       # painted from somebody else's pictures, in other colours
    paint: dict = field(default_factory=dict)

    @property
    def shorter(self):
        return len(self.skipped) - len(self.twice)

    @cached_property
    def pictures(self):
        pictures = [Canvas.load(REFERENCE / "people" / (self.like or self.name) / f"{view}.png") for view in ("east", "south", "north")]
        for part_of, new in self.paint.items():
            repaint(self, pictures, part_of, new)
        for picture, middle, head, body in zip(pictures, self.middle, self.slim_head, self.slim_body):
            picture.px = squeezed(picture.px, self.lower, middle, self.neck, head, body)
        return pictures

    @cached_property
    def colors(self):
        return colors_of(self)


def squeezed(rows, lower, middle, neck, head, body):
    """Smaller without a blur: whole rows and columns are left out. What is above moves down, and what is beside moves in towards the middle."""
    empty = (0, 0, 0, 0)
    new = []
    for y, row in enumerate(rows):
        gone = body if y >= neck else head
        left, right = [x for x in gone if x <= middle], [x for x in gone if x > middle]
        kept = [p for x, p in enumerate(row) if x not in gone]
        new.append([empty] * len(left) + kept + [empty] * len(right))
    return [[empty] * len(rows[0]) for _ in lower] + [row for y, row in enumerate(new) if y not in lower]


def light(p):
    return p[0] * 0.3 + p[1] * 0.59 + p[2] * 0.11


def darker(p, amount):
    return tuple(round(v * amount) for v in p)


def common(picture, rows, columns, test=lambda p: True, share=0.0):
    """The colours in a part of a picture, the most common one first. Those with less than a share of what the first one has are left out."""
    found = [(p, n) for p, n in Counter(picture.px[y][x][:3] for y in rows for x in columns if picture.px[y][x][3]).most_common() if test(p)]
    return [p for p, n in found if n >= found[0][1] * share]


def ramp(picture, rows, columns, outline, share=0.45, but_not=lambda p: False):
    """A colour and its shadow: the lightest of those that there is much of, and a darker one."""
    is_bright = lambda p: light(p) > light(outline) + 14 and not but_not(p)
    found = common(picture, rows, columns)
    main = max(common(picture, rows, columns, is_bright, share) or found[:1], key=light)
    shadow = next((p for p in found if light(outline) + 6 < light(p) < light(main) * 0.86 and max(abs(a - b) for a, b in zip(p, main)) < 90), darker(main, 0.68))
    return main, shadow


def colors_of(person):
    """The colours of the letters in walk_reference.py."""
    picture, (left, right, hand) = person.pictures[0], person.arm
    outline = min(common(picture, range(64), range(64))[:2], key=light)
    bright = lambda p: light(p) > light(outline) + 14
    sleeve = ramp(picture, range(25, 32 if person.short_sleeves else 37), range(left + 1, right), outline)
    hands = common(picture, range(hand - 1, hand + 2), range(left + 1, right + 1), lambda p: bright(p) and p[0] > p[2] + 40)
    skin = max(hands[:2], key=light)
    skin = skin, next((p for p in hands if light(p) < light(skin) * 0.88), darker(skin, 0.75))
    knees = range(53, 56) if person.has_coat else range(47, 52)
    pants = ramp(picture, knees, range(24, 38), outline, but_not=lambda p: p[0] > p[2] + 40)
    shoe = ramp(picture, range(57, 61), range(25, 36), outline, 0.6)
    sole = next(iter(common(picture, range(59, 63), range(25, 37), lambda p: light(p) > 135)), shoe[1])
    cuff = next(iter(common(picture, (person.cuff,), range(26, 34), bright)), pants[0]) if person.cuff else None
    edge = shoe if person.has_boots else (cuff, darker(cuff, 0.68)) if cuff else pants
    found = dict(zip("1tTsSpPcChHwW", (outline, *sleeve, *skin, *pants, *edge, *shoe, sole, darker(sole, 0.7))))
    return found | {one[0]: color("#" + one[1:])[:3] for one in person.own.split()}


def repaint(person, pictures, part_of, new):
    """Other clothes or other hair: the colours of one part get a new hue, and become lighter or darker."""
    hue, saturation, value = new
    rows = {"top": range(23, person.hem + 1), "hair": range(0, 12)}[part_of]
    kept = {p for picture in pictures[:2] for p in common(picture, range(13, 18) if part_of == "hair" else range(40, 46), range(27, 36))}
    for picture in pictures:
        colors = {p for p in common(picture, rows, range(64)) if 26 < light(p) < 190 and (part_of == "hair" or not p[0] > p[2] + 50)}
        for y in range(person.hem + 1):
            for x, p in enumerate(picture.px[y]):
                is_part = p[:3] in colors and (part_of == "top" and y >= 14 or part_of == "hair" and (y < 12 or p[:3] not in kept) and y < 24)
                if p[3] and is_part:
                    picture.px[y][x] = tuple(round(v * 255) for v in colorsys.hsv_to_rgb(hue, saturation, min(1, max(p[:3]) / 255 * value))) + (255,)


def sheet_of(person):
    return [from_the_side(person), *(turned(person, person.pictures[i], person.middle[i], steps) for i, steps in ((1, walk_reference.FRONT), (2, walk_reference.BACK)))]


def lines_of(person, picture, middle, rows):
    """Some rows of a picture as dots in the frame."""
    bottom = max(y for y, row in enumerate(picture.px) if any(p[3] for p in row))
    dots, y = {}, GROUND - bottom + person.shorter
    for row, line in enumerate(picture.px):
        for _ in range(0 if row in person.skipped else 2 if row in person.twice else 1):
            if row in rows:
                dots |= {(x - middle + W // 2, row + y): p[:3] for x, p in enumerate(line) if p[3]}
            y += 1
        y -= 1
    return dots


def hands_in_front(person, picture, middle):
    """The columns inside the arms, counted from the middle: there is a gap between the hand and the leg."""
    hand = person.arm[2]
    sides = []
    for direction in (-1, 1):
        edges = []
        for y in range(hand - 2, hand + 3):
            x = middle
            while 0 < x < 63 and picture.px[y][x][3]:
                x += direction
            if any(picture.px[y][i][3] for i in (range(0, x) if direction < 0 else range(x, 64))):
                edges.append(x - middle)
        edge = sorted(edges)[len(edges) // 2] if edges else 0
        sides.append(edge if abs(edge) > 5 else 9 * direction)
    return sides


def narrower(legs, columns):
    """Legs for slim hips: each of the trousers loses some columns, or gets one more if it is less than nothing. The shoes keep their size."""
    if columns < 0:
        wider = {(x + (1 if x > 4 else -1 if x < -4 else 0), y): what for (x, y), what in legs.items()}
        return wider | {(x, y): legs[x - 1 if x > 0 else x + 1, y] for x, y in legs if abs(x) == 5}
    slim = {}
    for side in (-1, 1):
        leg = {dot: what for dot, what in legs.items() if dot[0] * side > 0 or dot[0] == 0 and (side, dot[1]) in legs}
        first = min(y for (_, y), what in leg.items() if what in "hH") - 1
        room = max(0, min(abs(x) for x, y in leg if y >= first) - 1)    # how far the shoe can move before it meets the other one
        for (x, y), what in leg.items():
            column, gone = abs(x), max(0, columns - room) if y >= first else columns
            if not 5 <= column < 5 + gone:
                slim[x - side * (columns if column >= 5 else columns - gone), y] = what
    return slim


def fitting(steps, legs):
    """The steps with the legs as wide as they are when the person stands still."""
    def width(dots):
        return sum(1 for _, y in dots if GROUND - 14 <= y <= GROUND - 8)

    def average(columns):
        return sum(width([(x, y + GROUND) for x, y in narrower(walking, columns)]) for walking, _ in steps) / len(steps)

    wanted = width(legs) * (1.08 if steps is walk_reference.BACK else 1)      # from behind, the leg that is further away is always thinner
    columns = min((-1, 0, 1, 2), key=lambda n: abs(average(n) - wanted))
    return [(narrower(walking, columns), rise) for walking, rise in steps]


def in_one_piece(dots):
    """Without the loose pixels, like those of a leg just below the hand."""
    pieces, left = [], set(dots)
    while left:
        piece, new = set(), {left.pop()}
        while new:
            piece |= new
            new = {(x + dx, y + dy) for x, y in new for dx in (-1, 0, 1) for dy in (-1, 0, 1)} & left
            left -= new
        pieces.append(piece)
    return {dot: dots[dot] for dot in max(pieces, key=len, default=())}


def turned(person, picture, middle, steps):
    """From the front or the back. The steps come from walk_reference.py, and the arms swing with the leg on the other side."""
    still = lines_of(person, picture, middle, range(64))
    left_arm, right_arm = person.arms or hands_in_front(person, picture, middle)
    legs = lines_of(person, picture, middle, range((person.hem_in_front or person.hem) + 1, 64))
    top = min(y for _, y in legs)
    last = min(y for _, y in still) - min(y for y, row in enumerate(picture.px) if any(p[3] for p in row)) + person.arm[2] + 3
    hands = part(still, lambda x, y: last - 14 <= y <= last + 1 and not left_arm < x - W // 2 < right_arm)
    body = {dot: p for dot, p in still.items() if dot not in hands and dot not in legs}
    frames = [Frame().lay(still)]
    for number, (trousers, rise) in enumerate(steps if person.has_coat else fitting(steps, legs)):
        frame = Frame()
        if person.has_boots:
            trousers = with_boots(trousers)
        swing = (2, 2, 1, 0, -2, -2, -1, 0)[number]                # more than nothing: the left hand is in front of the body
        for is_right in (False, True):
            forward = -swing if is_right else swing
            hand = in_one_piece(part(hands, lambda x, y: (x >= W // 2) == is_right))
            up, inwards = -rise - (forward > 1) - (forward < 0), (-1 if is_right else 1) * (abs(forward) // 2)
            frame.lay(part(hand, lambda x, y: y < last - 6), dy=up).lay(part(hand, lambda x, y: y >= last - 6), dx=inwards, dy=up)
        frame.lay({(x + W // 2, y + GROUND): person.colors[what] for (x, y), what in trousers.items() if y + GROUND >= top - rise - 1})
        frames.append(frame.lay(body, dy=-rise))
    return frames


def with_boots(trousers):
    """The last rows of the trousers are boots instead."""
    low = [dot for dot, what in trousers.items() if what in "cC"]
    return trousers | {(x, y): "h" if what == "p" else "H" for (x, y), what in trousers.items() if what in "pP" and any(abs(x - i) < 4 and 0 <= j - y < 4 for i, j in low)}


def without_arm(person):
    """The head and the clothes from the side, and what the arm hid is filled in. Rows and columns as in the picture."""
    picture, (left, right, hand), colors = person.pictures[0], person.arm, person.colors
    body = {(x, y): p[:3] for y, row in enumerate(picture.px[:person.hem + 1]) for x, p in enumerate(row) if p[3]}
    for y in range(29, person.hem):
        if not person.has_coat or y < hand + 4:
            back = min(x for x, j in body if j == y)
            for x in range(max(back + 1, left), right + 1):
                if (x, y) in body:
                    body[x, y] = colors["T" if x == back + 1 else "t"]
    for x in range(left - 2, right + 2):                        # the edge of the clothes, where the hand was
        if (x, person.hem) in body and not person.has_coat:
            body[x, person.hem] = colors["1"]
    if person.flap:
        first, last = person.flap
        body |= {(x, y): p[:3] for y in range(person.hem, last + 1) for x, p in enumerate(picture.px[y]) if p[3] and x >= first}
    return body


def from_the_side(person):
    picture, middle, colors, body = person.pictures[0], person.middle[0], person.colors, without_arm(person)
    bottom = max(y for y, row in enumerate(picture.px) if any(p[3] for p in row))
    down = walk_reference.GROUND - bottom + person.shorter      # the body is moved, so the legs always reach the ground
    knees = [x for y in range(46, 50) for x, p in enumerate(picture.px[y]) if p[3]]
    legs_dx = 0 if person.has_coat else round((min(knees) + max(knees)) / 2 - 31)
    arm_dx = person.arm[0] - 24
    to_frame = dict(dx=W // 2 - middle, dy=GROUND - walk_reference.GROUND)

    def painted(dots, dx, dy, is_arm=False):
        # Short sleeves: skin from the elbow and down.
        names = lambda y, what: what.translate(str.maketrans("tT", "sS")) if is_arm and person.short_sleeves and y > 32 else what
        return {(x + dx, y + dy): colors[names(y, what)] for (x, y), what in dots.items()}

    still = lines_of(person, picture, middle, range(64))
    frames = [Frame().lay(still)]
    for legs, near, far, rise in walk_reference.STEPS:
        hem = person.hem + down - rise
        trousers = {(x, y): what for (x, y), what in legs.items() if y >= hem - 1}
        if person.has_boots:
            trousers = with_boots(trousers)
        frame = Frame().lay(painted(far, arm_dx if min(x for x, _ in far) < 24 else legs_dx, down, True) if far else {}, **to_frame)
        frame.lay(painted(trousers, legs_dx, 0), **to_frame)
        frame.lay(body, dx=to_frame["dx"], dy=to_frame["dy"] + down - rise)
        frames.append(frame.lay(painted(near, arm_dx, down, True), **to_frame))

    moved = to_frame["dy"] + down
    body = {(x + to_frame["dx"], y + moved): p for (x, y), p in body.items()}
    reach = Frame().lay({dot: p for dot, p in still.items() if dot[1] > person.hem + moved}).lay(body)
    hand = {(x + to_frame["dx"], y + moved) for x in range(person.arm[0] - 2, person.arm[1] + 2) for y in range(person.hem + 1, person.arm[2] + 5)}
    hand = {dot for dot in hand if reach.dots.get(dot) in (colors["s"], colors["S"]) or reach.dots.get(dot) and reach.dots[dot][0] > reach.dots[dot][2] + 70}
    for x, y in hand:
        reach.dots[x, y] = colors["p"]
    bent_arm(person, reach, (19, 26 + moved), (25, 28 + moved), (31, 28 + moved), (34, 28 + moved))
    return frames + [reach] + [on_a_chair(person, body, moved, drinks) for drinks in (False, True)]


def bent_arm(person, frame, shoulder, elbow, wrist, fist):
    colors, frame.OUTLINE = person.colors, person.colors["1"]
    frame.limb([wrist, fist], 3, colors["s"], colors["S"])
    frame.limb([elbow, wrist], *((4, colors["s"], colors["S"]) if person.short_sleeves else (5, colors["t"], colors["T"])))
    frame.limb([shoulder, elbow], 5, colors["t"], colors["T"])


def on_a_chair(person, body, moved, drinks):
    frame, seat, colors = Frame(), 54, person.colors
    frame.OUTLINE = colors["1"]
    last = (44 if person.has_coat else person.hem) + moved
    for x, foot, width, tones, is_far in ((21, 32, 5, "PP", True), (19, 30, 6, "pP", False)):
        pieces = player.Frame()
        player.shoe(pieces, foot, player.GROUND, 0, is_far)
        frame.lay({dot: colors[dict(zip("0pgwW", "1hHhw"))[what]] for dot, what in pieces.dots.items()})
        frame.limb([(foot, 52), (foot, 59)], width, *(colors[tone] for tone in tones))
        for y in range(player.GROUND - (7 if person.has_boots else 3), player.GROUND - 1):
            for dx in range(-3, 3):
                if frame.dots.get((foot + dx, y)) in (colors["p"], colors["P"]):
                    frame.dots[foot + dx, y] = colors["C" if is_far else "c"]
        lap = ("TT" if is_far else "tT") if person.has_coat else tones
        frame.limb([(x, 52), (foot, 52), (foot, 53)], width, *(colors[tone] for tone in lap))
    down = seat - last
    frame.lay(part(body, lambda x, y: y <= last), dy=down)
    y, mouth = 26 + moved + down, person.mouth + moved + down
    bent_arm(person, frame, (18.5, y), *(((23, y + 5), (26, mouth + 6), (27, mouth + 3)) if drinks else ((22, y + 5.5), (27, 45), (30, 44.5))))
    cup = dict(zip("1aoO", (colors["1"], color("#7a4a34"), color("#e8dcc8"), color("#c4b8a8"))))
    return frame.sprite(*((27, mouth - 1) if drinks else (31, 41)), (".1111.", "1aaaa1", "1oooO1", "1oooO1", ".1111."), cup)


# --- The sheet: side, towards you, away from you. Standing, eight steps, and from the side also reaching, sitting and drinking ---

EVERYBODY = [
    # The figures the player can choose between: player, player_2... Without characters/player.png the layers from player.py are used again.
    Person("player", 39, (25, 30, 41), (31, 31, 31), mouth=14, skipped=(47, 53)),
    Person("player_2", 40, (24, 31, 42), (30, 31, 31), mouth=16),
    Person("player_3", 37, (26, 32, 41), (32, 30, 31), mouth=16),
    Person("player_4", 36, (25, 31, 40), (31, 30, 31), cuff=54, mouth=15, own="hb02438 H712147 wecf7fa Wa0bcd1", hem_in_front=39),
    Person("sune", 51, (24, 31, 42), (30, 30, 31), has_coat=True, arms=(-13, 11)),
    Person("nilla", 39, (24, 30, 41), (30, 29, 30), cuff=55, skipped=(47, 51)),
    Person("emelie", 37, (26, 32, 41), (31, 30, 31), cuff=54, short_sleeves=True, own="t3f5978 T2b3058 c68839e C56618e h9056a8 H6e3986 we8f8ff W8caad2", flap=(34, 46), hem_in_front=46, skipped=(48, 50, 51)),
    Person("ralf", 40, (24, 30, 43), (30, 30, 31), mouth=17, own="p3d3d48 P231e30 c484b56 C2d2b39 h2d2b39 H231e30 w5f6571 W3d3d48", twice=(47, 50, 51)),
    Person("viggo", 38, (23, 30, 41), cuff=55, mouth=17, own="hbb312e H7b1734 we5f7fc W9eb9d5", skipped=(47, 51)),
    Person("fatima", 38, (24, 31, 41), (30, 30, 31), skipped=(47, 50)),
    Person("sonja", 51, (22, 32, 46), (30, 31, 31), has_coat=True, mouth=23, lower=(8, 11, 34, 38), slim_head=((24,), (), ()), skipped=(53,)),
    Person("goran", 41, (22, 30, 43), (31, 31, 31), has_boots=True, mouth=20, skipped=(47,)),
    Person("amina", 42, (24, 31, 43), (30, 30, 30), has_boots=True, skipped=(47, 50)),
    Person("tariq", 41, (21, 30, 45), (30, 31, 30), cuff=56),
    Person("agneta", 41, (24, 30, 43), (30, 31, 31), cuff=56, mouth=19, lower=(4, 9, 35),
           slim_head=((20, 22, 27), (20, 22, 41, 43), (22, 25, 38, 41)), slim_body=((27,), (), ())),
    Person("bengt", 42, (22, 31, 44), (31, 31, 31), cuff=53, has_boots=True, mouth=20, skipped=(47,)),
    Person("mehmet", 42, (24, 31, 44), (30, 30, 31), cuff=56, mouth=16, skipped=(50,)),
    Person("lisa", 38, (24, 31, 43), (30, 31, 31), cuff=56, lower=(6, 10),
           slim_head=((22, 24, 37), (22, 39), (23, 39)), slim_body=((22,), (), ())),
    Person("oskar", 41, (25, 30, 45), (31, 31, 31), cuff=56, skipped=(50,)),
    Person("otto", 51, (21, 31, 46), (30, 31, 31), has_coat=True, mouth=22, arms=(-12, 11), lower=(4, 10, 34, 40), twice=(54,), neck=28,
           slim_head=((21, 24, 35), (20, 42), (22, 41)), slim_body=((23, 35), (20, 23, 38, 42), (22, 25, 38, 41))),
    Person("yasmin", 39, (26, 31, 41), (30, 30, 30), cuff=56, skipped=(47, 51)),
    Person("hugo", 42, (25, 31, 45), (30, 30, 30), cuff=56, mouth=20, lower=(4, 7, 36), slim_head=((23,), (20, 41), (21, 40))),
    Person("maja", 40, (25, 31, 42), (30, 30, 30), cuff=56, skipped=(47, 50, 53)),
    Person("kevin", 38, (26, 33, 41), (31, 31, 31), cuff=56, mouth=16),
    Person("ellen", 37, (26, 32, 40), (30, 31, 31), cuff=56, skipped=(47,)),
    Person("ines", 38, (27, 32, 41), (30, 30, 31), has_boots=True, skipped=(46,)),
    Person("linnea", 39, (24, 30, 41), (29, 30, 30), cuff=56, skipped=(47, 50)),
    Person("nils", 39, (25, 31, 43), (31, 31, 31), cuff=54, mouth=19, skipped=(50,)),
]


def in_new_colors(name, like, **paint):
    return replace(next(person for person in EVERYBODY if person.name == like), name=name, like=like, paint=paint)


# Hue, how strong it is, and how light it is compared to the old one.
EVERYBODY += [
    in_new_colors("seller_1", "bengt", top=(0.6, 0.45, 1.0)),
    in_new_colors("seller_2", "ellen", top=(0.93, 0.5, 1.05)),
    in_new_colors("seller_3", "mehmet", top=(0.09, 0.5, 1.35)),
    in_new_colors("stranger", "hugo", top=(0.74, 0.4, 0.75)),
    in_new_colors("elliot", "nils", top=(0.12, 0.8, 1.3), hair=(0.05, 0.55, 0.5)),
]
PEOPLE = {"grandma_inga": inga} | {person.name: partial(sheet_of, person) for person in EVERYBODY}


def main(names):
    for name in names:
        sheet = Canvas(W * 12, H * 3)
        for row, frames in enumerate(PEOPLE[name]()):
            for column, frame in enumerate(frames):
                for (x, y), p in frame.dots.items():
                    if 0 <= x < W and 0 <= y < H:
                        sheet.px[row * H + y][column * W + x] = tuple(p) + (255,)
        sheet.save(OUT / "characters" / f"{name}.png")


if __name__ == "__main__":
    main(sys.argv[1:] or PEOPLE)
