#!/usr/bin/env python3
"""Render the original Veilward gameplay cues as PCM16 WAV."""
import argparse
from array import array
from math import exp, pi, sin, tanh
from pathlib import Path
from random import Random
import sys
import wave

ROOT = Path(__file__).resolve().parents[3]
RATE = 48000
TAU = 2 * pi
SEED = 490607


# Два сглаживания выделяют полосу шума. Тембр и длительность атаки задают
# фактуру материала, а короткие слои в партитуре формируют рисунок события.
TEXTURES = {
    "combustion": (.20, .012, .012, 3.8),
    "spark": (.54, .06, .0017, 7.0),
    "splash": (.35, .036, .0025, 5.2),
    "air_slice": (.085, .015, .034, 3.0),
    "gravel": (.30, .024, .0018, 5.5),
    "steam_jet": (.49, .08, .008, 2.6),
    "arc": (.63, .11, .0010, 5.0),
    "blast": (.26, .013, .0015, 4.8),
    "fracture": (.58, .074, .0009, 7.5),
}


def noise_texture(length, shape, seed):
    fast, slow, attack, decay = TEXTURES[shape]
    noise = Random(seed)
    upper = lower = 0.0
    count = round(length * RATE)
    for i in range(count):
        sample = noise.uniform(-1, 1)
        upper += fast * (sample - upper)
        lower += slow * (upper - lower)
        t = i / RATE
        edge = min(1.0, t / attack, (count - 1 - i) / (RATE * .018))
        yield (upper - lower) * edge * exp(-decay * t / length)


def layer(length, pitch, fall, shape, seed=SEED):
    """Each voice has a separate excitation, envelope and resonator bank."""
    if shape in TEXTURES:
        yield from noise_texture(length, shape, seed)
        return
    noise = Random(seed)
    brown = soft = phase = 0.0
    partials = {
        "bell": ((1, 0.70, 1), (2.01, 0.26, 1.8), (3.02, 0.13, 2.5), (4.19, 0.07, 4)),
        "wood": ((1, 0.72, 1), (1.59, 0.36, 2.8), (2.64, 0.16, 3.9)),
        "string": ((1, 0.7, 1), (2.002, 0.23, 1.65), (2.999, 0.1, 2.7), (4.008, 0.05, 5)),
        "drum": ((1, .85, 1), (1.46, .23, 2.3), (2.14, .09, 4)),
        "water": ((1, .8, 1), (1.995, .18, 2), (2.97, .09, 3)),
        "storm": ((1, .69, 1), (1.504, .32, 1.8), (2.541, .14, 3)),
    }.get(shape, ())
    noise_gain, lowpass = {
        "wind": (2.7, .035), "steam": (1.9, .12), "ember": (1.65, .18),
        "water": (.23, .42), "wood": (.64, .10), "drum": (.43, .065),
        "storm": (.96, .16), "string": (.1, .13), "bell": (.04, .12),
    }[shape]
    count = round(length * RATE)
    for i in range(count):
        t = i / RATE
        sample = noise.uniform(-1, 1)
        brown += lowpass * (sample - brown)
        soft += .013 * (brown - soft)
        phase += TAU / RATE * (pitch + fall * exp(-t * (17 if shape != "wind" else 6)))
        attack = .045 if shape in ("wind", "steam") else .007
        edge = min(1, t / attack, (count - 1 - i) / (RATE * .035))
        if shape == "wind":
            edge *= sin(pi * i / count) ** 1.3
        if shape == "ember":
            edge *= .58 + .42 * abs(sin(t * 117) * sin(t * 227))
        ring = sum(gain * exp(-t * decay * 4 / length) * sin(ratio * phase)
                   for ratio, gain, decay in partials)
        air = noise_gain * (brown - soft) * exp(-t * 3.25 / length)
        yield edge * (ring + air)


def write(path, channels, peak):
    highest = max(abs(value) for channel in channels for value in channel)
    pcm = array("h", (round(tanh(value / highest * 0.76) / tanh(.76) * 32767 * peak)
                      for frame in zip(*channels) for value in frame))
    if sys.byteorder == "big":
        pcm.byteswap()
    with wave.open(str(path), "wb") as stream:
        stream.setparams((len(channels), 2, RATE, 0, "NONE", "not compressed"))
        stream.writeframes(pcm.tobytes())


def cue(out, name, notes, seed=SEED):
    duration = max(at + length for at, length, *_ in notes)
    signal = array("f", [0]) * (round(duration * RATE) + 1)
    for index, (at, length, pitch, fall, shape, gain) in enumerate(notes):
        offset = round(at * RATE)
        for i, sample in enumerate(layer(length, pitch, fall, shape, seed + index * 739)):
            signal[offset + i] += sample * gain
    write(out / (name + ".wav"), (signal,), .60)


def chord(shape, pitches, gap=.08, length=.40):
    return [(i * gap, length, pitch, 0, shape, .65 ** (i * .5)) for i, pitch in enumerate(pitches)]


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--out", type=Path, default=ROOT / "Assets/_Game/Audio/Sfx")
    out = parser.parse_args().out
    out.mkdir(parents=True, exist_ok=True)
    attacks = {
        "Flame": [(0,.25,0,0,"combustion",.88),(.017,.14,152,70,"drum",.35),
                  (.027,.043,0,0,"spark",.52),(.071,.030,0,0,"spark",.45),
                  (.101,.050,0,0,"spark",.37),(.158,.035,0,0,"spark",.25)],
        "Tide": [(0,.18,0,0,"splash",.77),(.008,.11,295,205,"water",.65),
                 (.054,.094,430,185,"water",.63),(.092,.10,330,-120,"water",.44),
                 (.121,.084,0,0,"splash",.29)],
        "Gale": [(0,.21,0,0,"air_slice",1),(.025,.16,0,0,"wind",.56),
                 (.052,.080,0,0,"air_slice",.60)],
        "Stone": [(0,.22,148,90,"drum",.86),(.002,.13,220,-55,"wood",.54),
                  (.006,.12,0,0,"gravel",.71),(.048,.045,0,0,"gravel",.39),
                  (.082,.044,0,0,"gravel",.29)],
        "Steam": [(0,.052,0,0,"splash",.57),(.012,.24,0,0,"steam_jet",1),
                  (.056,.16,0,0,"steam",.63),(.126,.10,0,0,"steam_jet",.33)],
        "Storm": [(0,.071,0,0,"arc",.91),(.002,.10,522,390,"storm",.50),
                  (.032,.040,0,0,"arc",.72),(.062,.050,0,0,"arc",.57),
                  (.088,.061,421,-200,"storm",.38)],
    }
    for name, notes in attacks.items():
        for variation in (1, 2):
            adjusted = [(at, length, pitch * (1.025 if variation == 2 else 1), fall, shape, gain)
                        for at, length, pitch, fall, shape, gain in notes]
            cue(out, f"{name}Shot{variation}", adjusted, SEED + variation * 17)
    cues = {
        "SteamBurst": [(0,.31,0,0,"steam_jet",1),(.001,.18,145,73,"drum",.81),
                       (.021,.18,0,0,"splash",.51),(.065,.30,0,0,"steam",.77)],
        "StormChain": [(0,.10,0,0,"arc",.87),(.003,.12,463,335,"storm",.62),
                       (.071,.10,0,0,"arc",.71),(.078,.12,577,290,"storm",.49),
                       (.145,.105,0,0,"arc",.66),(.152,.11,359,-110,"storm",.39)],
        "SealCast": [(0,.29,0,0,"blast",1),(.001,.22,123,128,"drum",.80),
                     (.005,.080,0,0,"fracture",.73),(.035,.23,0,0,"combustion",.52)],
        "SealHit": [(.125,.22,148,90,"drum",1),(.126,.15,296,73,"wood",.83),
                    (.135,.12,0,0,"ember",.34)],
        "HeartDamage": [(0,.23,174,79,"drum",.64),(.002,.14,0,0,"fracture",1),
                        (.008,.10,690,-180,"wood",.54),(.019,.084,0,0,"gravel",.61),
                        (.039,.082,934,-120,"wood",.50),(.065,.069,0,0,"fracture",.64),
                        (.108,.060,0,0,"gravel",.46)],
        "BossSpawn": [(0,.84,63,23,"drum",.72),(.22,.92,97,64,"storm",.53),(.56,.67,146,6,"bell",.35)],
        "BossDeath": [(0,.71,66,70,"drum",.79), *chord("bell", (369, 293, 196), .16, .60)],
        "BossLeak": chord("storm", (196, 183, 146), .18, .88),
        "WaveStart": chord("drum", (117, 174), .14, .39),
        "WaveEnd": chord("bell", (293, 440), .15, .70),
        "Victory": chord("bell", (293, 369, 440, 587, 740), .21, 1.36),
        "Defeat": chord("string", (349, 293, 220, 146), .29, 1.32),
        "Select": chord("wood", (445,), .05, .15),
        "Build": [(0,.21,113,53,"wood",.92),(.052,.31,440,0,"bell",.41)],
        "Upgrade": chord("bell", (330, 440, 660), .07, .53),
        "Sell": chord("wood", (468, 323, 220), .06, .31),
    }
    for name, notes in cues.items():
        cue(out, name, notes)


if __name__ == "__main__":
    main()
