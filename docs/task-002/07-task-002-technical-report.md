# MEHR Task 002 - technical report

**Anatomical production standards and master anatomy library architecture**

Status: **DESIGN AND SPECIFICATION - PENDING OWNER APPROVAL**
Package commit: `6a34e7a9fb3930bdf02930b4db1d93abe7bba696` (the commit that added these seven documents; the line recording it here is the next commit)
Repository: `eazab204-crypto/MEHR-Unity-Foundation`, branch `task-002-anatomy-standards`
Foundation it builds on: Task 001, accepted and merged to `main` at `1fd9f22`

---

## 1. Executive summary

Task 002 defines how MEHR will produce and govern anatomy, and how the library will be built and
loaded. It produces no anatomy: no mesh, no GLB, no scene, no surgical interaction. That restraint is
the deliverable, not a shortfall.

What the package establishes:

- **A reference hierarchy** that decides what may establish anatomy (TA2 terminology, systematic
  anatomy, surgical literature) and what may only suggest shape (open 3D datasets), with a rule that
  a model is never evidence.
- **A production standard** covering geometry, topology, scale, MEHR-CS-1, materials, LODs and
  interaction meshes, with an enumerated material taxonomy and an explicit statement of what the
  standard refuses to fix without measurement.
- **An identity and metadata system** where the MEHR identifier is the only primary key, external
  standards (TA2, FMA, Uberon) are mappings rather than dependencies, and the file of record is
  reviewable JSON.
- **A library architecture** where the scenario declares a closed set, dependencies are declared and
  resolved, and the whole body is never loaded.
- **A pipeline** from Blender to GLB to Unity with eighteen numbered automated checks and a named
  human gate where automation cannot reach.
- **A clinical validation and provenance workflow** with a four-level status ladder, six review
  stages, four defect severities, and a licensing register that stores licence text and retrieval
  date rather than a remembered licence name.
- **A performance framework** that derives Quest 3 budgets from the frame arithmetic and from
  benchmark scenes, with every current number labelled as a proposal.

The two things this task deliberately does not do are the two most tempting: it does not produce a
sample anatomical asset, and it does not install the packages the architecture will need. Both belong
to Task 003, and both would have changed an accepted foundation before the owner approved the design.

## 2. Repository changes

| Change | Where |
| --- | --- |
| Seven documents | `docs/task-002/01` ... `docs/task-002/07` |
| Nothing else | no source, no scene, no package manifest, no workflow change |

**Why `docs/task-002/` rather than `docs/01-...` as the specification's section 10 lists them:** the
foundation already occupies `docs/01` through `docs/07` with the accepted Task 001 documents, and
those paths are cited by the Task 001 report, by the README and by the CI report. Writing Task 002
over them would destroy accepted, referenced documentation - a change this task is explicitly told
not to make. The seven required filenames are therefore kept exactly, inside `docs/task-002/`. The
mapping is one-to-one and is listed in section 3.

If the owner prefers the literal paths, the alternative is to move the Task 001 documents into
`docs/task-001/` and lift Task 002 into `docs/`. That is a one-command change, but it breaks every
existing link to the Task 001 docs, so it is a decision for the owner, not for me.

## 3. Deliverables

| # | Required file | Delivered as | Contents |
| --- | --- | --- | --- |
| 1 | `01-anatomical-production-standards.md` | `docs/task-002/01-anatomical-production-standards.md` | reference hierarchy, verification, terminology, variation, prioritisation, spatial validation, conflict resolution, geometry and topology, scale and coordinates, materials, LOD |
| 2 | `02-master-anatomy-library-architecture.md` | `docs/task-002/02-...` | library layers, depth layers and progressive reveal, dependency-aware loading, Addressables packaging, residency, surgical readiness tiers, the appendectomy as an architectural test, versioning, failure modes |
| 3 | `03-anatomical-identification-and-metadata.md` | `docs/task-002/03-...` | identity model, identifier grammar, TA2/FMA/Uberon mapping strategy, metadata schema v2 with a worked record, relation vocabulary, CI checks, migration from Task 001 |
| 4 | `04-blender-unity-anatomy-pipeline.md` | `docs/task-002/04-...` | eight pipeline stages, naming, Blender standard, GLB export configuration, what survives export, Unity import, eighteen automated checks, CI integration, version pinning |
| 5 | `05-clinical-validation-and-provenance.md` | `docs/task-002/05-...` | validation ladder, six review stages, automation boundary, defect severity, acceptance criteria, licensing and provenance register, language discipline, audit cadence |
| 6 | `06-quest3-performance-strategy.md` | `docs/task-002/06-...` | device facts, frame arithmetic, budget derivation method, proposed budgets, rendering levers, quality tiers, benchmark scenes, measurement protocol, risks |
| 7 | `07-task-002-technical-report.md` | `docs/task-002/07-...` | this report |

## 4. Key decisions and rationale

| # | Decision | Rationale | Alternative rejected |
| --- | --- | --- | --- |
| D1 | MEHR identifier is the only primary key; TA2, FMA and Uberon are mappings | our identifiers must survive ontology reorganisations; a mapping is correctable, a primary key is not | using FMA class IDs as primary keys - would make the library hostage to an external ontology |
| D2 | Metadata of record is JSON in the repository, with the Unity ScriptableObject generated from it | diffable, reviewable in a pull request, tool-independent, survives a change of editor or engine | a database (operational dependency for hundreds of records); a ScriptableObject as source (binary, merge-hostile) |
| D3 | glTF `extras` is redundancy, never authority | importer behaviour for untyped extras varies by version; a metadata system depending on it breaks silently | storing metadata only in `extras` |
| D4 | Addressables, grouped by anatomical system, not by scenario | the catalogue, dependency resolution and reference counting already exist; system grouping avoids duplicating shared anatomy across scenarios | additive scenes, raw AssetBundles, Resources, group-per-scenario |
| D5 | One structure = one GLB per LOD, never merged at source | isolation, licensing, selective loading and review all operate per structure; merging is reversible only if it happens at build time | merged system meshes for draw-call savings - irreversible and unreviewable |
| D6 | Capability tiers (`T-static`, `T-interactive`, `T-manipulable`) declared per structure | most anatomy is looked at, not cut; declaring the tier prevents paying simulation cost for content that will never be touched | assuming every structure is manipulable |
| D7 | Depth layers are explicit (`D0`-`D4`) with reveal as a visibility policy | an operation is a sequence of layers; making layers data lets reveal order be authored without new code per scenario | modelling reveal order into scenes |
| D8 | Interaction meshes are separate from render meshes | a dense visual mesh is a bad collision and cutting surface; separating them keeps both honest | cutting the render mesh directly |
| D9 | The licensing register stores the licence text and retrieval date per source | licences change: BodyParts3D's downloadable data is CC BY 4.0 today while its older site content was CC BY-SA 2.1 JP | remembering a licence name per provider |
| D10 | Performance numbers are proposals until benchmark scenes B2/B3 are measured | Task 001's rule: no number is a measurement of content that does not exist | publishing polygon caps now and calling them standards |
| D11 | The CI anatomy job is additive and path-filtered | it must not destabilise the accepted foundation pipeline | modifying the existing jobs |
| D12 | No package installation, no sample asset, no scene in this task | the foundation is accepted; design approval comes before implementation | installing Addressables now, "because we will need it" |

## 5. Alternatives considered at the architecture level

| Alternative | Why it was not chosen |
| --- | --- |
| **One big anatomy prefab per region** | fastest to a demo, fatal to selective loading, duplication and review granularity |
| **Anatomy authored directly in Unity** | loses Blender's modelling and the reproducible headless export the foundation already proves |
| **Runtime procedural anatomy** | no reference to verify against, so no path to clinical review; contradicts the evidence rules of `01` |
| **A commercial anatomy library as the base** | viable and fast, but its licence and its mesh topology decide the architecture for us; if it is ever considered, it enters through the provenance register first |
| **Per-scenario asset bundles** | duplicates shared structures and guarantees divergence between scenarios |
| **No formal metadata, names only** | makes validation, licensing and selective loading unenforceable; every later feature would re-derive metadata by parsing names |

## 6. Compatibility with the accepted Task 001 foundation

| Task 001 element | Task 002 position |
| --- | --- |
| MEHR-CS-1 (RAS, metres, identity root) | **reused unchanged**; all standards reference it, none redefine it |
| Axis test asset and its CI checks | **reused as the validation instrument** for every structure's orientation check |
| `AnatomicalAssetMetadata` (ScriptableObject) | **kept as the runtime contract**; schema v2 JSON becomes the source and generates it |
| `AnatomicalRegistry` | **lookup contract unchanged**; only its storage changes |
| `ScenarioAssetSet` with `required` / `reference` and `FindUnresolved` | **reused as the scenario declaration**, extended with assemblies and layer tags |
| `AnatomicalStructure` visibility isolation | **reused**; reveal is built on it |
| `validationStatus` ladder | **reused unchanged**, now with named reviewers and dates |
| Blender 4.2.9 pinned pipeline, deterministic GLB | **reused and extended** to every structure |
| URP, XR/OpenXR, Android ARM64/IL2CPP configuration | **untouched** |
| CI workflow | **untouched**; the anatomy job is designed to be added in Task 003, not now |
| `docs/00`-`docs/07` (Task 001 documents) | **untouched**; Task 002 lives in `docs/task-002/` |

No Task 001 file was modified, moved or deleted by this task.

## 7. Risks

| Risk | Severity | Mitigation |
| --- | --- | --- |
| The design is approved but never measured, so its budgets stay fictional | high | section 3 of `06` makes measurement the gate before any number becomes a standard |
| No named anatomist or surgeon is available | high | the validation ladder stops at `StructurallyValidated` and the product must say so; this is an owner decision |
| Share-alike contamination from a derived dataset | high | provenance register blocks a structure without commercial-use clearance; share-alike is an explicit owner decision per asset |
| Metadata discipline decays under production pressure | medium | CI checks are the enforcement; a record without sources or with a stale hash fails the build |
| Addressables adds complexity to the accepted foundation | medium | deferred to Task 003, added behind the existing package step, verified by the existing CI |
| The appendectomy reference set turns out to need a mechanism the architecture lacks | medium | it is used as a validation reference now precisely so that gap surfaces before production |
| Per-structure assets multiply draw calls | medium | class materials plus SRP Batcher; draw-call ceiling per scenario; measured at B2 |
| Textbooks are copyrighted and cannot be traced | medium | `01` section 1 forbids derivation from illustrations without a written licence |

## 8. Unresolved decisions requiring owner approval

1. **Named clinical reviewers.** Who the anatomist and surgeon are, and whether they agree to be named
   in the record. Without them, no asset can pass `AnatomicallyReviewed`.
2. **Third-party geometry policy.** Whether production anatomy is authored originally (cleaner
   licence, slower) or derived from open datasets such as BodyParts3D (faster, with attribution and,
   for Z-Anatomy, share-alike obligations).
3. **Share-alike acceptance.** Whether MEHR will accept any share-alike source, given that it obliges
   the derivative library to be licensed the same way.
4. **Target refresh rate.** 72 Hz floor (proposed) or 90 Hz requirement.
5. **Quality-tier policy.** Whether the sustained tier may reduce anatomical detail or must cut
   environment quality instead.
6. **Documentation layout.** Whether to keep Task 002 under `docs/task-002/` (proposed) or restructure
   Task 001 into `docs/task-001/` and put Task 002 at the literal paths in the specification.
7. **Addressables adoption timing.** Task 003, as proposed, or later with a hand-rolled loader.
8. **Budget for original modelling.** The standards assume original production; the number of
   structures a first release needs is a product decision this task cannot make.

## 9. Acceptance criteria checklist (specification section 13)

| # | Criterion | Status |
| --- | --- | --- |
| 1 | All required documentation exists and is internally consistent | **met** - seven documents, cross-referenced, one vocabulary throughout |
| 2 | Anatomical identification and metadata conventions explicitly defined | **met** - `03`, with grammar, mapping strategy, schema v2 and CI rules |
| 3 | Medical evidence and clinical validation workflows documented | **met** - `01` sections 1-7, `05` sections 1-5 |
| 4 | Coordinate, scale, modelling and export standards unambiguous | **met** - `01` sections 8-9, `04` sections 3-4 |
| 5 | Modular library architecture and selective loading specified | **met** - `02` sections 2-5 |
| 6 | Surgical readiness addressed without premature implementation | **met** - `02` section 6; no interaction implemented |
| 7 | Quest 3 performance strategy technically justified | **met** - `06`; budgets are proposals with a stated derivation and validation path, which is the only honest form before content exists |
| 8 | Licensing and provenance governance defined | **met** - `05` section 6 |
| 9 | Architecture compatible with the accepted Task 001 foundation | **met** - section 6 of this report; no Task 001 file modified |
| 10 | Major risks, trade-offs and unresolved decisions reported | **met** - sections 5, 7 and 8 of this report |

**I am not marking this task CLOSED or ACCEPTED.** That is the owner's decision, as the specification
requires.

## 10. Confirmation of scope

I confirm that this task produced:

- **no** anatomical model, mesh, sculpt or texture;
- **no** GLB or other anatomical asset;
- **no** appendix, abdominal wall or any other anatomical geometry;
- **no** surgical cutting, deformation, retraction or interaction code;
- **no** Open Appendectomy implementation, and no scene for it;
- **no** new VR interaction system;
- **no** Unity project restructuring, and no change to the accepted foundation's code, scenes,
  packages, settings or workflow;
- **no** TASK 003 work, and no anatomical production.

Everything delivered is documentation: seven markdown files under `docs/task-002/`.

## 11. What happens next, if approved

Task 003 would be the first implementation task, and it would begin with the two things this task
deliberately deferred: installing Addressables behind the existing package step, and building
benchmark scenes B0-B2 so the performance framework of `06` starts producing measurements instead of
proposals. Only after that does the first production structure make sense.

TASK 002 STATUS: DESIGN AND SPECIFICATION - PENDING OWNER APPROVAL.
