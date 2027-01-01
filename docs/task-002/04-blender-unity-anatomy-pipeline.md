# Blender to GLB to Unity anatomy pipeline

Task 002, deliverable 4. Status: **accepted by the project owner on 29 December 2026**, merged into `main` as `4738a8f`. The corrections applied before acceptance are recorded in deliverable 7. Clinical and anatomical review is still outstanding (D1), so nothing here is a clinical approval.

The pipeline is the part of this task that must survive contact with real production: eight stages,
each with an automated check where one is possible, and a named human gate where one is not. It
extends the pipeline Task 001 already proved - pinned Blender 4.2.9, deterministic GLB export,
`(x, y, z)_glTF = (x, z, -y)_Blender`, axis validation in glTF space and again inside Unity.

## 1. The eight stages

```
S0  Author in Blender            units, collections, naming, transforms applied
S1  Name and hierarchy check     object/collection/material names vs manifest      [automated]
S2  Scale and orientation check  MEHR-CS-1, metres, identity root                  [automated]
S3  Mesh and material check      manifold, UVs, material classes, triangle counts  [automated]
S4  GLB export                   pinned exporter settings, deterministic output    [automated]
S5  Unity import                 glTFast import, prefab generation, LOD group      [automated]
S6  Metadata join                manifest <-> imported asset agreement             [automated]
S7  Human review                 structural, anatomical, clinical                  [human]
S8  Library entry                index regenerated, revision pinned                [automated]
```

S1-S3 run in Blender's headless mode, S4-S6 in the Unity batch-mode runner, S7 in the review
workflow of `05`. Every automated stage fails loudly and produces a machine-readable report; no stage
"warns and continues".

## 2. Naming conventions

| Thing | Convention | Example |
| --- | --- | --- |
| Blender collection | `<SYS>/<REG>` | `GI/ABD` |
| Structure object | the anatomical identifier, exactly | `MEHR-GI-ABD-APPENDIX-00` |
| LOD object suffix | `_LOD<n>` | `MEHR-GI-ABD-APPENDIX-00_LOD0` |
| Interaction mesh object | `_INT` | `MEHR-GI-ABD-APPENDIX-00_INT` |
| Material | `anatomy.<class>.<variant>` | `anatomy.organ.serosa` |
| Texture | `<AnatomicalId>_<map>_<size>` | `MEHR-GI-ABD-APPENDIX-00_albedo_1024` |
| GLB file | `<AnatomicalId>_LOD<n>.glb` | `MEHR-GI-ABD-APPENDIX-00_LOD0.glb` |

Names carry the identifier, but the identifier is never *derived* from a name: the manifest is
authoritative and S1 checks the two agree.

## 3. Blender authoring standard

- **Units:** metric, scale 1.0, one Blender unit = one metre. The scene unit scale is checked, not
  trusted.
- **Transforms:** applied before export (`Ctrl+A` on location, rotation, scale). Any structure whose
  object transform is not identity fails S2.
- **Collections:** one collection per system/region; one object per structure per LOD; no nested
  parenting used to fake anatomy (parenting is scene structure, not anatomy - anatomy lives in the
  manifest).
- **Modifiers:** applied before export, except those the exporter evaluates. A modifier stack that
  changes the silhouette between authoring and export is a defect.
- **Custom properties:** written to the object as `mehr_id`, `mehr_revision`, `mehr_tier`. They are
  redundancy for a human opening the file, never the source of truth.
- **Materials:** one material per anatomical class per structure; no per-object colour tweaks.
- **No embedded textures:** textures are external files under `Art/Shared/Textures` or the
  structure's own folder, so the repository diff stays reviewable and the GLB stays small.

## 4. GLB export configuration

| Setting | Value | Reason |
| --- | --- | --- |
| Format | `.glb`, glTF 2.0 binary | single file, deterministic, well supported by glTFast |
| Selected objects only | yes, one structure per export | one GLB per structure per LOD |
| Apply modifiers | yes | export must match what was reviewed |
| Transform | `+Y up` (glTF convention) | exporter maps `(x, z, -y)`; verified in Task 001 |
| Normals | exported | shading is part of the review |
| Tangents | exported only if a normal map is used | unnecessary tangents cost memory |
| UVs | exported | required by S3 |
| Materials | exported, `PBR metallic-roughness` only | the only model glTFast imports faithfully |
| Extras | `mehr_id`, `mehr_revision`, `mehr_tier` written to node extras | redundancy, not authority |
| Cameras / lights | excluded | anatomy assets contain anatomy |
| Draco compression | **off initially** | see 5.1 |
| Animation | none in Task 002 | deformation is a Task 004+ concern |

### 4.1 What survives export, and what does not

| Information | Survives GLB? | Where it lives |
| --- | --- | --- |
| Mesh geometry, normals, UVs | yes | GLB |
| Material base colour, metallic, roughness | yes | GLB |
| Texture references | yes, if packed or resolvable | GLB / project textures |
| Node names, hierarchy | yes | GLB |
| Object custom properties | yes, as node `extras` | GLB (redundant) |
| Blender-specific data: modifiers, drivers, node graphs, collections, vertex groups as such | **no** | Blender source file |
| Anatomical metadata: identifiers, relations, dimensions, licences, validation status | **no** - `extras` is a convenience, not a schema | the JSON manifest |
| LOD transition heights, tier, surgical states | **no** | the JSON manifest |

**Consequence, and the decision it forces:** the manifest is the source of truth, and `extras` is
checked for agreement rather than relied on. This is deliberate - glTF `extras` is an untyped
dictionary whose import behaviour differs between importers and versions, and a metadata system that
depends on it would break silently on an importer upgrade. A CI check compares the two and fails on
disagreement, so the redundancy is useful without being load-bearing.

**Draco:** deferred. It reduces file size at the cost of decode time and a native dependency in the
importer; on a Quest 3 the download size matters less than the decode stall. Revisit with measurements
once real assets exist.

## 5. Unity import

- **Importer:** glTFast (`com.unity.cloud.gltfast`, already resolved in the accepted foundation at
  6.22.0).
- **Import mode:** each structure GLB becomes a prefab under
  `Assets/MEHR/Art/Anatomy/<SYS>/<REG>/`, generated by an editor script, not hand-placed.
- **Root transform:** identity, scale 1. S2 has already rejected anything else.
- **LOD group:** created from the LOD set in the manifest, with transition heights read from metadata.
- **Colliders:** none by default. A structure gets a collider only when its tier is `T-interactive` or
  above, and then the collider is the interaction mesh, not the render mesh.
- **Materials:** mapped to the class materials in `Art/Shared/Materials`, so two structures of the same
  class share one material instance and the SRP Batcher can batch them.
- **Addressables:** each structure becomes an addressable entry keyed by its identifier (see `02`).
  Adding Addressables is a Task 003 action; the pipeline is written so it can be switched on without
  changing asset layout.

## 6. Automated checks

Each check is a script with a defined pass condition and a machine-readable result. The list is the
contract between production and CI.

| ID | Stage | Check | Pass condition |
| --- | --- | --- | --- |
| A1 | S1 | identifier syntax and uniqueness | matches grammar, unique in library |
| A2 | S1 | object names match manifest | every declared structure has exactly one object per LOD, correctly named |
| A3 | S1 | collection layout | object sits in the collection its region declares |
| A4 | S2 | unit scale | scene unit scale 1.0, object scale 1.0 after apply |
| A5 | S2 | orientation | structure's local axes align with MEHR-CS-1 within 0.1 deg |
| A6 | S2 | dimension sanity | bounding box within the cited range, ±tolerance from metadata |
| A7 | S3 | manifold and normals | no non-manifold edges, no flipped normals, no interior faces |
| A8 | S3 | UVs | at least one UV set, no overlap in set 0 |
| A9 | S3 | materials | every material maps to a declared class; no metallic anatomy; no unknown shader |
| A10 | S3 | budget | triangle count within the structure's declared budget (see `06`) |
| A11 | S4 | determinism | two exports of the same source produce byte-identical GLB |
| A12 | S4 | extras agreement | `extras.mehr_id` and `mehr_revision` match the manifest |
| A13 | S5 | import | GLB imports without error; prefab generated; triangle count matches the GLB |
| A14 | S5 | transform | imported root is identity, scale 1 |
| A15 | S6 | metadata join | manifest, GLB and Unity asset agree on identifier, revision and LOD set |
| A16 | S6 | licence gate | all sources allow commercial use, or the structure is excluded from release |
| A17 | S7 | review record | named reviewer and date for each required review level (see `05`) |
| A18 | S8 | index freshness | `index.json` regenerated and matches the records |

A11 is the check Task 001 already proved for the axis asset; extending it to every anatomical asset is
what makes a rebuild trustworthy.

## 7. CI integration

The accepted workflow (`.github/workflows/foundation.yml`) keeps its two jobs and gains one, added in
Task 003, not now:

```yaml
  anatomy-validation:
    if: github.repository_owner == 'eazab204-crypto'
    runs-on: ubuntu-22.04
    steps:
      - checkout
      - install pinned Blender (same tarball and sha256 as the foundation job)
      - run A1-A3, A7-A10 headlessly on every changed structure
      - run A11 determinism on every changed structure
      # A13-A16 need the editor; they run in the Unity job, after package resolution
```

Design constraints for that job, so it cannot destabilise the foundation:

- it is **additive**: no change to the existing jobs, no change to the editor install path;
- it runs **only on changed structures** (path filter on `Anatomy/` and `Blender/`), so a docs change
  costs nothing;
- it uses the **same pinned Blender tarball and sha256** as the foundation job, so there is one Blender
  version in the project, not two;
- it produces a **validation report artifact** with one row per structure per check, which is the same
  shape as the foundation report and can be reviewed the same way.

## 8. Version pinning and reproducibility

| Component | Pinned by | Why |
| --- | --- | --- |
| Blender | 4.2.9 LTS tarball + sha256 | export behaviour changes between versions; a GLB must be reproducible |
| glTF exporter | the Blender build's bundled exporter | same reason |
| glTFast | the resolved package version, recorded in `packages-lock.json` | import behaviour changes between versions |
| Unity editor | 6000.0.85f2 + changeset | accepted foundation |
| Check scripts | repository, versioned with the assets | a check that changes silently is not a check |

The pipeline's output for a given source, Blender build and exporter version must be byte-identical on
every run. That is the property that lets a reviewer say "this GLB is what was reviewed" and be right.

## 9. Where the geometry comes from

Owner decision D2 fixes the production policy, and it is a policy about origin, not about tools:

1. **Original MEHR geometry is mandatory.** Every shipped structure is authored by MEHR against the
   cited references of `01`. No third-party anatomical mesh is used as production geometry, and no
   shipped geometry is derived from a third-party mesh dataset. D3 adds that no share-alike source
   enters the library at all.
2. **Procedural or computational generation is allowed only on the same terms as hand modelling.**
   It may be used where the output can be supported by traceable anatomical evidence, by deterministic
   source code that a reviewer can read and re-run, and by human anatomical review. Generated geometry
   that cannot name its evidence is not a shortcut, it is an unverifiable asset.
3. **AI-generated geometry is never treated as correct because it looks plausible.** If a generative
   step is ever used, its output enters the review workflow as an unverified proposal, exactly like a
   hand-made mesh, and the anatomical reviewer's sign-off is still the only thing that makes it
   usable. "It looks like an appendix" is not evidence; `01` section 1 already says so.
4. **The acceptance standard does not change with the tool.** Evidence-based anatomical review decides,
   whichever way the vertices were produced.

This replaces an earlier draft of this document that prohibited procedural and AI-generated geometry
outright. That blanket prohibition was not the owner's decision and was stricter than the evidence
required: what matters is that every shipped vertex can be traced to evidence and reviewed, not which
tool placed it.

## 10. What this pipeline does not do

- It does not rig, skin or animate. Deformation is a later task, and the pipeline only reserves the
  requirement (even edge flow, separate interaction mesh).
- It does not decide budgets. It enforces the budgets `06` derives.
- It does not decide what is anatomically correct. It reports what it measured; a named reviewer
  decides what that means (see `05`).
