"""Build the MEHR axis-validation asset and export it as GLB.

Runs headless:
    blender --background --factory-startup --python build_axis_test_asset.py -- --out out.glb --report report.json

The asset is deliberately trivial geometry: six asymmetric axis bars with tip markers,
an origin cube and a one-metre reference bar. It exists only to prove that the Blender to
Unity interchange preserves MEHR-CS-1 orientation and metric scale. It contains no
anatomical geometry.

Blender frame used here (Blender is right-handed, Z up):
    +Z = superior      -Z = inferior
    +Y = anterior      -Y = posterior
    +X = patient LEFT  -X = patient RIGHT
"""

import hashlib
import json
import os
import sys

import bpy


AXES = [
    # name, direction, length in metres
    ("SUPERIOR", (0.0, 0.0, 1.0), 0.60),
    ("INFERIOR", (0.0, 0.0, -1.0), 0.30),
    ("ANTERIOR", (0.0, 1.0, 0.0), 0.40),
    ("POSTERIOR", (0.0, -1.0, 0.0), 0.20),
    ("LEFT", (1.0, 0.0, 0.0), 0.45),
    ("RIGHT", (-1.0, 0.0, 0.0), 0.35),
]

BAR_THICKNESS = 0.02
TIP_SIZE = 0.04
ORIGIN_SIZE = 0.10
SCALE_BAR_LENGTH = 1.0


def parse_args():
    argv = sys.argv
    argv = argv[argv.index("--") + 1:] if "--" in argv else []
    out = "mehr-axis-test.glb"
    report = "blender-report.json"
    for i, arg in enumerate(argv):
        if arg == "--out" and i + 1 < len(argv):
            out = argv[i + 1]
        if arg == "--report" and i + 1 < len(argv):
            report = argv[i + 1]
    return out, report


def reset_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.unit_settings.system = "METRIC"
    scene.unit_settings.scale_length = 1.0
    scene.unit_settings.length_unit = "METERS"
    scene["mehr_convention"] = "MEHR-CS-1"
    scene["mehr_units"] = "metres"
    scene["mehr_up_axis"] = "+Z (Blender)"
    scene["mehr_anatomical_axes"] = "+Z superior, +Y anterior, +X patient left"
    return scene


def as_text(value):
    """Blender exposes some build values as bytes; JSON needs text."""
    if isinstance(value, bytes):
        return value.decode("utf-8", "replace")
    return str(value)


def add_box(name, location, size, role, material):
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=location)
    obj = bpy.context.active_object
    obj.name = name
    obj.data.name = name + "_mesh"
    obj.scale = size
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    obj.data.materials.append(material)
    obj["mehr_anatomical_role"] = role
    obj["mehr_units"] = "metres"
    obj["mehr_convention"] = "MEHR-CS-1"
    return obj


def add_bar(name, direction, length, role, material):
    axis_index = max(range(3), key=lambda i: abs(direction[i]))
    size = [BAR_THICKNESS, BAR_THICKNESS, BAR_THICKNESS]
    size[axis_index] = length
    centre = tuple(component * length / 2.0 for component in direction)
    return add_box(name, centre, tuple(size), role, material)


def make_material(name, colour):
    material = bpy.data.materials.new(name)
    material.use_nodes = True
    principled = material.node_tree.nodes.get("Principled BSDF")
    if principled is not None:
        principled.inputs["Base Color"].default_value = colour
        principled.inputs["Roughness"].default_value = 0.6
    return material


def export_glb(path):
    """Call the glTF exporter with only the options this Blender build understands."""
    operator = bpy.ops.export_scene.gltf
    available = set(operator.get_rna_type().properties.keys())
    wanted = {
        "filepath": path,
        "export_format": "GLB",
        "export_yup": True,
        "export_apply": True,
        "export_extras": True,
        "export_cameras": False,
        "export_lights": False,
        "export_animations": False,
        "export_skins": False,
        "export_morph": False,
        "export_texcoords": False,
        "export_normals": True,
        "export_materials": "EXPORT",
        "use_selection": False,
        "use_visible": False,
    }
    kwargs = {key: value for key, value in wanted.items() if key in available}
    dropped = sorted(set(wanted) - set(kwargs))
    operator(**kwargs)
    return dropped


def main():
    out_path, report_path = parse_args()
    out_path = os.path.abspath(out_path)
    report_path = os.path.abspath(report_path)
    os.makedirs(os.path.dirname(out_path) or ".", exist_ok=True)
    os.makedirs(os.path.dirname(report_path) or ".", exist_ok=True)

    scene = reset_scene()

    body = make_material("MEHR_AXIS_BODY", (0.55, 0.58, 0.62, 1.0))
    tip = make_material("MEHR_AXIS_TIP", (0.85, 0.35, 0.15, 1.0))
    origin_material = make_material("MEHR_AXIS_ORIGIN", (0.20, 0.75, 0.45, 1.0))
    scale_material = make_material("MEHR_AXIS_SCALE", (0.25, 0.45, 0.85, 1.0))

    add_box("MEHR_ORIGIN", (0.0, 0.0, 0.0), (ORIGIN_SIZE, ORIGIN_SIZE, ORIGIN_SIZE), "origin", origin_material)

    tips = {}
    for name, direction, length in AXES:
        add_bar("MEHR_AXIS_" + name, direction, length, "axis_" + name.lower(), body)
        tip_position = tuple(component * length for component in direction)
        add_box("MEHR_TIP_" + name, tip_position, (TIP_SIZE, TIP_SIZE, TIP_SIZE), "tip_" + name.lower(), tip)
        tips[name] = {"blender_position": list(tip_position), "length_m": length}

    add_box("MEHR_SCALE_BAR",
            (0.0, -0.60, 0.0),
            (SCALE_BAR_LENGTH, BAR_THICKNESS, BAR_THICKNESS),
            "scale_reference",
            scale_material)

    bpy.context.view_layer.update()

    object_count = len(bpy.data.objects)
    triangle_count = 0
    for obj in bpy.data.objects:
        if obj.type == "MESH":
            obj.data.calc_loop_triangles()
            triangle_count += len(obj.data.loop_triangles)

    dropped_options = export_glb(out_path)

    with open(out_path, "rb") as handle:
        payload = handle.read()

    digest = hashlib.sha256(payload).hexdigest()

    report = {
        "status": "PASS",
        "tool": "blender",
        "blender_version": as_text(bpy.app.version_string),
        "blender_build_hash": as_text(getattr(bpy.app, "build_hash", "")),
        "asset": os.path.basename(out_path),
        "asset_bytes": len(payload),
        "sha256": digest,
        "convention": "MEHR-CS-1",
        "units": "metres",
        "object_count": object_count,
        "triangle_count": triangle_count,
        "tips": tips,
        "dropped_export_options": dropped_options,
        "scene_unit_scale": scene.unit_settings.scale_length,
    }

    with open(report_path, "w", encoding="utf-8") as handle:
        json.dump(report, handle, indent=2, sort_keys=True)

    print("MEHR_BLENDER_REPORT " + json.dumps(report, sort_keys=True))


main()
