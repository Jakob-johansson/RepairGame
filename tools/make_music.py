"""Makes the music in game/assets/music. Every song is written as notes at the bottom of this file.

    python tools/make_music.py            all songs
    python tools/make_music.py cafe bar   only these

The instruments are calculated like the sounds in make_sounds.py. Windows turns the result into mp3 files.
Any mp3 with the same name can be put in the folder instead.
"""
import math
import random
import struct
import subprocess
import sys
import tempfile
import wave
from concurrent.futures import ProcessPoolExecutor
from functools import lru_cache
from pathlib import Path

RATE = 32000
OUT = Path(__file__).resolve().parent.parent / "game" / "assets" / "music"
TAU = 2 * math.pi
NOTES = {"C": 0, "D": 2, "E": 4, "F": 5, "G": 7, "A": 9, "B": 11}


def pitch(name):
    """C4 is 60, F#3 is 54, Bb2 is 46."""
    step = NOTES[name[0]] + name.count("#") - name.count("b")
    return step + 12 * (int(name.lstrip("ABCDEFG#b")) + 1)


def freq(note):
    return 440 * 2 ** ((note - 69) / 12)


# --- Instruments: a note number and seconds in, samples out ---

def shape(samples, attack, release):
    """No clicks: a short way up in the beginning, and a longer one down at the end."""
    up, down, count = int(RATE * attack), int(RATE * release), len(samples)
    for i in range(min(up, count)):
        samples[i] *= i / up
    for i in range(min(down, count)):
        samples[count - 1 - i] *= i / down
    return samples


def electric_piano(note, seconds):
    f, count = freq(note), int(RATE * (seconds + 0.35))
    bell = max(1, min(14, int(9000 / f)))  # the metal in the attack, but never higher than the file can hold
    w, samples = TAU * f / RATE, []
    slow = 0.9 + note / 90
    for i in range(count):
        t = i / RATE
        body = math.sin(w * i + (0.25 + 0.9 * math.exp(-3.5 * t)) * math.sin(w * i))
        tine = math.sin(w * i + 0.35 * math.exp(-14 * t) * math.sin(bell * w * i))
        samples.append((0.62 * body + 0.38 * tine) * math.exp(-slow * t) * (1 + 0.07 * math.sin(TAU * 4.2 * t)))
    return shape(samples, 0.004, 0.32)


def felt_piano(note, seconds):
    f, count = freq(note), int(RATE * (seconds + 0.4))
    parts = []
    for k in range(1, 9):
        fk = f * k * math.sqrt(1 + 0.0004 * k * k)
        if fk < 9000:
            parts.append((TAU * fk / RATE, 0.9 / k ** (1.35 + note / 160), 0.7 + 0.45 * k * (0.6 + note / 100)))
    samples = [0.0] * count
    for w, volume, decay in parts:
        fall, level = math.exp(-decay / RATE), volume
        for i in range(count):
            samples[i] += level * math.sin(w * i) * 0.6 + level * math.sin(w * 1.0009 * i) * 0.4
            level *= fall
    return shape(samples, 0.007, 0.38)


def pad(note, seconds):
    f, count = freq(note), int(RATE * (seconds + 1.4))
    samples = [0.0] * count
    for detune in (0.9983, 1.0, 1.0017):
        for k in range(1, 6):
            w, volume = TAU * f * detune * k / RATE, 0.3 / k ** 1.9
            for i in range(count):
                samples[i] += volume * math.sin(w * i)
    return shape(samples, min(1.2, seconds * 0.4), 1.4)


def bass(note, seconds):
    f, count = freq(note), int(RATE * (seconds + 0.12))
    w, samples = TAU * f / RATE, []
    for i in range(count):
        t = i / RATE
        samples.append(math.exp(-1.3 * t) * (math.sin(w * i) + 0.42 * math.exp(-3 * t) * math.sin(2 * w * i)
                                            + 0.16 * math.exp(-7 * t) * math.sin(3 * w * i)))
    return shape(samples, 0.009, 0.11)


def guitar(note, seconds, damp=0.996, soft=5):
    """A string is a short burst of noise that goes round and round, and gets duller every time."""
    f, count = freq(note), int(RATE * (seconds + 0.5))
    rnd = random.Random(note)
    period = RATE / f - 0.5
    length = int(period)
    part = period - length
    turn = (1 - part) / (1 + part)
    string = [rnd.uniform(-1, 1) for _ in range(length + 1)]
    for _ in range(soft):
        string = [(string[i] + string[i - 1]) / 2 for i in range(len(string))]
    middle = sum(string) / len(string)
    top = max(abs(s - middle) for s in string)
    string = [(s - middle) / top for s in string]

    samples, before, after = string[:], 0.0, 0.0
    for i in range(length + 1, count):
        mean = (samples[i - length] + samples[i - length - 1]) * 0.5 * damp
        after = turn * (mean - after) + before
        before = mean
        samples.append(after)
    return shape(samples[:count], 0.002, 0.45)


def harp(note, seconds):
    return guitar(note, seconds + 1.2, damp=0.9985, soft=9)


def pizzicato(note, seconds):
    return shape([s * math.exp(-7 * i / RATE) for i, s in enumerate(guitar(note, 0.5, damp=0.99, soft=7))], 0.003, 0.2)


def mallet(partials, decay, wobble=0.0):
    """Something that is struck. Every partial is (times the pitch, volume, how fast it dies)."""
    def play(note, seconds):
        f, count = freq(note), int(RATE * min(3.5, max(seconds + 0.8, 1.2)))
        samples = [0.0] * count
        for times, volume, dies in partials:
            if f * times > 12000:
                continue
            w, fall, level = TAU * f * times / RATE, math.exp(-(decay + dies) / RATE), volume
            for i in range(count):
                samples[i] += level * math.sin(w * i)
                level *= fall
        if wobble:
            samples = [s * (1 - wobble + wobble * math.sin(TAU * 5.1 * i / RATE)) for i, s in enumerate(samples)]
        return shape(samples, 0.003, 0.5)
    return play


vibraphone = mallet([(1, 0.9, 0), (4, 0.16, 5), (10, 0.03, 18)], 1.3, wobble=0.1)
marimba = mallet([(1, 1.0, 0), (4, 0.22, 22), (9.2, 0.05, 45)], 5.0)
music_box = mallet([(1, 0.8, 0), (2, 0.2, 2), (5.4, 0.09, 9)], 2.2)


def blown(partials, attack, breath):
    def play(note, seconds):
        f, count = freq(note), int(RATE * (seconds + 0.14))
        rnd, air, phase, samples = random.Random(note), 0.0, 0.0, []
        for i in range(count):
            t = i / RATE
            vibrato = min(1, max(0, t - 0.25) * 2.5) * 0.0045
            phase += f * (1 + vibrato * math.sin(TAU * 5 * t)) / RATE
            air = air * 0.8 + rnd.uniform(-1, 1) * 0.2
            samples.append(sum(v * math.sin(TAU * k * phase) for k, v in partials) + air * breath)
        return shape(samples, attack, 0.14)
    return play


flute = blown([(1, 0.85), (2, 0.2), (3, 0.06)], 0.07, 0.035)
clarinet = blown([(1, 0.75), (2, 0.04), (3, 0.3), (5, 0.1)], 0.045, 0.015)


def hiss(seconds, decay, dull, sharp):
    """Noise without its darkest part (sharp) and its brightest (dull). 0 to 1."""
    rnd, low, slow, samples = random.Random(int(decay * 100)), 0.0, 0.0, []
    for i in range(int(RATE * seconds)):
        low += (rnd.uniform(-1, 1) - low) * (1 - dull)
        slow += (low - slow) * sharp
        samples.append((low - slow) * math.exp(-decay * i / RATE))
    return shape(samples, 0.002, 0.02)


def kick(_, __):
    phase, samples = 0.0, []
    for i in range(int(RATE * 0.3)):
        t = i / RATE
        phase += (48 + 62 * math.exp(-32 * t)) / RATE
        samples.append(math.sin(TAU * phase) * math.exp(-11 * t))
    return shape(samples, 0.004, 0.05)


def brush(_, __):
    return hiss(0.24, 17, 0.35, 0.2)


def hat(_, __):
    return hiss(0.07, 60, 0.05, 0.75)


def shaker(_, __):
    return shape(hiss(0.09, 24, 0.1, 0.6), 0.03, 0.03)


def rim(_, __):
    return shape([math.exp(-70 * i / RATE) * (math.sin(TAU * 1650 * i / RATE) + 0.5 * math.sin(TAU * 820 * i / RATE))
                  for i in range(int(RATE * 0.08))], 0.001, 0.02)


def ride(_, __):
    metal = [3110, 4270, 5330, 6890]
    air = hiss(0.7, 6, 0.05, 0.8)
    return shape([s * 0.6 + 0.09 * math.exp(-5 * i / RATE) * sum(math.sin(TAU * m * i / RATE) for m in metal)
                  for i, s in enumerate(air)], 0.002, 0.2)


# Volume, where between the speakers (-1 to 1), and how much of the room is heard.
MIX = {
    electric_piano: (0.30, -0.15, 0.25), felt_piano: (0.34, -0.1, 0.35), pad: (0.16, 0.0, 0.5), bass: (0.42, 0.0, 0.03),
    guitar: (0.36, 0.2, 0.2), harp: (0.40, -0.1, 0.5), pizzicato: (0.45, -0.25, 0.3), vibraphone: (0.24, 0.3, 0.4),
    marimba: (0.30, 0.25, 0.3), music_box: (0.24, 0.15, 0.5), flute: (0.20, 0.15, 0.45), clarinet: (0.18, 0.2, 0.35),
    kick: (0.42, 0.0, 0.02), brush: (0.30, 0.08, 0.15), hat: (0.16, -0.3, 0.05), shaker: (0.20, 0.35, 0.1),
    rim: (0.10, -0.2, 0.2), ride: (0.11, 0.3, 0.1),
}


@lru_cache(maxsize=None)
def render(instrument, note, tenths):
    return instrument(note, tenths / 10)


class Song:
    def __init__(self, beats_per_minute, beats_per_bar=4, swing=0.0, seed=1):
        self.beat = 60 / beats_per_minute
        self.bar = beats_per_bar
        self.swing = swing
        self.random = random.Random(seed)
        self.notes = []

    def add(self, instrument, start, note, beats=1.0, volume=1.0):
        """A note, with start and length counted in beats. Nobody plays exactly on the beat, so neither does this."""
        place = start % 1
        if self.swing and abs(place - 0.5) < 0.01:
            start += self.swing
        seconds = max(0, start * self.beat + self.random.gauss(0, 0.006))
        self.notes.append((instrument, seconds, note, max(1, round(beats * self.beat * 10)), volume * self.random.uniform(0.86, 1.06)))

    def melody(self, instrument, bar, line, volume=1.0, up=0):
        """"E4:1 G4:0.5 -:1" = notes and how many beats they last. - is a rest."""
        at = bar * self.bar
        for word in line.replace("|", " ").split():
            name, beats = word.split(":")
            if name != "-":
                self.add(instrument, at, pitch(name) + up, float(beats) * 0.95, volume)
            at += float(beats)

    def chord(self, instrument, bar, at, names, beats, volume=1.0, strum=0.0):
        for i, name in enumerate(names.split()):
            self.add(instrument, bar * self.bar + at + i * strum, pitch(name), beats, volume)

    def beats(self, instrument, bar, places, volume=1.0):
        for at in places:
            self.add(instrument, bar * self.bar + at, 0, 0.1, volume)

    def mix(self):
        end = max(start + tenths / 10 for _, start, _, tenths, _ in self.notes) + 4
        count = int(end * RATE)
        left, right, room = [0.0] * count, [0.0] * count, [0.0] * count
        for instrument, start, note, tenths, volume in self.notes:
            level, side, wet = MIX[instrument]
            level *= volume
            a, b, c = level * math.sqrt((1 - side) / 2), level * math.sqrt((1 + side) / 2), level * wet
            for i, s in enumerate(render(instrument, note, tenths), int(start * RATE)):
                if i >= count:
                    break
                left[i] += s * a
                right[i] += s * b
                room[i] += s * c
        for side, delays in ((left, (1277, 1559, 1787, 2011)), (right, (1319, 1511, 1831, 1973))):
            for i, s in enumerate(echo(room, delays)):
                side[i] += s
        return left, right


def echo(samples, delays):
    """A small wooden room: four echoes that get darker, and are smeared out."""
    count = len(samples)
    total = [0.0] * count
    for delay in delays:
        line, dark, place = [0.0] * delay, 0.0, 0
        for i in range(count):
            old = line[place]
            dark = old * 0.6 + dark * 0.4
            line[place] = samples[i] + dark * 0.8
            total[i] += old * 0.25
            place = place + 1 if place + 1 < delay else 0
    for delay in (337, 113):
        line, place = [0.0] * delay, 0
        for i in range(count):
            old = line[place]
            value = total[i] + old * 0.6
            line[place] = value
            total[i] = old - value * 0.6
            place = place + 1 if place + 1 < delay else 0
    return total


# --- The songs ---

# The tune that Dad hums when he works. It turns up here and there, in different keys and on different instruments.
TUNE_A = "G4:1 C5:1 D5:0.5 E5:1.5 | D5:1 C5:0.5 A4:0.5 G4:2 | A4:1 C5:1 D5:0.5 C5:0.5 A4:1 | G4:3 -:1"
TUNE_B = "E5:1 G5:1 E5:0.5 D5:1.5 | C5:1 D5:0.5 C5:0.5 A4:2 | A4:0.5 C5:0.5 D5:1 E5:1 D5:1 | C5:3 -:1"


def title():
    song = Song(70)
    chords = [("C2", "E3 G3 C4 D4"), ("A1", "E3 G3 C4 E4"), ("F2", "E3 A3 C4 G4"), ("G2", "F3 A3 C4 D4")]
    last = [("C2", "E3 G3 C4 D4"), ("A1", "E3 G3 C4 E4"), ("F2", "F3 A3 C4 E4"), ("C2", "E3 G3 C4 D4")]
    for bar in range(22):
        low, high = (last if bar in range(6, 10) or bar in range(18, 22) else chords)[(bar - 2) % 4]
        song.chord(pad, bar, 0, high, 4, 0.8)
        song.add(bass, bar * 4, pitch(low), 3.5, 0.6)
        for i, name in enumerate((high + " " + " ".join(high.split()[1:3])).split()):
            song.add(electric_piano, bar * 4 + i * 0.5 + (0.5 if i > 3 else 0), pitch(name), 2, 0.5)
    song.melody(music_box, 2, TUNE_A)
    song.melody(music_box, 6, TUNE_B)
    song.melody(felt_piano, 10, "E4:2 G4:1 A4:1 | C5:3 A4:1 | G4:2 E4:1 D4:1 | D4:3 -:1", 0.8)
    song.melody(music_box, 14, TUNE_A)
    song.melody(felt_piano, 14, TUNE_A, 0.4, up=-12)
    song.melody(music_box, 18, TUNE_B)
    song.melody(felt_piano, 18, TUNE_B, 0.4, up=-12)
    return song


def shop_day():
    song = Song(80, swing=0.1, seed=2)
    a = [("F2", "A3 C4 E4 G4"), ("D2", "F3 A3 C4 E4"), ("Bb1", "F3 A3 D4 F4"), ("C2", "F3 Bb3 D4 G4")]
    b = [("Bb1", "F3 A3 D4 F4"), ("A1", "E3 G3 C4 E4"), ("G1", "F3 Bb3 D4 F4"), ("C2", "E3 Bb3 D4 G4")]
    plan = a + a + a + b + a + b + a + a
    for bar, (low, high) in enumerate(plan):
        song.chord(electric_piano, bar, 0, high, 1.4, 0.75, strum=0.02)
        song.chord(electric_piano, bar, 2.5, high, 1.2, 0.55)
        root = pitch(low)
        song.add(bass, bar * 4, root, 1.4)
        song.add(bass, bar * 4 + 2, root + 7, 0.9, 0.75)
        song.add(bass, bar * 4 + 3.5, root + (12 if bar % 2 else 10 if low in ("C2", "D2", "A1", "G1") else 11), 0.45, 0.6)
        if bar >= 4 and bar < 30:
            song.beats(kick, bar, [0, 2.5], 0.8)
            song.beats(brush, bar, [1, 3], 0.7)
            song.beats(hat, bar, [0, 0.5, 1, 1.5, 2, 2.5, 3, 3.5], 0.5)
    song.melody(marimba, 8, "C5:1 A4:0.5 C5:1 -:1.5 | D5:1 C5:0.5 A4:1 -:1.5 | F4:0.5 A4:0.5 C5:1 D5:0.5 C5:1.5 | G4:1.5 -:2.5")
    song.melody(vibraphone, 12, "D5:1.5 C5:0.5 A4:2 | C5:1.5 A4:0.5 G4:2 | Bb4:1 A4:0.5 G4:0.5 F4:1 D4:1 | G4:3 -:1")
    song.melody(marimba, 16, "C5:1 A4:0.5 C5:1 F5:1 -:0.5 | E5:1 C5:0.5 A4:1 -:1.5 | D5:0.5 C5:0.5 A4:1 F4:0.5 A4:1.5 | G4:1.5 -:2.5")
    song.melody(vibraphone, 20, "D5:1.5 F5:0.5 D5:2 | C5:1.5 E5:0.5 C5:2 | Bb4:1 D5:0.5 C5:0.5 Bb4:1 A4:1 | G4:3 -:1")
    song.melody(marimba, 24, "C5:1 A4:0.5 C5:1 -:1.5 | D5:1 C5:0.5 A4:1 -:1.5 | F4:0.5 A4:0.5 C5:1 A4:0.5 G4:1.5 | F4:2 -:2", 0.8)
    return song


def shop_evening():
    song = Song(60, seed=3)
    chords = [("Bb1", "F3 Bb3 C4 D4"), ("G1", "F3 A3 Bb3 D4"), ("Eb2", "G3 Bb3 Eb4 F4"), ("F2", "G3 A3 C4 D4")]
    turn = [("Eb2", "G3 Bb3 D4 F4"), ("D2", "F3 A3 C4 F4"), ("C2", "G3 Bb3 C4 Eb4"), ("F2", "G3 Bb3 C4 Eb4")]
    for bar, (low, high) in enumerate(chords * 2 + turn + chords * 2 + [chords[0]]):
        song.chord(pad, bar, 0, high, 4, 0.7)
        song.chord(electric_piano, bar, 0, high, 3.4, 0.6, strum=0.06)
        song.add(bass, bar * 4, pitch(low), 3, 0.65)
        if bar % 2 and bar < 20:
            song.add(electric_piano, bar * 4 + 3, pitch(high.split()[2]) + 12, 1, 0.35)
    song.melody(felt_piano, 4, "F4:1.5 G4:0.5 Bb4:2 | A4:1 G4:0.5 F4:0.5 D4:2 | G4:1.5 Bb4:0.5 C5:1 Bb4:1 | G4:3 -:1", 0.9)
    song.melody(felt_piano, 8, "D5:1.5 C5:0.5 Bb4:2 | C5:1.5 Bb4:0.5 A4:2 | G4:1 Bb4:1 Eb5:1 D5:1 | C5:3 -:1", 0.9)
    song.melody(felt_piano, 12, "D5:2 C5:1 Bb4:1 | A4:1 Bb4:0.5 A4:0.5 F4:2 | G4:1.5 Bb4:0.5 C5:1 D5:1 | C5:2 A4:2", 0.8)
    song.melody(felt_piano, 16, "F4:1.5 G4:0.5 Bb4:2 | A4:1 G4:0.5 F4:0.5 D4:2 | G4:1 F4:1 Eb4:1 F4:1 | F4:1 A4:1 G4:2 | Bb4:4", 0.7)
    return song


TOWN = {"G": "G2 B2 D3 G3 B3", "C": "C3 G3 C4 D4 G4", "D": "D3 A3 D4 E4 F#4", "Em": "E2 B2 E3 G3 D4", "Bm": "B2 F#3 A3 D4 F#4", "Am": "A2 E3 A3 C4 G4"}


def picking(song, bar, chord, volume):
    """The thumb goes back and forth, and the fingers fill in between."""
    low, fifth, *high = [pitch(n) for n in TOWN[chord].split()]
    for at, note, strength in [(0, low, 1), (0.5, high[0], 0.6), (1, fifth, 0.7), (1.5, high[2], 0.75), (2, low, 0.85), (2.5, high[1], 0.65), (3, fifth, 0.7), (3.5, high[2], 0.6)]:
        song.add(guitar, bar * 4 + at, note, 1.6, strength * volume)


def town_day():
    song = Song(98, swing=0.05, seed=4)
    verse = ["G", "C", "G", "D", "Em", "C", "G", "D"]
    tune = ["G", "Em", "C", "G", "G", "Em", "C", "G"]
    plan = ["G", "C", "G", "D"] + verse + tune + verse + ["G", "C", "G", "G"]
    for bar, chord in enumerate(plan):
        picking(song, bar, chord, 0.85)
        low = pitch(TOWN[chord].split()[0]) - (12 if TOWN[chord][1] == "3" or chord == "Bm" else 0)
        if 4 <= bar < 28:
            song.add(bass, bar * 4, low, 1.8, 0.7)
            song.add(bass, bar * 4 + 2, low + 7, 1.6, 0.55)
            song.beats(shaker, bar, [0.5, 1, 1.5, 2.5, 3, 3.5], 0.5)
        if 12 <= bar < 28:
            song.beats(kick, bar, [0, 2], 0.5)
            song.beats(rim, bar, [1, 3], 0.6)
    song.melody(flute, 4, "D5:1.5 B4:0.5 G4:1 A4:1 | C5:1 B4:0.5 A4:0.5 G4:2 | B4:1.5 D5:0.5 G5:1 D5:1 | A4:3 -:1")
    song.melody(flute, 8, "G4:1 B4:1 D5:1 E5:1 | E5:1 D5:0.5 C5:0.5 G4:2 | B4:1 D5:0.5 B4:0.5 G4:1 B4:1 | A4:3 -:1")
    song.melody(flute, 12, TUNE_A, up=7 - 12)
    song.melody(vibraphone, 12, TUNE_A, 0.6, up=7)
    song.melody(flute, 16, TUNE_B, up=7 - 12)
    song.melody(vibraphone, 16, TUNE_B, 0.6, up=7)
    song.melody(flute, 20, "D5:1.5 B4:0.5 G4:1 A4:1 | C5:1 B4:0.5 A4:0.5 G4:2 | B4:1.5 D5:0.5 G5:1 D5:1 | A4:3 -:1")
    song.melody(flute, 24, "G4:1 B4:1 D5:1 E5:1 | E5:1 D5:0.5 C5:0.5 G4:2 | B4:1 A4:0.5 G4:0.5 A4:1 B4:1 | A4:3 -:1 | G4:4")
    return song


def town_evening():
    song = Song(72, seed=5)
    plan = ["G", "Em", "C", "D", "G", "Em", "C", "D", "Em", "Bm", "C", "G", "Am", "Em", "C", "D", "G", "Em", "C", "D", "G", "G"]
    for bar, chord in enumerate(plan):
        notes = [pitch(n) for n in TOWN[chord].split()]
        for i, at in enumerate([0, 0.5, 1, 1.5, 2.5]):
            song.add(guitar, bar * 4 + at, notes[i], 2.5, 0.8 if i == 0 else 0.55)
        song.chord(pad, bar, 0, " ".join(TOWN[chord].split()[2:]), 4, 0.6)
    song.melody(vibraphone, 4, "D5:2 B4:1 A4:1 | G4:3 -:1 | E5:1.5 D5:0.5 C5:1 G4:1 | A4:3 -:1", 0.9)
    song.melody(vibraphone, 8, "B4:1 D5:1 G5:2 | F#5:1 D5:1 B4:2 | E5:1 D5:1 C5:1 E5:1 | D5:3 -:1", 0.9)
    song.melody(vibraphone, 12, "C5:1.5 B4:0.5 A4:2 | B4:1.5 A4:0.5 G4:2 | G4:1 A4:1 C5:1 E5:1 | D5:3 -:1", 0.8)
    song.melody(vibraphone, 16, "D5:2 B4:1 A4:1 | G4:3 -:1 | E5:1 D5:1 C5:1 A4:1 | A4:2 F#4:2 | G4:4", 0.7)
    return song


def cafe():
    song = Song(118, seed=6)
    a = [("D2", "F#3 A3 C#4 E4"), ("D2", "F#3 A3 C#4 E4"), ("E2", "G3 B3 D4 F#4"), ("A2", "G3 B3 C#4 F#4")]
    b = [("G2", "F#3 B3 D4 F#4"), ("F#2", "E3 A3 C#4 E4"), ("E2", "G3 B3 D4 F#4"), ("A2", "G3 B3 C#4 E4")]
    plan = a + a + a + b + a + b + a + a + [a[0]] * 2
    for bar, (low, high) in enumerate(plan):
        for at in ([0, 1.5, 3] if bar % 2 == 0 else [1, 2.5]):
            song.chord(guitar, bar, at, high, 1.0, 0.5, strum=0.03)
        root = pitch(low)
        song.add(bass, bar * 4, root, 1.4, 0.8)
        song.add(bass, bar * 4 + 1.5, root + 7 if root < 43 else root - 5, 0.45, 0.5)
        song.add(bass, bar * 4 + 2, root + 7 if root < 43 else root - 5, 1.6, 0.7)
        if 4 <= bar < 32:
            song.beats(shaker, bar, [i / 2 for i in range(8)], 0.55)
            song.beats(rim, bar, [0, 1.5, 3] if bar % 2 == 0 else [1, 2.5], 0.7)
    song.melody(vibraphone, 4, "-:1 A4:0.5 C#5:0.5 E5:1.5 C#5:0.5 | B4:1.5 A4:0.5 F#4:2 | -:1 B4:0.5 D5:0.5 F#5:1.5 D5:0.5 | C#5:3 -:1")
    song.melody(vibraphone, 8, "-:1 A4:0.5 C#5:0.5 E5:1.5 F#5:0.5 | E5:1.5 C#5:0.5 A4:2 | -:1 G4:0.5 B4:0.5 D5:1.5 B4:0.5 | A4:3 -:1")
    song.melody(flute, 12, "D5:1.5 E5:0.5 F#5:2 | E5:1.5 C#5:0.5 A4:2 | B4:1.5 D5:0.5 G5:1 F#5:1 | E5:3 -:1")
    song.melody(vibraphone, 16, "-:1 A4:0.5 C#5:0.5 E5:1.5 C#5:0.5 | B4:1.5 A4:0.5 F#4:2 | -:1 B4:0.5 D5:0.5 F#5:1.5 D5:0.5 | C#5:3 -:1")
    song.melody(flute, 20, "F#5:1.5 E5:0.5 D5:2 | C#5:1.5 E5:0.5 A5:2 | G5:1 F#5:0.5 E5:0.5 D5:1 B4:1 | C#5:3 -:1")
    song.melody(vibraphone, 24, "-:1 A4:0.5 C#5:0.5 E5:1.5 F#5:0.5 | E5:1.5 C#5:0.5 A4:2 | -:1 G4:0.5 B4:0.5 D5:1.5 B4:0.5 | C#5:1 B4:1 A4:2 | F#4:4", 0.8)
    return song


def bar():
    song = Song(104, swing=0.16, seed=7)
    chords = {"Cm7": ("C2", "Eb3 G3 Bb3 D4"), "F7": ("F2", "Eb3 A3 C4 D4"), "Bb": ("Bb1", "D3 F3 G3 C4"), "G7": ("G2", "F3 B3 D4 E4"),
              "Eb": ("Eb2", "G3 Bb3 D4 F4"), "Dm7": ("D2", "F3 A3 C4 E4"), "Gm": ("G2", "F3 Bb3 D4 A4")}
    scale = {"Cm7": [0, 3, 7, 10], "F7": [0, 4, 7, 9], "Bb": [0, 4, 7, 9], "G7": [0, 4, 7, 10], "Eb": [0, 4, 7, 9], "Dm7": [0, 3, 7, 10], "Gm": [0, 3, 7, 10]}
    a = ["Cm7", "F7", "Bb", "G7", "Cm7", "F7", "Bb", "Bb"]
    b = ["Eb", "Dm7", "Cm7", "Bb", "Eb", "Dm7", "Cm7", "F7"]
    plan = a[:4] + a + b + a + ["Cm7", "F7", "Bb", "Bb"]
    for at_bar, name in enumerate(plan):
        low, high = chords[name]
        root = pitch(low)
        after = pitch(chords[plan[min(at_bar + 1, len(plan) - 1)]][0])
        # The bass walks to the next chord, and comes from half a step beside it.
        steps = [root + s for s in scale[name][:3]] + [after + (1 if after < root + 4 else -1)]
        for i, note in enumerate(steps):
            song.add(bass, at_bar * 4 + i, note, 0.9, 0.85 if i % 2 == 0 else 0.7)
        song.chord(felt_piano, at_bar, 0.5 if at_bar % 2 else 0, high, 0.7, 0.45)
        song.chord(felt_piano, at_bar, 2.5, high, 0.5, 0.38)
        song.beats(ride, at_bar, [0, 1, 1.5, 2, 3, 3.5], 0.6)
        song.beats(brush, at_bar, [1, 3], 0.45)
        song.beats(hat, at_bar, [1, 3], 0.6)
    song.melody(clarinet, 4, "G4:1 Bb4:0.5 D5:1 C5:1.5 | A4:1.5 C5:0.5 Eb5:1 D5:1 | D5:0.5 C5:0.5 Bb4:1 G4:2 | F4:1 G4:0.5 B4:0.5 D5:2")
    song.melody(clarinet, 8, "Eb5:1 D5:0.5 C5:1 G4:1.5 | A4:1 C5:0.5 D5:0.5 C5:1 A4:1 | Bb4:3 -:1 | -:4")
    song.melody(vibraphone, 12, "D5:1 Bb4:0.5 G4:0.5 Bb4:2 | C5:1 A4:0.5 F4:0.5 A4:2 | Bb4:1 G4:0.5 Eb4:0.5 G4:1 Bb4:1 | D5:1.5 C5:0.5 Bb4:2")
    song.melody(vibraphone, 16, "D5:1 F5:0.5 D5:0.5 Bb4:2 | C5:1 E5:0.5 C5:0.5 A4:2 | Eb5:1 D5:0.5 C5:0.5 Bb4:1 G4:1 | A4:1 C5:1 Eb5:2")
    song.melody(clarinet, 20, "G4:1 Bb4:0.5 D5:1 C5:1.5 | A4:1.5 C5:0.5 Eb5:1 D5:1 | D5:0.5 C5:0.5 Bb4:1 G4:2 | F4:1 G4:0.5 B4:0.5 D5:2", 0.9)
    song.melody(clarinet, 24, "Eb5:1 D5:0.5 C5:1 G4:1.5 | A4:1 C5:0.5 D5:0.5 C5:1 A4:1 | Bb4:3 -:1 | -:4", 0.9)
    return song


def park():
    song = Song(56, seed=8)
    chords = ["A2 E3 A3 C#4 E4 B4", "F#2 C#3 F#3 A3 E4 A4", "D3 A3 D4 F#4 A4 E5", "E3 B3 E4 F#4 B4 E5"]
    for bar in range(18):
        notes = [pitch(n) for n in (chords[bar % 4] if bar < 16 else chords[0]).split()]
        for i, note in enumerate(notes + (notes[4:2:-1] if bar % 2 and bar < 16 else [])):
            song.add(harp, bar * 4 + i * 0.5, note, 2, 0.8 if i == 0 else 0.5)
        song.chord(pad, bar, 0, " ".join(chords[bar % 4 if bar < 16 else 0].split()[1:4]), 4, 0.7)
    song.melody(flute, 4, "E5:2 C#5:1 B4:1 | A4:3 -:1 | F#4:1 A4:1 D5:1 C#5:1 | B4:3 -:1", 0.8)
    song.melody(flute, 8, "C#5:1 E5:1 A5:2 | F#5:1 E5:1 C#5:2 | D5:1.5 C#5:0.5 A4:1 F#4:1 | B4:3 -:1", 0.8)
    song.melody(music_box, 12, "E5:2 C#5:1 B4:1 | A4:3 -:1 | F#4:1 A4:1 B4:1 C#5:1 | B4:3 -:1 | A4:4", 0.7)
    return song


def sune():
    song = Song(132, beats_per_bar=3, seed=9)
    chords = {"Am": ("A2", "A3 C4 E4"), "Dm": ("D3", "A3 D4 F4"), "E": ("E2", "G#3 B3 E4"), "F": ("F2", "A3 C4 F4"), "C": ("C3", "G3 C4 E4"), "G": ("G2", "G3 B3 D4")}
    first = ["Am", "Am", "Dm", "Dm", "E", "E", "Am", "Am"]
    second = ["F", "F", "C", "C", "Dm", "Dm", "E", "E"]
    plan = first + first + second + first + second + first + ["Am", "Am"]
    for at_bar, name in enumerate(plan):
        low, high = chords[name]
        song.add(pizzicato, at_bar * 3, pitch(low) + (7 if at_bar % 2 and name != "E" else 0), 1, 1.0)
        if at_bar < len(plan) - 2:
            song.chord(pizzicato, at_bar, 1, high, 0.8, 0.45)
            song.chord(pizzicato, at_bar, 2, high, 0.8, 0.4)
    tune = "E4:1 A4:1 C5:1 | B4:1 A4:1 E4:1 | F4:1 A4:1 D5:1 | C5:1 A4:1 F4:1 | E4:1 G#4:1 B4:1 | D5:1 C5:1 B4:1 | A4:2 E4:1 | A4:2 -:1"
    other = "C5:2 A4:1 | F4:2 A4:1 | G4:1 C5:1 E5:1 | E5:2 -:1 | D5:2 A4:1 | F4:1 A4:1 D5:1 | C5:1 B4:1 G#4:1 | B4:2 -:1"
    song.melody(clarinet, 8, tune)
    song.melody(marimba, 16, other)
    song.melody(clarinet, 24, tune)
    song.melody(marimba, 24, tune, 0.5, up=12)
    song.melody(marimba, 32, other)
    song.melody(clarinet, 40, tune, 0.9)
    return song


SONGS = {f.__name__: f for f in (title, shop_day, shop_evening, town_day, town_evening, cafe, bar, park, sune)}

# Windows can write mp3, so nothing has to be installed.
TO_MP3 = r"""
param($from, $to)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Runtime.WindowsRuntime
$methods = [System.WindowsRuntimeSystemExtensions].GetMethods() | Where-Object { $_.Name -eq 'AsTask' -and $_.GetParameters().Count -eq 1 }
function Wait-For($operation, $type) {
    $method = ($methods | Where-Object { $_.GetParameters()[0].ParameterType.Name -eq 'IAsyncOperation`1' })[0].MakeGenericMethod($type)
    $task = $method.Invoke($null, @($operation)); $task.Wait(); $task.Result
}
[void][Windows.Storage.StorageFile, Windows.Storage, ContentType = WindowsRuntime]
[void][Windows.Media.Transcoding.MediaTranscoder, Windows.Media.Transcoding, ContentType = WindowsRuntime]
[void][Windows.Media.MediaProperties.MediaEncodingProfile, Windows.Media.MediaProperties, ContentType = WindowsRuntime]
$source = Wait-For ([Windows.Storage.StorageFile]::GetFileFromPathAsync($from)) ([Windows.Storage.StorageFile])
$folder = Wait-For ([Windows.Storage.StorageFolder]::GetFolderFromPathAsync((Split-Path $to))) ([Windows.Storage.StorageFolder])
$target = Wait-For ($folder.CreateFileAsync((Split-Path $to -Leaf), 'ReplaceExisting')) ([Windows.Storage.StorageFile])
$profile = [Windows.Media.MediaProperties.MediaEncodingProfile]::CreateMp3('Medium')
$ready = Wait-For ([Windows.Media.Transcoding.MediaTranscoder]::new().PrepareFileTranscodeAsync($source, $target, $profile)) ([Windows.Media.Transcoding.PrepareTranscodeResult])
if (-not $ready.CanTranscode) { throw "Windows can't write this file: $($ready.FailureReason)" }
$write = ($methods | Where-Object { $_.GetParameters()[0].ParameterType.Name -eq 'IAsyncActionWithProgress`1' })[0].MakeGenericMethod([double])
$write.Invoke($null, @($ready.TranscodeAsync())).Wait()
"""

# How loud the songs are. All of them get the same, so no place is louder than another.
LOUDNESS = 0.09


def make(name, folder):
    left, right = SONGS[name]().mix()
    loud = math.sqrt(sum(a * a + b * b for a, b in zip(left, right)) / (2 * len(left)))
    gain = LOUDNESS / loud

    # Rounds off the few tops that are too high, instead of cutting them.
    frames = b"".join(struct.pack("<hh", int(math.tanh(a * gain) * 32000), int(math.tanh(b * gain) * 32000)) for a, b in zip(left, right))
    path = Path(folder) / f"{name}.wav"
    with wave.open(str(path), "wb") as file:
        file.setnchannels(2)
        file.setsampwidth(2)
        file.setframerate(RATE)
        file.writeframes(frames)
    return name, len(left) / RATE, max(max(map(abs, left)), max(map(abs, right))) * gain


def main():
    names = sys.argv[1:] or list(SONGS)
    OUT.mkdir(exist_ok=True)
    with tempfile.TemporaryDirectory() as folder:
        script = Path(folder) / "to_mp3.ps1"
        script.write_text(TO_MP3)
        with ProcessPoolExecutor(max_workers=5) as pool:
            for name, seconds, top in pool.map(make, names, [folder] * len(names)):
                subprocess.run(["powershell", "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", str(script),
                                str(Path(folder) / f"{name}.wav"), str(OUT / f"{name}.mp3")], check=True)
                print(f"{name}: {seconds:.0f} seconds, top {top:.2f}")


if __name__ == "__main__":
    main()
