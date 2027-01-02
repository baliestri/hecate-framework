# /// script
# requires-python = ">=3.12"
# dependencies = ["numpy>=2", "pillow>=11"]
# ///
"""Paints the images of the watermill. Everything is measured in meters, so the same drawing can have any density.

uv run paint_images.py [--density 32] [--output Images]"""

import argparse
import math
from pathlib import Path

import land
import numpy as np
from land import hashed, smooth, step
from PIL import Image, ImageDraw

WOOD = (0x2A1E16, 0x47362A, 0x65503D, 0x806850, 0x9A8168, 0xB39B80, 0xCDB79A)
SLATE = (0x141820, 0x232A35, 0x35404E, 0x4A5766, 0x627082, 0x7E8C9C, 0xA0ACB8)
STONE = (0x2A2721, 0x4A453B, 0x6B6455, 0x8A816C, 0xA79C82, 0xC2B696, 0xDCD0AE)
ROCK = (0x2B2519, 0x4D4430, 0x716648, 0x94875F, 0xB3A67A, 0xCDC197, 0xE4DAB4)
GRASS = (0x2A2B16, 0x40421F, 0x585A2A, 0x727338, 0x8E8C49, 0xA9A45E, 0xC4BC78)
EARTH = (0x2C2418, 0x443826, 0x5C4D35, 0x746347, 0x8B795A, 0xA28F6E)
COBBLE = (0x2F2B24, 0x524C40, 0x736B5A, 0x8E8570, 0xA79C84, 0xBFB398, 0xD5C9AC)
BARK = (0x1E140C, 0x33241A, 0x4B3726, 0x654C34, 0x7F6245, 0x9A7B58)
MOSS = (0x2B3512, 0x47541D, 0x67742C, 0x8A953F)
IRON = (0x14161A, 0x23272D, 0x363B43, 0x4F5660, 0x737C88)


def get_color(tone):
    return np.array([(tone >> shift) & 255 for shift in (16, 8, 0)], dtype=float)


def ramp(value, tones):
    """Gives each number from 0 to 1 one of the tones, from the darkest one."""
    table = np.array([get_color(tone) for tone in tones])
    return table[np.clip((np.asarray(value) * len(tones)).astype(int), 0, len(tones) - 1)]


class Painter:
    def __init__(self, density, output):
        self.density, self.output = density, output

    def grid(self, width, height):
        """Returns the X and the Y of the center of each pixel, in meters."""
        across, down = ((np.arange(round(size * self.density)) + 0.5) / self.density for size in (width, height))
        return np.meshgrid(across, down)

    def save(self, name, colors, alpha=None):
        pixels = np.clip(colors, 0, 255).astype(np.uint8)
        if alpha is not None:
            pixels = np.dstack((pixels, np.where(alpha, 255, 0).astype(np.uint8)))
        Image.fromarray(pixels).save(self.output / f"{name}.png", optimize=True)
        print(name, pixels.shape[1], "x", pixels.shape[0])

    def grain(self, width, height, seed):
        """Returns a random number for each pixel."""
        rows, columns = (round(size * self.density) for size in (height, width))
        return hashed(*np.meshgrid(np.arange(columns), np.arange(rows)), seed)

    def cells(self, x, y, period, seed=1):
        """Returns, for each point: the distance to the edge of its cell, a number of the cell, and the way to its center."""
        nearest, second = np.full(x.shape, 9.0), np.full(x.shape, 9.0)
        number, way = np.zeros(x.shape), np.zeros((*x.shape, 2))
        for down in (-1, 0, 1):
            for across in (-1, 0, 1):
                column, row = np.floor(x) + across, np.floor(y) + down
                place = (column % period, row % period) if period else (column, row)
                offset = np.stack(
                    (
                        x - column - 0.15 - 0.7 * hashed(*place, seed),
                        y - row - 0.15 - 0.7 * hashed(*place, seed + 1),
                    ),
                    axis=-1,
                )
                distance = np.linalg.norm(offset, axis=-1)
                closer = distance < nearest
                second = np.where(closer, nearest, np.minimum(second, distance))
                nearest = np.where(closer, distance, nearest)
                number = np.where(closer, hashed(*place, seed + 2), number)
                way = np.where(closer[..., None], offset, way)
        return second - nearest, number, way

    def wood(self):
        """Sixteen boards of a quarter of a meter. The light comes from above, so their lower edge is dark."""
        x, y = self.grid(4, 4)
        board = np.floor(y * 4)
        v = y * 4 - board
        wave = v * 6 + (smooth(x * 1.5, board * 7.3, 1, 0) - 0.5) * 1.6
        # The grain follows the board, and repeats after four meters.
        value = (
            0.3
            + 0.36 * smooth(x * 2, wave + board * 13, 2, 8 * 13)
            + 0.2 * smooth(x * 6, v * 9 + board * 31, 3, 24 * 31)
        )
        value += (hashed(board, 0, 4) - 0.5) * 0.16 + (self.grain(4, 4, 5) - 0.5) * 0.07
        for index in range(26):
            left, row = hashed(index, 1, 6) * 4, math.floor(hashed(index, 2, 6) * 16)
            distance = np.abs((x - left + 2) % 4 - 2)
            place = 0.25 + 0.5 * hashed(index, 3, 6)
            if index % 2:
                # A knot, with a ring around.
                radius = np.hypot(distance * 9, (v - place) * 2.6)
                value = np.where((board == row) & (radius < 0.62), 0.16 + 0.3 * (np.abs(radius - 0.4) < 0.12), value)
            else:
                # A crack along the board.
                line = place + (smooth(x * 5, index, 7) - 0.5) * 0.12
                is_open = (board == row) & (distance < 0.3 + 0.3 * hashed(index, 4, 6)) & (np.abs(v - line) < 0.07)
                value = np.where(is_open, 0.08, value)
        value += 0.2 * (v < 0.14) - 0.16 * (v > 0.76) - 0.26 * (v > 0.88)
        self.save("wood", ramp(value, WOOD))

    def slate(self):
        """Tiles of a third of a meter. The row above hides their top, which gives them a shadow."""
        x, y = self.grid(4, 4)
        column, row = np.floor(x * 3), np.floor(y * 3)
        u, v = x * 3 - column, y * 3 - row
        value = 0.42 + (hashed(column, row, 1) - 0.5) * 0.3
        value += 0.2 * (smooth(x * 9, y * 14, 2, 0) - 0.5) + 0.1 * (self.grain(4, 4, 3) - 0.5)
        value -= 0.32 * step(0.42, 0.12, v)
        value += 0.16 * step(0.55, 0.85, v) + 0.12 * (u < 0.12) - 0.2 * (u > 0.88) - 0.3 * (v > 0.93)
        colors = ramp(value, SLATE)
        is_moss = smooth(x * 1.5, y * 1.5, 4, 6) * 0.75 + self.grain(4, 4, 5) * 0.3 + 0.12 * v > 0.8
        self.save("slate", np.where(is_moss[..., None], ramp(value + 0.1, MOSS), colors))

    def stone(self):
        """Blocks of a wall, of half by a quarter of a meter, that the light rounds."""
        x, y = self.grid(4, 4)
        column, row = np.floor(x * 2), np.floor(y * 4)
        u, v = x * 2 - column, y * 4 - row
        value = 0.52 + (hashed(column, row, 1) - 0.5) * 0.26 + 0.34 * (smooth(x * 7, y * 7, 2, 28) - 0.5)
        value += 0.12 * (self.grain(4, 4, 3) - 0.5)
        value += 0.18 * step(0.3, 0.06, v) + 0.08 * step(0.12, 0.02, u)
        value -= 0.26 * step(0.7, 0.98, v) + 0.18 * step(0.9, 1, u)
        value -= 0.3 * (smooth(x * 11, y * 11, 4, 44) > 0.86)
        self.save("stone", ramp(value, STONE))

    def rock(self):
        """Faces of a rock that broke, with a light side and a dark one, as painted with a brush."""
        x, y = self.grid(4, 4)
        bend = (smooth(x * 2, y * 2, 9, 8) - 0.5) * 0.5
        edge, number, way = self.cells(x * 2 + bend, y * 3 + bend, 0 or 8 * 3)
        # The number of cells must repeat in both axes: 8 and 12 divide 24.
        small, piece, slant = self.cells(x * 7, y * 9, 0, 5)
        value = 0.5 + (number - 0.5) * 0.22 - 0.3 * way[..., 1] - 0.16 * way[..., 0]
        value += (piece - 0.5) * 0.16 - 0.12 * slant[..., 1] - 0.1 * (small < 0.1)
        value += 0.12 * (self.grain(4, 4, 3) - 0.5)
        value = np.where(edge < 0.07, 0.1 + 0.15 * number, value)
        colors = ramp(value, ROCK)
        is_moss = smooth(x * 1.5, y * 1.5, 12, 6) * 0.8 + 0.25 * self.grain(4, 4, 6) - 0.25 * way[..., 1] > 0.84
        self.save("rock", np.where(is_moss[..., None], ramp(value, MOSS), colors))

    def bark(self):
        x, y = self.grid(2, 2)
        bend = smooth(x * 2, y * 2, 1, 4) * 0.5
        value = 0.15 + 0.7 * smooth(x * 8 + bend, y * 1.5, 2, 0) + 0.25 * (smooth(x * 16, y * 5, 3, 0) - 0.5)
        value -= 0.35 * (np.abs(smooth(x * 6 + bend, y * 2, 4, 0) - 0.5) < 0.05)
        self.save("bark", ramp(value, BARK))

    def strokes(self, colors, x, y, tone, length, lean, tones):
        """Draws a blade of grass up from each point, whose tip is light."""
        height, width = colors.shape[:2]
        order = np.argsort(y)
        x, y, tone, length, lean = (values[order] for values in (x, y, tone, length, lean))
        count = max(2, round(0.24 * self.density))
        for index in range(count):
            up = index / count * length
            column = np.floor((x + lean * up * up * 4) * self.density).astype(int)
            row = np.floor((y - up) * self.density).astype(int)
            is_inside = (column >= 0) & (column < width) & (row >= 0) & (row < height)
            value = tone + (index / count - 0.55) * 0.5
            colors[row[is_inside], column[is_inside]] = ramp(value, tones)[is_inside]

    def scatter(self, width, height, each_meter, seed):
        """Returns points anywhere in the image, and four random numbers for each one."""
        index = np.arange(round(width * height * each_meter))
        return (
            hashed(index, 1, seed) * width,
            hashed(index, 2, seed) * height,
            *(hashed(index, k, seed) for k in range(3, 7)),
        )

    def meadow(self, x, y, patch):
        """Returns the grass, without its blades."""
        value = (
            0.2
            + 0.3 * patch
            + 0.25 * smooth(x * 6, y * 9, 21, 0)
            + 0.12 * self.grain(x[0, -1] + x[0, 0], y[-1, 0] + y[0, 0], 22)
        )
        return ramp(value, GRASS)

    def grass(self):
        """The ground of what is far, which repeats."""
        x, y = self.grid(8, 8)
        colors = self.meadow(x, y, smooth(x, y, 23, 8))
        a, b, tone, length, lean, _ = self.scatter(8, 8, 34, 24)
        tone = 0.25 + 0.3 * smooth(a, b, 23, 8) + 0.3 * tone
        self.strokes(colors, a, b, tone, 0.1 + 0.14 * length, lean - 0.5, GRASS)
        self.save("grass", colors)

    def ground(self):
        """The whole ground around the mill, whose top is the farthest side."""
        left, back, width, depth = land.GROUND
        x, y = self.grid(width, depth)
        across, forward = x + left, y + back
        patch = smooth(across * 0.45, forward * 0.45, 15)
        colors = self.meadow(x, y, patch)
        bank, path = land.get_stream(across, forward), land.get_path(across, forward)
        grain = self.grain(width, depth, 31)
        # Earth under the trees, next to the water, and around the path.
        loose = smooth(across * 1.3, forward * 1.3, 32) * 0.6 + smooth(across * 4, forward * 4, 33) * 0.4
        is_earth = (path < 0.55 * loose) | (bank < 0.25 + 0.7 * loose) | (loose > 0.76)
        earth = 0.3 + 0.4 * smooth(across * 7, forward * 9, 34) + 0.2 * (grain - 0.5) + 0.15 * patch
        colors = np.where(is_earth[..., None], ramp(earth, EARTH), colors)
        # Stones of the path, with grass between the ones of its edge.
        edge, number, way = self.cells(across * 3.6, forward * 4.6, 0, 35)
        value = 0.55 + (number - 0.5) * 0.35 - 0.34 * way[..., 1] - 0.16 * way[..., 0] + 0.12 * (grain - 0.5)
        is_stone = (path + (number - 0.5) * 0.9 < -0.12) & (edge > 0.1)
        colors = np.where(is_stone[..., None], ramp(value, COBBLE), colors)
        is_gap = (path < -0.3) & ~is_stone
        colors = np.where(is_gap[..., None], ramp(0.12 + 0.3 * grain, EARTH), colors)
        a, b, tone, length, lean, chance = self.scatter(width, depth, 40, 36)
        path, bank = land.get_path(a + left, b + back), land.get_stream(a + left, b + back)
        loose = smooth((a + left) * 1.3, (b + back) * 1.3, 32) * 0.6 + smooth((a + left) * 4, (b + back) * 4, 33) * 0.4
        amount = 0.04 + 0.96 * step(-0.15, 0.75, path) * step(0.1, 1, bank) * step(0.86, 0.68, loose)
        shown = chance < amount
        tone = 0.22 + 0.3 * smooth((a + left) * 0.45, (b + back) * 0.45, 15) + 0.32 * tone
        self.strokes(colors, a[shown], b[shown], tone[shown], (0.1 + 0.14 * length)[shown], (lean - 0.5)[shown], GRASS)
        # Leaves that fell.
        a, b, tone, *_ = self.scatter(width, depth, 1.6, 37)
        rows, columns = (b * self.density).astype(int), (a * self.density).astype(int)
        colors[rows, columns] = ramp(tone, (0x7A5A22, 0x9C7430, 0xB98F3E))
        self.save("ground", colors)

    def leaves(self):
        """Clusters in cells of one meter: three of leaves, one of needles, two of blades, a fern, and flowers.

        They are light, because each plant gives them its color."""
        side = self.density
        colors, alpha = np.zeros((side * 2, side * 4, 3)), np.zeros((side * 2, side * 4), dtype=bool)
        x, y = self.grid(1, 1)
        x, y = x * 2 - 1, y * 2 - 1

        def put(cell, shape, value, tones):
            area = np.s_[cell // 4 * side : (cell // 4 + 1) * side, cell % 4 * side : (cell % 4 + 1) * side]
            alpha[area] |= shape
            colors[area][shape] = ramp(value, tones)[shape] if np.ndim(value) else ramp(value, tones)

        light = (0x3E5A50, 0x5F7F64, 0x86A578, 0xB0C78C, 0xD6E3A4, 0xF4F5C6)
        for cell in range(3):
            for index in range(64):
                angle, reach = (
                    hashed(index, cell, 1) * math.tau,
                    math.sqrt(hashed(index, cell, 2)) * (0.86 - index * 0.004),
                )
                a, b = x - math.cos(angle) * reach * 0.86, y - math.sin(angle) * reach * 0.8
                turn = angle + (hashed(index, cell, 3) - 0.5) * 1.8
                along, across = a * math.cos(turn) + b * math.sin(turn), b * math.cos(turn) - a * math.sin(turn)
                shape = (along / 0.17) ** 2 + np.abs(across / 0.085) ** 1.6 < 1
                tone = 0.12 + index / 64 * 0.5 + 0.25 * hashed(index, cell, 4) - 0.2 * math.sin(angle) * reach
                put(cell, shape, tone + 0.16 * (across < 0) - 0.05, light)
        for index in range(40):
            # Needles, around twigs that go out of the center.
            angle = hashed(index, 1, 5) * math.tau
            line = np.abs(y * math.cos(angle) - x * math.sin(angle))
            along = x * math.cos(angle) + y * math.sin(angle)
            shape = (along > 0) & (along < 0.6 + 0.35 * hashed(index, 2, 5)) & (line < 0.05)
            put(3, shape, 0.15 + 0.6 * hashed(index, 3, 5) + 0.3 * along, light)
        for cell, count in ((4, 13), (5, 9), (7, 9)):
            for index in range(count):
                start, height = (hashed(index, cell, 6) * 2 - 1) * 0.6, 0.6 + 1.25 * hashed(index, cell, 7)
                up = (1 - y) / height
                bend = start + (hashed(index, cell, 8) - 0.5) * 1.1 * up * up
                shape = (up <= 1) & (np.abs(x - bend) < 0.07 * (1.2 - up))
                tones = light if cell != 7 else GRASS
                put(cell, shape, 0.1 + 0.75 * up + 0.2 * hashed(index, cell, 9) - 0.1, tones)
                if cell == 7 and index % 2:
                    top = start + (hashed(index, cell, 8) - 0.5) * 1.1, 1 - height
                    shape = np.hypot(x - top[0], y - top[1]) < 0.12
                    put(
                        cell, shape, 0.9 - 1.5 * np.hypot(x - top[0], y - top[1] - 0.05), (0xB9C4E8, 0xE8ECFF, 0xFFFFFF)
                    )
        for index in range(9):
            # The fronds of a fern.
            angle = -math.pi / 2 + (index - 4) * 0.33
            length = 1.75 - abs(index - 4) * 0.12
            along = x * math.cos(angle) + (y - 0.95) * math.sin(angle)
            droop = 0.22 * along * along * np.sign(index - 4 + 0.01)
            line = np.abs((y - 0.95) * math.cos(angle) - x * math.sin(angle) - droop)
            width = 0.17 * np.clip(1 - along / length, 0, 1) * (0.5 + 0.5 * (np.sin(along * 34) > -0.2))
            shape = (along > 0) & (along < length) & (line < np.maximum(width, 0.03))
            put(6, shape, 0.2 + 0.4 * along + 0.25 * (line < 0.04), light)
        # What is transparent has the color of the leaves, so a filter would not show a dark line.
        self.save("leaves", np.where(alpha[..., None], colors, get_color(0x86A578)), alpha)

    def props(self):
        """What does not repeat, in one image of four by four meters. PROPS of build_models.py has the same places."""
        colors = np.zeros((4 * self.density, 4 * self.density, 3))

        def area(left, top, width, height):
            a, b, c, d = (round(value * self.density) for value in (left, top, width, height))
            u, v = np.meshgrid((np.arange(c) + 0.5) / c, (np.arange(d) + 0.5) / d)
            return np.s_[b : b + d, a : a + c], u, v, u * width, v * height

        def boards(x, y, each, tones, seed):
            """Boards that stand."""
            board = np.floor(x / each)
            part = x / each - board
            value = 0.35 + 0.35 * smooth(x * 14, y * 2 + board * 9, seed) + (hashed(board, 1, seed) - 0.5) * 0.2
            return value + 0.14 * (part < 0.14) - 0.35 * (part > 0.86), tones

        teal = (0x07211F, 0x0D3733, 0x15504A, 0x226B60, 0x378877, 0x5CA791)
        # A door, with two bands of iron and a ring.
        part, u, v, x, y = area(0, 0, 1.1, 2.1)
        value, tones = boards(x, y, 0.22, teal, 41)
        value -= 0.25 * (v < 0.05) + 0.12 * (v > 0.93)
        door = ramp(value, tones)
        for band in (0.42, 1.62):
            is_band = (np.abs(y - band) < 0.055) & (x < 0.96)
            nails = (np.abs((x + 0.06) % 0.22 - 0.11) < 0.025) & (np.abs(y - band) < 0.025)
            door = np.where(is_band[..., None], ramp(0.35 + 0.35 * (y < band - 0.015) + 0.5 * nails, IRON), door)
        ring = np.abs(np.hypot(x - 0.9, y - 1.08) - 0.065) < 0.024
        colors[part] = np.where(ring[..., None], ramp(np.full(ring.shape, 0.9), IRON), door)
        # Glass that shows the sky, in six panes.
        part, u, v, x, y = area(1.2, 0, 0.6, 0.8)
        glass = 0.3 + 0.45 * (1 - v) + 0.25 * (np.abs((u - v * 0.7 + 0.1) % 0.62) < 0.13)
        glass = ramp(glass, (0x0E1C44, 0x1A3170, 0x2A4A9C, 0x4569C0, 0x7C9BE0))
        is_wood = (np.abs(u - 0.5) < 0.055) | (np.abs(v - 0.36) < 0.035) | (np.abs(v - 0.68) < 0.035)
        colors[part] = np.where(is_wood[..., None], ramp(0.62 + 0.2 * (u < 0.5), WOOD), glass)
        # A shutter.
        part, u, v, x, y = area(1.9, 0, 0.35, 0.9)
        value, tones = boards(x, y, 0.117, teal, 42)
        value += 0.25 * (np.abs(np.abs(v - 0.5) - 0.32) < 0.05) - 0.2 * (np.abs(np.abs(v - 0.5) - 0.25) < 0.02)
        colors[part] = ramp(value, tones)
        # The staves of a barrel with four hoops, which go around once in a meter and a half.
        part, u, v, x, y = area(2.4, 0, 1.5, 1)
        value, tones = boards(x, y, 0.125, WOOD, 43)
        barrel = ramp(value + 0.1 - 0.2 * (v > 0.9), tones)
        for band in (0.1, 0.3, 0.7, 0.9):
            is_band = np.abs(v - band) < 0.04
            barrel = np.where(is_band[..., None], ramp(0.45 + 0.4 * (v < band - 0.01), IRON), barrel)
        colors[part] = barrel
        # The lid of a barrel.
        part, u, v, x, y = area(0, 2.2, 0.8, 0.8)
        value, tones = boards(y, x, 0.16, WOOD, 44)
        reach = np.hypot(u - 0.5, v - 0.5)
        colors[part] = ramp(np.where(reach > 0.43, 0.75, value) - 0.35 * (np.abs(reach - 0.42) < 0.03), tones)
        # A stone of the mill, with its furrows.
        part, u, v, x, y = area(0.9, 2.2, 1.5, 1.5)
        reach, angle = np.hypot(x - 0.75, y - 0.75), np.arctan2(y - 0.75, x - 0.75)
        furrow = (angle / math.tau * 12 + reach * 0.9) % 1
        value = (
            0.55
            + 0.25 * (smooth(x * 8, y * 8, 45) - 0.5)
            - 0.3 * (furrow < 0.16)
            + 0.12 * (np.abs(furrow - 0.22) < 0.06)
        )
        value = np.where(reach < 0.15, 0.05, value + 0.15 * (np.abs(reach - 0.19) < 0.04))
        colors[part] = ramp(value, STONE)
        # Cloth of a sack.
        part, u, v, x, y = area(2.5, 2.2, 0.8, 0.8)
        value = 0.45 + 0.35 * smooth(x * 6, y * 3, 46) + 0.12 * ((x * 32 + y * 32).astype(int) % 2) - 0.25 * v
        colors[part] = ramp(value, (0x4E3E28, 0x7A6443, 0xA18860, 0xC2AB80, 0xDDCBA2, 0xF0E4C4))
        # A sign with an ear of wheat.
        part, u, v, x, y = area(2.5, 1.2, 0.8, 0.6)
        value, tones = boards(y, x, 0.2, WOOD, 47)
        is_ear = np.abs(np.abs(u - 0.5) - 0.07 - 0.05 * np.sin(v * 38)) < 0.045
        is_ear = (is_ear & (v > 0.18) & (v < 0.66)) | ((np.abs(u - 0.5) < 0.025) & (v > 0.18) & (v < 0.86))
        colors[part] = np.where(
            is_ear[..., None], ramp(0.6 + 0.4 * (u < 0.5), (0x8A5F18, 0xC48E2C, 0xEEC45A)), ramp(value, tones)
        )
        # Iron, and a crate.
        part, u, v, x, y = area(3.4, 1.2, 0.5, 0.5)
        colors[part] = ramp(0.3 + 0.5 * smooth(x * 12, y * 12, 48) + 0.15 * (v < 0.2), IRON)
        part, u, v, x, y = area(0, 3.1, 0.8, 0.8)
        value, tones = boards(y, x, 0.16, WOOD, 49)
        is_frame = (np.abs(u - 0.5) > 0.38) | (np.abs(v - 0.5) > 0.38) | (np.abs(u - v) < 0.1)
        is_line = (np.abs(np.abs(u - 0.5) - 0.37) < 0.02) | (np.abs(np.abs(v - 0.5) - 0.37) < 0.02)
        colors[part] = ramp(np.where(is_frame, value * 0.5 + 0.42, value - 0.05) - 0.35 * is_line, tones)
        self.save("props", colors)

    def water(self):
        """Short lines of light that lie on the water. The rest of the image has nothing."""
        x, y = self.grid(4, 4)
        alpha, value = np.zeros(x.shape, dtype=bool), np.zeros(x.shape)
        for index in range(150):
            left, top, length = (hashed(index, seed, 51) * size for seed, size in ((1, 4), (2, 4), (3, 0.55)))
            across = (x - left + 2) % 4 - 2
            line = top + 0.05 * np.sin(across * 9 + index)
            shape = (np.abs(across) < 0.06 + length / 2) & (np.abs(y - line) < 0.5 / self.density)
            alpha |= shape
            value = np.where(shape, 0.3 + 0.7 * hashed(index, 4, 51), value)
        self.save("water", ramp(value, (0x9FB8A8, 0xD8E6CC, 0xFFFFFF)), alpha)


# Pixels of the characters in each meter, which do not change with the density of the place.
PEOPLE_DENSITY = 24
FRAME = (32, 46)
SKIN = (0x8A4B36, 0xC47F58, 0xE8B088, 0xFBD3AC)


class Doll:
    """One drawing of a character, made of parts that get their own light and shade."""

    def __init__(self):
        self.pixels = np.zeros((FRAME[1], FRAME[0], 4), dtype=np.uint8)

    def part(self, tones, *shapes, lift=0):
        """Adds shapes in one color, from its darkest tone to its lightest one. Shapes are polygons, or boxes of ellipses."""
        image = Image.new("1", FRAME)
        draw = ImageDraw.Draw(image)
        for shape in shapes:
            points = [(x, y + lift) if isinstance(x, (int, float)) else x for x, y in shape[1]]
            if shape[0] == "o":
                draw.ellipse([*points[0], *points[1]], fill=1)
            elif shape[0] == "l":
                draw.line(points, fill=1, width=shape[2] if len(shape) > 2 else 1)
            else:
                draw.polygon(points, fill=1)
        mask = np.array(image)
        padded = np.pad(mask, 2)

        def has(across, down):
            return padded[2 + down : 2 + down + FRAME[1], 2 + across : 2 + across + FRAME[0]]

        level = np.full(mask.shape, 2)
        level[~has(-1, 0) | ~has(0, -1)] = 3
        level[~has(2, 0) | ~has(0, 2)] = 1
        level[~has(1, 0) | ~has(0, 1)] = 0
        table = np.array([get_color(tone) for tone in tones])
        self.pixels[mask, :3] = table[level[mask]]
        self.pixels[mask, 3] = 255

    def dots(self, tone, *points, lift=0):
        for x, y in points:
            self.pixels[y + lift, x] = (*get_color(tone), 255)

    def outline(self):
        """Puts a dark line around, with a little of the color next to it."""
        solid = self.pixels[..., 3] > 0
        result = self.pixels.copy()
        for down, across in ((0, 1), (0, -1), (1, 0), (-1, 0)):
            near = np.roll(self.pixels, (down, across), (0, 1))
            edge = ~solid & (near[..., 3] > 0) & (result[..., 3] == 0)
            result[edge, :3] = near[edge, :3] * 0.22 + np.array((14, 8, 10))
            result[edge, 3] = 255
        return result


def poly(*points):
    return "p", points


def oval(left, top, right, bottom):
    return "o", ((left, top), (right, bottom))


def line(*points, width=1):
    return "l", points, width


def face(doll, lift, turn=0):
    """Adds a head that looks to the front, or a little to a side."""
    doll.part(SKIN, oval(10, 7, 21, 18), lift=lift)
    for x in (13 + turn, 18 + turn):
        doll.dots(0x2A1A20, (x, 13), (x, 14), lift=lift)
        doll.dots(0xFFFFFF, (x - 1 if turn >= 0 else x + 1, 13), lift=lift)
    doll.dots(0xD88868, (12 + turn, 16), (19 + turn, 16), lift=lift)
    doll.dots(0xA85A48, (15 + turn, 17), (16 + turn, 17), lift=lift)


def legs(doll, tones, boots, spread=0):
    doll.part(
        tones,
        poly((11 - spread, 34), (15, 34), (15, 41), (11 - spread, 41)),
        poly((17, 34), (21, 34), (21, 41), (17, 41)),
    )
    doll.part(
        boots,
        poly((10 - spread, 40), (15, 40), (15, 44), (10 - spread, 44)),
        poly((17, 40), (22, 40), (22, 44), (17, 44)),
    )


def miller(lift):
    """She has a red scarf on the hair, and flour on the apron."""
    doll = Doll()
    red, green = (0x5A1A1C, 0x8E2C2A, 0xBE4738, 0xE57A5A), (0x1E3428, 0x2F5240, 0x47765A, 0x6E9E78)
    hair, linen = (0x3A1C10, 0x633218, 0x8E4E26, 0xB87440), (0x8C8478, 0xBCB4A2, 0xE4DDC8, 0xFFFBEC)
    doll.part(hair, oval(7, 12, 12, 24), lift=lift)
    legs(doll, (0x241A18, 0x3A2A24, 0x523C32, 0x6E5444), (0x22140E, 0x40281A, 0x5E3E28, 0x80583A))
    doll.part(green, poly((11, 19), (20, 19), (24, 38), (7, 38)), lift=0)
    doll.part(
        linen, poly((9, 20), (12, 20), (10, 28), (7, 27)), poly((19, 20), (22, 20), (25, 27), (21, 28)), lift=lift
    )
    doll.part(linen, poly((13, 21), (18, 21), (21, 36), (10, 36)))
    doll.part((0x5E3E20, 0x7C5630, 0x9C7444, 0xB88E58), line((10, 27), (21, 27)), lift=lift)
    doll.part(SKIN, oval(7, 26, 10, 29), oval(21, 26, 24, 29), lift=lift)
    face(doll, lift)
    doll.part(hair, poly((10, 9), (21, 9), (21, 12), (17, 10), (12, 12), (10, 15)), lift=lift)
    doll.part(red, oval(8, 3, 23, 12), poly((21, 8), (26, 11), (24, 15), (21, 11)), lift=lift)
    doll.part(hair, poly((10, 10), (21, 10), (20, 11), (12, 12)), lift=lift)
    return doll.outline()


def elder(lift):
    """He has a hat of straw, a white beard, and a stick."""
    doll = Doll()
    straw, coat = (0x7A5420, 0xA87C34, 0xD4A850, 0xF4D888), (0x2C2A40, 0x44425E, 0x605E80, 0x8482A4)
    beard = (0x9A98A4, 0xC4C2C8, 0xE8E6E4, 0xFFFFFF)
    legs(doll, (0x30261C, 0x4A3A2A, 0x66523C, 0x846C50), (0x22140E, 0x40281A, 0x5E3E28, 0x80583A))
    doll.part((0x3A2414, 0x5C3A20, 0x7E5430, 0xA27446), line((26, 21), (26, 44), width=2))
    doll.part(coat, poly((11, 19), (20, 19), (22, 36), (9, 36)))
    doll.part((0x6A3A1C, 0x945428, 0xBC7438, 0xDC9A58), poly((14, 20), (17, 20), (18, 35), (13, 35)))
    doll.part(coat, poly((9, 20), (12, 20), (11, 29), (7, 29)), poly((19, 20), (22, 20), (26, 25), (24, 28)), lift=lift)
    doll.part(SKIN, oval(7, 28, 10, 31), oval(24, 24, 27, 27), lift=lift)
    face(doll, lift)
    doll.part(beard, poly((10, 14), (13, 16), (18, 16), (21, 14), (20, 21), (16, 25), (11, 21)), lift=lift)
    doll.part(beard, poly((9, 9), (11, 9), (11, 14), (9, 14)), poly((20, 9), (22, 9), (22, 14), (20, 14)), lift=lift)
    doll.part(straw, oval(10, 1, 21, 10), lift=lift)
    doll.part(straw, oval(4, 7, 27, 11), lift=lift)
    doll.part(coat, line((10, 7), (21, 7)), lift=lift)
    return doll.outline()


def traveler(lift):
    """She has a long blue cloak and a bag, and looks to the right."""
    doll = Doll()
    blue, gold = (0x14223E, 0x223C66, 0x365C92, 0x5E8CC0), (0x7A5018, 0xAE7C28, 0xDCAE48, 0xF8DC8C)
    hair = (0x2A2028, 0x44343C, 0x665058, 0x8C747A)
    legs(doll, (0x2A2430, 0x403848, 0x5A5064, 0x787086), (0x2E1A10, 0x54321C, 0x7C4E2C, 0xA47244))
    doll.part(blue, poly((11, 18), (20, 18), (26, 39), (5, 40)))
    doll.part((0x6A5C4A, 0x948468, 0xBCAC8A, 0xDED2B0), poly((14, 20), (19, 20), (20, 36), (14, 36)))
    doll.part(
        (0x3E2414, 0x60391F, 0x86542E, 0xAA7646),
        line((13, 20), (20, 30), width=2),
        poly((18, 29), (24, 29), (24, 35), (18, 35)),
    )
    doll.part(blue, poly((11, 19), (15, 19), (13, 38), (5, 40)), lift=0)
    doll.part(gold, line((6, 39), (13, 38)))
    doll.part(hair, oval(8, 4, 23, 17), poly((8, 10), (13, 10), (12, 23), (7, 21)), lift=lift)
    face(doll, lift, turn=1)
    doll.part(hair, poly((9, 6), (21, 5), (22, 11), (19, 9), (15, 11), (11, 12), (10, 16), (9, 14)), lift=lift)
    doll.part(blue, oval(9, 17, 22, 22), lift=lift)
    doll.part(gold, oval(14, 19, 17, 22), lift=lift)
    return doll.outline()


def boy(lift):
    """He carries a basket with bread, and is smaller than the others."""
    doll = Doll()
    hair, shirt = (0x6E3410, 0xA05A1C, 0xD0862E, 0xF4B858), (0x7C6A50, 0xAE9A78, 0xDACBA6, 0xF8EFD2)
    brown = (0x3A2216, 0x5A3824, 0x7E5436, 0xA2764E)
    down = 6
    doll.part(SKIN, poly((12, 38), (14, 38), (14, 42), (12, 42)), poly((17, 38), (19, 38), (19, 42), (17, 42)))
    doll.part(brown, poly((11, 41), (15, 41), (15, 44), (10, 44)), poly((17, 41), (21, 41), (21, 44), (17, 44)))
    doll.part((0x1E3A30, 0x2F5A48, 0x468066, 0x6CA888), poly((11, 30), (20, 30), (21, 39), (10, 39)))
    doll.part(shirt, poly((11, 25), (20, 25), (21, 32), (10, 32)), lift=lift)
    doll.part(
        shirt, poly((9, 26), (11, 25), (11, 32), (8, 32)), poly((20, 25), (22, 26), (24, 31), (21, 33)), lift=lift
    )
    face(doll, lift + down, turn=-1)
    doll.part(
        hair,
        oval(8, 9, 23, 18),
        poly((8, 14), (11, 14), (10, 20), (8, 18)),
        poly((20, 14), (23, 14), (23, 18), (21, 20)),
        lift=lift,
    )
    doll.part(SKIN, poly((11, 16), (20, 16), (20, 18), (11, 18)), lift=lift)
    doll.part(hair, poly((9, 13), (22, 13), (22, 17), (19, 15), (12, 15), (9, 18)), lift=lift)
    doll.part((0x9C5C20, 0xC8853A, 0xE8AE5E, 0xFCD794), oval(15, 28, 20, 33), oval(19, 27, 24, 33), lift=lift)
    doll.part((0x4E3014, 0x78501F, 0xA67A36, 0xCEA258), poly((13, 32), (25, 32), (24, 38), (14, 38)), lift=lift)
    return doll.outline()


def paint_people(output):
    """Two frames for each character, the second one while they breathe in."""
    rows = [np.hstack([person(lift) for person in (miller, elder, traveler, boy)]) for lift in (0, -1)]
    Image.fromarray(np.vstack(rows)).save(output / "people.png", optimize=True)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--density", type=int, default=32)
    parser.add_argument("--output", type=Path, default=Path(__file__).parent / "Images")
    options = parser.parse_args()
    options.output.mkdir(parents=True, exist_ok=True)
    painter = Painter(options.density, options.output)
    for paint in ("wood", "slate", "stone", "rock", "bark", "grass", "ground", "leaves", "props", "water"):
        getattr(painter, paint)()
    paint_people(options.output)


main()
