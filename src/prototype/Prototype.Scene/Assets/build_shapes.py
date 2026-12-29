"""Builds the shapes of the scene showcase. Coordinates are in game space: X right, Y up, Z toward the camera."""

import sys
from pathlib import Path

import bpy


def linear(channel):
    return channel / 12.92 if channel <= 0.04045 else ((channel + 0.055) / 1.055) ** 2.4


def material(name, code, emission=0.0):
    color = [linear(int(code[i : i + 2], 16) / 255) for i in (0, 2, 4)] + [1.0]
    result = bpy.data.materials.new(name)
    result.use_nodes = True
    shader = next(node for node in result.node_tree.nodes if node.type == "BSDF_PRINCIPLED")
    shader.inputs["Base Color"].default_value = color
    shader.inputs["Emission Color"].default_value = color
    shader.inputs["Emission Strength"].default_value = emission
    return result


def shape(name, boxes, surface, place=(0, 0, 0), parent=None):
    """Creates one object from (minimum, maximum) boxes. The place is relative to the parent."""
    vertices, faces = [], []
    for low, high in boxes:
        start = len(vertices)
        for x in (low[0], high[0]):
            for y in (-high[2], -low[2]):
                for z in (low[1], high[1]):
                    vertices.append((x, y, z))
        for face in ((0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)):
            faces.append([start + index for index in face])
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(vertices, [], faces)
    mesh.materials.append(surface)
    mesh.update()
    result = bpy.data.objects.new(name, mesh)
    result.location = (place[0], -place[2], place[1])
    result.parent = parent
    bpy.context.scene.collection.objects.link(result)
    modifier = result.modifiers.new("Bevel", "BEVEL")
    modifier.width = 0.03
    modifier.segments = 2
    return result


def frame(half, width, height):
    """Returns the four boxes of a square frame around the origin."""
    inner = half - width
    return [
        ((-half, 0, -half), (half, height, -inner)),
        ((-half, 0, inner), (half, height, half)),
        ((-half, 0, -inner), (-inner, height, inner)),
        ((inner, 0, -inner), (half, height, inner)),
    ]


def build():
    """Returns the shapes of each file."""
    stone = material("Stone", "8C8F99")
    clay = material("Clay", "C2543B")
    glow = material("Glow", "FFC46B", 3.0)

    # These stay where they are. Each ring belongs to another shape, so its place is relative to it.
    board = shape("Board", [((-6, -0.4, -6), (6, 0, 6))], stone)
    tower = shape("Tower", [((-0.4, 0, -0.4), (0.4, 2.6, 0.4))], clay, (-5.2, 0, -5.2))
    tower_ring = shape("Tower_Ring", frame(0.75, 0.15, 0.2), glow, (0, 2, 0), tower)
    pillars = [((side - 0.3, 0, -0.3), (side + 0.3, 2.4, 0.3)) for side in (-1.5, 1.5)]
    arch = shape("Arch", [*pillars, ((-2.1, 2.4, -0.35), (2.1, 2.9, 0.35))], clay, (0, 0, -5.2))
    arch_ring = shape("Arch_Ring", frame(0.6, 0.12, 0.2), glow, (0, 1.2, 0), arch)

    # The program copies these, so they are at the origin.
    block = shape("Block", [((-0.45, -1.2, -0.45), (0.45, 0.2, 0.45))], material("White", "FFFFFF"))
    marker = shape("Marker", frame(0.5, 0.06, 0.04), material("Mint", "5FD9B4", 1.5))
    return {"board": [board], "blocks": [block, marker], "tower": [tower, tower_ring], "arch": [arch, arch_ring]}


def export(path, shapes):
    for item in bpy.context.scene.collection.objects:
        item.select_set(item in shapes)
    bpy.ops.export_scene.gltf(
        filepath=str(path), export_format="GLB", export_apply=True, export_yup=True, use_selection=True
    )


def main():
    directory = Path(sys.argv[sys.argv.index("--") + 1])
    bpy.ops.wm.read_factory_settings(use_empty=True)
    files = build()
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=str(directory / "shapes.blend"))
    for name, shapes in files.items():
        export(directory / f"{name}.glb", shapes)


main()
