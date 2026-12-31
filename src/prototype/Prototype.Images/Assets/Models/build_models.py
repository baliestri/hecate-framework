"""Builds the models of the showcase, whose images come from build_images.py. Coordinates are in game space: X right,
Y up, Z toward the camera. A coordinate of an image is in its pixels, from the top left."""

import sys
from pathlib import Path

import bpy

# Everything has the same number of pixels in a meter.
DENSITY = 12


def material(name, image, interpolation, cutoff=None):
    """Creates a material that shows an image. With a cutoff, what has less alpha than it does not appear."""
    result = bpy.data.materials.new(name)
    result.use_nodes = True
    nodes, links = result.node_tree.nodes, result.node_tree.links
    shader = next(node for node in nodes if node.type == "BSDF_PRINCIPLED")
    texture = nodes.new("ShaderNodeTexImage")
    texture.image, texture.interpolation = image, interpolation
    links.new(texture.outputs["Color"], shader.inputs["Base Color"])
    if cutoff is not None:
        # The exporter turns this pair of nodes into a mask: 1 - (alpha < cutoff).
        hidden, shown = nodes.new("ShaderNodeMath"), nodes.new("ShaderNodeMath")
        hidden.operation, hidden.inputs[1].default_value = "LESS_THAN", cutoff
        shown.operation, shown.inputs[0].default_value = "SUBTRACT", 1
        links.new(texture.outputs["Alpha"], hidden.inputs[0])
        links.new(hidden.outputs[0], shown.inputs[1])
        links.new(shown.outputs[0], shader.inputs["Alpha"])
    return result


def model(name, faces, surface, size):
    """Creates one object from faces, which are lists of (position, pixel) in the counterclockwise order."""
    mesh = bpy.data.meshes.new(name)
    points = [point for face in faces for point in face]
    ends = [sum(len(face) for face in faces[:index]) for index in range(len(faces))]
    mesh.from_pydata(
        [(x, -z, y) for (x, y, z), _ in points],
        [],
        [list(range(start, start + len(face))) for start, face in zip(ends, faces)],
    )
    layer = mesh.uv_layers.new(name="Image")
    for loop in mesh.loops:
        x, y = points[loop.vertex_index][1]
        layer.data[loop.index].uv = (x / size[0], 1 - y / size[1])
    mesh.materials.append(surface)
    mesh.update()
    result = bpy.data.objects.new(name, mesh)
    bpy.context.scene.collection.objects.link(result)


def quad(corners, area):
    """A face with four corners, from the bottom left, and the pixels of the image that it shows."""
    left, top, width, height = area
    pixels = [
        (left, top + height),
        (left + width, top + height),
        (left + width, top),
        (left, top),
    ]
    return list(zip(corners, pixels))


def house():
    """Walls of three by two meters, and a roof that goes beyond them. Every face is a part of the same image."""
    half, wall, top = 1.5, 2.0, 2.0 + 17 / DENSITY
    faces = []
    for turn, area in enumerate(((1, 1, 36, 24), (39, 1, 36, 24), (1, 1, 36, 24), (39, 1, 36, 24))):
        bottom = [
            (-half, 0, half),
            (half, 0, half),
            (half, wall, half),
            (-half, wall, half),
        ]
        faces.append(quad([rotate(point, turn) for point in bottom], area))
    for turn in (0, 2):
        corners = [(-half, wall, half), (half, wall, half), (0, top, half)]
        faces.append([(rotate(point, turn), pixel) for point, pixel in zip(corners, [(77, 18), (113, 18), (95, 1)])])
    # The roof goes from below the walls to above them, and has two sides because its edges can be seen from below.
    slope, end = (top - wall) / half, 1.75
    low = top + 0.05 - slope * end
    for turn in (0, 2):
        up = [
            (end, low, end),
            (end, low, -end),
            (0, top + 0.05, -end),
            (0, top + 0.05, end),
        ]
        faces.append(quad([rotate(point, turn) for point in up], (1, 27, 42, 27)))
        down = [
            (end, low - 0.12, -end),
            (end, low - 0.12, end),
            (0, top - 0.07, end),
            (0, top - 0.07, -end),
        ]
        faces.append(quad([rotate(point, turn) for point in down], (45, 27, 42, 3)))
        side = [
            (end, low - 0.12, end),
            (end, low - 0.12, -end),
            (end, low, -end),
            (end, low, end),
        ]
        faces.append(quad([rotate(point, turn) for point in side], (45, 27, 42, 3)))
        for z in (end, -end):
            gable = [
                (0, top - 0.07, z),
                (end, low - 0.12, z),
                (end, low, z),
                (0, top + 0.05, z),
            ]
            gable = gable if z > 0 else [gable[1], gable[0], gable[3], gable[2]]
            faces.append(quad([rotate(point, turn) for point in gable], (45, 27, 21, 3)))
    return faces


def rotate(point, quarters):
    """Turns a point around the vertical axis."""
    x, y, z = point
    for _ in range(quarters):
        x, z = z, -x
    return x, y, z


def fence(length):
    """One face for each side. The image repeats along it, and has a margin at the top and at the bottom."""
    half, height = length / 2, 14 / DENSITY
    area = (0, 1, length * DENSITY, 14)
    front = [(-half, 0, 0), (half, 0, 0), (half, height, 0), (-half, height, 0)]
    return [quad(front, area), quad([front[1], front[0], front[3], front[2]], area)]


def main():
    directory = Path(sys.argv[sys.argv.index("--") + 1])
    bpy.ops.wm.read_factory_settings(use_empty=True)
    images = {name: bpy.data.images.load(str(directory / f"{name}.png")) for name in ("house", "fence")}
    for prefix, interpolation in (("", "Closest"), ("Smooth", "Linear")):
        paint = material(f"{prefix}Paint", images["house"], interpolation)
        model(f"{prefix}House", house(), paint, (128, 64))
        posts = material(f"{prefix}Posts", images["fence"], interpolation, 0.5)
        model(f"{prefix}Fence", fence(4), posts, (16, 16))
    for image in images.values():
        image.pack()
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=str(directory / "models.blend"))
    bpy.ops.export_scene.gltf(filepath=str(directory / "models.glb"), export_format="GLB", export_yup=True)


main()
