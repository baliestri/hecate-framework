"""Shared helpers to model with boxes. Coordinates are in game space: X right, Y up, Z toward the south wall."""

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


def model(name, boxes, bevel=0.025):
    """Creates one object from (minimum, maximum, material) boxes, all in game space."""
    vertices, faces, slots, materials = [], [], [], []
    for low, high, surface in boxes:
        if surface not in materials:
            materials.append(surface)
        start = len(vertices)
        for x in (low[0], high[0]):
            for y in (-high[2], -low[2]):
                for z in (low[1], high[1]):
                    vertices.append((x, y, z))
        for face in ((0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)):
            faces.append([start + index for index in face])
            slots.append(materials.index(surface))
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(vertices, [], faces)
    for surface in materials:
        mesh.materials.append(surface)
    mesh.polygons.foreach_set("material_index", slots)
    mesh.update()
    result = bpy.data.objects.new(name, mesh)
    bpy.context.scene.collection.objects.link(result)
    modifier = result.modifiers.new("Bevel", "BEVEL")
    modifier.width = bevel
    modifier.segments = 1
    return result


def save(directory, name):
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=str(directory / f"{name}.blend"))
    bpy.ops.export_scene.gltf(
        filepath=str(directory / f"{name}.glb"),
        export_format="GLB",
        export_apply=True,
        export_yup=True,
        export_animation_mode="ACTIONS",
    )
