"""Makes the music of the showcase: the standard library writes the samples, and FFmpeg compresses them."""

import math
import struct
import subprocess
from pathlib import Path

RATE = 48000
SECONDS = 16
TARGET = Path(__file__).resolve().parent / "music"

# Each chord lasts a quarter of the music, and its notes are counted in semitones from A at 220 Hz.
CHORDS = ((3, 7, 10), (0, 3, 7), (-4, 0, 3), (-2, 2, 5))


def make_note(pitch, seconds, attack, harmonics):
    """Returns a note that rises for some seconds, and then falls until the end."""
    hertz = 220 * 2 ** (pitch / 12)
    count = round(seconds * RATE)
    note = []
    for index in range(count):
        time = index / RATE
        volume = min(time / attack, 1) * (1 - index / count) ** 2
        parts = (level * math.sin(math.tau * hertz * part * time) for part, level in enumerate(harmonics, 1))
        note.append(volume * sum(parts))
    return note


def add(music, note, start, volume, side):
    """Adds a note. What passes the end goes to the beginning, so that the music can repeat."""
    left, right = volume * math.cos(side * math.pi / 2), volume * math.sin(side * math.pi / 2)
    first = round(start * RATE)
    for index, sample in enumerate(note, first):
        frame = index % (SECONDS * RATE)
        music[frame * 2] += sample * left
        music[frame * 2 + 1] += sample * right


def make_calm():
    """Long chords, with slow notes above them."""
    music = [0.0] * (SECONDS * RATE * 2)
    for number, chord in enumerate(CHORDS):
        for index, pitch in enumerate(chord):
            add(music, make_note(pitch, 5.5, 0.8, (1, 0.3, 0.1)), number * 4, 0.5, 0.2 + index * 0.3)
        for index, pitch in enumerate((chord[0], chord[2], chord[1], chord[2])):
            add(music, make_note(pitch + 12, 2, 0.01, (1, 0.2)), number * 4 + index, 0.4, 0.3 + index % 2 * 0.4)
    return music


def make_lively():
    """The same chords, with a bass and quick notes."""
    music = [0.0] * (SECONDS * RATE * 2)
    for number, chord in enumerate(CHORDS):
        bass = make_note(chord[0] - 12, 0.45, 0.005, (1, 0.6, 0.4, 0.2))
        notes = [make_note(pitch + 12, 0.35, 0.003, (1, 0.5, 0.3, 0.2, 0.1)) for pitch in (*chord, chord[0] + 12)]
        for beat in range(8):
            add(music, bass, number * 4 + beat * 0.5, 0.8, 0.5)
        for step, index in enumerate((0, 1, 2, 3, 2, 1, 2, 1) * 2):
            add(music, notes[index], number * 4 + step * 0.25, 0.4, 0.25 + step % 2 * 0.5)
    return music


def save(name, music):
    """Writes a file whose loudest sample is 0.4, which leaves space for the other sounds."""
    peak = max(abs(sample) for sample in music)
    samples = struct.pack(f"<{len(music)}f", *(sample * 0.4 / peak for sample in music))
    source = ["-f", "f32le", "-ar", str(RATE), "-ac", "2", "-i", "-"]
    options = ["-c:a", "libvorbis", "-q:a", "5", "-bitexact", str(TARGET / f"{name}.ogg")]
    subprocess.run(["ffmpeg", "-loglevel", "error", "-y", *source, *options], input=samples, check=True)


TARGET.mkdir(exist_ok=True)
save("calm", make_calm())
save("lively", make_lively())
