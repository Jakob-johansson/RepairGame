"""The rooms, 384x190. Screen position = pixel * 3, plus 80 at the top. In the game a position is the pixel * 2, because the whole room is scaled up."""
import sys
from multiprocessing import Pool

from canvas import OUT, Image
from indoors import B, DARKWOOD, MID, PINE, SEASONS, H, W, Room
from soft import ell, poly, rect, stroke, tone

# --- The shop ---

WALLS = ("#d6a88b", "#dcb596", "#d9b08e", "#8098ae")                # one for each time it is rebuilt
SHOP_GLASS = (77, 60)                                                # the window. The one in the street looks the same, see town.py
RUGS = (("#96483f", "#dba36a"), ("#96483f", "#dba36a"), ("#3f6070", "#dfc08a"), ("#6a4478", "#e8b46a"))


def shop(stage, evening=False, season="spring", only_window=False):
    c = paint_shop(stage, evening, season)
    if not only_window: c.save_piece(f"counter_{stage}", lambda room: counter(room, stage), 124, 86, 124, 78)
    dust = c.rnd.getstate()
    c.mood()
    if stage == 0: c.save_window("shop")
    if only_window: return
    c.save_room(f"shop_{stage}")

    # What is behind the sign (to the left of x = 250) and behind the picture, for when the player takes them down.
    bare = paint_shop(stage, evening, season, sign=False, picture=False)
    bare.rnd.setstate(dust)
    bare.mood()
    part = Image(W, H)
    for y in range(H):
        for x in range(W):
            if bare.px[y][x] != c.px[y][x]: part.px[y][x] = bare.px[y][x]
    part.save(OUT / "rooms" / f"shop_{stage}_bare{c.time}.png")
    if not evening: save_places(stage)


def save_places(stage):
    """Where the paint goes, for ShopPainter. Red = the wall, green = the wall behind the sign, blue = behind the picture, white = the rug."""
    full, other = paint_shop(stage), paint_shop(stage, wall="#30d040", rug="#30d040")
    bare, other_bare = paint_shop(stage, sign=False, picture=False), paint_shop(stage, wall="#30d040", sign=False, picture=False)
    places = Image(W, H)
    for y in range(H):
        for x in range(W):
            if full.px[y][x] != other.px[y][x]: places.px[y][x] = (255, 0, 0, 255) if y < B else (255, 255, 255, 255)
            elif bare.px[y][x] != other_bare.px[y][x]: places.px[y][x] = (0, 255, 0, 255) if x < 250 else (0, 0, 255, 255)
    places.save(OUT / "rooms" / f"shop_{stage}_places.png")


def paint_shop(stage, evening=False, season="spring", wall=None, rug=None, sign=True, picture=True):
    """Without any light. The same dice are rolled no matter what is left out, so the rest looks the same."""
    c = Room(5, evening, season)
    wall = wall or WALLS[stage]
    c.shell(wall, "#8c4f43" if stage < 3 else "#5c5470")
    if stage == 0:
        c.bare(0, 24, [(0, 24), (0, 28), (0, 26), (0, 20)], wall).bare(362, 22, [(3, 22), (0, 24), (2, 22)], wall)
        c.line([(262, 9), (265, 16), (261, 24), (264, 31)], tone(wall, -0.24))
    if stage == 3:                                                   # a strip of light below the beam
        c.r(0, 9, W, 2, "#3a3448").r(0, 11, W, 1, "#8fe0ff", True)
        c.shine += [(x, 14, 44, 0.22) for x in range(10, W, 36)]

    c.window(awning="#5f82b4" if stage < 3 else "#7a5a9c", up=9, size=SHOP_GLASS)
    before = [row[:] for row in c.px]
    c.potted(59, 96)
    c.front |= {(x, y) for y in range(73, 97) for x in range(49, 71) if c.px[y][x] != before[y][x]}
    c.door(5, "#44689e" if stage < 3 else "#6a4a86")

    if stage < 2:
        c.chair(54), c.chair(84)
    else:                                                            # a sofa, where three people get to know each other
        t = "#5a7c86" if stage == 2 else "#a8607a"
        c.ground(52, 62, B + 5, 3)
        for x in (56, 104): c.box(x, B, 4, 5, "#4a2e2a", 0)
        c.box(54, 112, 57, 24, t, 3, light=0.25).box(56, 130, 27, 9, tone(t, 0.12), 2, light=0.25).box(82, 130, 27, 9, tone(t, 0.12), 2, light=0.25)
        c.box(54, 138, 57, 10, tone(t, -0.1), 1).box(50, 122, 9, 26, tone(t, 0.06), 3, light=0.3).box(106, 122, 9, 26, tone(t, 0.06), 3, light=0.3)
        c.box(64, 120, 12, 12, "#e0b060", 2, light=0.25)

    before = [row[:] for row in c.px], set(c.glow), list(c.shine)
    if stage == 0:
        for x in (150, 226):
            for y in range(8, 25, 4): c.r(x, y, 1, 3, "#7c7478").r(x + 1, y + 2, 1, 2, "#5a4a50")
        c.cast(140, 23, 98, 23, 3).box(138, 21, 100, 24, "#a4643a", 2, light=0.28).box(141, 24, 94, 18, "#96592f", 1, line=-0.3, light=0).grain(144, 25, 88, 15, "#96592f", 6)
        c.text(159, 30, "PHONE REPAIRS", tone("#96592f", -0.5)).text(158, 29, "PHONE REPAIRS", "#ffd595")
    else:
        c.neon(158, 29, "PHONE REPAIRS", ("", "#ffc070", "#ffc070", "#ff9ac0")[stage])
    if not sign: c.px, c.glow, c.shine = before

    c.tools(145, 52)
    # The extras hang here, so everybody at the counter sees them. The game puts them on the two shelves.
    c.cast(194, 47, 48, 41, 3).box(194, 47, 48, 41, DARKWOOD, 1, light=0.3).r(197, 50, 42, 35, "#e0b888").r(197, 50, 42, 1, tone("#e0b888", -0.3))
    for y in (65, 84): c.r(197, y - 1, 42, 1, tone("#e0b888", -0.2)).box(196, y, 44, 4, MID, 0, light=0.32)
    c.shine.append((218, 62, 34, 0.3))
    if picture: c.picture(258, 22, 22, 28, 0 if stage < 3 else 1)
    c.notes(288, 44)

    # The rack is a bit taller than a person and narrow, so that the desk gets the space.
    fb, teal, red, blue, box = B + 3, "#3f9080", "#b2524a", "#7c90a8", "#c08a54"
    c.ground(244, 23, fb, 3).cast(245, 74, 22, 72, 3).box(243, 74, 24, fb - 73, DARKWOOD).r(247, 79, 16, fb - 82, "#3a2229")
    for row, t in enumerate((teal, box, red, blue)):
        base, h = 93 + row * 17, 10 if t == box else 8
        c.box(248, base - h, 14, h + 1, t)
        if t != box: c.box(247, base - h, 16, 4, tone(t, 0.1))
        c.r(252, base - 4, 6, 3, "#f0e4d0").box(245, base, 20, 5, MID, 0, light=0.32)
    c.box(243, 74, 5, fb - 73, "#9c6140", 0).box(262, 74, 5, fb - 73, "#9c6140", 0).box(242, 72, 26, 5, "#a96c44", 1, light=0.3)
    c.carton(246, 58, 18, 15)

    # One big work desk, where the phones are repaired and the computer stands.
    db, l, r = B + 9, 273, 351
    c.ground(l, r - l, db, 4).dim(rect(l + 3, 126, r - l - 6, db - 127, 0), 0.45).box(l + 2, 126, 26, db - 126, DARKWOOD)
    for y in (129, 137, 145): c.box(l + 4, y, 22, 8, MID).r(l + 12, y + 3, 7, 1, "#e4d4c0")
    c.box(r - 8, 126, 6, db - 125, "#9c6140", 0).carton(r - 28, 139, 18, 15)
    c.paint(poly([(l + 4, 110), (r - 4, 110), (r, 121), (l, 121)]), "#cc9058", light=0.3).grain(l + 6, 112, r - l - 12, 8, "#cc9058", 6).box(l - 2, 120, r - l + 4, 7, "#a96c44", 1, light=0.3)
    c.monitor(274, 84).keyboard(280, 116)
    c.paint(poly([(314, 113), (341, 113), (344, 119), (313, 119)]), "#3f7a94", -0.45, 0.15, 0.1)
    c.box(319, 112, 6, 7, "#33323e", 0).r(320, 113, 4, 4, "#8ad0e0", True).r(328, 115, 5, 3, "#5a9458").r(329, 116, 2, 1, "#ecd08c").line([(335, 118), (340, 115)], "#c0503f")
    c.paint(ell(346, 114, 3.6, 1.6), "#4a4a58").paint(stroke([(346, 113), (347, 98), (339, 92)], 2), "#5c5c6c").paint(stroke([(329, 93), (340, 92)], 4), "#4a4a58").r(328, 96, 11, 1, "#fff0c0", True)
    c.shine.append((333, 111, 32, 0.75))
    c.ground(306, 16, db + 5, 3)                                     # a stool
    for a, b in ((309, 307), (319, 321)): c.paint(stroke([(a, 145), (b, db + 4)], 2.2), "#7d4a30")
    c.r(309, 152, 11, 1, "#7d4a30").box(305, 139, 19, 6, "#8c4650", 2, light=0.3)

    # The way to the storage.
    c.box(352, 70, 32, 77, DARKWOOD).r(357, 75, 22, B - 75, "#2c1f2a").paint(poly([(357, B), (379, B), (375, 138), (361, 138)]), "#6e5450", None, 0, 0)
    for y in (92, 110): c.r(358, y, 14, 2, "#5a3c38").box(360, y - 8, 9, 8, "#6a4a40")
    c.box(359, 127, 13, 13, "#7a5848").sign(338, 55, "STORAGE", 45)

    for x in (87, 188, 316): c.lamp(x, "#564852" if stage < 3 else "#5a4a7c")
    c.rug(128, 136, rug or RUGS[stage][0], RUGS[stage][1])
    c.shine.append((218, 94, 15, 0.3))                               # the till
    return c


def counter(c, stage):
    """Waist high, and it stands out in the room. The front is a glass case with a light in it, and the game puts what is for sale there."""
    side, cloth, top = (("#94593c", "#8c4650", "#cf9460"), ("#94593c", "#44689e", "#d8a06a"), ("#4e6e78", "#a05a5a", "#d8a06a"), ("#5e5084", "#6a4a86", "#e4c8a4"))[stage]
    back = ("#f4cc94", "#e8b880", "#d8a070") if stage < 3 else ("#ece4fc", "#d4c8f0", "#b8a8dc")
    c.ground(133, 104, 158, 5).box(137, 130, 96, 28, tone(side, -0.16), 0).box(134, 128, 102, 28, side, 1)
    c.r(138, 129, 94, 26, tone(side, -0.5)).r(139, 130, 92, 24, back[1], True).r(139, 130, 92, 2, "#fffae0", True).r(139, 132, 92, 6, back[0], True).r(139, 146, 92, 5, back[2], True)
    for x in range(139, 231, 2): c.r(x, 137, 1, 1, back[1], True).r(x + 1, 145, 1, 1, back[2], True)
    c.r(139, 151, 92, 3, cloth, True).r(139, 151, 92, 1, tone(cloth, 0.25), True)
    c.paint(poly([(134, 116), (236, 116), (240, 123), (130, 123)]), top, light=0.28).grain(140, 118, 92, 4, top, 4).box(129, 122, 112, 6, tone(top, -0.18), 1, light=0.3)
    if stage == 3: c.r(136, 129, 98, 1, "#8fe0ff", True)
    c.dim(ell(222, 121, 15, 2.4), 0.2).paint(poly([(210, 114), (230, 114), (235, 117), (235, 121), (210, 121)]), "#b98c62").paint(poly([(212, 103), (226, 103), (231, 113), (212, 113)]), "#cda074", light=0.3)
    c.box(216, 98, 3, 6, "#8c6c54", 0).box(210, 90, 17, 9, "#b98c62").r(213, 93, 11, 3, "#3c5c50").r(215, 94, 5, 1, "#8ce0a4", True)
    mug(c, 137, 121)
    c.paint(poly([(194, 117), (204, 117), (202, 121), (191, 121)]), "#f7efe0", -0.45, 0, 0.12).r(195, 119, 6, 1, "#c0b0a4")


def mug(c, x, y, t="#f3ebe0"):
    c.box(x, y - 9, 8, 9, t, 1).r(x + 2, y - 8, 4, 1, "#7a4a34").r(x + 8, y - 6, 2, 1, tone(t, -0.12)).r(x + 9, y - 5, 1, 2, tone(t, -0.12)).r(x + 8, y - 3, 2, 1, tone(t, -0.12))


# --- The flat ---

def apartment(evening=False, season="spring", only_window=False):
    c = Room(21, evening, season)
    wall = "#b9a0a8"
    c.shell(wall, "#7a5a72", "#855a4a", "#94603f", "#5c3f48")
    for x in range(4, W, 16):                                        # wallpaper
        for y in range(18 + x % 32 // 2, 104, 16): c.r(x, y, 1, 3, tone(wall, 0.2)).r(x - 1, y + 1, 3, 1, tone(wall, 0.2))
    c.door(5, "#6c8468", glass=False).sign(8, 53, "STAIRS", 36)

    # The mirror, tall enough to see your shoes.
    c.cast(52, 76, 19, 64).box(52, 76, 19, 64, "#a4683e", 2, light=0.3).r(55, 80, 13, 56, "#8a9cc4").r(55, 80, 13, 14, "#a4b4d4")
    for x, y in poly([(56, 112), (56, 102), (66, 88), (66, 97)]) | poly([(57, 122), (66, 106), (66, 109), (58, 125)]): c.dot(x, y, "#c4d2ea")

    # A low bookcase, with room for something on top.
    c.ground(74, 66, B + 4, 3).box(75, 112, 64, B - 108, DARKWOOD).r(79, 118, 56, 12, "#3a2229").r(79, 134, 56, 11, "#3a2229")
    for x, y, hues in ((80, 130, "abcad"), (112, 130, "dcab"), (84, 145, "cadb"), (106, 145, "bdacca")):
        c.books(x, y, [(8 + (i * 5 + x) % 4, {"a": "#a8554a", "b": "#4c6a8c", "c": "#5f8458", "d": "#c49a54"}[h]) for i, h in enumerate(hues)])
    c.box(76, 130, 62, 4, MID, 0, light=0.3).box(72, 110, 70, 5, "#a96c44", 1, light=0.3)

    # The desk below the window, with the computer and Dad's notebook.
    c.window(116, "#94614a", awning=None, up=9)
    l, r = 160, 238
    c.ground(l, r - l, B + 6, 4).dim(rect(l + 3, 126, r - l - 6, 24, 0), 0.4)
    for x in (l + 3, r - 9): c.box(x, 126, 6, B - 118, "#9c6140", 0)
    c.box(r - 34, 126, 26, 11, MID).r(r - 24, 131, 7, 1, "#e4d4c0")
    c.paint(poly([(l + 4, 110), (r - 4, 110), (r, 121), (l, 121)]), "#c88c58", light=0.3).grain(l + 6, 112, r - l - 12, 8, "#c88c58", 6).box(l - 2, 120, r - l + 4, 7, "#a96c44", 1, light=0.3)
    c.monitor(166, 91, 18).keyboard(172, 116)
    c.paint(poly([(207, 113), (225, 113), (227, 119), (205, 119)]), "#7a3c34", light=0.25).r(208, 114, 17, 4, "#f0e2c4").r(216, 114, 1, 4, "#b09a80").r(210, 115, 5, 1, "#a08a7a").r(218, 115, 5, 1, "#a08a7a").r(218, 117, 4, 1, "#a08a7a")
    mug(c, 229, 119, "#6f9cc0")
    c.ground(188, 18, B + 9, 3)
    for x in (190, 201): c.box(x, 144, 3, B - 134, "#5a3a34", 0)
    c.box(187, 138, 20, 7, "#5a7c86", 2, light=0.3)

    # The night stand and the bed. The game hangs a guitar over it, if there is one.
    c.ground(294, 18, B + 4, 3).box(295, 122, 17, B - 118, DARKWOOD).box(297, 126, 13, 8, MID).r(302, 129, 3, 1, "#e4d4c0").box(297, 136, 13, 9, MID).r(302, 140, 3, 1, "#e4d4c0")
    c.box(302, 111, 3, 10, "#7c5a48", 0).box(300, 119, 7, 3, "#7c5a48", 0).paint(poly([(299, 98), (308, 98), (312, 111), (295, 111)]), "#ffd894", glow=True)
    c.shine += [(303, 108, 58, 0.8), (303, 152, 40, 0.3)]
    c.ground(316, 64, B + 7, 4).box(372, 98, 8, B - 90, DARKWOOD, 2).box(314, 118, 7, B - 110, DARKWOOD, 1).box(318, 136, 58, 11, MID, 0)
    c.box(319, 124, 56, 13, "#eadfe2", 2).box(319, 123, 40, 17, "#4a6aa8", 2, light=0.25)
    for i in range(4): c.r(324 + i * 9, 129, 4, 1, "#7a9ad0").r(328 + i * 9, 134, 4, 1, "#7a9ad0")
    c.r(357, 124, 3, 15, "#7a9ad0").box(357, 117, 17, 10, "#f6eeee", 3, light=0.2)
    c.picture(322, 48, 28, 24, 1).big_plant(150, B + 5)
    c.lamp(106, "#7a5a7c"), c.lamp(272, "#7a5a7c")
    c.mood()
    c.save_window("apartment")
    if not only_window: c.save_room("apartment")


# --- The storage ---

def storage():
    c = Room(31, True)
    wall = "#a89aa0"
    c.shell(wall, "#7c5450", "#7d5644", "#8a5a42", "#5a4048")
    c.bare(192, 26, [(4, 20), (0, 28), (2, 24)], wall)
    c.door(5, "#8a5a44", glass=False).sign(13, 53, "SHOP", 26)
    for n, x in enumerate((62, 128)):                                # two racks of steel, a bit taller than a person
        c.ground(x, 60, B + 4, 3).cast(x + 2, 54, 58, 92, 3).r(x + 3, 56, 54, 92, tone(wall, -0.5))
        for i, y in enumerate((74, 97, 120, 144)):
            tones = ("#4c7090", "#a8554a", "#5f8458", "#c49a54")
            if (i + n) % 2: c.carton(x + 6, y - 17, 22, 17).box(x + 31, y - 11, 21, 11, tones[(i + n) % 4]).r(x + 37, y - 7, 8, 3, "#f0e4d0")
            else: c.box(x + 6, y - 11, 21, 11, tones[(i + n * 2) % 4]).r(x + 12, y - 7, 8, 3, "#f0e4d0").carton(x + 30, y - 15, 23, 15)
            c.box(x + 1, y, 58, 5, "#8a8ca4", 0, light=0.3)
        for px in (x, x + 55): c.box(px, 52, 5, B - 48, "#70728c", 0)
        c.box(x + 1, 52, 58, 5, "#8a8ca4", 0, light=0.3)
    c.tools(212, 42)
    c.ground(200, 80, B + 8, 4)                                      # a pallet for the deliveries
    for x in (202, 236, 270): c.box(x, B + 4, 9, 5, "#7a5240", 0)
    c.box(200, B, 81, 5, "#b0845c", 0, light=0.3)
    for i in range(1, 5): c.r(200 + i * 16, B + 1, 1, 3, tone("#b0845c", -0.4))
    for i in range(8):                                               # the stairs up to the flat
        x, y = 298 + i * 13, B - 7 - i * 13
        c.r(x, y, W - x, B + 3 - y, tone("#a4705a", -0.05 * i)).box(x, y + 4, 14, 10, tone("#a4705a", 0.05), 0).box(x - 2, y, 18, 5, "#c08a58", 1, light=0.3)
    c.paint(stroke([(300, 98), (386, 12)], 4), "#8f5638", light=0.3)
    for i in range(7): c.box(303 + i * 13, 98 - i * 13, 3, B - 104, "#7a4a34", 0)
    c.sign(286, 58, "HOME", 27)
    c.lamp(126), c.lamp(246)
    c.shine += [(372, 24, 70, 0.6), (330, 120, 50, 0.25)]
    c.mood(((0.42, 0.36, 0.48), (1.0, 0.86, 0.76)))
    c.save_room("storage")


# --- Sune's shop ---

def sune():
    c = Room(41, True)
    x0, x1 = 72, 312
    c.r(0, 0, W, 190, "#17101c")
    c.shell("#8f9a92", "#5a5464", "#6e5044", "#84583f", "#4a3a44", x0=x0, x1=x1)
    c.bare(x0, 28, [(0, 18), (0, 24), (0, 16)], "#8f9a92")
    c.r(x0 - 2, 0, 2, 190, "#17101c").door(82, "#4c7468")
    c.neon(158, 22, "UMBRELLAS", "#ff9ab8")
    c.cast(136, 46, 104, 4, 3).box(134, 44, 108, 5, "#8a8ca4", 1, light=0.35)
    for i, (x, t) in enumerate(zip(range(142, 236, 14), ("#3c4a6c", "#8a3f48", "#2f2f3e", "#3f6a5c", "#2f2f3e", "#9c7440", "#3c4a6c"))):
        c.cast(x - 3, 56, 8, 36).paint(stroke([(x, 50), (x, 55)], 1.6), "#c0b8b0").paint(poly([(x - 1, 54), (x + 3, 54), (x + 5, 68), (x + 2, 90), (x, 90), (x - 3, 68)]), t, light=0.25)
        c.r(x + 1, 58, 1, 28, tone(t, -0.35)).r(x - 1, 60, 1, 14, tone(t, 0.18)).box(x - 1, 90, 5, 6, "#b07a4a", 1)
    c.ground(134, 22, B + 5, 3)                                      # an umbrella stand
    for i, t in enumerate(("#8a3f48", "#2f2f3e", "#3c4a6c")): c.paint(stroke([(140 + i * 5, 128), (137 + i * 8, 106)], 3), t).paint(stroke([(137 + i * 8, 106), (137 + i * 8, 101), (140 + i * 8, 100)], 1.8), "#b07a4a")
    c.box(135, 124, 21, B - 119, "#9a7a54", 2, light=0.3).r(137, 130, 17, 1, tone("#9a7a54", -0.3)).r(137, 142, 17, 1, tone("#9a7a54", -0.3))
    c.shelf(250, 76, 52).box(254, 61, 26, 15, "#a4583e", 2, light=0.3).paint(ell(261, 69, 4.5, 4.5), "#4a2a28").r(269, 65, 8, 2, "#ffd890", True).r(269, 70, 8, 1, "#e8c8a0").line([(277, 61), (284, 50)], "#b0b0c0")
    c.box(286, 63, 6, 13, "#33323e", 1).r(288, 65, 2, 8, "#7ab8d8", True).books(293, 76, ((11, "#4c6a8c"), (9, "#a8554a")))
    c.picture(262, 24, 30, 24, 1)
    c.carton(290, 128, 21, 20), c.carton(293, 113, 16, 15)
    c.lamp(118, "#4a6058", 0.8), c.lamp(252, "#4a6058")

    def desk(room):
        room.ground(212, 74, 158, 5).box(213, 128, 76, 28, "#7a5548", 1)
        for i in range(4): room.box(217 + i * 18, 133, 16, 19, "#8a6252", 1, line=-0.4, light=-0.12, dark=-0.1)
        room.paint(poly([(212, 116), (290, 116), (294, 123), (208, 123)]), "#b98458", light=0.28).grain(218, 118, 66, 4, "#b98458", 4).box(207, 122, 88, 6, "#98683f", 1, light=0.3).dim(rect(213, 128, 76, 2, 0), 0.25)
        room.box(270, 106, 16, 14, "#4a4a5c", 1, light=0.25).r(273, 109, 10, 4, "#6ab0dc", True)
        mug(room, 218, 121, "#c8b898")
    light = ((0.40, 0.36, 0.48), (1.0, 0.86, 0.76))
    c.save_piece("sune_counter", desk, 200, 100, 100, 64, light)
    c.mood(light, x0, x1)
    c.save_room("sune")


# --- The cafe ---

def bakery(c):
    """The counter, with today's cakes below glass."""
    c.ground(217, 164, 158, 5).box(218, 128, 164, 28, "#9c6a5c", 1)
    for i in range(10): c.box(222 + i * 16, 133, 14, 20, "#ac7868", 1, line=-0.4, light=-0.12, dark=-0.1)
    c.paint(poly([(217, 116), (384, 116), (384, 123), (213, 123)]), "#d8a06a", light=0.28).grain(224, 118, 150, 4, "#d8a06a", 6).box(212, 122, 173, 6, "#b57a48", 1, light=0.3).dim(rect(218, 128, 164, 2, 0), 0.25)
    c.box(222, 102, 52, 19, "#b8cfd8", 2, light=0.4).r(225, 105, 46, 13, "#8a9ca8").r(225, 117, 46, 1, "#e8dcd0")
    for i, t in enumerate(("#c8844c", "#e8b0b4", "#c8844c", "#7a4838", "#e8cc84")): c.box(226 + i * 9, 110, 9, 7, t, 2, light=0.3).r(229 + i * 9, 109, 3, 1, "#fff4e4")
    c.r(225, 105, 46, 1, "#fff0c4", True).line([(262, 106), (256, 115)], "#cfe0e6")
    mug(c, 362, 121), mug(c, 324, 121, "#e0a8a0")
    c.shine.append((248, 112, 26, 0.35))


def cafe(evening=False, season="spring", only_window=False):
    c = Room(51, evening, season)
    wall = "#dcb09c"
    c.shell(wall, "#8c5c5c", "#94604a", "#a4683f", "#74483c")
    c.door(5, "#b05a50").window(4, "#94614a", awning="#b8564e")
    for x in (92, 172):
        c.table(x, B + 11).box(x - 4, B - 18, 7, 7, "#e8ddd0", 1).paint(ell(x, B - 21, 3, 3), "#d88a8a").r(x, B - 19, 1, 2, "#5a9250")
        c.side_chair(x - 23, -1, B + 11, "#7c6a9c"), c.side_chair(x + 23, 1, B + 11, "#7c6a9c")
    c.neon(158, 24, "FIKA", "#ffb878", 2)
    c.picture(140, 58, 24, 28, 2).picture(172, 52, 28, 22, 1).big_plant(204, B + 5, "#b8564e")

    # The board, the shelf and the big machine behind Emelie.
    c.cast(276, 24, 96, 48, 3).box(276, 24, 96, 48, "#8f5638", 1, light=0.3).r(279, 27, 90, 42, "#2c3a40")
    for i, (what, price) in enumerate((("COFFEE", 25), ("TEA", 15), ("BUNS", 20), ("THERMOS", 40))): c.text(283, 29 + i * 10, what, "#f0e4d8").text(338, 29 + i * 10, f"{price} KR", "#f0c878")
    c.shelf(224, 72, 46)
    for x, t in ((228, "#f3ebe0"), (238, "#e0a8a0"), (248, "#f3ebe0")): mug(c, x, 72, t)
    c.potted(264, 72, 4)
    c.box(330, 78, 46, 38, "#a84c48", 2, light=0.3).r(334, 82, 38, 4, "#d88a78").box(333, 94, 40, 14, "#4a3440", 1).r(341, 88, 3, 3, "#8ce0a4", True).r(361, 88, 3, 3, "#ffd890", True)
    for x in (341, 360): c.r(x, 94, 6, 3, "#c8ccd4").box(x - 1, 101, 7, 6, "#f3ebe0", 0)
    c.lamp(92, "#a8504a"), c.lamp(200, "#a8504a"), c.lamp(310, "#a8504a")
    if not only_window: c.save_piece("cafe_counter", bakery, 208, 86, 176, 78)
    c.mood()
    c.save_window("cafe")
    if not only_window: c.save_room("cafe")


# --- The bar ---

def tap(c):
    """The counter, with two brass taps."""
    c.ground(217, 132, 158, 5).box(218, 128, 130, 28, "#6a3f54", 1)
    for i in range(8): c.box(222 + i * 16, 133, 14, 20, "#7a4a60", 1, line=-0.4, light=-0.12, dark=-0.1)
    c.paint(poly([(217, 116), (349, 116), (353, 123), (213, 123)]), "#b06c42", light=0.28).grain(224, 118, 118, 4, "#b06c42", 5).box(212, 122, 142, 6, "#8c5234", 1, light=0.3).dim(rect(218, 128, 130, 2, 0), 0.25)
    c.r(219, 151, 128, 1, "#d8a850")
    c.box(228, 98, 22, 4, "#d8a850", 1, light=0.35).box(237, 101, 4, 19, "#d8a850", 0)
    for x in (230, 243): c.box(x, 90, 5, 9, "#a83c50", 1, light=0.3).r(x + 1, 102, 2, 3, "#d8a850")
    for x in (258, 328): c.box(x, 108, 8, 12, "#e0a040", 1).r(x + 1, 109, 6, 3, "#fff0d8").r(x + 8, 111, 2, 1, "#c8b8a8").r(x + 9, 112, 1, 4, "#c8b8a8").r(x + 8, 116, 2, 1, "#c8b8a8")


def bar():
    c = Room(61, True)
    c.shell("#8a6a8c", "#5a3f5c", "#6e4450", "#7a4c44", "#3c2c40").bricks(0, W, 10, 107, "#7c587c").dim(rect(0, 10, W, 3, 0), 0.3)
    c.door(5, "#5c3a62")
    # What they do on Fridays, and what they do otherwise.
    c.cast(56, 30, 84, 44, 3).box(56, 30, 84, 44, "#8f5638", 1, light=0.3).r(59, 33, 78, 38, "#2c3440")
    c.text(65, 37, "FRIDAY", "#f0e4d8").text(65, 48, "QUIZ NIGHT", "#ffc878").text(65, 59, "3 RIGHT WINS", "#a8c8d8")
    c.dim(ell(170, 52, 18, 18), 0.25)
    for r, t in ((16, "#2c2030"), (14, "#e0cca8"), (11, "#b0445a"), (8, "#e0cca8"), (5, "#b0445a"), (2, "#ffd890")): c.paint(ell(168, 50, r, r), t, None, 0.1, 0.1)
    c.line([(170, 47), (178, 42)], "#f0e8e0").r(178, 40, 3, 3, "#6ab0dc")
    for x in (92, 172):
        c.table(x, B + 11, "#9c5a40").box(x - 4, B - 17, 8, 5, "#a83c50", 1).r(x - 1, B - 20, 3, 4, "#ffe0a0", True)
        c.shine.append((x, B - 18, 34, 0.7))
        c.side_chair(x - 23, -1, B + 11, "#8a4464"), c.side_chair(x + 23, 1, B + 11, "#8a4464")

    c.neon(208, 30, "BAR", "#ff8090", 2)
    for i in range(7): c.dot(215 + i, 56 + i, "#8ae8f4", True).dot(228 - i, 56 + i, "#8ae8f4", True)
    c.r(215, 56, 14, 1, "#8ae8f4", True).r(218, 59, 8, 1, "#5098b8", True).r(221, 63, 2, 9, "#8ae8f4", True).r(217, 72, 10, 1, "#8ae8f4", True)
    c.shine.append((222, 64, 34, 0.35))
    c.cast(248, 24, 96, 86, 3).box(248, 24, 96, 86, "#7a4638", 1, light=0.3).r(251, 27, 90, 80, "#3a2234")
    for i, y in enumerate((50, 77, 104)):
        for k in range(9):
            t, tall = ("#d07a4a", "#5a9a70", "#b0445a", "#e0b060", "#5a86c0", "#9a6ac0")[(k * 5 + i * 2) % 6], 14 + (k * 7 + i) % 5
            c.box(252 + k * 10, y - tall + 5, 8, tall - 5, t, 1, light=0.35).box(254 + k * 10, y - tall, 4, 7, t, 0)
        c.box(249, y, 94, 4, MID, 0, light=0.35)
    c.shine.append((296, 62, 62, 0.4))
    c.ground(355, 26, B + 5, 3).box(355, 92, 27, B - 87, "#7c4a7c", 5, light=0.3).paint(ell(368.5, 106, 9, 9), "#ffb860", glow=True).box(359, 120, 19, 9, "#4a2c50", 1)
    for i, t in enumerate(("#8ae8f4", "#ff8090", "#ffd890")): c.r(361 + i * 6, 123, 4, 2, t, True)
    for y in (133, 137, 141): c.r(360, y, 17, 1, "#c89060")
    c.shine.append((368, 108, 44, 0.6))
    for x in range(50, 206, 13):                                     # fairy lights
        c.r(x, 12 + (x // 13) % 2 * 2, 2, 2, ("#ffd890", "#ff9ab8", "#8ae8f4")[x // 13 % 3], True)
    c.lamp(92, "#7a4060", 0.75), c.lamp(172, "#7a4060", 0.75), c.lamp(296, "#7a4060", 0.8)
    light = ((0.42, 0.33, 0.52), (1.04, 0.84, 0.76))
    c.save_piece("bar_counter", tap, 208, 86, 150, 78, light)
    c.mood(light)
    c.save_room("bar")


TIMES = (False, True)
JOBS = [(shop, i, e) for i in range(4) for e in TIMES] + [(room, e) for room in (apartment, cafe) for e in TIMES] + [(storage,), (sune,), (bar,)]
VIEWS = [(shop, 0, e, s, True) for e in TIMES for s in SEASONS[1:]] + [(room, e, s, True) for room in (apartment, cafe) for e in TIMES for s in SEASONS[1:]]


def run(job):
    job[0](*job[1:])


if __name__ == "__main__":
    wanted = sys.argv[1:]
    with Pool(6) as pool:
        pool.map(run, [j for j in JOBS + VIEWS if not wanted or j[0].__name__ in wanted], chunksize=1)
