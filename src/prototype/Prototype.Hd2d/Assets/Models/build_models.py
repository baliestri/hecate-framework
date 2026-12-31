"""Builds the models of the village, whose images come from the .aseprite files. Coordinates are in game space: X right,
Y up, Z toward the camera. Everything is measured in the pixels of the images, and 20 of them are one meter.

A mesh has one image. What repeats in a house is a part of its image, which the renderer cannot repeat, so every face is
divided where that part ends."""

import math
import sys
from dataclasses import dataclass
from itertools import pairwise
from pathlib import Path

import bpy

DENSITY = 20

# Parts of buildings.png, as left, top, width, and height.
SIZE = (240, 96)
DOOR = (1, 1, 22, 46)
DARK_DOOR = (25, 1, 22, 46)
GREEN_DOOR = (49, 1, 22, 46)
PLASTER = (73, 1, 40, 40)
TILES = (115, 1, 40, 40)
SLATE = (157, 1, 40, 40)
SHINGLES = (199, 1, 40, 40)
BLUE_SHUTTER = (1, 49, 9, 20)
GREEN_SHUTTER = (12, 49, 9, 20)
DARK_SHUTTER = (23, 49, 9, 20)
PLANKS = (34, 49, 40, 20)
DARK_PLANKS = (76, 49, 40, 20)
IVY = (118, 49, 20, 20)
BARREL = (140, 49, 20, 18)
STONE = (162, 49, 60, 16)
CLOTH = (1, 71, 20, 16)
IRON = (23, 71, 16, 16)
ROCK = (41, 71, 16, 16)
CRYSTAL = (59, 71, 10, 16)
ASH = (71, 71, 16, 16)
LID = (89, 71, 14, 14)
HAMMER = (105, 71, 12, 11)
HERB = (119, 71, 12, 11)
FLOWERS = (133, 71, 20, 8)
GLASS = (155, 71, 6, 8)
WOOD = (163, 71, 60, 6)
DARK_WOOD = (1, 89, 60, 6)

# The whole of stone.png, which the renderer repeats.
WHOLE_STONE = (0, 0, 60, 64)

X, Y, Z = (1, 0, 0), (0, 1, 0), (0, 0, 1)


def add(*vectors):
    return tuple(map(sum, zip(*vectors)))


def scale(vector, by):
    return tuple(value * by for value in vector)


def dot(first, second):
    return sum(a * b for a, b in zip(first, second))


def cross(first, second):
    (a, b, c), (d, e, f) = first, second
    return b * f - c * e, c * d - a * f, a * e - b * d


def unit(vector):
    return scale(vector, 1 / math.sqrt(dot(vector, vector)))


def cut(polygon, axis, limit, side):
    """Returns what a convex polygon has at one side of a line, which is the lower one when the side is 1."""
    result = []
    for index, point in enumerate(polygon):
        previous = polygon[index - 1]
        here, before = (side * (limit - corner[axis]) for corner in (point, previous))
        if here * before < 0:
            part = before / (before - here)
            result.append(tuple(a + (b - a) * part for a, b in zip(previous, point)))
        if here >= 0:
            result.append(point)
    return result


def surface(origin, right, up, polygon, area, holes=(), shift=(0, 0)):
    """Covers a convex polygon with a part of the image, which repeats from the bottom left of the polygon.

    The polygon is counterclockwise, in pixels to the right and up. Holes are left, bottom, right, and top."""
    left, top, width, height = area
    lines = []
    for axis, size in ((0, width), (1, height)):
        least, most = (limit(point[axis] for point in polygon) for limit in (min, max))
        first = math.floor((least + shift[axis]) / size) + 1
        last = math.ceil((most + shift[axis]) / size)
        inner = {index * size - shift[axis] for index in range(first, last)}
        inner |= {hole[axis + end] for hole in holes for end in (0, 2)}
        lines.append([least, *sorted(line for line in inner if least < line < most), most])
    faces = []
    for a, b in zip(lines[0], lines[0][1:]):
        for c, d in zip(lines[1], lines[1][1:]):
            if any(hole[0] <= a and b <= hole[2] and hole[1] <= c and d <= hole[3] for hole in holes):
                continue
            part = polygon
            for axis, limit, side in ((0, a, -1), (0, b, 1), (1, c, -1), (1, d, 1)):
                part = cut(part, axis, limit, side)
            if len(part) < 3:
                continue
            # Where the copy of the image that covers this piece starts.
            u = math.floor(((a + b) / 2 + shift[0]) / width) * width - shift[0]
            v = math.floor(((c + d) / 2 + shift[1]) / height) * height - shift[1]
            faces.append(
                [
                    (
                        add(origin, scale(right, x), scale(up, y)),
                        (left + x - u, top + height - (y - v)),
                    )
                    for x, y in part
                ]
            )
    return faces


def rectangle(width, height):
    return [(0, 0), (width, 0), (width, height), (0, height)]


def solid(center, axes, sizes, area, hidden=()):
    """A box with any direction. The image goes along the first axis, and its top is at the top of each face."""
    faces = []
    for index in range(3):
        for side in (1, -1):
            if (index, side) in hidden:
                continue
            normal = scale(axes[index], side)
            along = 1 if index == 0 else 0
            right = axes[along]
            up = cross(normal, right)
            if up[1] < -0.001:
                right, up = scale(right, -1), scale(up, -1)
            width, height = sizes[along], sizes[3 - index - along]
            corner = add(
                center,
                scale(normal, sizes[index] / 2),
                scale(right, -width / 2),
                scale(up, -height / 2),
            )
            shift = (0, -height % area[3])
            faces += surface(corner, right, up, rectangle(width, height), area, shift=shift)
    return faces


def box(least, most, area=WOOD, along=X):
    """A box between two corners, whose image goes along an axis. What is under the ground has no face."""
    first = along
    second = Y if first != Y else X
    axes = (first, second, cross(first, second))
    size = add(most, scale(least, -1))
    center = scale(add(least, most), 0.5)
    sizes = [abs(dot(size, axis)) for axis in axes]
    hidden = [(index, -1 if axis[1] > 0 else 1) for index, axis in enumerate(axes) if axis[1] and least[1] <= 0]
    return solid(center, axes, sizes, area, hidden)


def bar(start, end, width, depth, normal, area=WOOD):
    """A beam between two points, which are at the middle of it."""
    way = add(end, scale(start, -1))
    first, third = unit(way), normal
    axes = (first, cross(third, first), third)
    return solid(
        scale(add(start, end), 0.5),
        axes,
        (math.sqrt(dot(way, way)), width, depth),
        area,
    )


def prism(center, sides, rings, area, cap=None):
    """A shape with this many sides around the vertical. Rings are its radius at each height, from the ground."""
    x, y, z = center
    faces = []
    for (low, bottom), (high, top) in pairwise(rings):
        for index in range(sides):
            ends = [math.tau * (index + end) / sides for end in (0, 1)]
            corners = [
                (x + r * math.sin(a), y + h, z + r * math.cos(a)) for r, h in ((low, bottom), (high, top)) for a in ends
            ]
            right = unit(add(corners[1], scale(corners[0], -1)))
            # From the middle of the lower edge to the middle of the upper one.
            up = scale(add(corners[2], corners[3], scale(corners[0], -1), scale(corners[1], -1)), 0.5)
            height = math.sqrt(dot(up, up))
            wide, narrow = (2 * r * math.sin(math.pi / sides) for r in (low, high))
            inset = (wide - narrow) / 2
            shape = [(0, 0), (wide, 0), (wide - inset, height), (inset, height)]
            faces += surface(corners[0], right, unit(up), shape, area, shift=(index * wide, bottom))
    if cap:
        radius, top = rings[-1]
        angles = [math.tau * index / sides for index in range(sides)]
        shape = [(radius * math.sin(a), -radius * math.cos(a)) for a in angles]
        faces += surface((x, y + top, z), X, scale(Z, -1), shape, cap, shift=(cap[2] / 2, cap[3] / 2))
    return faces


class Side:
    """One of the four walls. Points on it go to the right and up, and out of it."""

    def __init__(self, corner, right):
        self.corner, self.right = corner, right
        self.out = cross(right, Y)

    def at(self, x, y, out=0):
        return add(self.corner, scale(self.right, x), scale(Y, y), scale(self.out, out))

    def box(self, x, y, out, area, along=None):
        """A box between two distances to the right, two heights, and two distances out of the wall."""
        corners = self.at(x[0], y[0], out[0]), self.at(x[1], y[1], out[1])
        least = tuple(map(min, *corners))
        most = tuple(map(max, *corners))
        return box(least, most, area, along or tuple(map(abs, self.right)))

    def picture(self, x, y, out, area):
        """A part of the image that does not repeat, with a board behind it."""
        _, _, width, height = area
        return surface(self.at(x, y, out), self.right, Y, rectangle(width, height), area)


@dataclass(frozen=True)
class Style:
    """What makes a house different from the others. Windows are their left and their bottom, and the door is its left."""

    tiles: tuple
    stagger: int
    wood: tuple
    planks: tuple
    shutter: tuple
    door: tuple
    base: int
    windows: dict
    entrance: tuple
    chimney: tuple


# Half of the size of a house, the height of the walls, and the thickness of them.
WIDE, DEEP, HIGH, WALL = 50, 40, 58, 4
# The roof goes from the edge, which is beyond the walls, to the top.
EDGE, LOW, TOP = 46, 56, 92
# A window, and the hole for a door with its frame.
WINDOW = 24
DOOR_HOLE = (32, 52)

SIDES = {
    "front": Side((-WIDE, 0, DEEP), X),
    "right": Side((WIDE, 0, DEEP), (0, 0, -1)),
    "back": Side((WIDE, 0, -DEEP), (-1, 0, 0)),
    "left": Side((-WIDE, 0, -DEEP), Z),
}


def house(style):
    """A house of five by four meters, closed on every side. Returns its faces and the places of the glass."""
    faces, panes = [], []
    for name, side in SIDES.items():
        width = 2 * (WIDE if name in ("front", "back") else DEEP)
        places = style.windows.get(name, [])
        holes = [(x, y, x + WINDOW, y + WINDOW) for x, y in places]
        door = style.entrance[1] if style.entrance[0] == name else None
        doors = [] if door is None else [(door, 0, door + DOOR_HOLE[0], DOOR_HOLE[1])]
        shape = rectangle(width, HIGH)
        if name in ("right", "left"):
            shape.insert(3, (width / 2, 89))
        faces += surface(side.corner, side.right, Y, shape, PLASTER, holes + doors)
        # The other side of the wall, seen from inside.
        inside = [(width - hole[2], hole[1], width - hole[0], hole[3]) for hole in holes]
        corner = side.at(width, 0, -WALL)
        faces += surface(corner, scale(side.right, -1), Y, rectangle(width, HIGH), PLASTER, inside)
        for left, bottom in places:
            faces += window(side, left, bottom, style)
            middle = WINDOW / 2
            panes.append((side.at(left + middle, bottom + middle, -0.5), side.out, WINDOW - 6))
        faces += timber(side, width, door, style)
        if door is not None:
            faces += entrance(side, door, style)
    faces += surface((-WIDE, 1, DEEP), X, (0, 0, -1), rectangle(WIDE * 2, DEEP * 2), style.planks)
    return faces + roof(style) + chimney(*style.chimney), panes


def window(side, left, bottom, style):
    """The frame around a hole, with a cross in the middle, and two shutters."""
    right, top, middle = left + WINDOW, bottom + WINDOW, WINDOW / 2
    depth, wood = (-WALL, 2.5), style.wood
    faces = side.box((left - 1, right + 1), (bottom - 1, bottom + 3), (-WALL, 4.5), wood)
    faces += side.box((left, right), (top - 3, top), depth, wood)
    for x in (left, right - 3):
        faces += side.box((x, x + 3), (bottom + 3, top - 3), depth, wood, along=Y)
    faces += side.box((left + 3, right - 3), (bottom + middle - 1, bottom + middle + 1), (-1, 0), wood)
    faces += side.box((left + middle - 1, left + middle + 1), (bottom + 3, top - 3), (-1.2, 0.2), wood, along=Y)
    for x in (left - 10, right + 1):
        faces += shutter(side, x, bottom + 2, style)
    return faces


def shutter(side, x, y, style):
    _, _, width, height = style.shutter
    faces = side.box((x, x + width), (y, y + height), (0, 1.4), style.wood, along=Y)
    return faces + side.picture(x, y, 1.5, style.shutter)


def timber(side, width, door, style):
    """The base of stone, and the beams on the wall."""
    base, wood, is_long = style.base, style.wood, width == WIDE * 2
    # The base of the front and of the back also covers the corners.
    ends = (-2, width + 2) if is_long else (2, width - 2)
    parts = [ends] if door is None else [(ends[0], door), (door + DOOR_HOLE[0], ends[1])]
    faces = []
    for start, end in parts:
        faces += side.box((start, end), (0, base), (-2, 2), STONE)
        faces += side.box((max(start, 5), min(end, width - 5)), (base, base + 4), (-1, 1), wood)
    if is_long:
        # The four posts at the corners.
        for x in (-1.5, width - 5):
            faces += side.box((x, x + 6.5), (base, HIGH), (-5, 1.5), wood, along=Y)
        return faces + side.box((5, width - 5), (50, 56), (-1, 1), wood)
    middle = width / 2
    faces += side.box((5, width - 5), (53, 59), (-1, 1.2), wood)
    for way in (-1, 1):
        # A brace at each corner, and the frame of the small door of the attic.
        start = side.at(middle + way * 36, 34, 0.4)
        faces += bar(start, side.at(middle + way * 22, 53, 0.4), 4, 1, side.out, wood)
        post = middle + way * 7
        faces += bar(side.at(post, 59, 0.5), side.at(post, 79, 0.5), 4, 1.4, side.out, wood)
    faces += side.box((middle - 9, middle + 9), (79, 82), (-0.5, 1.5), wood)
    return faces + shutter(side, middle - 4.5, 59, style)


def entrance(side, left, style):
    """The door, inside of its frame, and the step."""
    width, top = DOOR_HOLE
    faces = side.picture(left + 5, 0, -2, style.door)
    for x in (left, left + width - 5):
        faces += side.box((x, x + 5), (0, top - 6), (-3, 3), style.wood, along=Y)
    faces += side.box((left - 2, left + width + 2), (top - 6, top), (-3, 3.6), style.wood)
    return faces + side.box((left + 2, left + width - 2), (0, 2), (-2, 6), STONE)


def slope(side, style):
    """A side of the roof: rows of tiles, one over the other, and the wood around them."""
    faces = []
    end = WIDE + 6
    length = math.hypot(EDGE, TOP - LOW)
    rows, tiles = 7, style.tiles
    up = unit((0, TOP - LOW, -EDGE * side))
    right = scale(X, side)
    out = cross(right, up)

    def at(distance, height, x=-end):
        low = (0, LOW, EDGE * side)
        return add(low, scale(right, x), scale(up, distance), scale(out, height))

    step = length / rows
    for row in range(rows):
        low, high = at(row * step, 2), at((row + 1) * step, 0.4)
        rise = scale(add(high, scale(low, -1)), 1 / 8)
        # The image has five rows, so the sixth would be in line with the first.
        strip = (tiles[0], tiles[1] + 8 * (4 - row % 5), tiles[2], 8)
        shift = (style.stagger * (row // 5), 0)
        faces += surface(low, right, rise, rectangle(end * 2, 8), strip, shift=shift)
        faces += surface(at(row * step, 0.4), right, out, rectangle(end * 2, 1.6), (*tiles[:3], 2))
    # What is under the tiles, and the edge of it.
    faces += surface(at(0, -3, end), scale(right, -1), up, rectangle(end * 2, length), style.planks)
    faces += surface(at(0, -3), right, out, rectangle(end * 2, 3.4), (*style.wood[:3], 4))
    for x in (-end, end):
        faces += bar(at(-1.5, -0.5, x), at(length, -0.5, x), 7, 3, X, style.wood)
    return faces


def roof(style):
    """The two sides, and the beam on the top."""
    end = WIDE + 9
    top = box((-end, TOP - 3, -2.5), (end, TOP + 3, 2.5), style.wood)
    return slope(1, style) + slope(-1, style) + top


def chimney(least, most, bottom, top):
    """A chimney between two corners, as X and Z."""
    faces = box((least[0], bottom, least[1]), (most[0], top - 3, most[1]), STONE)
    return faces + box((least[0] - 1, top - 3, least[1] - 1), (most[0] + 1, top, most[1] + 1), STONE)


def cottage():
    """The house of someone who likes flowers: red tiles and blue shutters."""
    windows = {"front": [(60, 22)], "right": [(28, 22)], "back": [(38, 22)], "left": [(28, 22)]}
    chimney_at = ((20, -24), (32, -12), 66, 105)
    style = Style(TILES, 4, WOOD, PLANKS, BLUE_SHUTTER, DOOR, 14, windows, ("front", 16), chimney_at)
    faces, panes = house(style)
    front = SIDES["front"]
    faces += front.box((59, 85), (14, 19), (1, 6.5), WOOD)
    return faces + front.box((60, 84), (19, 22), (1.5, 6), FLOWERS), panes


def workshop():
    """The house of someone who works with metal: slate, dark wood, more stone, and a bench under an awning."""
    windows = {"right": [(28, 26)], "back": [(20, 26), (56, 26)], "left": [(28, 26)]}
    chimney_at = ((16, -26), (34, -10), 66, 110)
    style = Style(SLATE, 5, DARK_WOOD, DARK_PLANKS, DARK_SHUTTER, DARK_DOOR, 20, windows, ("front", 58), chimney_at)
    faces, panes = house(style)
    front, right = SIDES["front"], SIDES["right"]
    # The awning, from the wall down to its edge.
    left, end = 3, 53
    down = unit((0, -7, 16))
    axes = (X, scale(down, -1), cross(X, scale(down, -1)))
    middle = scale(add(front.at(left, 50, 0), front.at(end, 43, 16)), 0.5)
    faces += solid(middle, axes, (end - left, math.hypot(7, 16), 1), CLOTH)
    faces += front.box((left, end), (39, 43), (15.4, 16.4), CLOTH)
    for x in (left + 2, end - 2):
        faces += bar(front.at(x, 32, 1), front.at(x, 43.5, 14), 2.5, 2.5, X, DARK_WOOD)
    # The bench, with an anvil.
    faces += front.box((8, 46), (13, 16), (2.5, 13), DARK_PLANKS)
    for x in (9, 42):
        for out in (3, 9.5):
            faces += front.box((x, x + 3), (0, 13), (out, out + 3), DARK_WOOD, along=Y)
    faces += front.box((30, 36), (16, 19), (6, 10), IRON)
    faces += front.box((26, 40), (19, 23), (5.5, 10.5), IRON)
    faces += front.box((13, 21), (16, 17.5), (5, 8), IRON)
    faces += front.box((16, 17.5), (16, 17.2), (8, 12), WOOD)
    faces += right.box((64, 76), (30, 41), (0, 1.4), DARK_WOOD)
    return faces + right.picture(64, 30, 1.5, HAMMER), panes


def herbalist():
    """The house of someone who knows plants: old wood, green shutters, and leaves on the walls."""
    windows = {"front": [(12, 20)], "back": [(38, 20)], "left": [(28, 20)]}
    chimney_at = ((-6, 34), (8, 46), 0, 108)
    style = Style(SHINGLES, 0, WOOD, PLANKS, GREEN_SHUTTER, GREEN_DOOR, 10, windows, ("right", 24), chimney_at)
    faces, panes = house(style)
    front, right = SIDES["front"], SIDES["right"]
    faces += front.box((11, 37), (12, 17), (1, 6.5), WOOD)
    faces += front.box((12, 36), (17, 20), (1.5, 6), FLOWERS)
    # Leaves that climb from the corner, and on the chimney.
    for x, y, out in (
        ((62, 97), (0, 17), 3.4),
        ((70, 99), (17, 28), 2.9),
        ((78, 101.8), (28, 39), 2.6),
        ((88, 101.6), (39, 47), 2.3),
        ((60, 68), (17, 23), 2.5),
        ((43, 52), (0, 12), 7),
        ((43, 48), (12, 20), 6.8),
    ):
        faces += front.box(x, y, (0, out), IVY)
    for x in ((6, 20), (60, 74)):
        faces += right.box(x, (0, 7), (1, 6.8), WOOD)
        faces += right.box((x[0] + 1, x[1] - 1), (7, 11), (1.5, 6), FLOWERS)
    faces += right.box((61, 73), (28, 39), (0, 1.4), WOOD)
    faces += right.picture(61, 28, 1.5, HERB)
    return faces + dormer(-28, style), panes


def dormer(middle, style):
    """A small window of the attic, which is closed, with its own roof over the one of the house."""
    side = Side((middle - 11, 0, 34), X)
    faces = surface(side.corner, X, Y, [(0, 62), (22, 62), (22, 78), (11, 88), (0, 78)], PLASTER)
    for x, right in ((-11, Z), (11, scale(Z, -1))):
        start = (middle + x, 62, 8 if x < 0 else 34)
        faces += surface(start, right, Y, rectangle(26, 16), PLASTER)
    for x in (0, 18.5):
        faces += side.box((x, x + 3.5), (62, 79), (-2, 1), style.wood, along=Y)
    faces += side.box((0, 22), (62, 65), (-2, 1.4), style.wood)
    left, top, width, _ = style.shutter
    for x in (2.5, 10.5):
        faces += side.picture(x, 65, 0.6, (left, top + 3, width, 14))
    for way in (1, -1):
        up = unit((-way * 15, 12, 0))
        out = cross(Z, up) if way < 0 else cross(up, Z)
        center = add((middle + way * 7.5, 84, 21.5), scale(out, 1))
        faces += solid(center, (Z, up, out), (33, math.hypot(15, 12), 2), style.tiles)
        edge = (middle + way * 15.5, 77.5, 38)
        faces += bar(edge, (middle, 90, 38), 4, 2, Z, style.wood)
    return faces + box((middle - 1.5, 89, 4), (middle + 1.5, 93, 40), style.wood, along=Z)


def wall():
    """A wall of stone of three meters, whose top is broken."""
    faces = box((-31, 0, -5), (31, 8, 5), WHOLE_STONE)
    for start, end, top in ((-30, -14, 50), (-14, 3, 46), (3, 18, 52), (18, 30, 43)):
        faces += box((start, 8, -4), (end, top - 3, 4), WHOLE_STONE)
        faces += box((start - 0.5, top - 3, -5), (end + 0.5, top, 5), WHOLE_STONE)
    return faces


def arch():
    """An arch of stone over a street of three meters."""
    faces = []
    for x in (-38, 38):
        faces += box((x - 8, 0, -8), (x + 8, 84, 8), WHOLE_STONE)
        faces += box((x - 10, 0, -10), (x + 10, 8, 10), WHOLE_STONE)
        faces += box((x - 9.5, 58, -9.5), (x + 9.5, 64, 9.5), WHOLE_STONE)
    count, half, spring, rise = 9, 30, 64, 12
    points = [-half + 2 * half * index / count for index in range(count + 1)]
    points = [(x, spring + rise * (1 - (x / half) ** 2)) for x in points]
    for (a, b), (c, d) in pairwise(points):
        # The two sides, what is seen from under it, and a stone of the curve.
        faces += surface((0, 0, 7), X, Y, [(a, b), (c, d), (c, 84), (a, 84)], WHOLE_STONE)
        faces += surface((0, 0, -7), scale(X, -1), Y, [(-c, d), (-a, b), (-a, 84), (-c, 84)], WHOLE_STONE)
        way = unit((c - a, d - b, 0))
        length = math.hypot(c - a, d - b)
        faces += surface((a, b, -7), way, Z, rectangle(length, 14), WHOLE_STONE)
        out = cross(Z, way)
        middle = add(((a + c) / 2, (b + d) / 2, 0), scale(out, 3.4))
        faces += solid(middle, (way, out, Z), (length - 1, 7.4, 16.5), WHOLE_STONE)
    faces += box((-47, 84, -9.5), (47, 88, 9.5), WHOLE_STONE)
    return faces


def lamp():
    faces = box((-4, 0, -4), (4, 4, 4), STONE) + box((-1.5, 4, -1.5), (1.5, 36, 1.5), WOOD, along=Y)
    faces += box((-3, 31, -3), (3, 33, 3), IRON) + box((-4, 36, -4), (4, 37.5, 4), IRON)
    for x in (-4, 3):
        for z in (-4, 3):
            faces += box((x, 37.5, z), (x + 1, 45.5, z + 1), IRON, along=Y)
    faces += box((-5, 45.5, -5), (5, 47.5, 5), IRON) + box((-3, 47.5, -3), (3, 49.5, 3), IRON)
    return faces + box((-1, 49.5, -1), (1, 51.5, 1), IRON)


def fire():
    """Stones around the wood, without the fire."""
    faces = prism((0, 0, 0), 10, [(9, 0), (8.5, 1)], ASH, ASH)
    for index in range(9):
        angle = math.tau * index / 9
        axes = ((math.cos(angle), 0, -math.sin(angle)), Y, (math.sin(angle), 0, math.cos(angle)))
        height = 4 + index % 3
        center = add(scale(axes[2], 9), (0, height / 2, 0))
        faces += solid(center, axes, (5.5, height, 4.5 - index % 2), ROCK, [(1, -1)])
    for index in range(5):
        angle = math.tau * (index + 0.3) / 5
        low = (7 * math.sin(angle), 1.5, 7 * math.cos(angle))
        high = (-1.5 * math.sin(angle), 11, -1.5 * math.cos(angle))
        across = (math.cos(angle), 0, -math.sin(angle))
        faces += bar(low, high, 2.6, 2.6, across, DARK_WOOD if index % 2 else WOOD)
    return faces


def altar():
    faces = prism((0, 0, 0), 12, [(20, 0), (20, 4)], STONE, STONE)
    faces += prism((0, 4, 0), 12, [(15, 0), (15, 4)], STONE, STONE)
    faces += prism((0, 8, 0), 8, [(8, 0), (6, 3), (6, 13), (9, 16)], STONE)
    faces += prism((0, 24, 0), 8, [(10, 0), (10, 3)], STONE, STONE)
    for index in range(4):
        angle = math.tau * (index + 0.5) / 4
        x, z = 16.5 * math.sin(angle), 16.5 * math.cos(angle)
        faces += box((x - 2, 4, z - 2), (x + 2, 15 + 3 * (index % 2), z + 2), STONE, along=Y)
    return faces


def fence(is_old):
    """Two meters of fence. The post of the other end is the one of the next part."""
    faces = box((-22, 0, -2), (-18, 21, 2), WOOD, along=Y)
    if is_old:
        faces += bar((-18, 16.5, 0), (19, 13, 0), 3, 2, Z, WOOD) + box((-18, 6, -1), (18, 9, 1), WOOD)
    else:
        faces += box((-18, 14, -1), (18, 17, 1), WOOD) + box((-18, 6, -1), (18, 9, 1), WOOD)
    heights = (19, 0, 18, 15, 0) if is_old else (19, 20, 18, 20, 19)
    for index, height in enumerate(heights):
        if height:
            x = -14.5 + index * 7
            faces += box((x, 2, 1), (x + 4, height, 2.4), WOOD, along=Y)
    return faces


def gate():
    """Two closed doors of four meters, at the end of a street."""
    faces = []
    for way in (-1, 1):
        x = 37 * way
        faces += box((x - 3, 0, -3), (x + 3, 29, 3), DARK_WOOD, along=Y)
        faces += box((x - 4, 29, -4), (x + 4, 31, 4), DARK_WOOD)
        near, far = sorted((0.5 * way, 33.5 * way))
        faces += box((near, 3, -1), (far, 23, 1), PLANKS, along=Y)
        for y in (6, 17):
            faces += box((near, y, -1.8), (far, y + 3, 1.8), DARK_WOOD)
    return faces


def barrel():
    rings = [(5.8, 0), (7, 5), (7, 13), (5.8, 18)]
    return prism((0, 0, 0), 10, rings, BARREL, LID)


def crate():
    faces = box((-6.5, 0, -6.5), (6.5, 13, 6.5), PLANKS)
    for x in (-7, 5):
        for z in (-7, 5):
            faces += box((x, 0, z), (x + 2, 13.5, z + 2), DARK_WOOD, along=Y)
    return faces


def ground(half, area, height):
    """A square on the ground, whose image may repeat. The center of the village is the center of the image."""
    corners = [(-half, half), (half, half), (half, -half), (-half, -half)]
    return [[((x, height, z), (x + area / 2, z + area / 2)) for x, z in corners]]


def material(name, image, cutoff=None, emission=None):
    """Creates a material that shows an image. With a cutoff, what has less alpha than it does not appear."""
    result = bpy.data.materials.new(name)
    result.use_nodes = True
    nodes, links = result.node_tree.nodes, result.node_tree.links
    shader = next(node for node in nodes if node.type == "BSDF_PRINCIPLED")
    texture = nodes.new("ShaderNodeTexImage")
    texture.image, texture.interpolation = image, "Closest"
    links.new(texture.outputs["Color"], shader.inputs["Base Color"])
    if cutoff is not None:
        # The exporter turns this pair of nodes into a mask: 1 - (alpha < cutoff).
        hidden, shown = nodes.new("ShaderNodeMath"), nodes.new("ShaderNodeMath")
        hidden.operation, hidden.inputs[1].default_value = "LESS_THAN", cutoff
        shown.operation, shown.inputs[0].default_value = "SUBTRACT", 1
        links.new(texture.outputs["Alpha"], hidden.inputs[0])
        links.new(hidden.outputs[0], shown.inputs[1])
        links.new(shown.outputs[0], shader.inputs["Alpha"])
    if emission is not None:
        shader.inputs["Emission Color"].default_value = (1, 1, 1, 1)
        shader.inputs["Emission Strength"].default_value = emission
    return result


def convert(point):
    """Takes a point from the space of the game, in pixels, to the one of Blender, in meters."""
    x, y, z = scale(point, 1 / DENSITY)
    return x, -z, y


def model(name, faces, surface_material, size):
    """Creates one object from faces, which are lists of (position, pixel) in the counterclockwise order."""
    mesh = bpy.data.meshes.new(name)
    points = [point for face in faces for point in face]
    polygons, start = [], 0
    for face in faces:
        polygons.append(list(range(start, start + len(face))))
        start += len(face)
    mesh.from_pydata([convert(position) for position, _ in points], [], polygons)
    layer = mesh.uv_layers.new(name="Image")
    for loop in mesh.loops:
        x, y = points[loop.vertex_index][1]
        layer.data[loop.index].uv = (x / size[0], 1 - y / size[1])
    mesh.materials.append(surface_material)
    mesh.update()
    bpy.context.scene.collection.objects.link(bpy.data.objects.new(name, mesh))
    print(name, len(points), "vertices", sum(len(face) - 2 for face in faces), "triangles")


def glass(name, panes):
    """Marks where the glass of each window goes, which the program draws. Z of a mark points out of the house."""
    for index, (center, out, size) in enumerate(panes):
        mark = bpy.data.objects.new(f"{name}Glass{index}", None)
        mark.location = convert(center)
        mark.rotation_euler = (0, 0, math.atan2(out[0], out[2]))
        mark.scale = (size / DENSITY, 1, size / DENSITY)
        bpy.context.scene.collection.objects.link(mark)


def main():
    directory = Path(sys.argv[sys.argv.index("--") + 1])
    bpy.ops.wm.read_factory_settings(use_empty=True)
    names = ("grass", "street", "stone", "buildings")
    images = {name: bpy.data.images.load(str(directory / f"{name}.png")) for name in names}
    model("Grass", ground(1200, 160, 0), material("Grass", images["grass"]), (160, 160))
    model("Street", ground(320, 640, 0.2), material("Street", images["street"], cutoff=0.5), (640, 640))
    stone = material("Stone", images["stone"])
    model("Wall", wall(), stone, WHOLE_STONE[2:])
    model("Arch", arch(), stone, WHOLE_STONE[2:])
    paint = material("Buildings", images["buildings"])
    for name, build in (("Cottage", cottage), ("Workshop", workshop), ("Herbalist", herbalist)):
        faces, panes = build()
        model(name, faces, paint, SIZE)
        glass(name, panes)
    parts = {"Lamp": lamp(), "Fire": fire(), "Altar": altar(), "Barrel": barrel(), "Crate": crate(), "Gate": gate()}
    parts |= {"Fence": fence(is_old=False), "OldFence": fence(is_old=True)}
    for name, faces in parts.items():
        model(name, faces, paint, SIZE)
    light = material("Light", images["buildings"], emission=2)
    model("LampLight", box((-3, 37.5, -3), (3, 45.5, 3), GLASS), light, SIZE)
    model("Crystal", prism((0, 29, 0), 6, [(0.8, 0), (4.5, 6), (0.8, 18)], CRYSTAL), light, SIZE)
    for image in images.values():
        image.pack()
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=str(directory / "village.blend"))
    bpy.ops.export_scene.gltf(filepath=str(directory / "village.glb"), export_format="GLB", export_yup=True)


main()
