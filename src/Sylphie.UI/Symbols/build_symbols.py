"""Draws the symbols of the commands, using nothing but the standard library.

Each symbol is white, over nothing, because the interface gives it the color of the text. It is a function that returns
the distance from a point to its edge, negative inside. The points go from -1 to 1, with Y to the bottom.
"""

import math
import struct
import zlib
from pathlib import Path

SIZE = 64
LINE = 0.17
TARGET = Path(__file__).resolve().parent


def disc(x, y, radius):
    """A full circle."""
    return lambda px, py: math.hypot(px - x, py - y) - radius


def segment(ax, ay, bx, by, width=LINE):
    """A line with round ends."""
    dx, dy = bx - ax, by - ay
    length = dx * dx + dy * dy

    def distance(px, py):
        along = max(0.0, min(1.0, ((px - ax) * dx + (py - ay) * dy) / length))
        return math.hypot(px - ax - along * dx, py - ay - along * dy) - width / 2

    return distance


def box(x, y, width, height, radius):
    """A rectangle with round corners, given by its center."""

    def distance(px, py):
        qx = abs(px - x) - width / 2 + radius
        qy = abs(py - y) - height / 2 + radius
        return math.hypot(max(qx, 0), max(qy, 0)) + min(max(qx, qy), 0) - radius

    return distance


def polygon(*corners):
    """A full shape with straight sides."""

    def distance(px, py):
        closest, inside = math.inf, False
        for (ax, ay), (bx, by) in zip(corners, corners[1:] + corners[:1]):
            closest = min(closest, segment(ax, ay, bx, by, 0)(px, py))
            if (ay > py) != (by > py) and px < (bx - ax) * (py - ay) / (by - ay) + ax:
                inside = not inside
        return -closest if inside else closest

    return distance


def outline(shape, width=LINE):
    """Only the line around a shape, inside its edge."""
    return lambda px, py: abs(shape(px, py) + width / 2) - width / 2


def union(*shapes):
    """Everything that is in one of the shapes."""
    return lambda px, py: min(shape(px, py) for shape in shapes)


def common(first, second):
    """Only what is in both shapes."""
    return lambda px, py: max(first(px, py), second(px, py))


def without(first, second):
    """What is in the first shape and not in the second."""
    return lambda px, py: max(first(px, py), -second(px, py))


def turned(shape, quarters):
    """The shape after some quarters of a turn to the right."""

    def distance(px, py):
        for _ in range(quarters % 4):
            px, py = py, -px
        return shape(px, py)

    return distance


def arrow():
    """An arrow to the top."""
    return union(segment(0, 0.62, 0, -0.58), segment(0, -0.6, -0.48, -0.12), segment(0, -0.6, 0.48, -0.12))


def pad(quarters):
    """A directional pad with one full side, which starts at the top and goes to the right."""
    cross = union(box(0, 0, 0.58, 1.72, 0.12), box(0, 0, 1.72, 0.58, 0.12))
    side = turned(box(0, -0.58, 0.58, 0.56, 0.12), quarters)
    return union(outline(cross, 0.13), side)


def face(quarters):
    """The four buttons of the right side, where the top one is full and the others are lines."""
    others = [turned(outline(disc(0, -0.58, 0.3), 0.11), quarters + turn) for turn in (1, 2, 3)]
    return union(turned(disc(0, -0.58, 0.34), quarters), *others)


def letter(is_left):
    """L or R, for the side of a stick."""
    if is_left:
        return union(segment(-0.15, -0.25, -0.15, 0.25, 0.14), segment(-0.15, 0.25, 0.17, 0.25, 0.14))
    bowl = common(outline(disc(0.02, -0.1, 0.22), 0.14), box(0.3, -0.1, 0.6, 0.6, 0))
    stem = segment(-0.15, -0.25, -0.15, 0.25, 0.14)
    return union(
        stem,
        bowl,
        segment(-0.15, -0.25, 0.02, -0.25, 0.14),
        segment(-0.15, 0.05, 0.02, 0.05, 0.14),
        segment(0.02, 0.05, 0.17, 0.25, 0.14),
    )


def stick(is_left, sides):
    """A stick seen from above, with a point at each side to which it goes."""
    point = polygon((0, -0.98), (0.24, -0.72), (-0.24, -0.72))
    return union(outline(disc(0, 0, 0.62), 0.12), letter(is_left), *(turned(point, side) for side in sides))


def mouse(part):
    """A mouse with one full part."""
    body = box(0, 0, 1.16, 1.72, 0.56)
    parts = {
        "Left": common(body, box(-0.32, -0.52, 0.64, 0.8, 0)),
        "Right": common(body, box(0.32, -0.52, 0.64, 0.8, 0)),
        "Middle": box(0, -0.4, 0.26, 0.52, 0.13),
    }
    lines = union(outline(body, 0.13), common(body, segment(-0.6, -0.12, 0.6, -0.12, 0.11)))
    if part == "Middle":
        return union(outline(body, 0.13), parts[part])
    return union(lines, common(body, segment(0, -0.9, 0, -0.12, 0.11)), parts[part])


def wheel():
    """A mouse whose wheel goes to both sides."""
    up = polygon((0, -0.62), (0.24, -0.34), (-0.24, -0.34))
    down = polygon((0, 0.46), (0.24, 0.18), (-0.24, 0.18))
    return union(outline(box(0, 0, 1.16, 1.72, 0.56), 0.13), up, down, box(0, -0.08, 0.2, 0.3, 0.1))


def triangle():
    """The lines of a triangle, with round corners."""
    corners = [(0, -0.66), (0.7, 0.52), (-0.7, 0.52)]
    return union(*(segment(*a, *b) for a, b in zip(corners, corners[1:] + corners[:1])))


SYMBOLS = {
    "ArrowUp": arrow(),
    "ArrowRight": turned(arrow(), 1),
    "ArrowDown": turned(arrow(), 2),
    "ArrowLeft": turned(arrow(), 3),
    "MouseLeft": mouse("Left"),
    "MouseRight": mouse("Right"),
    "MouseMiddle": mouse("Middle"),
    "MouseWheel": wheel(),
    "DpadUp": pad(0),
    "DpadRight": pad(1),
    "DpadDown": pad(2),
    "DpadLeft": pad(3),
    "LeftStick": stick(True, (0, 1, 2, 3)),
    "LeftStickX": stick(True, (1, 3)),
    "LeftStickY": stick(True, (0, 2)),
    "RightStick": stick(False, (0, 1, 2, 3)),
    "RightStickX": stick(False, (1, 3)),
    "RightStickY": stick(False, (0, 2)),
    "Cross": union(segment(-0.56, -0.56, 0.56, 0.56), segment(-0.56, 0.56, 0.56, -0.56)),
    "Circle": outline(disc(0, 0, 0.74)),
    "Square": outline(box(0, 0, 1.32, 1.32, 0.08)),
    "Triangle": triangle(),
    "FaceNorth": face(0),
    "FaceEast": face(1),
    "FaceSouth": face(2),
    "FaceWest": face(3),
}


def draw(shape):
    """Rows of a PNG where only the opacity changes. The edge takes one pixel."""
    rows = bytearray()
    for row in range(SIZE):
        rows.append(0)
        for column in range(SIZE):
            x, y = ((place + 0.5) / SIZE * 2 - 1 for place in (column, row))
            covered = min(1.0, max(0.0, 0.5 - shape(x, y) * SIZE / 2))
            rows += bytes([255, 255, 255, round(255 * covered)])
    return bytes(rows)


def save(path, rows):
    """Writes a PNG with transparency."""

    def chunk(kind, data):
        return struct.pack(">I", len(data)) + kind + data + struct.pack(">I", zlib.crc32(kind + data))

    header = struct.pack(">IIBBBBB", SIZE, SIZE, 8, 6, 0, 0, 0)
    path.write_bytes(
        b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", header) + chunk(b"IDAT", zlib.compress(rows, 9)) + chunk(b"IEND", b"")
    )


if __name__ == "__main__":
    for name, symbol in SYMBOLS.items():
        save(TARGET / f"{name}.png", draw(symbol))
