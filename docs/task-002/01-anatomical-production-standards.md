# Anatomical production standards

Task 002, deliverable 1. Status: **accepted by the project owner on 29 December 2026**, merged into `main` as `4738a8f`. The corrections applied before acceptance are recorded in deliverable 7. Clinical and anatomical review is still outstanding (D1), so nothing here is a clinical approval.

This document defines how MEHR anatomy is referenced, verified, named, modelled and scaled. It is a
standard, not a description of assets: no anatomical asset exists yet, and none is produced by this
task.

Two rules govern everything below.

1. **A model is not evidence.** A mesh that resembles an illustration proves nothing about anatomy.
   Anatomy is established by a cited reference and by a named human reviewer, in that order.
2. **Nothing here is a measurement of MEHR content.** Where a number appears, it is either a
   verified external fact with its source, or a labelled proposal awaiting profiling.

---

## 1. Reference hierarchy

MEHR uses four tiers. The tier decides what a source may be used for, not how authoritative it feels.

| Tier | Sources | What it may establish | What it may not establish |
| --- | --- | --- | --- |
| **T1 - terminology** | Terminologia Anatomica, 2nd edition (FIPAT, 2019; approved by IFAA 2020) and its term lists | the canonical name, the Latin name, and the structure's place in the terminology hierarchy | geometry, dimensions, surgical relevance |
| **T2 - systematic anatomy** | Gray's Anatomy (42nd ed.), Moore's Clinically Oriented Anatomy, Netter's Atlas, Thieme Atlas of Anatomy | structural description, relations, variation frequency, dimensions within cited ranges | operative detail; individual case anatomy |
| **T3 - surgical** | operative texts and peer-reviewed surgical literature, specialty atlases | surgical relevance, approach, planes, danger zones, exposure sequence | fine detail outside the operative field |
| **T4 - visual reference only** | openly licensed 3D datasets (BodyParts3D, Z-Anatomy, Visible Human-derived surfaces) | nothing about production geometry; they may be looked at to understand proportion, and no vertex from them enters a shipped asset (owner decision D2) | anatomy as such; and, since D2, not even shape: MEHR geometry is authored originally |

**Copyright discipline.** T2 and T3 works are copyrighted. They are read as references and cited;
their illustrations are never traced, scanned or re-used as a modelling source without a written
licence. A structure's record names the reference used; it does not embed the reference's artwork.

**Owner decisions D2 and D3 settle the geometry question outright.** All shipped anatomical
geometry is produced originally by MEHR. No third-party anatomical mesh is used as production
geometry, and no shipped geometry is derived from a third-party mesh dataset. Share-alike sources
(CC BY-SA and equivalents) are therefore not introduced into the library at all. Third-party 3D
datasets remain useful only as visual references, and the provenance register in `05` still records
every third-party dependency explicitly rather than letting one in silently.

Two facts behind that decision, both checked at source and worth keeping: BodyParts3D's downloadable
data is published under **CC BY 4.0** by the LSDB Archive (license page last updated 2025-02-27, with
the attribution string supplied there), while Z-Anatomy is **CC BY-SA 4.0** and is itself derived from
BodyParts3D. The licences are workable on their own terms; the decision is that MEHR's library should
not depend on anyone else's meshes at all.

## 2. Verification of a structure

A structure enters the library only when three independent checks are recorded against it, each
naming its source, reviewer and date.

| Check | Question | Evidence recorded |
| --- | --- | --- |
| **Existence and nomenclature** | Does the structure exist as a named entity, and what is its canonical name? | TA2 term and Latin name; T2 page reference |
| **Topology and relations** | What is it part of, what is it adjacent to, what does it contain or supply? | parent structure; at least three relations, each cited |
| **Proportion and dimension** | What are its dimensions and their plausible range? | cited range from T2/T3; the modelled dimension and its deviation |

A structure that fails any of the three stays `Unverified` or `StructurallyValidated`, and the build
reports it as such.

**Owner decision D1:** the named anatomist and surgeon are appointed separately, before the relevant
clinical review gates. No reviewer name is invented here, and no asset may claim anatomical or
clinical approval until a real named person has signed it. Development and technical validation
proceed without them, which is why the status ladder has a level - `StructurallyValidated` - that a
run can reach on its own.

## 3. Terminology

- **Primary name:** the English term from TA2.
- **Latin name:** the TA2 Latin term verbatim, diacritics included.
- **Aliases:** eponyms and clinical synonyms (for example *vermiform appendix* and *appendicular
  vermiform process*), stored as aliases so search finds them without polluting the canonical name.
- **Language policy:** the canonical record is English plus Latin. Arabic and any further display
  language are presentation-layer translations keyed to the identifier, never edits to the record.
- Where TA2 has no term for a surgically used entity (a named plane, a named exposure), it is
  recorded as a *surgical concept* with `termSource: "surgical-literature"`, not as an anatomical
  term.

## 4. Normal anatomical variation

Variation is expected, not exceptional, and it is the main place where a plausible-looking model is
wrong.

- The canonical form is identifier variant `00`. Every documented variation gets its own identifier
  (`...-01`, `...-02`), its own metadata and, if modelled, its own geometry. A variation is never an
  edit of the canonical asset.
- Each variation record carries the cited frequency from T2/T3 and the population it was measured
  in, or states that the frequency is unknown.
- A scenario declares which variation it represents; a scenario that does not say is treated as
  canonical.
- Variation records exist from the start, even when no geometry does, so the modelling backlog is
  visible rather than discovered late.

## 5. Clinical prioritisation

Two notions, deliberately kept apart:

- **Anatomical criticality** - structures whose injury is clinically significant, such as the
  ileocolic artery or the lateral cutaneous nerve of the thigh in a McBurney approach. Recorded once
  in metadata, with a cited rationale.
- **Scenario criticality** - how much a structure matters *in this scenario*: `required`,
  `reference` or `context`. Declared by the scenario, not by the structure.

A structure can be anatomically critical and scenario-context at once. Conflating the two is how
training content ends up either missing danger structures or loading a whole body to show one.

## 6. Spatial validation

Spatial correctness is checked at three levels, cheapest first.

1. **Convention check (automated).** The imported root has identity rotation and unit scale, and its
   bounds sit where MEHR-CS-1 says. The six-axis interchange asset from Task 001 is the reference
   instrument for this class of check.
2. **Landmark check (automated, per structure).** Named landmarks in metadata (origin, hilum,
   attachment points) are compared against expected positions in the parent structure's local frame,
   with a tolerance stated per structure.
3. **Relation check (human).** A named reviewer confirms the cited relations in the model: *lies
   anterior to*, *passes between*, *supplies*. This is the check that catches a model that is
   dimensionally right and anatomically backwards.

Orientation is validated against MEHR-CS-1 only: **+X patient right, +Y anterior, +Z superior,
metres, identity root rotation** in Unity, which is a left-handed, Y-up engine. No asset carries its
own convention.

### 6.1 The two frames, and why both exist

Two different frames appear in this project, and confusing them is the single easiest way to ship
mirrored anatomy. Task 001 defines both; this table restates them so no document has to be read twice.

| Frame | +X | +Y | +Z | Handedness | Where it is authoritative |
| --- | --- | --- | --- | --- | --- |
| **Interchange frame** (Blender source, and the glTF file on disk) | patient **left** | superior | anterior | right-handed | the GLB, and the Blender file it came from |
| **Canonical frame, MEHR-CS-1** (Unity world, after the import correction) | patient **right** | anterior | superior | left-handed (Unity's own) | every asset inside the Unity project |

The mapping between them is fixed by Task 001 and is not re-decided per asset:
`(x, y, z)_glTF = (x, z, -y)_Blender` at export, then a measured import correction. The correction is
computed from the six axis markers, not assumed, because glTF importers disagree about the handedness
fix. In the accepted foundation the correction measures as the quaternion `(0.7071, 0, 0, 0.7071)`,
and the six markers land exactly on their MEHR-CS-1 positions:

| Marker | In the GLB, glTF space | In Unity before the correction | In Unity after the correction (MEHR-CS-1) |
| --- | --- | --- | --- |
| superior | `(0.000, 0.600, 0.000)` | `(0.000, 0.600, 0.000)` | `(0.000, 0.000, 0.600)` |
| inferior | `(0.000, -0.300, 0.000)` | `(0.000, -0.300, 0.000)` | `(0.000, 0.000, -0.300)` |
| anterior | `(0.000, 0.000, -0.400)` | `(0.000, 0.000, -0.400)` | `(0.000, 0.400, 0.000)` |
| posterior | `(0.000, 0.000, 0.200)` | `(0.000, 0.000, 0.200)` | `(0.000, -0.200, 0.000)` |
| patient right | `(-0.350, 0.000, 0.000)` | `(0.350, 0.000, 0.000)` | `(0.350, 0.000, 0.000)` |
| patient left | `(0.450, 0.000, 0.000)` | `(-0.450, 0.000, 0.000)` | `(-0.450, 0.000, 0.000)` |

The three columns are three different spaces, and reading one as another is the error this table
exists to prevent.

- **In the GLB, glTF space** is what the Blender validator asserts: `MEHR_TIP_LEFT` at `+0.45` and
  `MEHR_TIP_RIGHT` at `-0.35` (`Blender/scripts/validate_glb.py`, `EXPECTED_TIPS`). It follows from
  the source frame: patient left is `+X` in Blender and stays `+X` through the export mapping, so in
  the file the patient's right is on `-X`.
- **In Unity before the correction** is what the importer produces and the axis validator records as
  its raw measurement: glTFast converts into Unity's left-handed space, which puts patient right on
  `+X` and patient left on `-X`. The raw frame determinant is 1.000000, so this is a rotation, not a
  mirror; a mirrored frame would have failed the run.
- **In Unity after the correction** is MEHR-CS-1, and it is the column every Task 002 standard refers
  to. The measured rotation is `(0.7071, 0, 0, 0.7071)`, about X, so the X values pass through
  unchanged while superior and anterior move into their canonical axes.

Measured in CI on the accepted foundation (`ci-out/axis-validation.tsv`, run 51860433745), against
the expected values in `Assets/MEHR/Scripts/Editor/AxisInterchangeValidation.cs`.

## 7. Conflicting references

References disagree; the standard is what happens next.

| Situation | Resolution |
| --- | --- |
| Terminology differs between T1 and T2 | TA2 wins for the name; the T2 term becomes an alias |
| Dimensions differ between T2 sources | model the mid-range, record both and the deviation; a range wider than 20% is escalated to the clinical reviewer |
| T2 and T3 disagree on relations | T3 wins for the operative view; the disagreement is recorded as a note, not silently resolved |
| A T4 dataset contradicts T1-T3 | T4 is wrong for our purposes; the deviation is recorded and the dataset is not corrected by us |
| Two reviewers disagree | the more conservative model ships; the disagreement is logged and the owner decides if it is material |

Every resolution is a row in the asset's review record with the source cited. "It looked wrong" is
not a resolution.

## 8. Geometry and topology standards

| Property | Standard | Why |
| --- | --- | --- |
| Unit of production | one anatomical structure = one GLB per LOD + one metadata record | isolation, licensing and selective loading all work per structure |
| Object separation | one render mesh object per structure; no merging at source | merging is a batching decision that must stay reversible |
| Topology | quad-dominant where hand-modelled; manifold; no interior faces; no n-gons above 4 sides without a documented reason | deformation and cutting need predictable topology |
| Normals | outward; smoothing breaks only where anatomically real (bone ridges, vessel ostia) | shading errors read as anatomy errors |
| UVs | one non-overlapping set for albedo and detail; a second only where a shader needs it | overlapping UVs hide texel-density problems |
| Origin | at the structure's declared anatomical origin (hilum, attachment, centroid) | landmark validation needs a stable origin |
| Transforms | applied in Blender before export; identity rotation and unit scale on import | non-identity transforms are the commonest cause of a wrong-scale asset |
| Deformable or cuttable structures | watertight, even edge flow through the region that will deform or divide, plus a separate interaction mesh | a visual mesh is not a collision or cutting surface |

### 8.1 Interaction meshes

Any structure that will be cut, retracted or collided with carries a **second, simpler mesh** for
interaction. The render mesh stays visually dense; the interaction mesh stays cheap and topologically
regular. The two are linked by identifier in metadata. Task 002 defines the requirement; it does not
implement cutting.

## 9. Scale and coordinate convention

- **Units:** metres everywhere. One Unity unit = one metre. No centimetre assets, no scaled roots.
- **Blender source:** metres, Z-up, in the interchange frame of section 6.1 (`+X` patient left,
  `+Y` superior, `+Z` anterior), exported with the mapping `(x, y, z)_glTF = (x, z, -y)_Blender`,
  which Task 001 measured and verified.
- **Unity:** MEHR-CS-1, RAS expressed in Unity's left-handed Y-up world (+X patient right, +Y
  anterior, +Z superior), identity root rotation, scale 1, after the measured import correction.
- **Scale sanity:** a structure's bounding box is compared at import against the cited dimension
  range, which is how a 10x or 100x error is caught, not by eye.
- **Validation instrument:** the Task 001 axis test asset (six markers, verified in glTF space and
  again after Unity import) is rebuilt by CI and must keep passing. Any change to the conversion rule
  breaks it, which is the point.

## 10. Materials and textures

Material classes are enumerated, not improvised. Each class fixes a shader family, a PBR parameter
range and a texture set, so two modellers produce the same look and the renderer can batch.

| Class | Base colour family | Roughness | Special | Notes |
| --- | --- | --- | --- | --- |
| `mucosa` | pink-red | 0.35-0.55 | thin subsurface allowed | wet surface, no specular spikes |
| `serosa` | pale pink, translucent | 0.45-0.60 | slight subsurface | peritoneum, visceral serosa |
| `muscle-skeletal` | deep red | 0.60-0.75 | none | striation via normal or detail map |
| `muscle-smooth` | muted red-brown | 0.60-0.75 | none | organ wall |
| `fat` | yellow | 0.70-0.85 | none | must read distinctly from fascia |
| `fascia` | white-grey | 0.50-0.70 | thin translucency allowed | sheet-like, double-sided where justified |
| `vessel-arterial` | red | 0.45-0.60 | none | interior faces only if the lumen is exposed |
| `vessel-venous` | blue-violet | 0.45-0.60 | none | as above |
| `nerve` | cream-white | 0.55-0.70 | none | must not read as fascia at distance |
| `bone-cortical` | ivory | 0.50-0.70 | none | |
| `bone-cancellous` | beige, porous | 0.80-0.90 | none | only where exposed |
| `cartilage` | blue-white | 0.30-0.50 | slight subsurface | |
| `ligament` | pale yellow-white | 0.55-0.70 | none | |
| `skin-epidermis` | skin-tone set | 0.50-0.65 | subsurface allowed | |
| `skin-dermis-subcutis` | layered tones | 0.60-0.80 | none | the layer a McBurney incision divides |

Rules: metallic-roughness PBR only; no metallic anatomy; subsurface scattering only where the table
allows and only after it is profiled on device, because it is the most expensive effect in the list;
transparency only for anatomically translucent structures; every material belongs to a class, and a
material outside the list fails CI.

## 11. Level of detail

- Three LODs by default: LOD0 for the structure under the surgeon's focus, LOD1 for adjacent
  structures, LOD2 for context. A structure may ship with fewer if it is small or peripheral, and the
  decision is recorded in metadata.
- LOD generation is decimation with UV and material preservation, not a hand remesh, unless the
  structure deforms.
- Transition heights live in metadata, not in the prefab, so they can be tuned per scenario.
- The triangle ratio between LODs is a per-class proposal, not a universal rule; the first real
  ratios come from profiling the first production asset set.

## 12. What this standard deliberately does not fix

- Absolute polygon counts per structure. They depend on visual role and on profiling; `06` defines
  how budgets are derived.
- Texture resolution per class, for the same reason.
- One topology recipe for every organ. Hollow organs, solid organs, bones and vessels do not share
  one, and pretending they do produces bad geometry.
