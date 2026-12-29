"""The player: a body, and layers with hair, clothes and hats to put on top of it. PlayerPainter in the game does that, with the
colours the player has chosen. A pixel is a number in TONES (see player_parts.py), and has the alpha CODE. Run it alone to make them all."""
import math

from canvas import OUT, Canvas, color
from player_parts import (CHEST, FACE, HAIR, HATS, HOODIE, LEGS_FRONT, ON_THE_FACE, SHOES_BACK, SHOES_FRONT, SWEATER, rows)

W, H, STEPS = 40, 66, 8
VIEWS = ("side", "front", "back")
TONES = "hHbBsSFm1234567pgwWxXy"         # the same order as Tones in PlayerPainter
CODE, HOLE = 254, 253
REAL = {"0": "#18101c", "e": "#f6efe8", "r": "#b4b0be", "o": "#e8dcc8", "O": "#c4b8a8", "q": "#8a5a44", "Q": "#6a4034", "k": "#f0c868",
        "L": "#75708a", "a": "#7a4a34"}

TOP = 3                                  # the row in the frame where the head starts
COLLAR = 15                              # the first row that is clothes and not head
LEGS = 37                                # the first row of the legs, from the front and the back
MIDDLE = 8                               # how far in the pictures from the front and the back are
SIDE = 11
SEAT = 13                                # how much lower somebody sits
BOB = (1, 1, 0, 0)                       # the body is lowest when both feet are down
STRIDE, GROUND, LEG = 6.8, 61, 18.9
HIP, SHOULDER = 41, 24


class Frame:
    OUTLINE = "0"

    def __init__(self):
        self.dots = {}

    def put(self, x, y, picture, only=lambda row, column: True):
        for row, line in enumerate(picture):
            for column, letter in enumerate(line):
                if letter != "." and only(row, column):
                    self.dots[x + column, y + row] = letter
        return self

    def limb(self, points, width, fill, dark):
        """A bent arm or leg: one colour with a shadow at the back, and an outline."""
        inside = set()
        for (x0, y0), (x1, y1) in zip(points, points[1:]):
            n = int(max(abs(x1 - x0), abs(y1 - y0), 1) * 3)
            for k in range(n + 1):
                x, y = (round(a + (b - a) * k / n - width / 2 + 0.01) for a, b in ((x0, x1), (y0, y1)))
                inside |= {(x + i, y + j) for i in range(width) for j in range(width)
                           if width <= 3 or not (i in (0, width - 1) and j in (0, width - 1))}
        for x, y in inside:
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                if (x + dx, y + dy) not in inside:
                    self.dots[x + dx, y + dy] = self.OUTLINE
        for x, y in inside:
            is_shadow = (x - 1, y) not in inside or (x - 2, y) not in inside and width > 4
            self.dots[x, y] = dark if is_shadow else fill
        return inside


# --- Clothes ---

class Outfit:
    """How one of the garments looks from every side."""
    def __init__(self, name):
        self.name = name
        self.has_skirt = name in ("coat", "dress")
        base = HOODIE if name == "hoodie" else SWEATER
        self.rows = {view: [list(line) for line in base[view]] for view in VIEWS}
        getattr(self, name, lambda: None)()

    def paint(self, view, row, start, letters):
        """Row 0 is the collar. Longer garments go on below the hem."""
        lines = self.rows[view]
        while len(lines) <= row:
            lines.append(["."] * len(lines[0]))
        for i, letter in enumerate(letters):
            if letter != ".":
                lines[row][start + i] = letter

    def sweater(self):
        for view, columns in (("front", range(8, 16, 2)), ("back", range(8, 16, 2)), ("side", range(5, 12, 2))):
            for row in range(5, 18, 3):
                for x in columns:
                    if self.rows[view][row][x] == "3":
                        self.rows[view][row][x] = "2"

    def stripes(self):
        for view in VIEWS:
            for row in range(3, 20):
                if row % 5 < 2:
                    self.rows[view][row] = [{"4": "o", "3": "o", "2": "O", "1": "O"}.get(p, p) for p in self.rows[view][row]]

    def apron(self):
        for row in range(5, 34):
            is_bib = row < 10
            self.paint("front", row, 8 if is_bib else 7, "0qqqqqq0" if is_bib and row > 5 else "0kkkkkk0" if is_bib else
                       "0QQQQQQQQ0" if row == 33 else "0qqqqqqqQ0")
            self.paint("side", row, 9 if is_bib else 8, ("qqqQ" if is_bib and row > 5 else "kkkk" if is_bib else "qqqqQ") if row < 21 else "qqqqQ0")
        for row in range(2, 5):
            self.paint("front", row, 9, "q....Q")
            self.paint("back", row, 9, "Q....Q")
        for column, letters in ((16, "QQQQQQ"), (17, "Q....Q"), (18, "Q....Q")):
            self.paint("front", column, 9, letters)
        self.paint("back", 17, 6, "0qqqqkkqqqq0")
        self.paint("back", 18, 10, "0kk0")
        self.paint("back", 19, 10, "k00k")
        self.paint("side", 34, 8, "000000")

    def dungarees(self):
        for row in range(4, 22):
            is_strap = row < 9
            self.paint("front", row, 8, "6......5" if is_strap else "77777775" if row == 9 else "76666665")
            self.paint("back", row, 8, "6......5" if row < 12 else "66666665")
            self.paint("side", row, 5, "......5" if row < 6 else "......65" if is_strap else "......775" if row == 9 else "...666665" if row > 12 else ".....6665")
        for view in ("front", "back"):
            for row in (18, 19, 20, 21):
                self.paint(view, row, 6, "0" + "6" * 9 + "50")
        for row in range(17, 21):
            self.paint("side", row, 3, "0666666650" if row < 20 else "0666666650")
        self.paint("front", 10, 8, "k......k")
        for row, letters in ((12, "555555"), (13, "577775"), (14, "555555")):
            self.paint("front", row, 9, letters)

    def coat(self):
        for row, letters in enumerate(("..0330ssss0330..", "0033320ss0233300", "233333200233333", "3333333223333333")):
            self.paint("front", row, 4, letters.ljust(16, ".")[:16])
        self.rows["front"][0] = list("......02330ssss03320....")
        self.rows["front"][1] = list("....0023332ss2333200....")
        self.rows["front"][2] = list("....0233310oo0133320....")
        self.rows["front"][3] = list("...001333310013333200...")
        self.rows["back"][0] = list("......033333333330......")
        self.rows["back"][1] = list("....00222222222222200...")
        for row in range(4, 32):
            self.paint("front", row, 11, "0" if row > 4 else "1")
        for row in (8, 13, 18, 23):
            self.paint("front", row, 13, "k")
        for row in range(18, 32):
            edge = 6 if row < 25 else 5
            inside = 22 - 2 * edge
            for view in ("front", "back"):
                self.paint(view, row, edge, "0" + "2" + "3" * (inside - 3) + "20" if view == "back" else "0" + "3" * (11 - edge - 1) + "0" + "3" * (17 - (11 - edge) - 12 + edge) + "2" + "0")
        for view in ("front", "back"):
            self.paint(view, 32, 5, "0" * 14)
        for row in range(26, 32):
            self.paint("back", row, 11, "1")
        for row in (17, 18):
            self.paint("front", row, 7, "2222")
        self.paint("side", 0, 6, "0333sS0")
        self.paint("side", 1, 5, "033333o0")
        for row in range(19, 32):
            self.paint("side", row, 2 if row > 25 else 3, "0" + "3" * (9 if row > 25 else 8) + ("20" if row > 25 else "20"))
        self.paint("side", 32, 2, "0" * 13)

    def dress(self):
        for view in ("front", "back"):
            self.paint(view, 13, 7, "0111111110")
            for row in range(14, 34):
                edge = 7 if row < 18 else 6 - max(0, min(3, (row - 18) // 4))
                width = 24 - 2 * edge
                middle = "".join("2" if (x + row // 9) % 4 == 3 else "3" for x in range(width - 3))
                self.paint(view, row, edge, "0" + middle + "20" if row < 33 else "0" * width)
        self.paint("side", 13, 3, "01111111110")
        for row in range(14, 34):
            flare = max(0, min(2, (row - 15) // 5))
            width = 11 + 2 * flare
            self.paint("side", row, 3 - flare, "0" + "".join("2" if x % 4 == 0 else "3" for x in range(width - 2)) + "0" if row < 33 else "0" * width)

    def sleeve(self, is_far):
        return ("2", "1") if is_far else ("3", "2")

    def striped(self, inside, frame):
        if self.name == "stripes":
            for x, y in inside:
                if y % 5 < 2:
                    frame.dots[x, y] = "O" if frame.dots[x, y] in "12" else "o"


# --- From the side ---

def shoe(frame, x, y, tilt, is_far=False):
    picture = ('.0pppwwp0...', '.0ppppwww0..', '0gppppwwwW0.', '0wwwwwwwwwW0', '000000000000')
    left, top = round(x) - 4, round(y)
    for column in range(12):
        for row in range(5):
            letter = picture[row][column]
            if letter != ".":
                frame.dots[left + column, top + row + round((column - 4) / 7 * tilt)] = {"w": "g", "W": "g", "g": "p"}.get(letter, letter) if is_far else letter


def foot_at(phase):
    """Where the ankle is, and how much the toe points down. The first half is on the ground, the second in the air."""
    if phase < 0.5:
        return STRIDE * (1 - 4 * phase), GROUND, -2 if phase < 0.04 else 2 if phase > 0.42 else 0
    t = (phase - 0.5) * 2
    return -STRIDE * math.cos(t * math.pi), GROUND - 4.5 * math.sin(math.pi * t ** 0.75), 3 if t < 0.35 else 0 if t < 0.8 else -1


def leg(frame, x, y, phase, is_far, colors=None):
    dx, ankle_y, tilt = foot_at(phase)
    ankle_y -= max(round((column - 4) / 7 * tilt) for column in (0, 11))        # the foot tilts, but never down into the ground
    reach = math.hypot(dx, ankle_y - y)
    half = max(LEG, reach + 0.2) / 2
    along, bend = math.atan2(ankle_y - y, dx), math.acos(min(1, reach / (2 * half)))
    knee = x + math.cos(along - bend) * half, y + math.sin(along - bend) * half
    shoe(frame, x + dx, ankle_y, tilt, is_far)
    frame.limb([(x, y), knee, (x + dx, ankle_y - 1.5)], 5 if is_far else 6, *(colors or ("5" if is_far else "6", "5")))


def arm(frame, outfit, x, y, swing=0.0, is_far=False, bend=0.25, points=None):
    if points:
        elbow, wrist, hand = points
        along = math.atan2(wrist[0] - elbow[0], wrist[1] - elbow[1])
    else:
        along = swing + bend
        elbow = x + math.sin(swing) * 7, y + math.cos(swing) * 7
        wrist = elbow[0] + math.sin(along) * 7, elbow[1] + math.cos(along) * 7
        hand = wrist[0] + math.sin(along) * 3, wrist[1] + math.cos(along) * 3
    frame.limb([wrist, hand], 3, *(("S", "s") if is_far else ("F", "S")))
    inside = frame.limb([(x, y), elbow, wrist], 5, *outfit.sleeve(is_far))
    outfit.striped(inside, frame)
    for dot in inside:
        if (dot[0] - wrist[0]) * math.sin(along) + (dot[1] - wrist[1]) * math.cos(along) > 1.2:
            frame.dots[dot] = "1"                                               # the cuff


def body(frame, outfit, down=0, is_sitting=False):
    lines = outfit.rows["side"]
    frame.put(SIDE, TOP + COLLAR + 1 + down, lines[:21] if is_sitting else lines)
    frame.put(SIDE, TOP + down, FACE["side"])
    return frame


def standing(outfit, reaches=False):
    frame = Frame()
    shoe(frame, 19, GROUND, 0)
    frame.limb([(20, HIP + 1), (20, 51), (19, 59)], 6, "6", "5")
    body(frame, outfit)
    if reaches:
        arm(frame, outfit, 19, SHOULDER, 1.25, bend=0.2)
    else:
        arm(frame, outfit, 18.5, SHOULDER, -0.08)
    return frame


def walking(outfit, step):
    frame, phase, bob = Frame(), step / STEPS, BOB[step % 4]
    swing = math.cos(phase * math.tau) * 0.36
    arm(frame, outfit, 20.5, SHOULDER + bob, swing, is_far=True)
    leg(frame, 20.5, HIP + bob, (phase + 0.5) % 1, is_far=True)
    leg(frame, 19.5, HIP + bob, phase, is_far=False)
    body(frame, outfit, bob)
    arm(frame, outfit, 18.5, SHOULDER + bob, -swing)
    return frame


def sitting(outfit, drinks):
    """On a chair with a cup, which is on the table or at the mouth."""
    frame = Frame()
    fills = (("2", "2"), ("3", "2")) if outfit.has_skirt else (("5", "5"), ("6", "5"))
    if outfit.name == "apron":
        fills = fills[0], ("q", "Q")
    for x, foot, width, (fill, dark), is_far in ((21, 32, 5, fills[0], True), (19, 30, 6, fills[1], False)):
        shoe(frame, foot, GROUND, 0, is_far)
        frame.limb([(foot, 52), (foot, 59)], width, "5" if is_far else "6", "5")
        frame.limb([(x, 52), (foot, 52), (foot, 53)], width, fill, dark)
    body(frame, outfit, SEAT, is_sitting=True)
    arm(frame, outfit, 18.5, SHOULDER + SEAT, points=((24, 42), (25.5, 37), (26.5, 33.5)) if drinks else ((22.5, 43.5), (27, 45), (30, 44.5)))
    return frame.put(*((27, 29) if drinks else (31, 41)), (".0000.", "0aaaa0", "0oooO0", "0oooO0", ".0000."))


# --- From the front and the back ---

def turned(outfit, view, step=None):
    """The feet take turns to leave the ground, and the hand on the other side swings forward, which makes the arm look shorter."""
    frame, lifts = Frame(), (0, 2, 4, 2, 0, 0, 0, 0)
    bob = 0 if step is None else BOB[step % 4]
    left, right = (0 if step is None else lifts[(step + half) % STEPS] for half in (0, 4))
    legs = LEGS_FRONT + (SHOES_FRONT if view == "front" else SHOES_BACK)
    top = TOP + bob

    for lift, inwards, columns in ((left, 1, range(6, 12)), (right, -1, range(12, 18))):
        for row, line in enumerate(legs):
            y = LEGS + row - lift
            is_low = row > 8
            for column in range(0 if columns[0] == 6 else 12, 12 if columns[0] == 6 else 24) if row > 2 else columns:
                if line[column] != "." and y >= LEGS:
                    moved = inwards if is_low and step is not None and column not in (11, 12) else 0
                    frame.dots[MIDDLE + column + moved, TOP + y] = line[column]
    if bob:
        frame.put(MIDDLE, TOP + LEGS, legs[:1], lambda row, column: 5 < column < 18)

    def is_arm(row, column):
        return 27 < row + COLLAR < LEGS + 3 and not 5 < column < 18
    lines = outfit.rows[view]
    frame.put(MIDDLE, top, FACE[view])
    frame.put(MIDDLE, top + COLLAR, lines, lambda row, column: not is_arm(row, column))
    for lift, columns in ((right, range(6)), (left, range(18, 24))):
        up = lift // 2
        frame.put(MIDDLE, top + COLLAR - up, lines, lambda row, column: is_arm(row, column) and row < 22 and column in columns)
        frame.put(MIDDLE, top + LEGS - up, legs[:3], lambda row, column: column in columns)
    return frame


# --- The sheet: side, towards you, away from you. Standing, eight steps, and from the side also reaching, sitting and drinking ---

def sheet(outfit):
    return [[standing(outfit), *(walking(outfit, i) for i in range(STEPS)), standing(outfit, reaches=True), sitting(outfit, False), sitting(outfit, True)],
            *([turned(outfit, view), *(turned(outfit, view, i) for i in range(STEPS))] for view in ("front", "back"))]


def head_layer(pictures):
    """The same picture in every frame, where the head is."""
    frames = [[], [], []]
    for row, view in enumerate(VIEWS):
        for column in range(12 if view == "side" else 9):
            frame = Frame()
            frames[row].append(frame)
            if view in pictures:
                start, picture = pictures[view]
                down = SEAT if column >= 10 else BOB[(column - 1) % 4] if 0 < column < 9 else 0
                frame.put(SIDE if view == "side" else MIDDLE, TOP + start + down, picture)
    return frames


def difference(frames, under):
    """What changes when somebody puts it on. Where there was something and now is nothing, there are holes."""
    result = []
    for line, line_under in zip(frames, under):
        result.append([])
        for frame, below in zip(line, line_under):
            new = Frame()
            new.dots = {dot: frame.dots.get(dot, "-") for dot in {*frame.dots, *below.dots} if frame.dots.get(dot) != below.dots.get(dot)}
            result[-1].append(new)
    return result


def pixel(letter):
    if letter == "-":
        return 0, 0, 0, HOLE
    return (TONES.index(letter), 0, 0, CODE) if letter in TONES else color(REAL[letter]) + (255,)


def save(name, frames):
    picture = Canvas(W * 12, H * 3)
    for row, line in enumerate(frames):
        for column, frame in enumerate(line):
            for (x, y), letter in frame.dots.items():
                if 0 <= x < W and 0 <= y < H:
                    picture.px[row * H + y][column * W + x] = pixel(letter)
    picture.save(OUT / "player" / f"{name}.png")


CLOTHES = ("sweater", "stripes", "coat", "apron", "dungarees", "dress")


def main():
    usual = sheet(Outfit("hoodie"))
    save("body", usual)
    for name in CLOTHES:
        save(name, difference(sheet(Outfit(name)), usual))
    for name, pictures in (HAIR | ON_THE_FACE | HATS).items():
        save(name, head_layer(pictures))


if __name__ == "__main__":
    main()
