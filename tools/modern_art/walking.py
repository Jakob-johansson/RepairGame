"""The walk. The picture only has one leg behind the other, which looks like a limp, so the legs and arms are drawn here:
both legs do exactly the same thing, half a cycle apart, and the arms swing against them."""
import math

from canvas import LINE, Canvas, color, shade

W, H = 40, 66
STEPS = 8
STRIDE = 6.5        # how far a foot gets in front of and behind the body
GROUND = 61         # the row where the ankle is when the foot is on the ground
LEG = 14.6           # hip to ankle when the leg is in the air
BOB = (1, 1, 0, 0)  # the body is lowest when both feet are down


def limb(c, points, fill, width, highlight=0.0):
    """A bent arm or leg with an outline."""
    dense = []
    for (x0, y0), (x1, y1) in zip(points, points[1:]):
        dense += [(x0 + (x1 - x0) * i / 24, y0 + (y1 - y0) * i / 24) for i in range(25)]
    half = width / 2
    for extra, tone in ((1, None), (0, fill)):
        for x, y in dense:
            c.oval(x, y, half + extra, half + extra, LINE if tone is None else tone)
    for x, y in dense[4:-4]:
        if highlight:
            c.dot(round(x + half - 1.6), round(y), shade(fill, highlight))


def foot_at(phase):
    """Position of the ankle, and how much the toe points down. The first half is on the ground, the second in the air."""
    if phase < 0.5:
        x = STRIDE * (1 - 4 * phase)
        return x, GROUND, 1 if phase > 0.4 else -1 if phase < 0.02 else 0
    t = (phase - 0.5) * 2
    return -STRIDE * math.cos(t * math.pi), GROUND - 3.5 * math.sin(math.pi * t ** 0.8), 2 if t < 0.4 else 0


def shoe(c, x, y, tilt, fill):
    x, y = round(x) - 3, round(y)
    for i in range(10):
        drop = round((i - 3) / 6 * tilt)
        top = 0 if i < 5 else 1 if i < 8 else 2
        column = 5 - top
        if i in (0, 9):
            c.r(x + i, y + drop + top + 1, 1, column - 2, LINE)
            continue
        c.r(x + i, y + drop + top - 1, 1, column + 1, LINE)
        c.r(x + i, y + drop + top, 1, column - 1, fill)
        c.dot(x + i, y + drop + 3, shade(fill, 0.35))


def leg(c, hip_x, hip_y, phase, pants, shoes):
    dx, ankle_y, tilt = foot_at(phase)
    ankle_x = hip_x + dx
    reach = math.hypot(dx, ankle_y - hip_y)
    half = max(LEG, reach + 0.25) / 2                           # nearly straight when it carries the body
    along = math.atan2(ankle_y - hip_y, dx)
    bend = math.acos(min(1, reach / (2 * half)))
    knee = hip_x + math.cos(along - bend) * half, hip_y + math.sin(along - bend) * half
    shoe(c, ankle_x, ankle_y, tilt, shoes)
    limb(c, [(hip_x, hip_y), knee, (ankle_x, ankle_y - 1.5)], pants, 5, 0.07)


def arm(c, x, y, swing, sleeve, skin):
    hand = x + math.sin(swing) * 11, y + math.cos(swing) * 11
    elbow = x + math.sin(swing) * 5.5 - 0.8, y + math.cos(swing) * 5.5
    limb(c, [(x, y), elbow, (x + math.sin(swing) * 8, y + math.cos(swing) * 8)], sleeve, 5, 0.08)
    hx, hy = round(hand[0]), round(hand[1])
    c.r(hx - 2, hy - 1, 5, 4, LINE).r(hx - 1, hy - 2, 3, 6, LINE).r(hx - 1, hy - 1, 3, 4, skin).r(hx - 1, hy + 2, 3, 1, shade(skin, -0.15))


def side_steps(stand, colors):
    """Eight pictures of walking to the right. The head and body are the ones from the picture."""
    skin, top, pants, shoes = (color(colors[k]) for k in ("skin", "top", "pants", "shoes"))
    pants = shade(pants, -0.07)
    frames = []
    for step in range(STEPS):
        phase, bob = step / STEPS, BOB[step % 4]
        swing = math.cos(phase * math.tau) * 0.42
        c = Canvas(W, H)
        c.shift = stand.shift + bob
        arm(c, 23, 36 + bob, swing, shade(top, -0.22), shade(skin, -0.15))
        leg(c, 22, 46 + bob, (phase + 0.5) % 1, shade(pants, -0.24), shade(shoes, -0.2))
        leg(c, 20.5, 46 + bob, phase, pants, shoes)

        for y in range(46):
            for x in range(W):
                p = stand.get(x, y)
                if not p[3] or y > 34 and (x < 17 or x > 27):
                    continue                                    # the arms in the picture hang still
                c.px[y + bob][x] = p
        for y in range(35, 46):                                 # the back that was hidden behind the arm
            c.r(14, y + bob, 1, 1, LINE).r(15, y + bob, 3, 1, LINE if y == 45 else shade(top, -0.1))
        arm(c, 18.5, 36 + bob, -swing, top, skin)
        frames.append(c)
    return frames


def reaching(stand, colors):
    """Standing still with an arm out."""
    c = Canvas(W, H)
    c.px = [row[:] for row in stand.px]
    c.shift = stand.shift
    arm(c, 19.5, 36, 1.35, color(colors["top"]), color(colors["skin"]))
    return c


def sitting(stand, colors, drinks):
    """On a chair, 15 pixels above the floor, holding a cup. The hand is on the table, or at the mouth."""
    skin, top, pants, shoes = (color(colors[k]) for k in ("skin", "top", "pants", "shoes"))
    c, down = Canvas(W, H), 4
    c.shift, c.is_sitting = stand.shift + down, True
    for x, tone in ((2, -0.26), (0, -0.07)):
        shoe(c, 29 + x, GROUND, 0, shade(shoes, -0.2 if x else 0))
        limb(c, [(20 + x, 48), (29 + x, 48), (29 + x, GROUND - 1.5)], shade(pants, tone), 5, 0 if x else 0.07)
    for y in range(46):
        for x in range(W):
            p = stand.get(x, y)
            if p[3] and not (y > 34 and (x < 17 or x > 27)):
                c.px[y + down][x] = p
    for y in range(35, 46):
        c.r(14, y + down, 1, 1, LINE).r(15, y + down, 3, 1, LINE if y == 45 else shade(top, -0.1))
    arm(c, 17.5 if drinks else 19.5, 36 + down, 1.95 if drinks else 1.45, top, skin)
    return c


def cup(c, drinks):
    """Not a part of the person, so it's added after the clothes have got their colours."""
    x, y = (29, 32) if drinks else (32, 39)
    c.r(x - 1, y - 1, 6, 6, LINE).r(x, y, 4, 4, "#e8dcc8").r(x, y, 4, 1, "#7a4a34")


def front_steps(stand):
    """Walking towards or away from the viewer: the feet take turns to leave the ground."""
    hip, middle = stand.shift + 40, W // 2
    lifts = (0, 2, 4, 2, 0, 0, 0, 0)
    frames = []
    for step in range(STEPS):
        c, bob = Canvas(W, H), BOB[step % 4]
        c.shift = stand.shift + bob
        for y in range(hip - 1, H):
            for x in range(W):
                p = stand.get(x, y)
                lift = lifts[step] if x < middle else lifts[(step + 4) % STEPS]
                if p[3] and y - lift >= hip - 1:
                    c.px[y - lift][x] = shade(p, -0.05 * lift) + (255,)
        for y in range(hip + 1):
            for x in range(W):
                p = stand.get(x, y)
                # The arm swings forward together with the opposite foot, seen from here as a slightly shorter arm.
                is_arm = y > stand.shift + 28 and (x < 15 or x > 26)
                up = is_arm and lifts[(step + 4) % STEPS if x < middle else step] >= 2
                if p[3]:
                    c.px[y + bob - (1 if up else 0)][x] = p
        frames.append(c)
    return frames
