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


def save(name, samples, loops=False):
    # Ends in silence, so there is no click at the end. A loop has no end.
    fade = 0 if loops else min(len(samples), int(RATE * 0.01))
    for i in range(fade):
        samples[-1 - i] *= i / fade

    with wave.open(str(OUT / f"{name}.wav"), "wb") as file:
        file.setnchannels(1)
        file.setsampwidth(2)
        file.setframerate(RATE)
        file.writeframes(b"".join(struct.pack("<h", int(max(-1, min(1, s)) * 32767)) for s in samples))


def bell(freq, volume):
    return mix((0, tone(freq, 1.1, volume, 4)), (0, tone(freq * 2.76, 0.6, volume * 0.4, 9)), (0, tone(freq * 5.4, 0.3, volume * 0.2, 18)))


OUT.mkdir(parents=True, exist_ok=True)
save("bell", mix((0, bell(1320, 0.26)), (0.13, bell(1760, 0.2))))
save("coin", mix((0, tone(988, 0.1, 0.25, 12, "square")), (0.08, tone(1319, 0.35, 0.25, 9, "square"))))
save("pay", mix((0, tone(660, 0.1, 0.2, 14, "square")), (0.08, tone(494, 0.2, 0.2, 12, "square"))))
save("door", mix((0, noise(0.25, 1.3, 14, 0.93)), (0.02, tone(95, 0.2, 0.4, 16)), (0.2, noise(0.06, 0.5, 40, 0.6))))
save("pick_up", mix((0, tone(520, 0.07, 0.2, 25)), (0.04, tone(780, 0.08, 0.2, 25))))
save("click", mix((0, noise(0.03, 0.6, 90, 0.3)), (0, tone(1400, 0.05, 0.25, 60))))
save("screw", mix(*[(i * 0.07, mix((0, noise(0.04, 0.4, 60, 0.4)), (0, tone(300 + i * 40, 0.05, 0.12, 40)))) for i in range(5)]))
noise(0.7)  # not a sound anymore, but the ones below keep the random numbers they have always had
save("pry", mix((0, noise(0.12, 0.6, 20, 0.7)), (0.1, tone(240, 0.12, 0.4, 25, slide=900))))
save("brush", mix(*[(i * 0.12, noise(0.11, 0.45, 18, 0.25)) for i in range(4)]))
save("glue", tone(180, 0.35, 0.35, 7, slide=420))
save("beep", tone(1900, 0.12, 0.2, 6))
save("nope", mix((0, tone(220, 0.1, 0.22, 14, "square")), (0.09, tone(175, 0.16, 0.22, 14, "square"))))
save("crack", mix((0, noise(0.35, 0.9, 14, 0.1)), (0.03, tone(2400, 0.2, 0.25, 20, slide=-5000)), (0.09, noise(0.2, 0.5, 22, 0.1))))
save("talk", tone(430, 0.05, 0.16, 30))
save("morning", mix(*[(i * 0.16, tone(f, 0.7, 0.2, 5)) for i, f in enumerate((523, 659, 784, 1047))]))
save("right", mix((0, tone(784, 0.12, 0.22, 10)), (0.09, tone(1175, 0.4, 0.22, 7))))
save("purr", mix(*[(i * 0.045, mix((0, noise(0.04, 0.5, 40, 0.9)), (0, tone(62, 0.05, 0.35, 30)))) for i in range(26)]))
save("rain", mix((0, noise(6, 0.5, 0, 0.55)), (0, noise(6, 0.9, 0, 0.95)), *[(random.uniform(0, 5.8), noise(0.03, 0.25, 90, 0.2)) for _ in range(160)]))
save("heat", swell(warm_air(0.9, 0.4)))
save("heat_loop", warm_air(2, 0.4), loops=True)
