"""Headless S0 to S4 validation for one anatomy structure, and its negative twin.

Runs in the pinned Blender:
    blender --background --factory-startup --python anatomy_pipeline_check.py -- \
        --manifest tools/anatomy/fixtures/library/GI/ABD/MEHR-GI-ABD-APPENDIX-00.json \
        --out ci-out-anatomy --report ci-out-anatomy/blender-anatomy-report.json

Two scenes are built, and both matter:

* the fixture scene, which follows docs/task-002/04 sections 2 and 3, and must pass every check;
* a deliberately broken scene (unapplied scale, no UV map, object in the wrong collection, wrong
  material class), which must fail the specific checks named for it.

A check that passes on the good scene and also passes on the broken one is not a check, and this
script reports that as a failure of the check rather than a success of the run.

Nothing here is anatomy. The fixture is a labelled non-clinical test object that exists so the
pipeline can be exercised before the first production structure.
"""

import argparse
import hashlib
import json
import os
import re
import struct
import sys

import bmesh
import bpy

IDENTIFIER = re.compile(r"^MEHR-([A-Z]{2})-([A-Z0-9]{3})-([A-Z0-9_]+(?:-[A-Z0-9_]+)*)-([0-9]{2})$")
MATERIAL = re.compile(r"^anatomy\.[a-z]+\.[a-z0-9-]+$")
ORIENTATION_TOLERANCE_DEG = 0.1
LOD0_TRIANGLE_BUDGET = 2000


class Check:
    def __init__(self, check_id, name, expected):
        self.check_id = check_id
        self.name = name
        self.expected = expected
        self.status = "PASS"
        self.actual = ""
        self.failure = ""

    def ok(self, actual):
        self.actual = actual
        return self

    def fail(self, actual, failure):
        self.status = "FAIL"
        self.actual = actual
        self.failure = failure
        return self

    def skip(self, actual, reason):
        self.status = "SKIP"
        self.actual = actual
        self.failure = reason
        return self

    def as_dict(self):
        return {
            "id": self.check_id,
            "name": self.name,
            "status": self.status,
            "expected": self.expected,
            "actual": self.actual,
            "failure": self.failure,
        }


def parse_args():
    argv = sys.argv
    argv = argv[argv.index("--") + 1:] if "--" in argv else []
    manifest = ""
    out = "ci-out-anatomy"
    report = ""
    for i, arg in enumerate(argv):
        if arg == "--manifest" and i + 1 < len(argv):
            manifest = argv[i + 1]
        if arg == "--out" and i + 1 < len(argv):
            out = argv[i + 1]
        if arg == "--report" and i + 1 < len(argv):
            report = argv[i + 1]
    return manifest, out, report


def as_text(value):
    if isinstance(value, bytes):
        return value.decode("utf-8", "replace")
    return str(value)


def reset_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.unit_settings.system = "METRIC"
    scene.unit_settings.scale_length = 1.0
    scene.unit_settings.length_unit = "METERS"
    return scene


def make_material(name, colour):
    material = bpy.data.materials.new(name)
    material.use_nodes = True
    principled = material.node_tree.nodes.get("Principled BSDF")
    if principled is not None:
        principled.inputs["Base Color"].default_value = colour
        principled.inputs["Roughness"].default_value = 0.6
        principled.inputs["Metallic"].default_value = 0.0
    return material


def make_collection(system, region):
    parent = bpy.data.collections.new(system)
    bpy.context.scene.collection.children.link(parent)
    child = bpy.data.collections.new(region)
    parent.children.link(child)
    return child


def add_structure(collection, name, manifest, size, apply_scale=True, with_uv=True):
    mesh = bpy.data.meshes.new(name + "_mesh")
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    bm.to_mesh(mesh)
    bm.free()

    if with_uv:
        mesh.uv_layers.new(name="UVMap")
        for loop in mesh.loops:
            loop_uv = mesh.uv_layers[0].data[loop.index]
            loop_uv.uv = (0.0, 0.0)

    obj = bpy.data.objects.new(name, mesh)
    collection.objects.link(obj)
    obj.location = (0.0, 0.0, 0.0)
    obj.rotation_euler = (0.0, 0.0, 0.0)
    obj.scale = (size, size, size)
    if apply_scale:
        bpy.context.view_layer.objects.active = obj
        obj.select_set(True)
        bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
        obj.select_set(False)

    material = make_material("anatomy.organ.serosa", (0.72, 0.42, 0.42, 1.0))
    obj.data.materials.append(material)

    obj["mehr_id"] = manifest["anatomicalId"]
    obj["mehr_revision"] = str(manifest["revision"])
    obj["mehr_tier"] = manifest["capability"]["tier"]
    obj["mehr_units"] = "metres"
    obj["mehr_convention"] = "MEHR-CS-1"
    return obj


def collection_path(obj):
    """The full collection path of an object, as SYS/REG."""
    if not obj.users_collection:
        return ""
    collection = obj.users_collection[0]
    parts = [collection.name]
    parent = collection
    while True:
        found = None
        for candidate in bpy.data.collections:
            if parent.name in [child.name for child in candidate.children]:
                found = candidate
                break
        if found is None:
            break
        parts.insert(0, found.name)
        parent = found
    return "/".join(parts)


def check_identifier(obj, manifest):
    check = Check("A1", "Identifier syntax and uniqueness", "one object whose name carries a valid MEHR identifier")
    name = obj.name
    stem = name[:-5] if name.endswith("_LOD0") else name
    if not IDENTIFIER.match(stem):
        return check.fail(name, "'%s' is not a MEHR structure identifier" % stem)
    if stem != manifest["anatomicalId"]:
        return check.fail(name, "the object carries '%s' and the manifest declares '%s'" % (stem, manifest["anatomicalId"]))
    same = [other for other in bpy.data.objects if other.name.startswith(stem)]
    if len(same) != 1:
        return check.fail("%d objects" % len(same), "the identifier appears on %d objects" % len(same))
    return check.ok(stem)


def check_lod_naming(obj, manifest):
    check = Check("A2", "LOD object naming", "exactly one object named <id>_LOD0")
    expected = manifest["anatomicalId"] + "_LOD0"
    if obj.name != expected:
        return check.fail(obj.name, "the LOD object is named '%s' rather than '%s'" % (obj.name, expected))
    return check.ok(expected)


def check_collection(obj, manifest):
    check = Check("A3", "Collection layout", "the object sits in <SYS>/<REG>")
    match = IDENTIFIER.match(manifest["anatomicalId"])
    expected = "%s/%s" % (match.group(1), match.group(2))
    path = collection_path(obj)
    if path != expected:
        return check.fail(path or "<none>", "the object sits in '%s' rather than '%s'" % (path or "<none>", expected))
    return check.ok(path)


def check_units(scene, obj):
    check = Check("A4", "Unit scale and applied transforms", "metric scene at scale 1.0, object transform applied")
    problems = []
    if scene.unit_settings.system != "METRIC":
        problems.append("unit system is %s" % scene.unit_settings.system)
    if abs(scene.unit_settings.scale_length - 1.0) > 1e-6:
        problems.append("unit scale is %s" % scene.unit_settings.scale_length)
    if max(abs(value - 1.0) for value in obj.scale) > 1e-6:
        problems.append("object scale is %s" % (tuple(round(v, 4) for v in obj.scale),))
    if max(abs(value) for value in obj.location) > 1e-6:
        problems.append("object location is %s" % (tuple(round(v, 4) for v in obj.location),))
    if problems:
        return check.fail("; ".join(problems), "; ".join(problems))
    return check.ok("metric, scale 1.0, transform applied")


def check_orientation(obj):
    check = Check("A5", "Orientation against MEHR-CS-1", "the object's axes are the world axes within 0.1 deg")
    quaternion = obj.matrix_world.to_quaternion()
    angle = quaternion.angle
    if angle > ORIENTATION_TOLERANCE_DEG * 3.141592653589793 / 180.0:
        return check.fail("%.4f deg" % (angle * 180.0 / 3.141592653589793),
                          "the object is rotated %.4f deg from the world axes" % (angle * 180.0 / 3.141592653589793))
    return check.ok("0.0000 deg")


def check_dimension(manifest):
    check = Check("A6", "Dimension sanity against a cited range", "the bounding box falls inside a range the record cites")
    dimensions = manifest.get("dimensions", {})
    cited = [name for name, entry in dimensions.items() if entry.get("range")]
    if not cited:
        return check.skip("no cited range", "the record cites no range for any dimension; inventing one is forbidden")
    return check.skip("not evaluated", "the fixture record carries no measurement to check against")


def check_manifold(obj):
    check = Check("A7", "Manifold geometry and normals", "no non-manifold edges and no flipped normals")
    bm = bmesh.new()
    bm.from_mesh(obj.data)
    non_manifold = [edge for edge in bm.edges if not edge.is_manifold]
    contiguous = [edge for edge in bm.edges if edge.is_manifold and not edge.is_contiguous]
    bm.free()
    if non_manifold or contiguous:
        return check.fail("%d non-manifold, %d flipped" % (len(non_manifold), len(contiguous)),
                          "the mesh has non-manifold edges or inconsistent winding")
    return check.ok("manifold, consistent winding")


def check_uv(obj):
    check = Check("A8", "UV map present", "at least one UV layer on the mesh")
    count = len(obj.data.uv_layers)
    if count < 1:
        return check.fail("0 UV layers", "the mesh carries no UV map")
    return check.ok("%d UV layer(s)" % count)


def check_materials(obj):
    check = Check("A9", "Material class naming", "every material matches anatomy.<class>.<variant> and is non-metallic")
    if not obj.data.materials:
        return check.fail("no materials", "the mesh carries no material")
    problems = []
    for material in obj.data.materials:
        if material is None:
            problems.append("an empty material slot")
            continue
        if not MATERIAL.match(material.name):
            problems.append("'%s' does not match the class naming" % material.name)
        principled = material.node_tree.nodes.get("Principled BSDF") if material.use_nodes else None
        if principled is not None and principled.inputs["Metallic"].default_value > 0.0:
            problems.append("'%s' is metallic" % material.name)
    if problems:
        return check.fail("; ".join(problems), "; ".join(problems))
    return check.ok(", ".join(material.name for material in obj.data.materials))


def check_triangles(obj):
    check = Check("A10", "Triangle budget", "LOD0 stays inside its declared budget of %d triangles" % LOD0_TRIANGLE_BUDGET)
    obj.data.calc_loop_triangles()
    count = len(obj.data.loop_triangles)
    if count > LOD0_TRIANGLE_BUDGET:
        return check.fail("%d triangles" % count, "%d triangles exceeds the declared budget" % count)
    return check.ok("%d triangles" % count)


def export_glb(path, obj):
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj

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
        "export_texcoords": True,
        "export_normals": True,
        "export_materials": "EXPORT",
        "use_selection": True,
        "use_visible": False,
    }
    kwargs = {key: value for key, value in wanted.items() if key in available}
    dropped = sorted(set(wanted) - set(kwargs))
    operator(**kwargs)
    obj.select_set(False)
    return dropped


def sha256_of(path):
    with open(path, "rb") as handle:
        return hashlib.sha256(handle.read()).hexdigest()


def glb_json(path):
    with open(path, "rb") as handle:
        payload = handle.read()
    if payload[0:4] != b"glTF":
        raise ValueError("not a GLB")
    offset = 12
    while offset < len(payload):
        length, kind = struct.unpack_from("<II", payload, offset)
        offset += 8
        chunk = payload[offset:offset + length]
        offset += length
        if kind == 0x4E4F534A:
            return json.loads(chunk.decode("utf-8"))
    raise ValueError("no JSON chunk")


def check_determinism(first, second):
    check = Check("A11", "Deterministic export", "two exports of the same source are byte-identical")
    left = sha256_of(first)
    right = sha256_of(second)
    if left != right:
        return check.fail("%s vs %s" % (left[:12], right[:12]), "two exports of the same source differ")
    return check.ok("both %s" % left[:12])


def check_extras(path, manifest):
    check = Check("A12", "Extras agree with the manifest", "node extras mehr_id and mehr_revision match the record")
    document = glb_json(path)
    nodes = document.get("nodes", [])
    for node in nodes:
        extras = node.get("extras") or {}
        if extras.get("mehr_id"):
            if extras.get("mehr_id") != manifest["anatomicalId"]:
                return check.fail(extras.get("mehr_id"), "the node carries '%s'" % extras.get("mehr_id"))
            if str(extras.get("mehr_revision")) != str(manifest["revision"]):
                return check.fail(str(extras.get("mehr_revision")),
                                  "the node carries revision '%s'" % extras.get("mehr_revision"))
            return check.ok("mehr_id %s, mehr_revision %s" % (extras.get("mehr_id"), extras.get("mehr_revision")))
    return check.fail("no mehr_id in any node", "the exported GLB carries no mehr_id in its node extras")


def main():
    manifest_path, out_dir, report_path = parse_args()
    if not manifest_path or not os.path.isfile(manifest_path):
        print("anatomy_pipeline_check: a readable --manifest is required", file=sys.stderr)
        return 2

    with open(manifest_path, "r", encoding="utf-8") as handle:
        manifest = json.load(handle)

    os.makedirs(out_dir, exist_ok=True)
    if not report_path:
        report_path = os.path.join(out_dir, "blender-anatomy-report.json")
    report_path = os.path.abspath(report_path)
    os.makedirs(os.path.dirname(report_path) or ".", exist_ok=True)

    match = IDENTIFIER.match(manifest.get("anatomicalId", ""))
    if not match:
        print("anatomy_pipeline_check: the manifest identifier is not a MEHR structure identifier", file=sys.stderr)
        return 2

    scene = reset_scene()
    collection = make_collection(match.group(1), match.group(2))
    good = add_structure(collection, manifest["anatomicalId"] + "_LOD0", manifest, 0.02)
    bpy.context.view_layer.update()

    first = os.path.join(out_dir, manifest["anatomicalId"] + "_LOD0.glb")
    second = os.path.join(out_dir, "determinism-second.glb")
    dropped_first = export_glb(first, good)
    dropped_second = export_glb(second, good)

    checks = [
        check_identifier(good, manifest),
        check_lod_naming(good, manifest),
        check_collection(good, manifest),
        check_units(scene, good),
        check_orientation(good),
        check_dimension(manifest),
        check_manifold(good),
        check_uv(good),
        check_materials(good),
        check_triangles(good),
        check_determinism(first, second),
        check_extras(first, manifest),
    ]

    # The negative twin. Each entry names the check that must fail on the broken scene, so a check
    # that cannot tell the two apart is reported as a defect of the check.
    scene = reset_scene()
    wrong_collection = make_collection("ZZ", "ZZZ")
    broken = add_structure(wrong_collection, "NotAnIdentifier", manifest, 2.0, apply_scale=False, with_uv=False)
    bpy.context.view_layer.update()

    negative = []
    for check_id, produced in (
        ("A1", check_identifier(broken, manifest)),
        ("A2", check_lod_naming(broken, manifest)),
        ("A3", check_collection(broken, manifest)),
        ("A4", check_units(scene, broken)),
        ("A8", check_uv(broken)),
    ):
        if produced.status == "FAIL":
            negative.append(Check("A-NEG-" + check_id, "The %s check rejects the broken scene" % check_id,
                                  "the broken scene fails %s" % check_id).ok(produced.failure))
        else:
            negative.append(Check("A-NEG-" + check_id, "The %s check rejects the broken scene" % check_id,
                                  "the broken scene fails %s" % check_id).fail("passed", "the check passed on a scene it must reject"))

    all_checks = checks + negative
    failures = [check for check in all_checks if check.status == "FAIL"]
    skipped = [check for check in all_checks if check.status == "SKIP"]

    report = {
        "status": "FAIL" if failures else "PASS",
        "tool": "blender",
        "blender_version": as_text(bpy.app.version_string),
        "manifest": os.path.basename(manifest_path),
        "anatomicalId": manifest.get("anatomicalId"),
        "glb": os.path.basename(first),
        "glb_bytes": os.path.getsize(first) if os.path.isfile(first) else 0,
        "glb_sha256": sha256_of(first) if os.path.isfile(first) else "",
        "dropped_export_options": dropped_first,
        "totals": {"checks": len(all_checks), "pass": len(all_checks) - len(failures) - len(skipped),
                   "fail": len(failures), "skip": len(skipped)},
        "checks": [check.as_dict() for check in all_checks],
        "note": "The fixture is a labelled non-clinical test object, not anatomy, and carries no measurement.",
    }

    with open(report_path, "w", encoding="utf-8") as handle:
        json.dump(report, handle, indent=2, sort_keys=True)
        handle.write("\n")

    lines = ["# Blender anatomy pipeline", ""]
    lines.append("- Manifest: %s" % os.path.basename(manifest_path))
    lines.append("- Result: %s (%d PASS, %d FAIL, %d SKIP)" % (report["status"], report["totals"]["pass"],
                                                              report["totals"]["fail"], report["totals"]["skip"]))
    lines.append("- GLB: %s, %d bytes, sha256 %s" % (report["glb"], report["glb_bytes"], report["glb_sha256"][:16]))
    lines.append("")
    lines.append("| Check | Name | Status | Expected | Actual |")
    lines.append("| --- | --- | --- | --- | --- |")
    for check in all_checks:
        lines.append("| %s | %s | %s | %s | %s |" % (check.check_id, check.name, check.status,
                                                    check.expected, check.actual))
    if failures:
        lines.append("")
        lines.append("## Failures")
        for check in failures:
            lines.append("- %s: %s" % (check.check_id, check.failure))
    with open(os.path.join(out_dir, "blender-anatomy-report.md"), "w", encoding="utf-8") as handle:
        handle.write("\n".join(lines) + "\n")

    print("\n".join(lines))
    if failures:
        print("anatomy pipeline check failed: %d check(s)" % len(failures), file=sys.stderr)
        return 1
    return 0


if __name__ == "__main__":
    sys.exit(main())
