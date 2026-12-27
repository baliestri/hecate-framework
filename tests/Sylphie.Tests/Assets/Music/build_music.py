"""Makes the music of the tests with FFmpeg: tones that fit a whole number of times in a second, so that they repeat."""

import subprocess
from pathlib import Path

TARGET = Path(__file__).resolve().parent


def save(name, expression, rate=48000, codec="libvorbis"):
    """Writes a file of one second, which is always the same."""
    source = f"aevalsrc={expression}:s={rate}:d=1"
    options = ["-c:a", codec, "-q:a", "6", "-bitexact", str(TARGET / f"{name}.ogg")]
    subprocess.run(["ffmpeg", "-loglevel", "error", "-y", "-f", "lavfi", "-i", source, *options], check=True)


save("low", "0.5*sin(2*PI*400*t)|0.25*sin(2*PI*400*t)")
save("high", "0.5*sin(2*PI*1200*t)|0.5*sin(2*PI*1200*t)")
save("mono", "0.5*sin(2*PI*400*t)")
save("slow", "0.5*sin(2*PI*400*t)", rate=44100)
save("three", "|".join(["0.5*sin(2*PI*400*t)"] * 3) + ":c=3.0")
save("flac", "0", codec="flac")
