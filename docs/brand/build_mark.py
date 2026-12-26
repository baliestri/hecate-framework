"""Builds the head used in the logo, out of boxes like the avatars, and renders it on a transparent background."""

import math
import sys
from pathlib import Path

import bpy
from mathutils import Matrix, Vector

ROOT = Path(__file__).resolve().parents[2]

# Blender does not add other directories to the path.
sys.dont_write_bytecode = True
sys.path.insert(0, str(Path(__file__).resolve().parent))

from blocks import material, model

SIZE = 1024
YAW = math.radians(-24)
ELEVATION = math.radians(14)


def mirrored(boxes):
    """The given boxes and their reflections on the other side of the face."""
    return boxes + [((-high[0], *low[1:]), (-low[0], *high[1:]), surface) for low, high, surface in boxes]


def gem(name, center, radius, height, surface):
    """A long octahedron, like the stone of an earring."""
    x, y, z = center
    corners = [(radius, 0, 0), (0, 0, radius), (-radius, 0, 0), (0, 0, -radius)]
    points = [(x + a, y + b + height * 0.15, z + c) for a, b, c in corners]
    points += [(x, y + height * 0.5, z), (x, y - height * 0.5, z)]
    faces = [face for i in range(4) for face in ((i, 4, (i + 1) % 4), ((i + 1) % 4, 5, i))]
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata([(a, -c, b) for a, b, c in points], [], faces)
    mesh.materials.append(surface)
    bpy.context.scene.collection.objects.link(bpy.data.objects.new(name, mesh))


def build():
    skin = material("Skin", "FBDDC2")
    skin_dark = material("SkinDark", "E0A58A")
    hair = material("Hair", "F2ECEB")
    hair_dark = material("HairDark", "D6CCD1")
    white = material("White", "FFFFFF")
    ruby = material("Ruby", "C5303F")
    ruby_dark = material("RubyDark", "5E1424")
    amber = material("Amber", "FFB765")
    lash = material("Lash", "2A2028")
    brow = material("Brow", "9A8580")
    blush = material("Blush", "F2A796")
    mouth = material("Mouth", "8A4038")
    gold = material("Gold", "D9A94A")
    sapphire = material("Sapphire", "2450E0")

    head = [
        ((-0.5, 0.14, -0.45), (0.5, 1.0, 0.45), skin),
        ((-0.41, 0.0, -0.4), (0.41, 0.16, 0.45), skin),
        ((-0.27, -0.09, -0.35), (0.27, 0.02, 0.45), skin),
    ]
    model("Head", head, 0.012)

    eyes = [
        ((0.1, 0.28, 0.45), (0.36, 0.56, 0.462), white),
        ((0.13, 0.28, 0.462), (0.31, 0.55, 0.474), ruby),
        ((0.13, 0.28, 0.474), (0.31, 0.36, 0.48), amber),
        ((0.185, 0.36, 0.474), (0.255, 0.49, 0.48), ruby_dark),
        ((0.08, 0.55, 0.45), (0.38, 0.6, 0.5), lash),
        ((0.37, 0.52, 0.45), (0.42, 0.64, 0.49), lash),
        ((0.12, 0.665, 0.45), (0.33, 0.695, 0.47), brow),
        ((0.3, 0.18, 0.45), (0.42, 0.23, 0.458), blush),
        ((0.07, 0.125, 0.45), (0.11, 0.155, 0.464), mouth),
    ]
    face = mirrored(eyes)
    face += [((x, 0.46, 0.48), (x + 0.06, 0.52, 0.486), white) for x in (-0.3, 0.14)]
    face += [((-0.08, 0.1, 0.45), (0.08, 0.13, 0.464), mouth), ((-0.025, 0.22, 0.45), (0.025, 0.26, 0.475), skin_dark)]
    model("Face", face, 0.004)

    ears = [
        ((0.5, 0.3, -0.08), (0.7, 0.54, 0.08), skin),
        ((0.68, 0.37, -0.1), (0.87, 0.58, 0.05), skin),
        ((0.85, 0.45, -0.12), (1.03, 0.62, 0.02), skin),
        ((1.01, 0.53, -0.14), (1.18, 0.65, -0.02), skin),
        ((0.62, 0.39, 0.04), (0.84, 0.5, 0.09), skin_dark),
    ]
    model("Ears", mirrored(ears), 0.012)

    sides = [
        ((0.49, 0.56, -0.44), (0.6, 1.1, 0.4), hair),
        ((0.49, 0.48, -0.02), (0.625, 1.06, 0.17), hair),
        ((0.44, 0.4, 0.34), (0.615, 1.08, 0.56), hair),
        ((0.46, 0.08, 0.36), (0.6, 0.42, 0.53), hair),
        ((0.49, -0.1, 0.37), (0.64, 0.12, 0.51), hair),
        ((0.55, -0.2, 0.385), (0.7, -0.05, 0.495), hair),
        ((0.63, -0.26, 0.4), (0.78, -0.15, 0.48), hair),
        ((0.46, 0.06, -0.55), (0.64, 0.6, -0.16), hair_dark),
        ((0.5, -0.12, -0.53), (0.7, 0.1, -0.2), hair_dark),
        ((0.58, -0.22, -0.5), (0.79, -0.08, -0.24), hair),
        ((0.7, -0.27, -0.46), (0.9, -0.17, -0.28), hair),
    ]
    locks = mirrored(sides)
    locks += [
        ((-0.58, 1.0, -0.56), (0.58, 1.13, 0.52), hair),
        ((-0.5, 1.11, -0.48), (0.5, 1.2, 0.44), hair),
        ((-0.36, 1.18, -0.34), (0.36, 1.25, 0.28), hair),
        ((-0.57, -0.2, -0.61), (0.57, 1.06, -0.42), hair_dark),
    ]
    # The fringe parts to one side and leaves the forehead in sight.
    fringe = [(-0.46, 0.6), (-0.35, 0.7), (-0.24, 0.8), (-0.13, 0.89), (-0.02, 0.86), (0.09, 0.79), (0.2, 0.7)]
    fringe += [(0.31, 0.62)]
    for index, (x, low) in enumerate(fringe):
        top, depth, surface = (1.11, 0.575, hair) if index % 2 else (1.07, 0.55, hair_dark)
        locks.append(((x, low, 0.43), (x + 0.115, top, depth), surface))
    model("Hair", locks, 0.014)

    model("Hooks", mirrored([((0.6, 0.18, 0.08), (0.64, 0.3, 0.12), gold)]), 0.006)
    for side in (-1, 1):
        gem(f"Earring{side}", (side * 0.62, 0.05, 0.1), 0.085, 0.3, sapphire)


def light(name, energy, angle, direction, color):
    data = bpy.data.lights.new(name, "SUN")
    data.energy, data.angle, data.color = energy, angle, color
    result = bpy.data.objects.new(name, data)
    result.rotation_euler = Vector(direction).to_track_quat("Z", "Y").to_euler()
    bpy.context.scene.collection.objects.link(result)


def render(path):
    scene = bpy.context.scene
    camera = bpy.data.cameras.new("Camera")
    camera.type = "ORTHO"
    camera.ortho_scale = 2.35
    view = bpy.data.objects.new("Camera", camera)
    toward = Vector((math.sin(YAW) * math.cos(ELEVATION), -math.cos(YAW) * math.cos(ELEVATION), math.sin(ELEVATION)))
    place = Matrix.Translation(Vector((0, 0, 0.47)) + toward * 10)
    view.matrix_world = place @ toward.to_track_quat("Z", "Y").to_matrix().to_4x4()
    scene.collection.objects.link(view)
    scene.camera = view

    light("Sun", 2.25, 0.15, (-0.45, -0.75, 0.9), (1.0, 0.95, 0.88))
    light("Rim", 0.8, 0.3, (0.9, -0.2, 0.3), (0.75, 0.82, 1.0))
    scene.world = bpy.data.worlds.new("World")
    scene.world.use_nodes = True
    background = next(node for node in scene.world.node_tree.nodes if node.type == "BACKGROUND")
    background.inputs["Color"].default_value = (0.72, 0.76, 1.0, 1.0)
    background.inputs["Strength"].default_value = 0.55

    scene.render.engine = "CYCLES"
    scene.cycles.samples = 96
    scene.view_settings.view_transform = "Standard"
    scene.render.film_transparent = True
    scene.render.resolution_x = scene.render.resolution_y = SIZE
    scene.render.filepath = str(path)
    bpy.ops.render.render(write_still=True)


def main():
    directory = Path(sys.argv[sys.argv.index("--") + 1])
    bpy.ops.wm.read_factory_settings(use_empty=True)
    build()
    render(directory / "mark.png")
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=str(directory / "mark.blend"))


main()
