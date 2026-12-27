"""Makes the sounds of the showcase, using nothing but the standard library."""

import math
import random
import struct
import wave
from pathlib import Path

RATE = 48000
TARGET = Path(__file__).resolve().parent / "sounds"


def decay(time, speed):
    """Volume that falls from 1, after a start that takes 2 ms so that it does not click."""
    return min(time / 0.002, 1) * math.exp(-time * speed)


def tone(time, pitch):
    """A pure tone."""
    return math.sin(math.tau * pitch * time)


def pluck(time, _noise):
    """A string: each harmonic is weaker and shorter than the one before."""
    return sum(tone(time, 330 * part) / part * decay(time, 4 * part) for part in range(1, 7))


def knock(time, noise):
    """A knock on wood: a low tone and a little noise, both very short."""
    return tone(time, 180) * decay(time, 30) + 0.4 * noise * decay(time, 120)


def bell(time, _noise):
    """A bell: its tones are not multiples of each other."""
    parts = ((1, 1, 1.6), (2.76, 0.6, 2.4), (5.4, 0.35, 4), (8.93, 0.2, 7))
    return sum(tone(time, 440 * pitch) * volume * decay(time, speed) for pitch, volume, speed in parts)


def click(time, _noise):
    """A soft click, for the interface."""
    return tone(time, 1200) * decay(time, 150)


def sweep(time, noise):
    """Wind that rises and falls while it goes from the left to the right."""
    volume = math.sin(math.pi * min(time / 1.5, 1)) ** 2 * noise
    side = min(time / 1.5, 1) * math.pi / 2
    return volume * math.cos(side), volume * math.sin(side)


def hum(time, _noise):
    """A hum that swells. Everything in it fits a whole number of times in 2 seconds, so that it can repeat."""
    return sum(tone(time, 165 * part) / part for part in range(1, 7)) * (0.6 + 0.4 * tone(time, 1.5))


def soft_noise(count):
    """Noise without its highest tones, always the same."""
    source = random.Random(7)
    level = 0.0
    for _ in range(count):
        level += 0.15 * (source.uniform(-1, 1) - level)
        yield level * 3


def save(name, seconds, sound, repeats=False):
    """Writes a file whose loudest sample is 0.7."""
    count = round(seconds * RATE)
    frames = [sound(index / RATE, noise) for index, noise in enumerate(soft_noise(count))]
    channels = 2 if isinstance(frames[0], tuple) else 1
    samples = [sample for frame in frames for sample in frame] if channels == 2 else frames
    peak = max(abs(sample) for sample in samples)
    # The last 10 ms fade, so that nothing is cut. A sound that repeats goes on from its beginning.
    last = RATE // 100
    ends = [1 if repeats else min((count - 1 - index // channels) / last, 1) for index in range(len(samples))]
    with wave.open(str(TARGET / f"{name}.wav"), "wb") as file:
        file.setnchannels(channels)
        file.setsampwidth(2)
        file.setframerate(RATE)
        levels = (sample * end * 0.7 * 32767 / peak for sample, end in zip(samples, ends, strict=True))
        file.writeframes(b"".join(struct.pack("<h", round(level)) for level in levels))


TARGET.mkdir(exist_ok=True)
save("pluck", 1.0, pluck)
save("knock", 0.3, knock)
save("bell", 2.5, bell)
save("sweep", 1.5, sweep)
save("click", 0.05, click)
save("hum", 2.0, hum, repeats=True)
