# Blender headless pipeline

## 1. Pinned toolchain

| Component | Pin | Why |
| --- | --- | --- |
| Blender | **4.2.9 LTS**, `linux-x64`, sha256 `dfbc127a7d28f9c2175b23bf9d6701b2855f31eedfb391f9a6e60adb24572846` | an LTS line with a stable glTF exporter; a pinned build makes the export reproducible |
| Python inside Blender | shipped with 4.2.9 | no external packages |
| Interchange format | **glTF 2.0 binary (GLB)** | one file, no external references, well specified, imported by Unity's official glTFast package |

The CI downloads the pinned build from `download.blender.org` and verifies the SHA-256 before use.
Nothing comes from an unversioned source.

## 2. Execution

```
blender --background --factory-startup --python Blender/scripts/build_axis_test_asset.py -- \
        --out <file.glb> --report <report.json>
```

- `--background`: no UI, no GPU requirement.
- `--factory-startup`: ignores local user preferences, so the same script produces the same bytes
  on any machine. This is what makes the export reproducible.
- Arguments come after `--` so Blender does not try to parse them.

## 3. Determinism

The CI builds the asset **twice** in the same job and compares SHA-256 of the two GLB files. A
mismatch fails the job. Determinism is a requirement, not a nice-to-have: without it a diff
between two exports of "the same" anatomy cannot be trusted.

What the script does to stay deterministic: no random numbers, no evaluation-order-dependent
modifiers, no scene-dependent state, fixed material definitions, `--factory-startup`.

## 4. Export conventions

| Convention | Value |
| --- | --- |
| Format | GLB, glTF 2.0 |
| Up axis | exported Y-up (glTF standard), converted back to MEHR-CS-1 at import |
| Units | metres, `scale_length = 1.0` |
| Object names | the anatomical identifier plus the LOD for anatomy; descriptive names for test assets |
| Custom properties | exported as glTF `extras` (`mehr_convention`, `mehr_anatomical_role`, `mehr_units`) |
| Materials | one material per structure family, named `MEHR_<FAMILY>`, shared |
| Origin | anatomical origin landmark (see the coordinate document) |
| Cameras and lights | not exported |

The exporter is called with only the options the installed Blender build actually exposes: the
script filters its desired options against the operator's RNA properties and reports which ones
were dropped. That keeps one script working across Blender versions instead of failing on an
unknown keyword.

## 5. Validation before Unity

`Blender/scripts/validate_glb.py` is a standard-library-only validator:

- parses the GLB container (magic, version, declared length, chunk table);
- walks the node graph with its own 4x4 matrix maths, so it does not depend on how a particular
  exporter lays out transforms;
- checks every marker against its expected position in glTF space (1e-4 tolerance);
- checks the `mehr_convention` extra;
- reports node, mesh, primitive and material counts and the file SHA-256.

It runs in CI on every build, and its report is handed to the Unity job, which turns it into a row
of the validation table.

## 6. What this pipeline does not do yet

- No anatomical geometry (Task 002 onwards).
- No LOD generation in Blender: the decimation strategy is a Task 002 decision.
- No material standard beyond "shared, named, ASTC-compressible".
- No rigging or skinning.

## 7. Local versus CI Blender

The pinned CI version is 4.2.9 LTS. A newer Blender on a workstation may export slightly different
bytes, because exporters change between versions, so **the CI build is the reference**. If a
workstation version produces a different hash for the same script, that is expected and the CI
result wins. Aligning the workstation to the pin is listed as a decision.
