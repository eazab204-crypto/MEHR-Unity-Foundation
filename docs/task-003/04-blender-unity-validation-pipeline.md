# Blender to Unity validation pipeline

Status: implemented in Stage D for a labelled fixture structure. No production anatomy goes through
it, because there is none.

## 1. What runs, and where

| Stage | Where | File |
| --- | --- | --- |
| S0 authoring standard, S1 naming, S2 scale and orientation, S3 geometry and material | pinned Blender 4.2.9, headless, in the anatomy job | `Blender/scripts/anatomy_pipeline_check.py` |
| S4 deterministic GLB export with hashes and extras | same run | same script |
| S5 Unity import, S6 metadata join | the foundation Unity job | `Assets/MEHR/Scripts/Editor/Task003/AnatomyImportValidation.cs` |
| S7 human review | not automated, by definition | the review workflow of `docs/task-002/05` |
| S8 library registration | the generator, see `docs/task-003/02` | `AnatomyMetadataGenerator` |

The Blender side uses the same tarball and the same sha256 as the foundation job, so the project has
one Blender version and not two. The anatomy job installs it, runs the checks and uploads
`mehr-anatomy-evidence`; the Unity job downloads that artifact if it exists and imports the GLB.

The download is optional on purpose. The foundation job must behave exactly as it did before Task
003, so a missing anatomy artifact leaves the import row as `NOT TESTED` rather than failing the
foundation run. `NOT TESTED` is not a pass and the report says so.

## 2. The two scenes

The script builds two scenes in the same run, and both matter:

- **the fixture**, which follows `docs/task-002/04` sections 2 and 3 and must pass every check;
- **the broken twin**: unapplied scale of 2, no UV map, an object in a `ZZ/ZZZ` collection, and an
  object name that is not an identifier.

For each of A1, A2, A3, A4 and A8 the run asserts that the check *rejects* the broken twin
(`A-NEG-A1` and so on). A check that passes on both scenes is reported as a defect of the check, not
as a success of the run. This is the negative testing the specification asks for, and it is the only
way to know a check is not decorative.

## 3. The checks

| ID | Check | Pass condition |
| --- | --- | --- |
| A1 | identifier syntax and uniqueness | the object name carries a valid MEHR identifier, it is the one the record declares, and it appears once |
| A2 | LOD object naming | exactly one object named `<id>_LOD0` |
| A3 | collection layout | the object sits in a `<SYS>/<REG>` collection matching its identifier |
| A4 | unit scale and applied transforms | metric scene at scale 1.0, object scale 1, location zero |
| A5 | orientation | the object's axes are the world axes within 0.1 deg |
| A6 | dimension sanity | SKIP on the fixture: the record cites no range, and inventing one is forbidden |
| A7 | manifold geometry and normals | no non-manifold edges, no inconsistent winding |
| A8 | UV map | at least one UV layer |
| A9 | material class naming | every material matches `anatomy.<class>.<variant>` and is non-metallic |
| A10 | triangle budget | LOD0 inside its declared budget |
| A11 | deterministic export | two exports of the same source are byte-identical |
| A12 | extras agreement | the GLB node extras `mehr_id` and `mehr_revision` match the record |

A6 skipping is deliberate and is reported as `SKIP` with the reason. A check that cannot be
evaluated is not a check that passed.

## 4. Export configuration

The export uses the settings of `docs/task-002/04` section 4: GLB, `+Y up`, modifiers applied,
normals and UVs exported, materials exported, extras written, cameras and lights excluded, selection
only. The script asks the exporter which of those options this Blender build actually has and records
the ones it had to drop in `dropped_export_options`, so a Blender upgrade that renames an option
shows up in the evidence instead of silently changing the export.

## 5. The Unity side

`AnatomyImportValidation` copies the handed-over GLB into `Assets/MEHR/Anatomy/Interchange/`, imports
it, and checks:

- the imported root transform is identity (position zero, rotation identity, scale one);
- the imported mesh triangle count equals the count the export reported;
- the file name carries the identifier the report declares.

Then it deletes the temporary import, so nothing from a check lands in the committed tree.

The row is `NOT TESTED` when no GLB arrived, `FAIL` when any of the three does not hold, and `PASS`
otherwise. It does not claim that the import is visually correct: that is S7, a person looking at it.

## 6. What is not done

- No production structure has been through this pipeline.
- A6 has never run against a real cited range, because no record cites one.
- Textures, tangents and Draco are not exercised: the fixture has no texture and the export leaves
  Draco off, which is the decision recorded in `docs/task-002/04` section 5.1.
- S7 has no tooling, because it is a human review.
