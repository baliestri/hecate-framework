"""The ground of the watermill, which the images and the models share. X goes right, Y up, and Z toward the camera.

Every function takes arrays, and gives the same numbers in every run."""

import itertools

import numpy as np

# Height of the water.
WATER = -0.6
BED = -1.5

# The part of the ground that has an image of its own: left, back, width, and depth, in meters.
GROUND = (-20.0, -16.0, 40.0, 30.0)

# Where the stream goes, as X, Z, and half of its width.
STREAM = ((4.2, -5.2, 1.7), (5.6, -2.2, 1.3), (6.9, 1.6, 1.5), (7.2, 5, 2.5), (6.2, 9, 4), (4.5, 16, 6))
PATHS = (
    ((-3.6, -3.6), (-2.6, -1), (0, 1.4), (4.2, 1.7)),
    ((9.4, 1.7), (13, 1), (20, -2)),
    ((0, 1.4), (-5, 3.4), (-14, 4.4)),
)


def hashed(x, y=0, seed=0):
    """Returns numbers from 0 to 1 that look random, for whole numbers."""
    x, y, seed = (np.asarray(value).astype(np.int64) for value in (x, y, seed))
    value = ((x * 374761393 + y * 668265263 + seed * 1274126177) & 0xFFFFFFFF).astype(np.uint64)
    value = ((value ^ (value >> 13)) * 1274126177) & 0xFFFFFFFF
    value ^= value >> 16
    value = ((value ^ (value >> 15)) * 2246822519) & 0xFFFFFFFF
    return ((value ^ (value >> 13)) & 0xFFFFFF) / 0x1000000


def smooth(x, y, seed=0, period=0):
    """Returns numbers from 0 to 1 that change slowly, with a lump in each unit."""
    x, y = np.asarray(x, dtype=float), np.asarray(y, dtype=float)
    left, top = np.floor(x), np.floor(y)
    across, down = (part * part * (3 - 2 * part) for part in (x - left, y - top))

    def get(column, row):
        return hashed(column % period, row % period, seed) if period else hashed(column, row, seed)

    upper = get(left, top) * (1 - across) + get(left + 1, top) * across
    lower = get(left, top + 1) * (1 - across) + get(left + 1, top + 1) * across
    return upper * (1 - down) + lower * down


def step(start, end, value):
    """Returns 0 before the first value and 1 after the second one, in any order."""
    part = np.clip((value - start) / (end - start), 0, 1)
    return part * part * (3 - 2 * part)


def get_line(x, z, start, end):
    """Returns the distance to a line, and how much of it was gone through."""
    way = (end[0] - start[0], end[1] - start[1])
    part = np.clip(((x - start[0]) * way[0] + (z - start[1]) * way[1]) / (way[0] ** 2 + way[1] ** 2), 0, 1)
    return np.hypot(x - start[0] - way[0] * part, z - start[1] - way[1] * part), part


def get_stream(x, z):
    """Returns the distance to the edge of the stream, which is negative inside."""
    least = np.inf
    for start, end in itertools.pairwise(STREAM):
        distance, part = get_line(x, z, start, end)
        least = np.minimum(least, distance - start[2] - (end[2] - start[2]) * part)
    return least


def get_path(x, z):
    """Returns the distance to the edge of the closest path, which is negative inside."""
    least = np.inf
    for path in PATHS:
        for start, end in itertools.pairwise(path):
            least = np.minimum(least, get_line(x, z, start, end)[0])
    return least - 1.05 - (smooth(x * 1.4, z * 1.4, 13) - 0.5) * 1.1


def get_height(x, z):
    """Returns the height of the ground."""
    x, z = np.asarray(x, dtype=float), np.asarray(z, dtype=float)
    wobble = smooth(x * 0.5, z * 0.5, 11) - 0.5
    height = (smooth(x * 1.6, z * 1.6, 12) - 0.5) * 0.1
    # A terrace at the left, and hills behind.
    height += 1.25 * step(-8.2, -9.6, x + wobble * 2 + np.maximum(z - 1, 0) * 1.6)
    height += 1.3 * step(-9, -10.6, z + wobble * 2.4) + 1.8 * step(-14, -17, z + wobble * 5)
    height += np.maximum(-z - 18, 0) * 0.42
    height += 0.9 * step(11, 13, x + wobble * 2)
    bank = step(-0.35, 0.45, get_stream(x, z) + wobble * 0.7)
    return BED + (height - BED) * bank


def get_normal(x, z):
    """Returns the direction out of the ground, with the axes in the last dimension."""
    reach = 0.2
    normal = np.stack(
        (
            get_height(x - reach, z) - get_height(x + reach, z),
            np.full(np.shape(x), 2 * reach),
            get_height(x, z - reach) - get_height(x, z + reach),
        ),
        axis=-1,
    )
    return normal / np.linalg.norm(normal, axis=-1, keepdims=True)
