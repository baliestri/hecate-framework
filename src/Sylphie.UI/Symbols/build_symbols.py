"""Draws the symbols of the commands, using nothing but the standard library.

A symbol is white, over nothing, because the interface gives it the color of the text. A frame goes around a name, and
its corners keep their shape while the middle stretches. Both are made of shapes: functions that return the distance
from a point to the edge, negative inside. The points go from -1 to 1 in the height, with Y to the bottom.

An eighth is one pixel of a symbol that is 16 pixels tall, the smallest one to read. Straight lines start and end at a
multiple of it, so that they stay sharp there and at 32 pixels.
"""

import math
import struct
import zlib
from pathlib import Path

SIZE = 128
LINE = 0.125
DIM = 0.75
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


def path(points, width=LINE, is_closed=False):
    """A line that goes through many points."""
    ends = points[1:] + points[:1] if is_closed else points[1:]
    return union(*(segment(*start, *end, width) for start, end in zip(points, ends)))


def box(x, y, width, height, radius):
    """A rectangle with round corners, given by its center."""

    def distance(px, py):
        qx = abs(px - x) - width / 2 + radius
        qy = abs(py - y) - height / 2 + radius
        return math.hypot(max(qx, 0), max(qy, 0)) + min(max(qx, qy), 0) - radius

    return distance


def polygon(corners, radius=0.0):
    """A full shape with straight sides, which grows by the radius to have round corners."""

    def distance(px, py):
        closest, inside = math.inf, False
        for (ax, ay), (bx, by) in zip(corners, corners[1:] + corners[:1]):
            closest = min(closest, segment(ax, ay, bx, by, 0)(px, py))
            if (ay > py) != (by > py) and px < (bx - ax) * (py - ay) / (by - ay) + ax:
                inside = not inside
        return (-closest if inside else closest) - radius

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


def moved(shape, x, y, scale=1.0):
    """The shape somewhere else, with another size."""
    return lambda px, py: shape((px - x) / scale, (py - y) / scale) * scale


def mirrored(shape):
    """The shape with its left at the right."""
    return lambda px, py: shape(-px, py)


def flipped(shape):
    """The shape with its top at the bottom."""
    return lambda px, py: shape(px, -py)


def arc(x, y, radius, start, end, steps=10):
    """Points of a part of a circle, with angles in degrees."""
    angles = (math.radians(start + (end - start) * step / steps) for step in range(steps + 1))
    return [(x + radius * math.cos(angle), y + radius * math.sin(angle)) for angle in angles]


# Symbols that go inside a key or a button. They have a thicker line, because they are smaller than it.

INNER = 0.19


def arrow():
    """An arrow to the top."""
    return union(
        segment(0, 0.66, 0, -0.62, INNER),
        path([(-0.5, -0.14), (0, -0.64), (0.5, -0.14)], INNER),
    )


INNER_SYMBOLS = {
    "ArrowUp": arrow(),
    "ArrowRight": turned(arrow(), 1),
    "ArrowDown": turned(arrow(), 2),
    "ArrowLeft": turned(arrow(), 3),
    "Cross": union(
        segment(-0.55, -0.55, 0.55, 0.55, INNER),
        segment(-0.55, 0.55, 0.55, -0.55, INNER),
    ),
    "Circle": outline(disc(0, 0, 0.72), INNER),
    "Square": outline(box(0, 0, 1.24, 1.24, 0.1), INNER),
    # Its middle is above the one of its box, so it looks centered a little higher.
    "Triangle": path([(0, -0.7), (0.68, 0.46), (-0.68, 0.46)], INNER, True),
}


# Symbols that are a whole button. What is not the answer is dimmer.


def pad(quarters):
    """A directional pad where only one side is full."""
    cross = union(box(0, 0, 0.75, 2, 0.14), box(0, 0, 2, 0.75, 0.14))
    side = turned(box(0, -0.6875, 0.75, 0.625, 0.14), quarters)
    gap = turned(box(0, -0.625, 1, 0.75, 0), quarters)
    return 1.0, [(without(outline(cross), gap), DIM), (side, 1)]


def face(quarters):
    """The four buttons of the right side, where only one is full."""
    others = [turned(outline(disc(0, -0.65, 0.33)), quarters + turn) for turn in (1, 2, 3)]
    return 1.0, [(union(*others), DIM), (turned(disc(0, -0.64, 0.36), quarters), 1)]


def letter(is_left, scale):
    """L or R, for the side of a stick."""
    width = 0.24
    if is_left:
        shape = path([(-0.24, -0.38), (-0.24, 0.38), (0.26, 0.38)], width)
    else:
        bowl = [(-0.26, -0.38), (0.02, -0.38), *arc(0.02, -0.15, 0.23, -90, 90), (-0.26, 0.08)]
        shape = union(
            segment(-0.26, -0.38, -0.26, 0.38, width),
            path(bowl, width),
            segment(0.04, 0.08, 0.28, 0.38, width),
        )
    return moved(shape, 0, 0, scale)


def chevron(size, slope=0.8):
    """The point of an arrow to the top."""
    return path([(-size, size * slope), (0, 0), (size, size * slope)], 0.16)


def stick(is_left):
    """A stick from above, which goes to any side."""
    return 1.0, [(union(outline(disc(0, 0, 1)), letter(is_left, 1)), 1)]


def stick_x(is_left):
    """A stick between the two sides of its horizontal axis."""
    right = turned(moved(chevron(0.36), 0, -1.54), 1)
    return 1.625, [(union(outline(disc(0, 0, 1)), letter(is_left, 1), right, mirrored(right)), 1)]


def stick_y(is_left):
    """A stick between the two sides of its vertical axis. It is smaller, because every symbol has the same height."""
    top = moved(chevron(0.36, 0.55), 0, -0.92)
    return 1.0, [(union(outline(disc(0, 0, 0.66)), letter(is_left, 0.76), top, flipped(top)), 1)]


def stick_click(is_left):
    """A stick that goes down: it is full."""
    return 1.0, [(without(disc(0, 0, 1), letter(is_left, 1)), 1)]


BODY = box(0, 0, 1.375, 2, 0.6)
BODY_WIDTH = 0.6875
WHEEL = box(0, -0.5, 0.375, 0.5, 0.1875)
BUTTONS = segment(-1, -0.0625, 1, -0.0625)


def mouse(part):
    """A mouse where only one button is full."""
    lines = union(outline(BODY), common(BODY, BUTTONS))
    if part == "Middle":
        return BODY_WIDTH, [(lines, DIM), (WHEEL, 1)]
    side = common(BODY, box(-0.5 if part == "Left" else 0.5, -0.5625, 1, 0.875, 0))
    lines = union(lines, common(BODY, segment(0, -1, 0, -0.0625)))
    return BODY_WIDTH, [(without(lines, side), DIM), (side, 1)]


def wheel():
    """A mouse beside the two directions of its wheel."""
    lines = moved(union(outline(BODY), common(BODY, BUTTONS)), -0.3125, 0)
    up = moved(chevron(0.21), 0.71, -0.52)
    return 1.0, [(lines, DIM), (moved(WHEEL, -0.3125, 0), 1), (union(up, flipped(up)), 1)]


def side_button(is_forward):
    """A mouse with its two side buttons, where the one closer to the front is the one that goes forward."""
    y, other_y = (-0.375, 0.25) if is_forward else (0.25, -0.375)
    full = box(-0.5625, y, 0.5, 0.5, 0.1)
    other = box(-0.625, other_y, 0.375, 0.5, 0.1)
    lines = moved(union(outline(BODY), common(BODY, BUTTONS), common(BODY, segment(0, -1, 0, -0.0625))), 0.125, 0)
    # The body leaves a space around the buttons.
    space = union(full, other)
    return 0.8125, [(without(lines, lambda px, py: space(px, py) - LINE / 2), DIM), (outline(other), DIM), (full, 1)]


SYMBOLS = {
    **{name: (1.0, [(shape, 1)]) for name, shape in INNER_SYMBOLS.items()},
    "MouseLeft": mouse("Left"),
    "MouseRight": mouse("Right"),
    "MouseMiddle": mouse("Middle"),
    "MouseWheel": wheel(),
    "MouseBack": side_button(False),
    "MouseForward": side_button(True),
    "DpadUp": pad(0),
    "DpadRight": pad(1),
    "DpadDown": pad(2),
    "DpadLeft": pad(3),
    "LeftStick": stick(True),
    "LeftStickX": stick_x(True),
    "LeftStickY": stick_y(True),
    "LeftStickClick": stick_click(True),
    "RightStick": stick(False),
    "RightStickX": stick_x(False),
    "RightStickY": stick_y(False),
    "RightStickClick": stick_click(False),
    "FaceNorth": face(0),
    "FaceEast": face(1),
    "FaceSouth": face(2),
    "FaceWest": face(3),
}

# Frames. The corners take half of the image each, so the height of the name sets the size of the whole frame.

TRIGGER = polygon(
    [*arc(-0.21, -0.21, 0.62, 180, 270), (0.83, -0.83), (0.83, -0.2), (0.55, 0.83), (-0.55, 0.83), (-0.83, -0.2)], 0.17
)
SHOULDER = polygon(
    [*arc(-0.33, -0.33, 0.5, 180, 270), *arc(0.33, -0.33, 0.5, 270, 360), (0.83, 0.83), (-0.83, 0.83)], 0.17
)

FRAMES = {
    "Key": box(0, 0, 2, 2, 0.38),
    "Round": disc(0, 0, 1),
    "Shoulder": SHOULDER,
    "LeftTrigger": mirrored(TRIGGER),
    "RightTrigger": TRIGGER,
    "Paddle": flipped(SHOULDER),
}


def draw(width, layers):
    """Rows of a PNG where only the opacity changes. The layers go from back to front, and an edge takes one pixel."""
    columns = round(SIZE * width / 2) * 2
    rows = bytearray()
    for row in range(SIZE):
        rows.append(0)
        for column in range(columns):
            x, y = (column + 0.5 - columns / 2) / SIZE * 2, (row + 0.5) / SIZE * 2 - 1
            alpha = 0.0
            for shape, opacity in layers:
                over = opacity * min(1.0, max(0.0, 0.5 - shape(x, y) * SIZE / 2))
                alpha = over + (1 - over) * alpha
            rows += bytes([255, 255, 255, round(255 * alpha)])
    return columns, bytes(rows)


def save(path, width, rows):
    """Writes a PNG with transparency."""

    def chunk(kind, data):
        return struct.pack(">I", len(data)) + kind + data + struct.pack(">I", zlib.crc32(kind + data))

    header = struct.pack(">IIBBBBB", width, SIZE, 8, 6, 0, 0, 0)
    path.write_bytes(
        b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", header) + chunk(b"IDAT", zlib.compress(rows, 9)) + chunk(b"IEND", b"")
    )


if __name__ == "__main__":
    for name, (width, layers) in SYMBOLS.items():
        save(TARGET / f"{name}.png", *draw(width, layers))
    for name, frame in FRAMES.items():
        save(TARGET / f"Frame{name}.png", *draw(1.0, [(outline(frame), 1)]))
