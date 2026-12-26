"""Makes the sound effects in game/assets/sounds. Change a number, run it again, and listen.

    python tools/make_sounds.py
"""
import math
import random
import struct
import wave
from pathlib import Path

RATE = 22050
OUT = Path(__file__).resolve().parent.parent / "game" / "assets" / "sounds"
random.seed(1)


def tone(freq, seconds, volume=0.4, decay=8.0, shape="sine", slide=0.0):
    """One note that fades out. slide changes the pitch along the way, in Hz per second."""
    samples, phase = [], 0.0
    for i in range(int(RATE * seconds)):
        t = i / RATE
        phase += (freq + slide * t) / RATE
        wave_value = math.sin(2 * math.pi * phase)
        if shape == "square":
            wave_value = 0.5 if wave_value > 0 else -0.5
        attack = min(1.0, t / 0.004)
        samples.append(wave_value * volume * attack * math.exp(-decay * t))
    return samples


def noise(seconds, volume=0.3, decay=12.0, softness=0.5):
    """Hiss. softness close to 1 gives a dull thud, close to 0 a sharp hiss."""
    samples, last = [], 0.0
    for i in range(int(RATE * seconds)):
        t = i / RATE
        last = last * softness + random.uniform(-1, 1) * (1 - softness)
        samples.append(last * volume * min(1.0, t / 0.004) * math.exp(-decay * t))
    return samples


def warm_air(seconds, volume=0.5):
    """Soft air and a low hum that can be looped: the end is blended into the start, and the hum fits a whole number of times."""
    blend = 0.4
    raw, soft, softer = [], 0.0, 0.0
    for _ in range(int(RATE * (seconds + blend))):
        soft = soft * 0.93 + random.uniform(-1, 1) * 0.07
        softer = softer * 0.93 + soft * 0.07
        raw.append(softer * 7)

    count, overlap = int(RATE * seconds), int(RATE * blend)
    samples = raw[:count]
    for i in range(overlap):
        t = i / overlap
        samples[i] = raw[i] * math.sqrt(t) + raw[count + i] * math.sqrt(1 - t)
    return [(s * 0.7 + 0.10 * math.sin(2 * math.pi * 110 * i / RATE) + 0.05 * math.sin(2 * math.pi * 165 * i / RATE)) * volume
            for i, s in enumerate(samples)]


def swell(samples):
    """Fades in and out like a breath."""
    return [s * math.sin(math.pi * i / len(samples)) for i, s in enumerate(samples)]


def mix(*parts):
    """Each part is (start in seconds, samples)."""
    length = max(int(start * RATE) + len(samples) for start, samples in parts)
    result = [0.0] * length
    for start, samples in parts:
        for i, value in enumerate(samples):
            result[int(start * RATE) + i] += value
    return result


# These are real recordings now (see CREDITS.txt next to them). Take a name away from here to get the made one back.
RECORDED = {"purr", "page", "coin", "pay", "door"}


def save(name, samples, loops=False):
    if name in RECORDED:
        return

    # Ends in silence, so there is no click at the end. A loop has no end.
    fade = 0 if loops else min(len(samples), int(RATE * 0.01))
    for i in range(fade):
        samples[-1 - i] *= i / fade

    with wave.open(str(OUT / f"{name}.wav"), "wb") as file:
        file.setnchannels(1)
        file.setsampwidth(2)
        file.setframerate(RATE)
        file.writeframes(b"".join(struct.pack("<h", int(max(-1, min(1, s)) * 32767)) for s in samples))


def band(seconds, low, high, volume, attack=0.003, decay=20.0, rnd=random):
    """Noise with only the pitches between low and high left. This is what most real things sound like: cloth, wood, paper."""
    a, b = math.exp(-2 * math.pi * high / RATE), math.exp(-2 * math.pi * low / RATE)
    top = top2 = bottom = 0.0
    samples = []
    for i in range(int(RATE * seconds)):
        t = i / RATE
        top = top * a + rnd.uniform(-1, 1) * (1 - a)
        top2 = top2 * a + top * (1 - a)
        bottom = bottom * b + top2 * (1 - b)
        samples.append((top2 - bottom) * min(1.0, t / attack) * math.exp(-decay * t))
    return to_peak(samples, volume)


def to_peak(samples, volume):
    loudest = max(abs(s) for s in samples)
    return [s * volume / loudest for s in samples]


def thud(freq, volume, decay=45.0):
    """Something soft that lands: a low note that falls."""
    return tone(freq, 0.12, volume, decay, slide=-freq * 3)


def clink(freq, volume):
    """A coin. Metal rings in several pitches that don't fit together."""
    return mix(*[(0, tone(freq * k, 0.4, volume * v, d)) for k, v, d in ((1, 0.5, 16), (1.59, 0.35, 20), (2.24, 0.22, 26), (2.83, 0.12, 34))])


def creak(seconds, volume, rnd):
    """A dry hinge: small jerks that get closer to each other, in a hollow door."""
    samples, phase = [0.0] * int(RATE * seconds), 0.0
    for i in range(len(samples)):
        part = i / len(samples)
        phase += (38 + 50 * part + rnd.uniform(-6, 6)) / RATE
        if phase < 1:
            continue
        phase -= 1
        jerk = rnd.uniform(0.6, 1) * math.sin(math.pi * part)
        for k in range(min(260, len(samples) - i)):
            t = k / RATE
            samples[i + k] += jerk * math.exp(-420 * t) * (math.sin(math.tau * 540 * t) + 0.5 * math.sin(math.tau * 1130 * t))
    return to_peak(samples, volume)


def bell(freq, volume):
    return mix((0, tone(freq, 1.1, volume, 4)), (0, tone(freq * 2.76, 0.6, volume * 0.4, 9)), (0, tone(freq * 5.4, 0.3, volume * 0.2, 18)))


def purr_breath(seconds, pitch, volume, rnd):
    """One breath of a happy cat: soft air that flutters about 21 times a second. Never sharp pulses, that sounds like a growl."""
    samples, phase = [], 0.0
    for air in to_peak(band(seconds, 110 * pitch, 480 * pitch, 1, 0.001, 0, rnd), 1):
        phase += (21 * pitch + rnd.uniform(-2, 2)) / RATE
        flutter = 0.5 + 0.5 * math.sin(math.tau * phase)
        warmth = math.sin(math.tau * phase * 6) * 0.22
        samples.append((air + warmth) * (0.3 + 0.7 * flutter) * volume)
    return swell(samples)


OUT.mkdir(parents=True, exist_ok=True)
save("bell", mix((0, bell(1320, 0.26)), (0.13, bell(1760, 0.2))))
noise(0.25), noise(0.06)  # not sounds anymore, but the ones below keep the random numbers they have always had
save("pick_up", mix((0, tone(520, 0.07, 0.2, 25)), (0.04, tone(780, 0.08, 0.2, 25))))
save("click", mix((0, noise(0.03, 0.6, 90, 0.3)), (0, tone(1400, 0.05, 0.25, 60))))
[noise(0.04) for _ in range(5)], noise(0.7), noise(0.12)
[noise(0.11) for _ in range(4)]
save("beep", tone(1900, 0.12, 0.2, 6))
save("nope", mix((0, tone(220, 0.1, 0.22, 14, "square")), (0.09, tone(175, 0.16, 0.22, 14, "square"))))
save("crack", mix((0, noise(0.35, 0.9, 14, 0.1)), (0.03, tone(2400, 0.2, 0.25, 20, slide=-5000)), (0.09, noise(0.2, 0.5, 22, 0.1))))
save("talk", tone(430, 0.05, 0.16, 30))
save("morning", mix(*[(i * 0.16, tone(f, 0.7, 0.2, 5)) for i, f in enumerate((523, 659, 784, 1047))]))
save("right", mix((0, tone(784, 0.12, 0.22, 10)), (0.09, tone(1175, 0.4, 0.22, 7))))
[noise(0.04) for _ in range(26)]
save("rain", mix((0, noise(6, 0.5, 0, 0.55)), (0, noise(6, 0.9, 0, 0.95)), *[(random.uniform(0, 5.8), noise(0.03, 0.25, 90, 0.2)) for _ in range(160)]))
save("heat", swell(warm_air(0.9, 0.4)))
save("heat_loop", warm_air(2, 0.4), loops=True)

# The ones below have random numbers of their own, so one of them can be changed without changing the rest.
# A name that ends with a number is one of several, and the game picks a new one every time.


def step(kind, number):
    """Heel and toe. Low and short, because it's heard all the time."""
    rnd = random.Random(f"{kind}{number}")
    heel, toe = rnd.uniform(0.94, 1.06), rnd.uniform(0.045, 0.06)
    if kind == "wood":
        return mix((0, thud(135 * heel, 0.3)), (0, band(0.07, 250, 900, 0.16, decay=55, rnd=rnd)), (toe, band(0.05, 400, 1300, 0.07, decay=70, rnd=rnd)))
    if kind == "stone":
        return mix((0, thud(105 * heel, 0.16, 60)), (0, band(0.06, 500, 1700, 0.15, decay=60, rnd=rnd)), (toe, band(0.08, 900, 2600, 0.07, 0.01, 45, rnd)))
    if kind == "grass":
        return mix((0, thud(90 * heel, 0.1, 60)), (0, band(0.16, 900, 3200, 0.13, 0.03, 24, rnd)), (toe, band(0.1, 1500, 4000, 0.05, 0.02, 35, rnd)))
    grains = [(i * 0.011 + rnd.uniform(0, 0.008), band(0.03, 700, 2600, rnd.uniform(0.05, 0.14), 0.004, 120, rnd)) for i in range(11)]
    return mix((0, thud(85 * heel, 0.12, 60)), *grains)


for kind in ("wood", "stone", "grass", "snow"):
    for number in range(1, 5):
        save(f"step_{kind}_{number}", step(kind, number))

# The work at the bench is made like the steps: low, soft, and a little different every time. Hiss and clear notes get tiring.
for number in range(1, 5):
    rnd = random.Random(f"work{number}")
    pitch = rnd.uniform(0.92, 1.08)

    # Soft hairs, back and forth.
    save(f"brush_{number}", mix((0, swell(band(0.14, 220, 750 * pitch, 0.13, 0.001, 0, rnd))), (0.12, swell(band(0.12, 260, 950 * pitch, 0.09, 0.001, 0, rnd)))))

    [rnd.uniform(-1, 1) for _ in range(int(RATE * 0.26) + 2 * int(RATE * 0.02) + 2)]  # keeps the sounds below as they are

    # One turn of the wrist: small dry clicks from the thread, closer at first. No hiss at all, that sounds like a brush.
    turn = random.Random(f"screw{number}")
    clicks, at = [], 0.0
    for i in range(6):
        note = 880 * pitch * turn.uniform(0.95, 1.05)
        loud = 0.6 + 0.4 * math.sin(math.pi * (i + 1) / 7)
        clicks.append((at, mix((0, tone(note, 0.03, 0.09 * loud, 170)), (0, tone(note * 2.7, 0.015, 0.03 * loud, 320)), (0, thud(210 * pitch, 0.1 * loud, 90)))))
        at += 0.038 + i * 0.004 + turn.uniform(0, 0.006)
    save(f"screw_{number}", mix(*clicks))

    # Thick glue out of a tube.
    save(f"squeeze_{number}", swell(band(0.4, 120, 420 * pitch, 0.13, 0.001, 0, rnd)))
    # The glue below the screen lets go in one place.
    save(f"loosen_{number}", mix((0, swell(band(0.07, 250, 900 * pitch, 0.1, 0.001, 0, rnd))), (0.045, thud(165 * pitch, 0.24, 60))))

rnd = random.Random("cat")                                     # in, out, in, out, and a little quieter every time
save("purr", mix((0, purr_breath(1.1, 1.08, 0.065, rnd)), (1.05, purr_breath(1.5, 1, 0.08, rnd)), (2.6, purr_breath(1.1, 1.08, 0.05, rnd)), (3.65, purr_breath(1.6, 1, 0.06, rnd))))

rnd = random.Random("work")
save("screw_done", mix((0, thud(150, 0.3, 55)), (0, band(0.03, 400, 1500, 0.09, 0.001, 150, rnd))))
save("glue", mix((0, swell(band(0.16, 120, 450, 0.1, 0.001, 0, rnd))), (0.13, thud(130, 0.26, 50))))                       # the last drop, and the tube is put down
save("pry", mix((0, swell(band(0.3, 180, 800, 0.17, 0.001, 0, rnd))), (0.2, thud(120, 0.34, 32)), (0.2, band(0.06, 200, 900, 0.12, decay=60, rnd=rnd))))  # the whole screen comes loose
save("lift", mix((0, swell(band(0.18, 200, 800, 0.11, 0.001, 0, rnd))), (0.02, thud(140, 0.15, 55))))

rnd = random.Random("things")
WOOD_STEPS = [step("wood", n) for n in range(1, 5)]
LATCH = mix((0, band(0.02, 700, 3000, 0.22, 0.001, 200, rnd)), (0.035, band(0.03, 400, 1800, 0.3, 0.001, 130, rnd)))
SHUT = mix((0, thud(82, 0.42, 24)), (0, band(0.12, 80, 500, 0.3, decay=32, rnd=rnd)), (0.03, band(0.02, 700, 2600, 0.13, 0.001, 180, rnd)))
save("coin", mix((0, clink(2050, 0.2)), (0.075, clink(2480, 0.24)), (0.13, clink(2200, 0.1)), (0, thud(150, 0.12))))
save("pay", mix((0, swell(band(0.16, 1200, 4200, 0.16, 0.001, 0, rnd))), (0.13, clink(1720, 0.14)), (0.2, thud(120, 0.2))))
save("door", mix((0, LATCH), (0.05, creak(0.3, 0.13, rnd)), (0.4, SHUT)))
save("shop_door", mix((0, LATCH), (0.06, bell(1568, 0.12)), (0.2, bell(1976, 0.1)), (0.3, bell(1568, 0.05)), (0.5, [s * 0.7 for s in SHUT])))
save("stairs", mix(*[(i * 0.17, [s * (1.3 - i * 0.12) for s in WOOD_STEPS[i]]) for i in range(4)]))
save("phone_ring", [s * (0.62 + 0.38 * math.sin(math.tau * 19 * i / RATE)) for i, s in enumerate(mix((0, tone(1046, 0.9, 0.13, 2.2)), (0, tone(1318, 0.9, 0.1, 2.2)), (0, tone(2637, 0.5, 0.03, 5))))])
save("clock", mix(*[(i * 0.55, mix((0, tone(f, 1.4, 0.16, 3.2)), (0, tone(f * 2.01, 0.8, 0.06, 6)), (0, tone(f * 3.03, 0.4, 0.03, 12)))) for i, f in enumerate((659, 523))]))
save("box", mix((0, band(0.22, 300, 1700, 0.28, 0.02, 12, rnd)), (0.16, band(0.1, 500, 2400, 0.2, 0.01, 30, rnd)), (0.27, thud(110, 0.35, 30)), (0.27, band(0.06, 150, 800, 0.2, decay=50, rnd=rnd))))
save("page", swell(mix((0, band(0.28, 800, 2800, 0.2, 0.001, 0, rnd)), (0.1, band(0.12, 1400, 4000, 0.1, 0.001, 0, rnd)))))
save("snap", mix((0, band(0.012, 900, 4000, 0.16, 0.001, 260, rnd)), (0.03, band(0.02, 600, 2600, 0.3, 0.001, 170, rnd)), (0.03, thud(210, 0.2, 60))))
band(0.36, 260, 1000, 0.2, rnd=rnd), band(0.2, 260, 1100, 0.2, rnd=rnd)  # not used, keeps "tap" as it is
save("tap", mix((0, tone(620, 0.04, 0.12, 95)), (0, band(0.012, 800, 3000, 0.07, 0.001, 260, rnd))))
save("notice", mix((0, tone(740, 0.22, 0.09, 14)), (0.09, tone(988, 0.3, 0.08, 11))))

# In a customer's phone: something that goes away, and something they wanted to keep. Both are small and soft.
save("app_gone", mix((0, tone(520, 0.13, 0.13, 22, slide=-1900)), (0.09, thud(140, 0.12, 60))))
save("oops", mix((0, tone(392, 0.2, 0.13, 13)), (0.15, tone(311, 0.35, 0.13, 9))))

own = random.Random("soldering")                               # the station: solder that melts, one that burns, and the quiet hiss of the iron
save("melt", mix((0, band(0.22, 1600, 5000, 0.12, 0.004, 16, own)), (0.01, tone(1250, 0.12, 0.05, 26, slide=-900))))
save("fizz", mix((0, band(0.7, 1200, 5200, 0.2, 0.01, 5, own)), *[(own.uniform(0, 0.4), band(0.01, 1200, 4500, own.uniform(0.05, 0.12), 0.001, 260, own)) for _ in range(12)]))
save("solder_loop", mix((0, warm_air(2, 0.22)), (0, band(2, 1500, 4500, 0.05, 0.001, 0, own))), loops=True)

water = random.Random("water")                                 # watches: something small falls in a glass of water, bubbles, and a seal of rubber
save("splash", mix((0, band(0.25, 300, 2200, 0.28, 0.004, 18, water)), (0.03, tone(420, 0.12, 0.14, 24, slide=1500)), (0.12, tone(620, 0.1, 0.09, 28, slide=1800)), (0, thud(170, 0.18, 40))))
save("bubbles", mix(*[(i * 0.085 + water.uniform(0, 0.03), tone(water.uniform(380, 760), 0.07, water.uniform(0.07, 0.13), 36, slide=water.uniform(1800, 3600))) for i in range(8)]))
for number in range(1, 4):
    save(f"rubber_{number}", mix((0, swell(band(0.12, 160, 620, 0.12, 0.001, 0, water))), (0.05, tone(water.uniform(190, 230), 0.05, 0.08, 60, slide=600))))
save("tick", mix((0, tone(1500, 0.015, 0.05, 320)), (0, thud(420, 0.07, 160))))
