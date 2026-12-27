"""Builds the puppet of the animation showcase. Coordinates are in game space, with the puppet facing positive Z."""

import math
import sys
from pathlib import Path

import bpy
from mathutils import Matrix, Vector

FRAMES_PER_SECOND = 30

# Each bone has its parent and the point that it turns around.
BONES = {
    "Hips": (None, (0.0, 1.5, 0.0)),
    "Body": ("Hips", (0.0, 1.6, 0.0)),
    "Head": ("Body", (0.0, 2.6, 0.0)),
    "Arm_Left": ("Body", (0.6, 2.4, 0.0)),
    "Arm_Right": ("Body", (-0.6, 2.4, 0.0)),
    "Leg_Left": ("Hips", (0.25, 1.4, 0.0)),
    "Leg_Right": ("Hips", (-0.25, 1.4, 0.0)),
}


def to_blender(point):
    return Vector((point[0], -point[2], point[1]))


def linear(channel):
    return channel / 12.92 if channel <= 0.04045 else ((channel + 0.055) / 1.055) ** 2.4


def material(name, code):
    result = bpy.data.materials.new(name)
    result.use_nodes = True
    shader = next(node for node in result.node_tree.nodes if node.type == "BSDF_PRINCIPLED")
    shader.inputs["Base Color"].default_value = [linear(int(code[i : i + 2], 16) / 255) for i in (0, 2, 4)] + [1.0]
    return result


def box(name, low, high, surface, bevel=0.05):
    vertices = [(x, y, z) for x in (low[0], high[0]) for y in (-high[2], -low[2]) for z in (low[1], high[1])]
    faces = [(0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)]
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(vertices, [], faces)
    mesh.materials.append(surface)
    mesh.update()
    result = bpy.data.objects.new(name, mesh)
    bpy.context.scene.collection.objects.link(result)
    modifier = result.modifiers.new("Bevel", "BEVEL")
    modifier.width = bevel
    modifier.segments = 2
    return result


def build_rig():
    data = bpy.data.armatures.new("Rig")
    rig = bpy.data.objects.new("Puppet", data)
    bpy.context.scene.collection.objects.link(rig)
    bpy.context.view_layer.objects.active = rig
    bpy.ops.object.mode_set(mode="EDIT")
    for name, (parent, position) in BONES.items():
        bone = data.edit_bones.new(name)
        bone.head = to_blender(position)
        bone.tail = bone.head + Vector((0, 0.2, 0))  # Aligned with the axes: local X swings limbs, local Z is up.
        bone.roll = 0
        if parent:
            bone.parent = data.edit_bones[parent]
    bpy.ops.object.mode_set(mode="OBJECT")
    return rig


def build_blocks(rig):
    """Every block follows one bone and keeps its shape, because the framework has no skinning."""
    wood = material("Wood", "D9A66B")
    dark = material("Dark", "8A5A34")

    def attach(name, bone, low, high, surface):
        block = box(name, low, high, surface)
        block.parent, block.parent_type, block.parent_bone = rig, "BONE", bone
        bpy.context.view_layer.update()
        block.matrix_world = Matrix.Identity(4)

    attach("Hips_Block", "Hips", (-0.4, 1.35, -0.22), (0.4, 1.6, 0.22), dark)
    attach("Body_Block", "Body", (-0.45, 1.65, -0.25), (0.45, 2.5, 0.25), wood)
    attach("Head_Block", "Head", (-0.3, 2.6, -0.3), (0.3, 3.2, 0.3), wood)
    attach("Nose_Block", "Head", (-0.07, 2.8, 0.28), (0.07, 2.94, 0.45), dark)
    for side, sign in (("Left", 1), ("Right", -1)):
        low, high = sorted((sign * 0.5, sign * 0.75))
        attach(f"Arm_{side}_Block", f"Arm_{side}", (low, 1.4, -0.13), (high, 2.5, 0.13), dark)
        low, high = sorted((sign * 0.1, sign * 0.4))
        attach(f"Leg_{side}_Block", f"Leg_{side}", (low, 0.0, -0.15), (high, 1.35, 0.15), wood)


def add_clip(rig, name, seconds, pose):
    """pose(phase) returns, for a phase from 0 to 1, a map of bone to (swing, rise, side)."""
    rig.animation_data_create()
    rig.animation_data.action = bpy.data.actions.new(name)
    rig.animation_data.action.use_fake_user = True
    frames = round(seconds * FRAMES_PER_SECOND)
    for frame in range(frames + 1):
        values = pose(frame / frames)
        for bone in rig.pose.bones:
            swing, rise, side = values.get(bone.name, (0.0, 0.0, 0.0))
            bone.rotation_mode = "XYZ"
            bone.rotation_euler = (swing, side, 0)
            bone.location = (0, 0, rise)
            bone.keyframe_insert("rotation_euler", frame=frame)
            bone.keyframe_insert("location", frame=frame)


# Each clip ends in the pose that it starts with, so that it repeats without a jump.
def idle(phase):
    breath = math.sin(phase * math.tau)
    return {
        "Body": (0.0, 0.02 * breath, 0.0),
        "Arm_Left": (0.0, 0.0, -0.06 - 0.03 * breath),
        "Arm_Right": (0.0, 0.0, 0.06 + 0.03 * breath),
    }


def walk(phase):
    swing = math.sin(phase * math.tau)
    return {
        "Hips": (0.0, -0.06 * abs(swing), 0.0),
        "Body": (0.06, 0.0, 0.0),
        "Arm_Left": (-0.6 * swing, 0.0, 0.0),
        "Arm_Right": (0.6 * swing, 0.0, 0.0),
        "Leg_Left": (0.55 * swing, 0.0, 0.0),
        "Leg_Right": (-0.55 * swing, 0.0, 0.0),
    }


def jump(phase):
    height = max(0.0, math.sin(phase * math.tau))
    return {
        "Hips": (0.0, 0.8 * height, 0.0),
        "Arm_Left": (0.0, 0.0, -2.2 * height),
        "Arm_Right": (0.0, 0.0, 2.2 * height),
        "Leg_Left": (0.0, 0.0, -0.4 * height),
        "Leg_Right": (0.0, 0.0, 0.4 * height),
    }


def wave(phase):
    return {
        "Head": (0.0, 0.0, 0.12),
        "Arm_Right": (0.0, 0.0, 2.45 + 0.35 * math.sin(phase * 2 * math.tau)),
    }


def main():
    directory = Path(sys.argv[sys.argv.index("--") + 1])
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.scene.render.fps = FRAMES_PER_SECOND
    rig = build_rig()
    build_blocks(rig)
    box("Stand", (-1.0, -0.25, -1.0), (1.0, 0.0, 1.0), material("White", "FFFFFF"))
    add_clip(rig, "Idle", 2.0, idle)
    add_clip(rig, "Walk", 0.8, walk)
    add_clip(rig, "Jump", 1.2, jump)
    add_clip(rig, "Wave", 1.0, wave)
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=str(directory / "puppet.blend"))
    bpy.ops.export_scene.gltf(
        filepath=str(directory / "puppet.glb"),
        export_format="GLB",
        export_apply=True,
        export_yup=True,
        export_animation_mode="ACTIONS",
    )


main()
