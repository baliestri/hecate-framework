"""Draws the pictures of the showcase, using nothing but the standard library."""

import math
import struct
import zlib
from pathlib import Path

SIZE = 128
SAMPLES = 4
TARGET = Path(__file__).resolve().parent / "shapes"


def polygon(count, radius, turn=0.0, inner=None):
    """Corners of a regular polygon, or of a star when there is an inner radius."""
    total = count * 2 if inner else count
    corners = []
    for index in range(total):
        angle = math.radians(turn - 90) + math.tau * index / total
        reach = inner if inner and index % 2 else radius
        corners.append((reach * math.cos(angle), reach * math.sin(angle)))
    return corners


def contains(corners, x, y):
    """Whether a point is inside the corners, by counting the edges at its right."""
    inside = False
    for (ax, ay), (bx, by) in zip(corners, corners[1:] + corners[:1]):
        if (ay > y) != (by > y) and x < (bx - ax) * (y - ay) / (by - ay) + ax:
            inside = not inside
    return inside


def draw(corners, color):
    """Rows of a PNG, with smooth edges and a color that gets darker toward the bottom."""
    rows = bytearray()
    for row in range(SIZE):
        shade = 1.1 - 0.3 * row / (SIZE - 1)
        pixel = bytes(min(255, round(part * shade)) for part in color)
        rows.append(0)
        for column in range(SIZE):
            covered = 0
            for sample in range(SAMPLES * SAMPLES):
                x = (column + (sample % SAMPLES + 0.5) / SAMPLES) / SIZE * 2 - 1
                y = (row + (sample // SAMPLES + 0.5) / SAMPLES) / SIZE * 2 - 1
                covered += contains(corners, x, y)
            rows += pixel + bytes([round(255 * covered / SAMPLES**2)])
    return bytes(rows)


def save(path, rows):
    """Writes a PNG with transparency."""

    def chunk(kind, data):
        return struct.pack(">I", len(data)) + kind + data + struct.pack(">I", zlib.crc32(kind + data))

    header = struct.pack(">IIBBBBB", SIZE, SIZE, 8, 6, 0, 0, 0)
    path.write_bytes(
        b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", header) + chunk(b"IDAT", zlib.compress(rows, 9)) + chunk(b"IEND", b"")
    )


def paint(x, y):
    """Color of a point of the landscape: a sun over two hills."""
    if y > 0.35 + 0.18 * math.sin(2.4 * x + 0.4):
        return (0x2F, 0x5D, 0x57)
    if y > 0.08 + 0.16 * math.sin(3.1 * x + 2.6):
        return (0x4F, 0x8A, 0x6B)
    if math.hypot(x - 0.25, y + 0.3) < 0.26:
        return (0xFF, 0xE3, 0xA1)
    amount = (y + 1) / 2
    return tuple(top + (bottom - top) * amount for top, bottom in zip((0x5B, 0x4B, 0x9A), (0xF2, 0x9A, 0x6B)))


def draw_landscape():
    """Rows of a PNG without anything transparent, for a picture that fills its frame."""
    rows = bytearray()
    for row in range(SIZE):
        rows.append(0)
        for column in range(SIZE):
            colors = [
                paint((column + (x + 0.5) / SAMPLES) / SIZE * 2 - 1, (row + (y + 0.5) / SAMPLES) / SIZE * 2 - 1)
                for x in range(SAMPLES)
                for y in range(SAMPLES)
            ]
            rows += bytes(round(sum(parts) / SAMPLES**2) for parts in zip(*colors)) + b"\xff"
    return bytes(rows)


SHAPES = {
    "Circle": (polygon(64, 0.85), (0x5F, 0xA8, 0xF0)),
    "Square": (polygon(4, 1.05, 45), (0x6F, 0xC9, 0x7B)),
    "Triangle": (polygon(3, 0.95), (0xF0, 0x7F, 0x6A)),
    "Diamond": (polygon(4, 0.92), (0xB5, 0x8A, 0xF0)),
    "Star": (polygon(5, 0.95, 0, 0.42), (0xF0, 0xC4, 0x60)),
    "Hexagon": (polygon(6, 0.9), (0x5F, 0xCF, 0xC8)),
}

if __name__ == "__main__":
    TARGET.mkdir(exist_ok=True)
    for name, (corners, color) in SHAPES.items():
        save(TARGET / f"{name}.png", draw(corners, color))
    save(TARGET / "Landscape.png", draw_landscape())
