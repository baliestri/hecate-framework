"""Builds the head used in the logo, out of boxes, and renders it on a transparent background."""

import math
import sys
from pathlib import Path

import bpy
from mathutils import Matrix, Vector

# Blender does not add the directory of the script to the path.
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
    """A long octahedron, like the stone of a pendant."""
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
    skin = material("Skin", "F3E3E2")
    skin_dark = material("SkinDark", "D2B2B6")
    hair = material("Hair", "F4F2F6")
    hair_dark = material("HairDark", "CBC6D4")
    white = material("White", "FFFFFF")
    ruby = material("Ruby", "C01426")
    ruby_dark = material("RubyDark", "4A0712")
    pupil = material("Pupil", "FF2A3C", 0.6)
    black = material("Black", "17121B")
    ribbon = material("Ribbon", "2A2232")
    shadow = material("Shadow", "8A5A70")
    brow = material("Brow", "8D8494")
    lips = material("Lips", "4E1224")
    silver = material("Silver", "C9CCD6")

    head = [
        ((-0.5, 0.14, -0.45), (0.5, 1.0, 0.45), skin),
        ((-0.41, 0.0, -0.4), (0.41, 0.16, 0.45), skin),
        ((-0.27, -0.09, -0.35), (0.27, 0.02, 0.45), skin),
        ((-0.17, -0.3, -0.25), (0.17, -0.06, 0.2), skin_dark),
    ]
    model("Head", head, 0.012)

    eyes = [
        ((0.1, 0.29, 0.45), (0.36, 0.53, 0.462), white),
        ((0.13, 0.29, 0.462), (0.32, 0.53, 0.474), ruby),
        ((0.13, 0.45, 0.474), (0.32, 0.53, 0.478), ruby_dark),
        ((0.19, 0.34, 0.474), (0.26, 0.46, 0.482), pupil),
        # Upper lid, and the liner that ends in a wing.
        ((0.07, 0.52, 0.45), (0.39, 0.59, 0.5), black),
        ((0.35, 0.55, 0.45), (0.43, 0.63, 0.495), black),
        ((0.41, 0.6, 0.45), (0.47, 0.66, 0.49), black),
        ((0.1, 0.265, 0.45), (0.37, 0.29, 0.47), black),
        ((0.34, 0.29, 0.45), (0.39, 0.36, 0.47), black),
        ((0.1, 0.59, 0.45), (0.35, 0.625, 0.458), shadow),
        ((0.12, 0.665, 0.45), (0.34, 0.69, 0.47), brow),
    ]
    face = mirrored(eyes)
    face += [((x, 0.43, 0.482), (x + 0.05, 0.48, 0.488), white) for x in (-0.3, 0.14)]
    face += [
        ((-0.1, 0.105, 0.45), (0.1, 0.14, 0.47), lips),
        ((-0.065, 0.07, 0.45), (0.065, 0.105, 0.47), lips),
        ((-0.025, 0.22, 0.45), (0.025, 0.26, 0.475), skin_dark),
        ((0.27, 0.16, 0.45), (0.3, 0.19, 0.458), black),
    ]
    model("Face", face, 0.004)

    # A hime cut: the locks at the cheeks and at the back end in straight lines.
    sides = [
        ((0.49, 0.5, -0.44), (0.6, 1.1, 0.4), hair),
        ((0.44, 0.13, 0.34), (0.615, 1.08, 0.56), hair),
        ((0.505, 0.13, 0.2), (0.605, 0.72, 0.36), hair_dark),
        ((0.47, -0.36, -0.55), (0.66, 0.8, -0.14), hair),
        ((0.52, -0.42, -0.48), (0.63, -0.34, -0.22), hair_dark),
    ]
    locks = mirrored(sides)
    locks += [
        ((-0.58, 1.0, -0.56), (0.58, 1.13, 0.52), hair),
        ((-0.5, 1.11, -0.48), (0.5, 1.2, 0.44), hair),
        ((-0.36, 1.18, -0.34), (0.36, 1.25, 0.28), hair),
        ((-0.6, -0.38, -0.62), (0.6, 1.06, -0.42), hair_dark),
    ]
    # A blunt fringe that covers the top of the brows.
    for index in range(8):
        x = -0.46 + index * 0.115
        top, depth, surface = (1.11, 0.575, hair) if index % 2 else (1.07, 0.55, hair_dark)
        low = 0.665 if index % 2 else 0.685
        locks.append(((x, low, 0.43), (x + 0.115, top, depth), surface))
    model("Hair", locks, 0.014)

    # A bow on one side of the head and two clips on the other. The loops widen away from the knot.
    bow = [
        ((0.45, 0.93, 0.54), (0.55, 1.05, 0.64), ribbon),
        ((0.39, 0.94, 0.55), (0.45, 1.04, 0.61), black),
        ((0.31, 0.9, 0.55), (0.39, 1.08, 0.61), black),
        ((0.25, 0.87, 0.55), (0.31, 1.11, 0.61), black),
        ((0.55, 0.94, 0.55), (0.61, 1.04, 0.61), black),
        ((0.61, 0.9, 0.55), (0.69, 1.08, 0.61), black),
        ((0.69, 0.87, 0.55), (0.75, 1.11, 0.61), black),
        ((0.43, 0.78, 0.57), (0.49, 0.93, 0.61), black),
        ((0.39, 0.66, 0.57), (0.45, 0.8, 0.61), black),
        ((0.52, 0.78, 0.57), (0.58, 0.93, 0.61), ribbon),
        ((0.56, 0.66, 0.57), (0.62, 0.8, 0.61), ribbon),
    ]
    model("Bow", bow, 0.01)
    clips = [((-0.6, low, 0.56), (-0.38, low + 0.045, 0.6), black) for low in (0.82, 0.91)]
    model("Clips", clips, 0.006)

    choker = [
        ((-0.19, -0.24, -0.27), (0.19, -0.13, 0.22), black),
        ((-0.06, -0.29, 0.22), (0.06, -0.26, 0.25), silver),
        ((-0.06, -0.21, 0.22), (0.06, -0.18, 0.25), silver),
        ((-0.09, -0.26, 0.22), (-0.06, -0.21, 0.25), silver),
        ((0.06, -0.26, 0.22), (0.09, -0.21, 0.25), silver),
        ((-0.3, -0.38, -0.3), (0.3, -0.29, 0.24), ribbon),
    ]
    model("Choker", choker, 0.006)

    chains = [((0.615, 0.12, 0.47), (0.645, 0.22, 0.5), silver)]
    model("Chains", mirrored(chains), 0.004)
    for side in (-1, 1):
        gem(f"Earring{side}", (side * 0.63, 0.0, 0.485), 0.06, 0.24, ruby)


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
    place = Matrix.Translation(Vector((0, 0, 0.44)) + toward * 10)
    view.matrix_world = place @ toward.to_track_quat("Z", "Y").to_matrix().to_4x4()
    scene.collection.objects.link(view)
    scene.camera = view

    light("Sun", 2.25, 0.15, (-0.45, -0.75, 0.9), (1.0, 0.95, 0.88))
    light("Rim", 0.8, 0.3, (0.9, -0.2, 0.3), (0.75, 0.82, 1.0))
    scene.world = bpy.data.worlds.new("World")
    scene.world.use_nodes = True
    background = next(node for node in scene.world.node_tree.nodes if node.type == "BACKGROUND")
    background.inputs["Color"].default_value = (0.72, 0.76, 1.0, 1.0)
    background.inputs["Strength"].default_value = 0.5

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
