"""Structural validation of a GLB produced by the MEHR Blender pipeline.

Pure standard library: parses the container and the JSON chunk, walks the node graph with
its own matrix maths and checks that every anatomical marker sits where MEHR-CS-1 says it
should. Runs anywhere, with no Blender and no glTF library.

    python3 validate_glb.py --glb axis-test.glb --report glb-validation.json
"""

import argparse
import hashlib
import json
import os
import struct
import sys

# Expected marker positions in glTF space, i.e. after Blender's Y-up conversion
# (x, y, z) = (blender_x, blender_z, -blender_y).
EXPECTED_TIPS = {
    "MEHR_TIP_SUPERIOR": (0.0, 0.60, 0.0),
    "MEHR_TIP_INFERIOR": (0.0, -0.30, 0.0),
    "MEHR_TIP_ANTERIOR": (0.0, 0.0, -0.40),
    "MEHR_TIP_POSTERIOR": (0.0, 0.0, 0.20),
    "MEHR_TIP_LEFT": (0.45, 0.0, 0.0),
    "MEHR_TIP_RIGHT": (-0.35, 0.0, 0.0),
}

IDENTITY = (
    (1.0, 0.0, 0.0, 0.0),
    (0.0, 1.0, 0.0, 0.0),
    (0.0, 0.0, 1.0, 0.0),
    (0.0, 0.0, 0.0, 1.0),
)


def matmul(a, b):
    return tuple(
        tuple(sum(a[r][k] * b[k][c] for k in range(4)) for c in range(4))
        for r in range(4)
    )


def translation_matrix(t):
    return (
        (1.0, 0.0, 0.0, t[0]),
        (0.0, 1.0, 0.0, t[1]),
        (0.0, 0.0, 1.0, t[2]),
        (0.0, 0.0, 0.0, 1.0),
    )


def scale_matrix(s):
    return (
        (s[0], 0.0, 0.0, 0.0),
        (0.0, s[1], 0.0, 0.0),
        (0.0, 0.0, s[2], 0.0),
        (0.0, 0.0, 0.0, 1.0),
    )


def quaternion_matrix(q):
    x, y, z, w = q
    return (
        (1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w), 0.0),
        (2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w), 0.0),
        (2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y), 0.0),
        (0.0, 0.0, 0.0, 1.0),
    )


def local_matrix(node):
    if "matrix" in node:
        m = node["matrix"]
        return tuple(tuple(m[c * 4 + r] for c in range(4)) for r in range(4))
    matrix = translation_matrix(node.get("translation", [0.0, 0.0, 0.0]))
    matrix = matmul(matrix, quaternion_matrix(node.get("rotation", [0.0, 0.0, 0.0, 1.0])))
    matrix = matmul(matrix, scale_matrix(node.get("scale", [1.0, 1.0, 1.0])))
    return matrix


def read_glb(path):
    with open(path, "rb") as handle:
        data = handle.read()

    if len(data) < 20:
        raise ValueError("file too short to be a GLB")

    magic, version, length = struct.unpack_from("<4sII", data, 0)
    if magic != b"glTF":
        raise ValueError("bad magic: %r" % magic)
    if version != 2:
        raise ValueError("unsupported glTF version %d" % version)
    if length != len(data):
        raise ValueError("declared length %d does not match file length %d" % (length, len(data)))

    offset = 12
    document = None
    bin_length = 0
    while offset < len(data):
        chunk_length, chunk_type = struct.unpack_from("<II", data, offset)
        offset += 8
        chunk = data[offset:offset + chunk_length]
        offset += chunk_length
        if chunk_type == 0x4E4F534A:
            document = json.loads(chunk.decode("utf-8"))
        elif chunk_type == 0x004E4942:
            bin_length = len(chunk)

    if document is None:
        raise ValueError("no JSON chunk")

    return data, document, bin_length


def world_positions(document):
    nodes = document.get("nodes", [])
    parents = {}
    for index, node in enumerate(nodes):
        for child in node.get("children", []):
            parents[child] = index

    cache = {}

    def world_matrix(index):
        if index in cache:
            return cache[index]
        matrix = local_matrix(nodes[index])
        if index in parents:
            matrix = matmul(world_matrix(parents[index]), matrix)
        cache[index] = matrix
        return matrix

    positions = {}
    for index, node in enumerate(nodes):
        name = node.get("name", "")
        if not name:
            continue
        matrix = world_matrix(index)
        positions[name] = (matrix[0][3], matrix[1][3], matrix[2][3])

    return positions


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--glb", required=True)
    parser.add_argument("--report", required=True)
    args = parser.parse_args()

    failures = []
    data, document, bin_length = read_glb(args.glb)
    positions = world_positions(document)

    measured = {}
    for name, expected in EXPECTED_TIPS.items():
        actual = positions.get(name)
        if actual is None:
            failures.append("missing node " + name)
            continue
        measured[name] = [round(value, 6) for value in actual]
        error = max(abs(actual[i] - expected[i]) for i in range(3))
        if error > 1e-4:
            failures.append("%s at %s, expected %s" % (name, tuple(round(v, 4) for v in actual), expected))

    for name in ("MEHR_ORIGIN", "MEHR_SCALE_BAR"):
        if name not in positions:
            failures.append("missing node " + name)

    origin = positions.get("MEHR_ORIGIN")
    if origin is not None and max(abs(value) for value in origin) > 1e-6:
        failures.append("origin node is not at (0,0,0): %s" % (origin,))

    # Blender writes object custom properties to node extras; the asset-level extras block is
    # only populated by exporters that support it. Accept the convention from either place.
    convention = document.get("asset", {}).get("extras", {}).get("mehr_convention")
    convention_source = "asset.extras"
    if convention is None:
        for node in document.get("nodes", []):
            value = node.get("extras", {}).get("mehr_convention")
            if value is not None:
                convention = value
                convention_source = "node:%s" % node.get("name", "?")
                break
    if convention != "MEHR-CS-1":
        failures.append("mehr_convention is %r, expected MEHR-CS-1" % (convention,))

    meshes = document.get("meshes", [])
    primitives = sum(len(mesh.get("primitives", [])) for mesh in meshes)

    report = {
        "status": "PASS" if not failures else "FAIL",
        "glb": os.path.basename(args.glb),
        "bytes": len(data),
        "sha256": hashlib.sha256(data).hexdigest(),
        "generator": document.get("asset", {}).get("generator"),
        "convention": convention,
        "convention_source": convention_source,
        "gltf_version": document.get("asset", {}).get("version"),
        "node_count": len(document.get("nodes", [])),
        "mesh_count": len(meshes),
        "primitive_count": primitives,
        "material_count": len(document.get("materials", [])),
        "bin_chunk_bytes": bin_length,
        "measured_tip_positions_gltf": measured,
        "node_names": sorted(positions.keys()),
        "failures": failures,
    }

    with open(args.report, "w", encoding="utf-8") as handle:
        json.dump(report, handle, indent=2, sort_keys=True)

    print(json.dumps(report, indent=2, sort_keys=True))
    return 0 if not failures else 1


if __name__ == "__main__":
    sys.exit(main())
