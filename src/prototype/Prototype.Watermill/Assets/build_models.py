"""Builds the models of the watermill with Blender 5.3, from the images that paint_images.py made.

    blender --background --python-exit-code 1 --python build_models.py -- <directory of this file>

Coordinates are in the space of the game, in meters: X right, Y up, Z toward the camera. Boards, tiles, and stones are
separate shapes, so that each one takes the light. What the lights do not calculate, such as the shade of a corner, is in
the colors of the vertices. They are half of what they mean, because a file has none above one, and the program doubles
them. What has a light of its own, which is the last value of a color here, has another material in the file."""

import math
import sys
from itertools import pairwise
from pathlib import Path

import bpy
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree

DIRECTORY = Path(sys.argv[sys.argv.index("--") + 1])
sys.path.insert(0, str(DIRECTORY))
sys.dont_write_bytecode = True

import land
from land import WATER, get_height, get_path, get_stream, hashed, smooth, step

X, Y, Z = np.eye(3)
TAU = math.tau

# The materials of what has a light of its own, by how much. All of it is in the image of the props.
GLOWS = {0.5: "glass", 1: "lantern"}

# Meters that each image covers. The one of the leaves has cells of one unit.
IMAGES = {
    "wood": (4, 4),
    "slate": (4, 4),
    "stone": (4, 4),
    "rock": (4, 4),
    "bark": (2, 2),
    "grass": (8, 8),
    "ground": land.GROUND[2:],
    "leaves": (4, 2),
    "props": (4, 4),
}
# Parts of props.png: left, top, width, and height, in meters.
PROPS = {
    "door": (0, 0, 1.1, 2.1),
    "glass": (1.2, 0, 0.6, 0.8),
    "shutter": (1.9, 0, 0.35, 0.9),
    "staves": (2.4, 0, 1.5, 1),
    "lid": (0, 2.2, 0.8, 0.8),
    "millstone": (0.9, 2.2, 1.5, 1.5),
    "cloth": (2.5, 2.2, 0.8, 0.8),
    "sign": (2.5, 1.2, 0.8, 0.6),
    "iron": (3.4, 1.2, 0.5, 0.5),
    "crate": (0, 3.1, 0.8, 0.8),
}
# The first cell of each kind of leaf in leaves.png.
NEEDLES, BLADES, FERN, FLOWERS = 3, 4, 6, 7

WOOD, OLD, DARK = (1.0, 0.9, 0.8), (0.68, 0.6, 0.54), (0.4, 0.34, 0.31)
OAK, PINE, BUSH = (0.5, 0.46, 0.2), (0.13, 0.19, 0.12), (0.24, 0.31, 0.13)

count = 0


def rnd(low=0.0, high=1.0):
    """Returns the next number that looks random. The order of the calls is always the same."""
    global count
    count += 1
    return low + (high - low) * float(hashed(count, 7, 500))


def vec(*values):
    return np.array(values, dtype=float)


def unit(vector):
    return vector / np.linalg.norm(vector)


def turn(axis, angle):
    """Returns a turn, for points in rows."""
    a, b = [index for index in range(3) if index != axis]
    result = np.eye(4)
    sine, cosine = math.sin(angle), math.cos(angle)
    if axis == 1:
        sine = -sine
    result[a, a] = result[b, b] = cosine
    result[a, b], result[b, a] = sine, -sine
    return result


def move(x, y, z):
    result = np.eye(4)
    result[3, :3] = x, y, z
    return result


class Part:
    """Polygons that show one image."""

    def __init__(self, image, is_shaded=True):
        self.image, self.is_shaded = image, is_shaded
        self.points, self.normals, self.places, self.colors, self.polygons = [], [], [], [], []
        self.place = np.eye(4)
        self.color, self.emission = (1, 1, 1), 0

    def face(self, points, places, normal=None, color=None):
        """Adds a polygon whose corners run counterclockwise. Places are in meters of the image, down from the top left."""
        points = np.asarray(points, dtype=float) @ self.place[:3, :3] + self.place[3, :3]
        if normal is None:
            normal = np.cross(points[1] - points[0], points[2] - points[0])
            length = np.linalg.norm(normal)
            if length < 1e-9:
                return
            normal = normal / length
        first, wide = len(self.points), IMAGES[self.image]
        self.points.extend(points)
        self.normals.extend(normal if np.ndim(normal) == 2 else [normal] * len(points))
        self.places.extend((x / wide[0], y / wide[1]) for x, y in places)
        self.colors.extend([(*(self.color if color is None else color), self.emission)] * len(points))
        self.polygons.append(range(first, first + len(points)))

    def slab(self, corner, right, up, size, area, color=None, slant=(0, 0, 0, 0), has_back=False):
        """Adds a box on a surface. The corner is its lower left one, and the last size goes out of the surface.

        The area is a part of the image, for its front. The slant moves each corner of the front out."""
        out = np.cross(right, up)
        (w, h, d), (left, top, wide, high) = size, area
        low = [corner, corner + right * w, corner + right * w + up * h, corner + up * h]
        front = [point + out * (d + more) for point, more in zip(low, slant)]
        edge = min(d, wide, high) + 0.01
        a, b, c, e = low
        f, g, k, m = front
        whole = [(left, top + high), (left + wide, top + high), (left + wide, top), (left, top)]
        self.face(front, whole, color=color)
        self.face(
            [a, b, g, f],
            [
                (left, top + high),
                (left + wide, top + high),
                (left + wide, top + high - edge),
                (left, top + high - edge),
            ],
            color=color,
        )
        self.face(
            [m, k, c, e], [(left, top + edge), (left + wide, top + edge), (left + wide, top), (left, top)], color=color
        )
        self.face(
            [g, b, c, k],
            [
                (left + wide - edge, top + high),
                (left + wide, top + high),
                (left + wide, top),
                (left + wide - edge, top),
            ],
            color=color,
        )
        self.face(
            [a, f, m, e], [(left, top + high), (left + edge, top + high), (left + edge, top), (left, top)], color=color
        )
        if has_back:
            self.face([b, a, e, c], whole, color=color)

    def box(self, least, most, color=None, area=None):
        """Adds a box along the axes, with the grain of the wood along its longest side."""
        least, most = vec(*least), vec(*most)
        size = most - least
        along = int(np.argmax(size))
        first, second = [(X, Y), (Y, -X), (Z, Y)][along]
        third = np.cross(first, second)
        sizes = [abs(size @ axis) for axis in (first, second, third)]
        self.bar((least + most) / 2 - first * sizes[0] / 2, first, second, sizes, color, area)

    def bar(self, start, along, up, sizes, color=None, area=None):
        """Adds a box around a line from its start, with a row of the wood on each side."""
        length, high, deep = sizes
        out = np.cross(along, up)
        for normal, across, wide, far in (
            (out, up, high, deep),
            (up, -out, deep, high),
            (-out, -up, high, deep),
            (-up, out, deep, high),
        ):
            corner = start + normal * far / 2 - across * wide / 2
            corners = [corner, corner + along * length, corner + along * length + across * wide, corner + across * wide]
            left, top, across_image, down = area or self.board(length, wide)
            self.face(
                corners,
                [(left, top + down), (left + across_image, top + down), (left + across_image, top), (left, top)],
                color=color,
            )
        for end, side in ((start, -1), (start + along * length, 1)):
            a, b = up * high / 2, out * deep / 2 * side
            left, top, *_ = area or self.board(0.2, 0.2)
            self.face(
                [end - a + b, end - a - b, end + a - b, end + a + b],
                [(left, top + 0.2), (left + 0.2, top + 0.2), (left + 0.2, top), (left, top)],
                color=np.array(self.color if color is None else color) * 0.7,
            )

    @staticmethod
    def board(length, wide):
        """Returns a part of one of the sixteen boards of the image, or of more when it is wide."""
        rows = max(1, round(wide / 0.25))
        return rnd(0, 4), math.floor(rnd(0, 17 - rows)) * 0.25, length, 0.25 * rows if wide > 0.12 else max(wide, 0.06)

    def beam(self, start, end, width, depth=None, color=None):
        start, end = vec(*start), vec(*end)
        along = unit(end - start)
        side = X if abs(along[1]) > 0.99 else unit(np.cross(Y, along))
        self.bar(start, along, np.cross(along, side), (np.linalg.norm(end - start), width, depth or width), color)

    def ring(self, center, rings, sides, area=None, around=1.0, cap=None, color=None):
        """Adds a round shape that stands. Rings are its radius at each height. The image goes around."""
        center = vec(*center)
        angles = [TAU * index / sides for index in range(sides + 1)]
        ways = [vec(math.sin(angle), 0, math.cos(angle)) for angle in angles]
        for (low, bottom), (high, top) in pairwise(rings):
            for index, (first, second) in enumerate(pairwise(ways)):
                corners = [
                    center + way * r + Y * h
                    for way, r, h in (
                        (first, low, bottom),
                        (second, low, bottom),
                        (second, high, top),
                        (first, high, top),
                    )
                ]
                if area:
                    left, highest, wide, tall = area
                    total = rings[-1][1] - rings[0][1]
                    a, b = (left + wide * (index + part) / sides * around for part in (0, 1))
                    c, d = (highest + tall * (1 - (h - rings[0][1]) / total) for h in (bottom, top))
                else:
                    a, b = (low * TAU * (index + part) / sides for part in (0, 1))
                    c, d = -bottom, -top
                normals = [
                    unit(way + Y * (low - high) / max(top - bottom, 0.01)) @ self.place[:3, :3]
                    for way in (first, second, second, first)
                ]
                self.face(corners, [(a, c), (b, c), (b, d), (a, d)], np.array(normals), color)
        if cap:
            radius, top = rings[-1]
            left, highest, wide, tall = cap
            self.face(
                [center + way * radius + Y * top for way in ways[:-1]],
                [(left + wide * (0.5 + way[0] / 2), highest + tall * (0.5 + way[2] / 2)) for way in ways[:-1]],
                color=color,
            )

    def card(self, center, right, up, normal, cell, color, is_double=True):
        """Adds a rectangle with leaves, which takes the light of a normal of its own."""
        corners = [center - right - up, center + right - up, center + right + up, center - right + up]
        x, y = cell % 4, cell // 4
        places = [(x, y + 1), (x + 1, y + 1), (x + 1, y), (x, y)]
        normal = unit(normal) @ self.place[:3, :3]
        self.face(corners, places, normal, color)
        if is_double:
            self.face(corners[::-1], places[::-1], normal, color)


def prop(name):
    return PROPS[name]


# ---------------------------------------------------------------- The mill


def siding(wood, corner, right, wide, high, holes=(), clip=None, tone=1.0):
    """Covers a wall with boards that lie one over the other. Holes are left, bottom, right, and top."""
    rows = round(high / 0.25)
    each = high / rows
    for row in range(rows):
        bottom, middle = row * each, (row + 0.5) * each
        start, end = clip(middle) if clip else (0, wide)
        parts = [(start, end)]
        for left, low, far, top in holes:
            if low < middle < top:
                parts = [
                    piece
                    for a, b in parts
                    for piece in ((a, min(b, left)), (max(a, far), b))
                    if piece[1] - piece[0] > 0.03
                ]
        for a, b in parts:
            while b - a > 0.03:
                length = rnd(1.1, 3.2)
                stop = b if b - a - length < 0.6 else a + length
                lift = rnd(0, 0.012)
                shade = tone * rnd(0.72, 1.12)
                color = np.array(WOOD) * shade * (1, rnd(0.95, 1.03), rnd(0.9, 1.06))
                wood.slab(
                    corner + right * (a + 0.004) + Y * bottom,
                    right,
                    Y,
                    (stop - a - 0.008, each + 0.02, 0.02 + lift),
                    wood.board(stop - a, 0.25),
                    color,
                    (0.035, 0.035, 0, 0),
                )
                a = stop


def masonry(stone, corner, right, wide, high, holes=(), tone=1.0, each=0.3):
    """Builds a wall of stones of different sizes, over a dark one."""
    stone.face(
        [corner, corner + right * wide, corner + right * wide + Y * high, corner + Y * high],
        [(0, high), (wide, high), (wide, 0), (0, 0)],
        color=(0.12, 0.11, 0.1),
    )
    bottom = 0.0
    while high - bottom > 0.05:
        tall = min(each * rnd(0.75, 1.25), high - bottom)
        if high - bottom - tall < 0.1:
            tall = high - bottom
        left = 0.0
        while wide - left > 0.02:
            length = each * rnd(1, 2.3)
            if wide - left - length < each * 0.7:
                length = wide - left
            middle = left + length / 2, bottom + tall / 2
            if not any(a < middle[0] < c and b < middle[1] < d for a, b, c, d in holes):
                area = math.floor(rnd(0, 8)) * 0.5, math.floor(rnd(0, 16)) * 0.25, 0.5, 0.25
                color = np.array((1, 0.97, 0.92)) * tone * rnd(0.72, 1.15)
                slant = [rnd(-0.025, 0.03) for _ in range(4)]
                stone.slab(
                    corner + right * (left + 0.012) + Y * (bottom + 0.012),
                    right,
                    Y,
                    (length - 0.024, tall - 0.024, 0.07),
                    area,
                    color,
                    slant,
                )
            left += length
        bottom += tall


def tiles(slate, corner, right, up, wide, long):
    """Covers a side of a roof with rows of tiles, whose lower edges stand out."""
    rows = round(long / 0.27)
    each, out = long / rows, np.cross(right, up)
    slate.face(
        [corner, corner + right * wide, corner + right * wide + up * long, corner + up * long],
        [(0, 1), (1, 1), (1, 0), (0, 0)],
        color=(0.1, 0.1, 0.1),
    )
    # The other side, which is seen from under the edge.
    low = corner - out * 0.05
    slate.face(
        [low + right * wide, low, low + up * long, low + right * wide + up * long],
        [(0, 1), (1, 1), (1, 0), (0, 0)],
        color=(0.35, 0.28, 0.22),
    )
    for row in range(rows):
        left = -rnd(0, 0.3)
        # Old wood under the tiles, which is not straight any more.
        sag = 0.02 * math.sin(row * 1.7)
        while left < wide:
            length = rnd(0.27, 0.38)
            a, b = max(left, 0), min(left + length, wide)
            if b - a > 0.05:
                area = math.floor(rnd(0, 12)) / 3, math.floor(rnd(0, 12)) / 3, 1 / 3, 1 / 3
                drop = rnd(-0.03, 0.02)
                slant = np.array((0.055, 0.055, 0.005, 0.005)) + rnd(-0.012, 0.012)
                slate.slab(
                    corner + right * (a + 0.006) + up * (row * each + drop) + out * sag,
                    right,
                    up,
                    (b - a - 0.012, each * 1.35, 0.022),
                    area,
                    np.ones(3) * rnd(0.75, 1.2),
                    slant,
                )
            left += length


def window(parts, x, y, z, has_shutters=True):
    wood, props = parts["Wood"], parts["Props"]
    left, top, wide, high = prop("glass")
    corner = vec(x - 0.3, y - 0.4, z)
    # The sky in the glass is a light of its own, because nothing here reflects.
    props.emission = 0.5
    props.face(
        [corner, corner + X * 0.6, corner + X * 0.6 + Y * 0.8, corner + Y * 0.8],
        [(left, top + high), (left + wide, top + high), (left + wide, top), (left, top)],
        color=(0.9, 0.9, 0.9),
    )
    props.emission = 0
    pale = (1.5, 1.2, 0.85)
    wood.box((x - 0.46, y - 0.52, z - 0.03), (x + 0.46, y - 0.4, z + 0.16), pale)
    wood.box((x - 0.44, y + 0.4, z - 0.03), (x + 0.44, y + 0.52, z + 0.13), pale)
    for side in (-1, 1):
        wood.box((x + side * 0.36 - 0.06, y - 0.4, z - 0.03), (x + side * 0.36 + 0.06, y + 0.4, z + 0.1), pale)
        if has_shutters:
            start = vec(x + (0.44 if side > 0 else -0.79), y - 0.45, z)
            props.slab(
                start,
                X,
                Y,
                (0.35, 0.9, 0.05),
                prop("shutter"),
                slant=(0.03, 0, 0, 0.03) if side > 0 else (0, 0.03, 0.03, 0),
            )


def mill(parts):
    wood, stone, slate, props = (parts[name] for name in ("Wood", "Stone", "Slate", "Props"))
    front = {"low": [(-4.45, 2), (-0.35, 2), (1.55, 2)], "high": [(0.55, 4.35), (1.85, 4.35)]}

    def holes(places, left, bottom):
        return [(x - 0.4 - left, y - 0.45 - bottom, x + 0.4 - left, y + 0.45 - bottom) for x, y in places]

    # What stops the light, inside of the walls.
    for least, most in (
        ((-4.95, -1, -4.95), (2.55, 5.2, -0.06)),
        ((-5.1, 3.35, -4.95), (2.6, 5.2, 0.38)),
        ((2.5, -2, -4.3), (6.2, 3.6, -0.06)),
    ):
        wood.box(least, most, (0.1, 0.09, 0.08))
    door = (-3.25, -9, -1.95, 2.7)
    masonry(stone, vec(-5.1, -0.6, 0.03), X, 7.7, 1.55, [(door[0] + 5.1, -9, door[2] + 5.1, 9)])
    siding(wood, vec(-5, 0.95, 0), X, 7.5, 2.35, [*holes(front["low"], -5, 0.95), (door[0] + 5, -9, door[2] + 5, 1.75)])
    siding(wood, vec(-5.2, 3.35, 0.45), X, 7.9, 1.9, holes(front["high"], -5.2, 3.35), tone=0.92)
    # The side over the stone part, up to the top of the roof.
    siding(
        wood,
        vec(2.7, 3.35, 0.45),
        -Z,
        5.5,
        4.75,
        clip=lambda y: (max(0, (y - 1.8) * 0.95), 5.5 - max(0, (y - 1.8) * 0.95)),
        tone=0.85,
    )
    for x in (-5, -3.9, -1.2, 0.6, 2.42):
        wood.box((x - 0.12, 0.95, 0), (x + 0.12, 3.35, 0.13), DARK)
    for x in (-5.12, -0.75, 1.2, 2.62):
        wood.box((x - 0.12, 3.4, 0.45), (x + 0.12, 5.3, 0.58), DARK)
    for x in np.arange(-4.95, 2.8, 0.62):
        wood.box((x - 0.09, 3.08, 0), (x + 0.09, 3.28, 0.62), OLD)
    wood.box((-5.35, 3.26, 0.4), (2.85, 3.46, 0.62), DARK)
    for start, end in (((-4.9, 3.6), (-4.2, 5.2)), ((-0.65, 3.6), (0, 5.2))):
        wood.beam((*start, 0.52), (*end, 0.52), 0.16, 0.1, DARK)
    # Braces under the upper floor.
    for x in (-5, -1.2, 2.42):
        wood.beam((x, 2.65, 0.1), (x, 3.15, 0.55), 0.13, color=OLD)
    roof(wood, slate, -5.8, 3.3, -5.8, 1.15, 5.1, 8.3)
    gable(parts)
    entrance(parts)
    for x, y in front["low"]:
        window(parts, x, y, 0.06, has_shutters=x < 1)
    for x, y in front["high"]:
        window(parts, x, y, 0.52)
    # The stone part, next to the wheel.
    masonry(stone, vec(2.62, -2, 0), X, 3.7, 5.55, tone=0.92, each=0.36)
    masonry(stone, vec(6.32, -2, 0.05), -Z, 4.4, 5.55, tone=0.85, each=0.36)
    slope = unit(vec(0, 1.85, -5.2))
    tiles(slate, vec(2.75, 3.5, 0.55), X, slope, 4.05, 5.5)
    wood.box((2.65, 3.3, 0.38), (6.85, 3.52, 0.56), DARK)
    wood.beam((6.82, 3.45, 0.6), (6.82, 5.35, -4.7), 0.2, 0.12, DARK)
    # The chimney, with a wider top.
    for corner, right, wide in ((vec(1.2, 6.6, -2.1), X, 0.9), (vec(2.1, 6.6, -2.1), -Z, 0.9)):
        masonry(stone, corner, right, wide, 2.6, tone=0.8, each=0.25)
    stone.slab(vec(1.05, 9.2, -3.2), X, Y, (1.25, 0.2, 1.3), (0, 0, 0.5, 0.25), (0.8, 0.77, 0.73))
    # The axle goes into the wall through a frame.
    wood.box((4.15, 1.35, 0), (4.95, 2.15, 0.16), DARK)
    # A beam with a rope and a sack, to lift the flour to the attic.
    wood.box((-2.68, 6.3, 0.9), (-2.52, 6.46, 2.1), OLD)
    wood.box((-2.62, 5.9, 1.93), (-2.58, 6.32, 1.97), (1.6, 1.3, 0.8))
    sack(props, vec(-2.6, 5.62, 1.95), 0.56)
    # The sign, over the path.
    wood.box((-1.62, 3.02, 0.1), (-1.54, 3.1, 1.15), DARK)
    props.slab(vec(-1.6, 2.35, 1.1), -Z, Y, (0.8, 0.6, 0.05), prop("sign"), has_back=True)
    props.slab(vec(-1.42, 2.35, 0.3), Z, Y, (0.01, 0.01, 0.01), prop("sign"))


def roof(wood, slate, left, right, back, front, low, high):
    middle, wide = (back + front) / 2, right - left
    run, rise = front - middle, high - low
    long = math.hypot(run, rise)
    tiles(slate, vec(left, low, front), X, vec(0, rise, -run) / long, wide, long)
    tiles(slate, vec(right, low, back), -X, vec(0, rise, run) / long, wide, long)
    # What is under them, so that the sun does not cross.
    wood.face(
        [(left, low, back), (right, low, back), (right, low, front), (left, low, front)],
        [(0, 0), (4, 0), (4, 4), (0, 4)],
        color=(0.3, 0.25, 0.2),
    )
    for x in (left - 0.02, right + 0.02):
        wood.beam((x, low - 0.03, front + 0.03), (x, high + 0.06, middle), 0.26, 0.14, DARK)
        wood.beam((x, low - 0.03, back - 0.03), (x, high + 0.06, middle), 0.26, 0.14, DARK)
    wood.box((left, low - 0.16, front - 0.1), (right, low + 0.02, front + 0.03), DARK)
    # Tiles over the edge at the top.
    place = left
    while place < right:
        length = rnd(0.4, 0.5)
        slate.beam(
            (place, high + 0.06, middle),
            (min(place + length, right) - 0.02, high + 0.06 + rnd(0, 0.02), middle),
            0.16,
            0.34,
            np.ones(3) * rnd(0.8, 1.2),
        )
        place += length


def gable(parts):
    """The small roof over the door, whose top goes from the front to the back."""
    wood, slate = parts["Wood"], parts["Slate"]
    x, left, right, low, top, z = -2.6, -4.1, -1.1, 4.72, 7.05, 0.95
    pitch = (top - low - 0.2) / 2
    wood.box((left + 0.05, 3.5, 0.3), (right - 0.05, 5.1, z - 0.05), (0.1, 0.09, 0.08))

    def clip(y):
        half = min(1.5, (top - 0.25 - 3.5 - y) / pitch)
        return 1.5 - half, 1.5 + half

    siding(wood, vec(left, 3.5, z), X, 3, 3.25, [(1.1, 0.6, 1.9, 1.5)], clip, 1.05)
    siding(wood, vec(right, 3.5, z), -Z, 0.6, 1.7, tone=0.8)
    window(parts, x, 4.55, z + 0.05)
    long, way = math.hypot(2, top - low), unit(vec(2, top - low, 0))
    tiles(slate, vec(x - 2, low, -2.6), Z, way, 3.95, long)
    tiles(slate, vec(x + 2, low, 1.35), -Z, way * (-1, 1, 1), 3.95, long)
    for side in (-1, 1):
        wood.beam((x + side * 2.03, low - 0.06, 1.34), (x, top + 0.02, 1.34), 0.26, 0.14, DARK)
        wood.beam((x + side * 1.5, 3.45, z + 0.06), (x + side * 1.5, 5.1, z + 0.06), 0.2, 0.12, DARK)
        wood.beam((x + side * 1.5, 3.2, z - 0.4), (x + side * 1.5, 3.5, z), 0.14, color=OLD)
    wood.box((left - 0.1, 3.36, 0.4), (right + 0.1, 3.54, z + 0.14), DARK)
    wood.box((x - 1.2, 5.5, z), (x + 1.2, 5.64, z + 0.12), DARK)
    wood.beam((x, 5.6, z + 0.06), (x, 6.8, z + 0.06), 0.14, 0.1, DARK)
    slate.beam((x, top + 0.04, 1.4), (x, top + 0.04, -2.5), 0.14, 0.3)


def entrance(parts):
    wood, stone, _slate, props = (parts[name] for name in ("Wood", "Stone", "Slate", "Props"))
    left, x = -3.15, -2.6
    props.slab(vec(left, 0.48, -0.05), X, Y, (1.1, 2.1, 0.06), prop("door"))
    pale = (1.35, 1.1, 0.8)
    wood.box((left - 0.2, 0.4, -0.05), (left, 2.72, 0.2), pale)
    wood.box((left + 1.1, 0.4, -0.05), (left + 1.3, 2.72, 0.2), pale)
    wood.box((left - 0.35, 2.6, -0.05), (left + 1.45, 2.82, 0.28), pale)
    for wide, top, out in ((2.9, 0.16, 1.5), (2.2, 0.46, 0.85)):
        steps = 4
        for index in range(steps):
            area = math.floor(rnd(0, 8)) * 0.5, math.floor(rnd(0, 16)) * 0.25, 0.5, 0.25
            start = vec(x - wide / 2 + wide * index / steps, top - 0.5, 0)
            stone.slab(
                start, X, Y, (wide / steps - 0.02, 0.5, out + rnd(-0.03, 0.03)), area, np.ones(3) * rnd(0.85, 1.1)
            )
    # A lantern, whose light the program adds.
    wood.box((-1.5, 2.3, 0), (-1.44, 2.36, 0.4), DARK)
    for y, half in ((1.98, 0.09), (2.24, 0.11)):
        props.box((-1.47 - half, y, 0.36 - half), (-1.47 + half, y + 0.04, 0.36 + half), area=(3.4, 1.2, 0.2, 0.1))
    props.emission = 1
    props.box((-1.53, 2.02, 0.3), (-1.41, 2.24, 0.42), (2, 1.3, 0.6), area=(2.7, 2.3, 0.05, 0.05))
    props.emission = 0
    # Flour that waits next to the door.
    for place, size in (((-1.35, 0.98, 0.9), 0.75), ((-0.72, 0.95, 0.75), 0.7), ((-1.05, 1.46, 0.75), 0.62)):
        sack(props, vec(*place) - Y * 0.42, size)


def sack(props, center, size):
    """A sack that is full, tied at the top."""
    rings = [(0.3, 0), (0.44, 0.12), (0.42, 0.5), (0.3, 0.78), (0.1, 0.9), (0.18, 1.02)]
    props.ring(
        center - Y * size * 0.5,
        [(r * size, h * size) for r, h in rings],
        9,
        prop("cloth"),
        color=np.ones(3) * rnd(0.9, 1.1),
    )


def wheel(wood):
    """The wheel, around its own center."""
    radius, count_of = 2.15, 16
    ways = [vec(math.cos(TAU * index / count_of), math.sin(TAU * index / count_of), 0) for index in range(count_of + 1)]
    for index, (first, second) in enumerate(pairwise(ways)):
        tone = rnd(0.8, 1.2)
        for depth in (-0.5, 0.5):
            for r, wide in ((radius, 0.3), (radius - 0.62, 0.14)):
                wood.beam(first * r + Z * depth, second * r + Z * depth, wide, 0.09, np.array(OLD) * tone)
            if index % 2 == 0:
                wood.beam(Z * depth, first * radius + Z * depth, 0.17, 0.11, np.array(WOOD) * 0.75)
        # Wet boards that hold the water.
        out, along = first * (radius + 0.1), unit(second - first)
        wood.bar(out - Z * 0.5, Z, first, (1, 0.5, 0.06), np.array(DARK) * tone)
        wood.bar(first * (radius - 0.3) + along * 0.2 - Z * 0.5, Z, along, (1, 0.45, 0.05), np.array(DARK) * tone)
    wood.beam((0, 0, -1.2), (0, 0, 0.85), 0.36, color=DARK)
    for depth in (-0.5, 0.5):
        wood.bar(vec(0, 0, depth - 0.1), Z, Y, (0.2, 0.62, 0.62), OLD)


def flume(wood):
    start, end = vec(17, 5.3, 0.4), vec(4.9, 4.35, 0.85)
    for side in (-0.45, 0.45):
        for part in range(4):
            a, b = (start + (end - start) * (part + more) / 4 + (0, 0.2, side) for more in (0, 1))
            wood.beam(a, b, 0.5, 0.09, np.array(WOOD) * rnd(0.7, 1))
    wood.beam(start, end, 0.1, 0.9, OLD)
    for progress in np.arange(0.03, 1, 0.085):
        top = end + (start - end) * progress
        wood.box(top + (-0.05, 0.38, -0.55), top + (0.05, 0.48, 0.55), OLD)
        wood.box(top + (-0.05, -0.14, -0.55), top + (0.05, -0.04, 0.55), DARK)
    for progress in (0.24, 0.5, 0.76):
        x, y, z = end + (start - end) * progress
        for side in (-1, 1):
            wood.beam((x, y, z + side * 0.5), (x, -1.6, z + side * 1.05), 0.24, color=OLD)
            wood.beam((x, 2.9, z + side * 0.75), (x, 0.7, z - side * 0.95), 0.14, color=OLD)
        for height, half in ((2.9, 0.95), (0.8, 1.15)):
            wood.beam((x, height, z - half), (x, height, z + half), 0.18, color=OLD)


# ---------------------------------------------------------------- Around the mill


def bridge(wood):
    left, right = 3.6, 10.2

    def lift(x):
        part = (x - left) / (right - left) * 2 - 1
        return 0.14 + 0.36 * (1 - part * part)

    boards = 26
    for index in range(boards):
        x = left + (right - left) * (index + 0.5) / boards
        uneven = rnd(0, 0.18)
        slope = unit(vec(1, (lift(x + 0.1) - lift(x - 0.1)) / 0.2, 0))
        start = vec(x, lift(x) + rnd(-0.015, 0.015), 3.05 + uneven)
        wood.bar(start, -Z, np.cross(Z, slope), (2.65 + uneven, 0.09, 0.235), np.array(WOOD) * rnd(0.6, 1.05))
    for z in (0.75, 2.75):
        for a, b in pairwise(np.linspace(left, right, 7)):
            wood.beam((a, lift(a) - 0.17, z), (b, lift(b) - 0.17, z), 0.24, 0.16, DARK)
    for z in (0.55, 2.95):
        posts = [vec(x, lift(x), z) for x in (left + 0.15, 5.8, 8, right - 0.15)]
        for post in posts:
            wood.beam((post[0], -1.7, z), (post[0], post[1] + 1.02, z), 0.2, color=np.array(OLD) * 1.1)
            wood.box(post + (-0.14, 1, -0.14), post + (0.14, 1.07, 0.14), OLD)
        for a, b in pairwise(posts):
            wood.beam(a + (0, 0.9, 0), b + (0, 0.9, 0), 0.12, 0.1, WOOD)
            wood.beam(a + (0, 0.48, 0), b + (0, 0.48, 0), 0.1, 0.07, OLD)
    # Braces of the legs, over the water.
    for x in (5.8, 8):
        wood.beam((x, -0.9, 0.55), (x, 0.15, 2.95), 0.12, color=DARK)


def stand(x, z):
    return vec(x, float(get_height(x, z)), z)


def things(parts):
    wood, props, bark = parts["Wood"], parts["Props"], parts["Bark"]
    rings = [(0.36, 0), (0.44, 0.3), (0.45, 0.5), (0.44, 0.7), (0.36, 1)]
    for x, z in ((-7.5, -2.9), (-6.7, -2.35), (-5.95, -3.1)):
        props.ring(
            stand(x, z) - Y * 0.05, rings, 14, prop("staves"), cap=prop("lid"), color=np.ones(3) * rnd(0.85, 1.05)
        )
    # One that lies on its side, on two pieces of wood.
    props.place = turn(0, math.pi / 2) @ turn(1, 0.5) @ move(*(stand(11.1, -0.6) + (0, 0.48, 0)))
    props.ring(vec(0, -0.5, 0), rings, 14, prop("staves"), cap=prop("lid"))
    props.place = np.eye(4)
    for x, z, size, angle, lift in (
        (-8.6, -1.9, 0.8, 0.3, 0),
        (-8.45, -1.95, 0.62, -0.2, 0.8),
        (12.3, -0.3, 0.8, -0.35, 0),
    ):
        props.place = turn(1, angle) @ move(*(stand(x, z) + (0, lift - 0.04, 0)))
        for way, right in ((Z, X), (X, -Z), (-X, Z)):
            props.slab(way * (size / 2 - 0.05) - right * size / 2, right, Y, (size, size, 0.05), prop("crate"))
        props.face(
            [vec(x1, size, z1) * (size / 2, 1, size / 2) for x1, z1 in ((-1, 1), (1, 1), (1, -1), (-1, -1))],
            [(0.8, 3.9), (0, 3.9), (0, 3.1), (0.8, 3.1)],
        )
    props.place = np.eye(4)
    fence(wood)
    # A stone of the mill, next to the wall.
    props.place = turn(0, 1.32) @ move(0.55, 0.72, -3.7)
    left, top, wide, high = prop("millstone")
    props.ring(
        (0, -0.12, 0),
        [(0.74, 0), (0.76, 0.05), (0.74, 0.24)],
        22,
        (left + 0.1, top + 0.05, 1.3, 0.24),
        cap=(left, top, wide, high),
    )
    props.place = np.eye(4)
    ground = stand(12, 4.4)[1]
    for x, y in ((11.6, 0.2), (12.05, 0.2), (12.5, 0.2), (11.83, 0.58), (12.28, 0.58)):
        bark.place = turn(0, -math.pi / 2) @ move(x, ground + y, 5.2 + rnd(-0.1, 0.1))
        bark.ring((0, 0, 0), [(0.2, 0), (0.215, 1.6)], 9, color=(1, 1, 1))
        bark.place = np.eye(4)
        wood.face(
            [
                vec(x, ground + y, 5.34) + vec(math.sin(a), math.cos(a), 0) * 0.2
                for a in np.linspace(0, -TAU, 9, endpoint=False)
            ],
            [(0.1 * math.sin(a), 0.1 * math.cos(a) + 0.12) for a in np.linspace(0, -TAU, 9, endpoint=False)],
            color=(1.4, 1.15, 0.85),
        )
    # A boat place: three posts in the water.
    for x, z, top in ((4.35, 3.9, 0.35), (4.6, 4.7, 0.1), (9.4, 4.2, 0.2)):
        bark.ring((x, -1.6, z), [(0.13, 0), (0.12, top + 1.6)], 8, cap=(0, 0, 0.3, 0.3), color=(0.8, 0.8, 0.8))


def fence(wood):
    """The fence closes the foreground at the left."""
    places = [(-13.6, 6.6), (-11.2, 7.1), (-8.8, 7.5), (-6.4, 7.7), (-4, 7.6), (-1.7, 7.2)]
    feet = [stand(*place) for place in places]
    for index, foot in enumerate(feet):
        wood.beam(foot - Y * 0.3, foot + (rnd(-0.05, 0.05), 1.08, 0), 0.2, color=np.array(WOOD) * rnd(0.8, 1))
        if index:
            for height in (0.32, 0.6, 0.88):
                a, b = feet[index - 1] + Y * (height + rnd(-0.03, 0.03)), foot + Y * (height + rnd(-0.03, 0.03))
                wood.beam(a + Z * 0.1, b + Z * 0.1, 0.17, 0.05, np.array(WOOD) * rnd(0.7, 1.1))


def rock(part, size, seed):
    """A stone with flat faces, as one that broke, around its own center."""
    planes = [unit(vec(*(float(hashed(index, axis, seed)) * 2 - 1 for axis in range(3)))) for index in range(15)]
    planes += [Y * 1.0, unit(vec(0.1, 1, 0.2))]
    limits = [0.72 + 0.3 * float(hashed(index, 5, seed)) for index in range(len(planes))]
    mesh = bpy.data.meshes.new("temporary")
    import bmesh

    shape = bmesh.new()
    bmesh.ops.create_cube(shape, size=2.4)
    for plane, limit in zip(planes, limits):
        everything = [*shape.verts, *shape.edges, *shape.faces]
        bmesh.ops.bisect_plane(shape, geom=everything, plane_co=plane * limit, plane_no=plane, clear_outer=True)
        edges = [edge for edge in shape.edges if edge.is_boundary]
        if edges:
            bmesh.ops.contextual_create(shape, geom=edges)
    bmesh.ops.recalc_face_normals(shape, faces=shape.faces)
    size = np.asarray(size)
    shift = vec(float(hashed(seed, 8)), float(hashed(seed, 9)), 0) * 4
    for face in shape.faces:
        points = [vec(*vertex.co) * size for vertex in face.verts]
        normal = unit(np.cross(points[1] - points[0], points[2] - points[0]))
        if normal[1] > 0.75:
            places = [(point[0] + shift[0], point[2] + shift[1]) for point in points]
        else:
            right = unit(np.cross(Y, normal)) if abs(normal[1]) < 0.99 else X
            up = np.cross(normal, right)
            places = [(point @ right + shift[0], -(point @ up) + shift[1]) for point in points]
        # Moss on what looks up, and a dark foot.
        green = float(step(0.55, 0.95, normal[1]))
        color = np.array((1.05, 1.02, 0.95)) * (1 - green) + np.array((0.72, 0.86, 0.42)) * green
        part.face(points, places, color=color)
    shape.free()
    bpy.data.meshes.remove(mesh)


def terrain(parts):
    """The ground: a fine part with an image of its own, and a coarse one around it."""
    left, back, wide, deep = land.GROUND

    def sheet(name, xs, zs, keep, scale, drop=0.0):
        part = parts[name]
        x, z = np.meshgrid(xs, zs)
        y = get_height(x, z) - drop
        normal = land.get_normal(x, z)
        columns = len(xs)
        middle_x, middle_z = (xs[1:] + xs[:-1]) / 2, (zs[1:] + zs[:-1]) / 2
        slopes = land.get_normal(*np.meshgrid(middle_x, middle_z))[..., 1]
        known = {}

        def add(row, column, target, is_steep):
            key = row, column, is_steep
            if key not in known:
                known[key] = len(target.points)
                point = vec(x[row, column], y[row, column], z[row, column])
                target.points.append(point)
                target.normals.append(normal[row, column])
                if is_steep:
                    place = (point[0] + point[2] * 0.7) / 4, -point[1] * 1.2 / 4
                else:
                    place = scale(point)
                target.places.append(place)
                wet = 0.35 if point[1] < WATER + 0.12 else 1
                target.colors.append((wet, wet, wet, 0))
            return known[key]

        for row in range(len(zs) - 1):
            for column in range(columns - 1):
                corners = [(row + 1, column), (row + 1, column + 1), (row, column + 1), (row, column)]
                if not keep(middle_x[column], middle_z[row]) or all(y[corner] < WATER - 0.3 for corner in corners):
                    continue
                is_steep = bool(slopes[row, column] < 0.74)
                target = parts["Rock"] if is_steep else part
                target.polygons.append([add(*corner, target, is_steep) for corner in corners])

    # Two sheets never share a point, so each one has a list of its own.
    sheet(
        "Ground",
        np.arange(left, left + wide + 0.01, 0.25),
        np.arange(back, back + deep + 0.01, 0.25),
        lambda x, z: True,
        lambda point: ((point[0] - left) / wide, (point[2] - back) / deep),
    )
    sheet(
        "Grass",
        np.arange(-36, 36.1, 1),
        np.arange(-52, 18.1, 1),
        lambda x, z: not (left + 1 < x < left + wide - 1 and back + 1 < z < back + deep - 1),
        lambda point: (point[0] / 8, point[2] / 8),
        0.06,
    )


# ---------------------------------------------------------------- Plants


def leaf(part, center, normal, size, cell, color):
    """Adds a cluster that mostly faces the front, because the camera never goes behind."""
    facing = unit(vec(0, 0.35, 1) + normal * 0.7)
    angle = rnd(-0.9, 0.9)
    right = unit(np.cross(vec(math.sin(angle), math.cos(angle), 0), facing))
    part.card(center, right * size, np.cross(facing, right) * size, normal, cell, color)


def limb(bark, points, sides=9):
    """Adds a branch through points, which are a place and a radius."""
    rings = []
    for index, (place, radius) in enumerate(points):
        before, after = points[max(index - 1, 0)][0], points[min(index + 1, len(points) - 1)][0]
        along = unit(after - before)
        right = unit(np.cross(along, Z if abs(along[2]) < 0.9 else X))
        forward = np.cross(right, along)
        rings.append(
            [
                (
                    place + (right * math.cos(a) + forward * math.sin(a)) * radius,
                    right * math.cos(a) + forward * math.sin(a),
                )
                for a in (TAU * side / sides for side in range(sides + 1))
            ]
        )
    down = 0.0
    for index, (low, high) in enumerate(pairwise(rings)):
        length = np.linalg.norm(points[index + 1][0] - points[index][0])
        for side in range(sides):
            corners = [low[side + 1], low[side], high[side], high[side + 1]]
            u, v = (side + 1) * 2 / sides, side * 2 / sides
            bark.face(
                [corner[0] for corner in corners],
                [(u, -down), (v, -down), (v, -down - length), (u, -down - length)],
                np.array([corner[1] for corner in corners]),
            )
        down += length


def oak(bark, leaves, height, radius, color, seed, blobs=17, each=38):
    """A tree around the point where it stands. The tone of a leaf says how deep in the crown it is."""
    lean = vec(rnd(-0.5, 0.5), 0, rnd(-0.2, 0.3))
    crown = vec(0, height - radius * 0.95, 0) + lean
    limb(
        bark,
        [
            (vec(0, -0.3, 0), 0.62),
            (vec(0.03, 0.25, 0), 0.42),
            (vec(0.08, 0.9, 0), 0.33),
            (lean * 0.4 + Y * height * 0.35, 0.27),
            (crown - Y * radius * 0.5, 0.2),
            (crown, 0.1),
        ],
    )
    for index in range(6):
        angle = index * TAU / 6 + rnd(-0.3, 0.3)
        way = vec(math.cos(angle), 0, math.sin(angle))
        limb(bark, [(Y * 0.55, 0.2), (way * 0.55 + Y * 0.12, 0.15), (way * rnd(0.9, 1.25) - Y * 0.15, 0.06)], 6)
    for blob in range(blobs):
        angle, level = blob * 2.4 + seed, (blob + 0.5) / blobs * 1.75 - 0.75
        reach = math.sqrt(max(1 - level * level * 0.9, 0.05)) * radius * 0.7
        center = crown + vec(math.cos(angle) * reach, level * radius * 0.85, math.sin(angle) * reach)
        if blob % 2 == 0:
            start = crown - Y * radius * (0.75 - 0.3 * level)
            limb(bark, [(start, 0.11), ((start + center) / 2 + Y * 0.15, 0.08), (center, 0.03)], 5)
        size = radius * rnd(0.32, 0.46)
        for _ in range(each):
            height_of, around = rnd(-1, 1), rnd(0, TAU)
            flat = math.sqrt(1 - height_of * height_of)
            normal = vec(math.cos(around) * flat, height_of, math.sin(around) * flat)
            point = center + normal * size * rnd(0.55, 1.05)
            depth = np.linalg.norm(point - crown) / radius
            shade = 0.3 + 0.45 * float(np.clip(normal[1] + 0.45, 0, 1.2)) + 0.35 * float(np.clip(depth - 0.35, 0, 1))
            tone = np.array(color) * shade * rnd(0.8, 1.3) * (rnd(0.9, 1.15), 1, 1)
            # Leaves let the light through, so the ones at the sides also take some of it.
            leaf(
                leaves,
                point,
                unit(normal + unit(point - crown) * 0.7 + (0, 0.6, 0.55)),
                rnd(0.42, 0.56),
                blob % 3,
                tone,
            )


def cypress(bark, leaves, height, seed):
    limb(bark, [(vec(0, -0.3, 0), 0.24), (vec(0, 0.9, 0), 0.16), (vec(0, 2, 0), 0.12)], 7)
    for index in range(230):
        level, angle = index / 230, index * 2.4 + seed
        wide = height * 0.17 * math.sqrt(1 - level) * min(level * 8 + 0.4, 1) * rnd(0.75, 1.05)
        normal = vec(math.cos(angle), 0.4, math.sin(angle))
        tone = np.array(PINE) * rnd(0.55, 1.4) * (0.7 + 0.5 * level)
        leaf(
            leaves,
            vec(normal[0] * wide, 0.7 + level * (height - 0.9), normal[2] * wide),
            unit(normal),
            0.42,
            NEEDLES if index % 3 else 1,
            tone,
        )


def bush(leaves, size, seed, color=BUSH):
    for index in range(84):
        height, angle = rnd(0, 1), index * 2.4 + seed
        flat = math.sqrt(1 - height * height)
        normal = vec(math.cos(angle) * flat, height, math.sin(angle) * flat)
        tone = np.array(color) * (0.4 + height * 0.7) * rnd(0.75, 1.3)
        leaf(
            leaves, normal * size * (1.15, 0.85, 0.9) * rnd(0.6, 1), unit(normal + (0, 0.6, 0.4)), 0.34, index % 3, tone
        )


def growth(leaves):
    """Grass, ferns, flowers, and reeds, where each one grows."""
    index = np.arange(21000)
    x, z = hashed(index, 1, 100) * 36 - 18, hashed(index, 2, 100) * 29 - 16
    bank, path, height = get_stream(x, z), get_path(x, z), get_height(x, z)
    lump, kind = smooth(x * 0.9, z * 0.9, 101), hashed(index, 3, 100)
    slope = land.get_normal(x, z)[:, 1]
    inside = np.zeros(len(x), dtype=bool)
    # Nothing grows under the mill or on the stones at the door.
    cosine, sine = math.cos(0.2), math.sin(0.2)
    a, b = x + 1.6, z + 5.2
    local_x, local_z = a * cosine + b * sine, b * cosine - a * sine
    inside |= (local_x > -5.3) & (local_x < 6.5) & (local_z < 0.1)
    inside |= (np.abs(local_x + 2.6) < 1.5) & (local_z < 1.5) & (local_z > -1)
    close = np.exp(-np.maximum(path, 0) * 1.5)
    shown = ~inside & (bank > 0.12) & (path > 0.05) & ((lump > 0.42) | (hashed(index, 4, 100) < 0.22 + 0.2 * close))
    for i in index[shown]:
        size, cell, tone = (
            0.13 + 0.17 * rnd() * (0.6 + lump[i]),
            BLADES + (i % 2),
            np.array((0.5, 0.42, 0.21)) * rnd(0.6, 1.35),
        )
        if bank[i] < 1 and kind[i] < 0.3:
            size, tone = rnd(0.38, 0.62), tone * (0.8, 0.95, 1)
        elif kind[i] > 0.985:
            size, cell, tone = rnd(0.2, 0.28), FLOWERS, np.ones(3) * 0.8
        elif 0.95 < kind[i] < 0.965 and slope[i] < 0.985:
            size, cell, tone = rnd(0.3, 0.45), FERN, np.array((0.24, 0.34, 0.12)) * rnd(0.8, 1.2)
        angle = rnd(-0.45, 0.45)
        leaves.card(
            vec(x[i], height[i] + size * 0.88, z[i]),
            vec(math.cos(angle), 0, -math.sin(angle)) * size,
            Y * size,
            Y,
            cell,
            tone,
            is_double=False,
        )


def ivy(leaves):
    """Leaves that climb the stone part of the mill, and the corner of the front."""
    for index in range(330):
        level = rnd() ** 1.4
        spread = 1.15 * (1 - level) + 0.15
        x = (
            6.1 - abs(rnd(-1, 1)) * spread * (1.2 + 0.5 * math.sin(level * 7))
            if index % 3
            else -4.95 + rnd() * spread * 0.7
        )
        top = 3.3 if index % 3 else 2.2
        z = 0.14 if index % 3 else 0.2
        tone = np.array((0.16, 0.25, 0.08)) * rnd(0.6, 1.4)
        leaf(
            leaves,
            vec(x, 0.3 + level * top, z + rnd(0, 0.08)),
            unit(vec(rnd(-0.4, 0.4), 0.5, 1)),
            rnd(0.16, 0.26),
            index % 3,
            tone,
        )


# ---------------------------------------------------------------- The file


def shade(parts):
    """Darkens the corners: what sees less of the sky, up to more than a meter, has a darker color."""
    points, polygons = [], []
    for part in parts:
        if part.image == "leaves":
            continue
        first = len(points)
        points.extend(map(Vector, part.points))
        polygons.extend([first + index for index in polygon] for polygon in part.polygons)
    tree = BVHTree.FromPolygons(points, polygons)
    ways = []
    for index in range(14):
        height = (index + 0.5) / 14
        ways.append(
            (
                math.cos(index * 2.4) * math.sqrt(1 - height * height),
                height,
                math.sin(index * 2.4) * math.sqrt(1 - height * height),
            )
        )
    ways = np.array(ways)
    for part in parts:
        if part.image == "leaves" or not part.is_shaded:
            continue
        known = {}
        for index, (point, normal) in enumerate(zip(part.points, part.normals)):
            key = tuple(np.round(point, 2)), tuple(np.round(normal, 1))
            if key not in known:
                right = unit(np.cross(normal, X if abs(normal[0]) < 0.9 else Y))
                forward = np.cross(right, normal)
                start = Vector(point + normal * 0.03)
                hidden = 0.0
                for way in ways[:, :1] * right + ways[:, 1:2] * normal + ways[:, 2:] * forward:
                    hit = tree.ray_cast(start, Vector(way), 1.3)
                    if hit[3] is not None:
                        hidden += 1 - hit[3] / 1.3
                known[key] = max(0.0, 1 - 1.15 * hidden / len(ways))
            open_part = known[key]
            red, green, blue, emission = part.colors[index]
            # The shade is warm, as the light that comes back from the wood and the ground.
            part.colors[index] = (
                red * (0.3 + 0.7 * open_part),
                green * (0.25 + 0.75 * open_part),
                blue * (0.22 + 0.78 * open_part),
                emission,
            )


def material(name, image, has_mask=False, emission=0.0):
    result = bpy.data.materials.new(name)
    result.use_nodes = True
    nodes, links = result.node_tree.nodes, result.node_tree.links
    shader = next(node for node in nodes if node.type == "BSDF_PRINCIPLED")
    texture = nodes.new("ShaderNodeTexImage")
    texture.image, texture.interpolation = image, "Closest"
    links.new(texture.outputs["Color"], shader.inputs["Base Color"])
    shader.inputs["Emission Color"].default_value = (1, 1, 1, 1)
    shader.inputs["Emission Strength"].default_value = emission
    if has_mask:
        # The exporter turns this pair of nodes into a mask: 1 - (alpha < cutoff).
        hidden, shown = nodes.new("ShaderNodeMath"), nodes.new("ShaderNodeMath")
        hidden.operation, hidden.inputs[1].default_value = "LESS_THAN", 0.5
        shown.operation, shown.inputs[0].default_value = "SUBTRACT", 1
        links.new(texture.outputs["Alpha"], hidden.inputs[0])
        links.new(hidden.outputs[0], shown.inputs[1])
        links.new(shown.outputs[0], shader.inputs["Alpha"])
    return result


def convert(points):
    points = np.asarray(points, dtype=float).reshape(-1, 3)
    return np.stack((points[:, 0], -points[:, 2], points[:, 1]), axis=1)


def create(name, part, materials):
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(convert(part.points).tolist(), [], [list(polygon) for polygon in part.polygons])
    order = np.array([loop.vertex_index for loop in mesh.loops])
    places = np.array(part.places)
    layer = mesh.uv_layers.new(name="Image")
    layer.data.foreach_set("uv", np.stack((places[order, 0], 1 - places[order, 1]), axis=1).astype(np.float32).ravel())
    colors = mesh.color_attributes.new(name="Color", type="FLOAT_COLOR", domain="POINT")
    values = np.array(part.colors, dtype=float)
    emissions = [values[polygon[0], 3] for polygon in part.polygons]
    values[:, :3] /= 2
    values[:, 3] = 1
    if values.max() > 1:
        print("warning:", name, "has colors above two:", values.max(axis=0))
    colors.data.foreach_set("color", np.clip(values, 0, 1).astype(np.float32).ravel())
    mesh.color_attributes.active_color = colors
    kinds = sorted(set(emissions))
    for emission in kinds:
        mesh.materials.append(materials[GLOWS.get(emission, part.image)])
    mesh.polygons.foreach_set("material_index", [kinds.index(emission) for emission in emissions])
    mesh.normals_split_custom_set(convert(part.normals)[order].tolist())
    mesh.update()
    print(f"{name}: {len(part.points)} vertices, {sum(len(polygon) - 2 for polygon in part.polygons)} triangles")
    return mesh


def put(name, mesh, place=(0, 0, 0), angle=0.0, scale=1.0):
    item = bpy.data.objects.new(name, mesh)
    item.location = convert([place])[0]
    item.rotation_euler = (0, 0, angle)
    item.scale = (scale,) * 3
    bpy.context.scene.collection.objects.link(item)


def build_kinds(materials):
    """Creates what is there many times, and returns the meshes of each kind."""
    kinds = {}

    def add(name, build, *arguments):
        bark, leaves = Part("bark"), Part("leaves")
        build(bark, leaves, *arguments)
        kinds[name] = [
            create(f"{name}{kind}", part, materials)
            for kind, part in (("Bark", bark), ("Leaves", leaves))
            if part.points
        ]

    add("OakLarge", oak, 8.6, 3.2, OAK, 1, 24, 46)
    add("OakMiddle", oak, 9, 3, np.array(OAK) * 0.75, 2)
    add("OakSmall", oak, 7.6, 2.7, np.array(OAK) * (0.6, 0.72, 0.8), 3, 13, 34)
    add("CypressHigh", cypress, 8, 1)
    add("CypressLow", cypress, 6.4, 2)
    add("BushWide", lambda bark, leaves: bush(leaves, 0.95, 1))
    add("BushBlue", lambda bark, leaves: bush(leaves, 0.8, 2, (0.13, 0.22, 0.13)))
    for index, size in enumerate(
        ((0.36, 0.26, 0.3), (0.3, 0.3, 0.3), (0.62, 0.45, 0.5), (0.55, 0.55, 0.5), (1.25, 0.95, 1), (1.05, 0.8, 1.1))
    ):
        part = Part("rock", is_shaded=False)
        rock(part, size, 40 + index)
        kinds[f"Rock{index}"] = [create(f"Rock{index}", part, materials)]
    return kinds


def place_plants(kinds):
    def plant(name, x, z, angle=0.0, scale=1.0, prefix=""):
        for mesh in kinds[name]:
            put(f"{prefix}{mesh.name}", mesh, stand(x, z), angle, scale)

    plant("OakLarge", -10.8, -3.6)
    plant("OakMiddle", -16.2, -8, 0.5)
    plant("OakMiddle", -6.8, -12.5, -0.5, 1.05)
    plant("OakSmall", 12.6, -7.6, 0.4, 1.08)
    for x, z, scale in (
        (-13.6, -10.4, 0.85),
        (-9.6, -14.6, 0.9),
        (8.8, -10.8, 0.95),
        (15.4, -11, 1),
        (17.2, -5, 0.9),
        (-18.2, -3.4, 0.8),
    ):
        plant("CypressHigh" if x > 0 else "CypressLow", x, z, rnd(-0.6, 0.6), scale)
    names = "OakMiddle", "OakSmall", "CypressHigh", "CypressLow"
    for index in range(60):
        x, z = float(hashed(index, 1, 40)) * 62 - 31, -17 - float(hashed(index, 2, 40)) * 24
        plant(names[math.floor(rnd(0, 4))], x, z, rnd(-0.7, 0.7), rnd(0.8, 1.15), "Far")
    for name, x, z, scale in (
        ("BushWide", -8.6, -4.2, 1),
        ("BushBlue", -7.9, 0.2, 0.9),
        ("BushWide", -12.6, 0.4, 0.95),
        ("BushBlue", 10.8, -3.4, 1.3),
        ("BushWide", 12.4, -1.4, 0.85),
        ("BushBlue", 9.6, -5.6, 1.5),
        ("BushBlue", -13, 3.4, 1),
        ("BushWide", 13.8, 6.4, 1.1),
        ("BushBlue", -9.7, 9.4, 1),
        ("BushBlue", 3, 9.6, 1),
        ("BushWide", 13.2, 9.6, 1.3),
    ):
        plant(name, x, z, rnd(-0.5, 0.5), scale)


def place_rocks(kinds):
    def lay(kind, x, y, z, scale=1.0):
        put(f"Rock{kind}", kinds[f"Rock{kind}"][0], (x, y, z), rnd(0, TAU), scale)

    # Along the stream, and where the ground is steep.
    for index in range(2600):
        x, z = float(hashed(index, 1, 30)) * 30 - 13, float(hashed(index, 2, 30)) * 24 - 11
        bank = float(get_stream(x, z))
        is_bank = -0.3 < bank < 0.4 and not (2.8 < x < 11 and 0.2 < z < 3.3) and z > -3.6
        is_steep = float(land.get_normal(x, z)[1]) < 0.8 and bank > 0.6 and z < 6
        if is_steep:
            if hashed(index, 3, 30) < 0.75:
                kind = math.floor(rnd(0, 4))
                lay(kind, x, float(get_height(x, z)) + 0.02, z, rnd(0.85, 1.2))
        elif is_bank and hashed(index, 3, 30) < 0.62:
            kind = math.floor(rnd(0, 4.2))
            lay(min(kind, 3), x, -0.38 + bank * 0.75 + rnd(-0.05, 0.1), z, rnd(0.8, 1.15))
    for kind, x, z, scale in (
        (4, 1.1, 6.9, 0.95),
        (2, 0.1, 7.6, 1.3),
        (5, 11.8, 7.6, 1.1),
        (5, -10.4, 0.8, 0.8),
        (2, -9.2, 1.6, 0.9),
        (4, -7.9, -6, 0.8),
        (3, 2.3, 7.5, 1),
        (1, 2.2, 5.9, 1),
        (0, -3.4, 5.6, 1),
        (1, 8.9, 0.2, 1.1),
    ):
        lay(kind, x, stand(x, z)[1] + 0.12, z, scale)
    # Cliffs behind, which close the valley.
    for index in range(46):
        x, z = float(hashed(index, 1, 31)) * 44 - 22, -11 - float(hashed(index, 2, 31)) * 8
        if float(land.get_normal(x, z)[1]) < 0.93:
            lay(4 + index % 2, x, stand(x, z)[1], z, rnd(1, 1.7))


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    images = {name: bpy.data.images.load(str(DIRECTORY / "Images" / f"{name}.png")) for name in IMAGES}
    materials = {name: material(name, image, name == "leaves") for name, image in images.items()}
    materials |= {name: material(name, images["props"], emission=emission) for emission, name in GLOWS.items()}
    parts = {
        name: Part(name.lower())
        for name in ("Wood", "Stone", "Slate", "Props", "Bark", "Rock", "Ground", "Grass", "Leaves")
    }
    parts["Grass"].is_shaded = False
    at_mill = turn(1, -0.2) @ move(-1.6, 0, -5.2)
    for part in parts.values():
        part.place = at_mill
    mill(parts)
    flume(parts["Wood"])
    ivy(parts["Leaves"])
    for part in parts.values():
        part.place = np.eye(4)
    bridge(parts["Wood"])
    things(parts)
    terrain(parts)
    shade(parts.values())
    growth(parts["Leaves"])
    # A branch in front of everything, at the top.
    for _ in range(26):
        along = rnd()
        leaf(
            parts["Leaves"],
            vec(-7.6 + along * 4.4, 9.9 + along * 0.5 + rnd(0, 0.9), 13),
            unit(vec(-0.4, 0.8, 0.4)),
            0.45,
            0,
            np.array(OAK) * 0.7,
        )
    for name, part in parts.items():
        put(name, create(name, part, materials))
    kinds = build_kinds(materials)
    place_plants(kinds)
    place_rocks(kinds)
    turning = Part("wood")
    wheel(turning)
    shade([turning])
    axle = vec(4.55, 1.75, 0.85) @ at_mill[:3, :3] + at_mill[3, :3]
    put("Wheel", create("Wheel", turning, materials), axle, -0.2)
    lantern = vec(-1.47, 2.12, 0.62) @ at_mill[:3, :3] + at_mill[3, :3]
    put("Lantern", None, lantern)
    spout = vec(4.75, 4.4, 0.85) @ at_mill[:3, :3] + at_mill[3, :3]
    put("Spout", None, spout)
    for name, x, z in (("Miller", -0.5, 1.55), ("Elder", 0.75, 1.75), ("Traveler", -1.9, 0.75), ("Boy", 2.1, 0.6)):
        put(name, None, stand(x, z))
    for image in images.values():
        image.pack()
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=str(DIRECTORY / "watermill.blend"), compress=True)
    bpy.ops.export_scene.gltf(
        filepath=str(DIRECTORY / "watermill.glb"), export_format="GLB", export_yup=True, export_vertex_color="ACTIVE"
    )


main()
