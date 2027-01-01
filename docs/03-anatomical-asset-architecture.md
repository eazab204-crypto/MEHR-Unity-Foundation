# Anatomical asset architecture and data contract

Task 001 establishes the shape of the data, not the data. No anatomical structure exists yet.

## 1. Unit of production

One **anatomical structure** is the unit of production, of licensing and of loading.

- One structure = one GLB per LOD + one metadata asset.
- File naming: `<AnatomicalId>_LOD<n>.glb`, for example `MEHR-GI-ABD-APPENDIX-00_LOD0.glb`.
- A structure is never merged with another to save draw calls at the source. Merging is a build
  and batching decision, and it is reversible; a merged source is not.

## 2. Identifier

```
MEHR-{SYS}-{REG}-{STRUCTURE}-{VARIANT}
MEHR-GI-ABD-APPENDIX-00
```

| Field | Rule |
| --- | --- |
| `SYS` | two letters: GI, AR (arterial), VE (venous), NE (nervous), LY (lymphatic), SK (skeletal), MU (muscular), FA (fascia/connective), PE (peritoneum) |
| `REG` | three characters: ABD, THX, PEL, HND, LIM, WHO |
| `STRUCTURE` | upper snake case, at most 24 characters, the standard English name |
| `VARIANT` | two digits; `00` is the canonical anatomy, `01` and up are documented variations |

Task 002 extends the same grammar without changing the shape of a structure identifier: the
vocabularies grow, a structure code may itself be hyphenated, and three reserved prefixes name
object classes rather than structures (`MEHR-ASM-` assembly, `MEHR-SCN-` scenario, `MEHR-ENV-`
environment). The runtime contract `AnatomicalId` accepts both shapes; the grammar is written out in
`docs/task-002/03` section 2, and the codes themselves are fixed in the identifier registry at
`Anatomy/identifier-registry.json`, which is the official table since 1 January 2027.

Rules:

- The identifier is **immutable**. A renamed structure keeps its identifier and gains a new
  display name; identifiers are never reused.
- Anatomical variations are separate identifiers, never edits of the canonical one
  (`...-APPENDIX-01` for a retrocaecal appendix, for instance).
- The identifier is not a Unity object name and does not appear in the hierarchy path. Object
  names may change; the identifier may not.

## 3. Metadata contract

`AnatomicalAssetMetadata` (ScriptableObject) carries:

| Field | Purpose |
| --- | --- |
| `anatomicalId` | the identifier above |
| `standardName`, `latinName` | display and reference naming |
| `category` | Skeleton, Organ, Artery, Vein, Nerve, Lymphatic, Muscle, Fascia, Peritoneum |
| `parentAnatomicalId` | anatomical parent, independent of the transform hierarchy |
| `spatialRelations` | plain-language surgical relationships (for example "lies on psoas fascia") |
| `sources` | provider, URL, licence, licence version, attribution, retrieval date, commercial-use and share-alike flags |
| `validationStatus` | Unverified, StructurallyValidated, AnatomicallyReviewed, ClinicallyReviewed |
| `lods` | index, asset path, triangle count, screen-relative transition height |
| `surgicalStates` | states the structure supports (intact, incised, resected, ...) |
| `revision`, `notes` | provenance and free notes |

`validationStatus` is only ever raised by a named reviewer. A structure that no anatomist or
surgeon has reviewed stays `Unverified` or `StructurallyValidated`, and the build reports counts
by status so the gap is visible rather than assumed.

## 4. Registry and scenarios

- `AnatomicalRegistry` maps identifier to metadata. It is a flat list plus a dictionary index,
  rebuilt on demand. Task 002 replaces the storage; the lookup contract stays.
- `ScenarioAssetSet` declares the structures a scenario needs:
  - `requiredStructureIds`: the trainee must see and act on them;
  - `referenceStructureIds`: shown for orientation, droppable under memory pressure.
- `ScenarioAssetSet.FindUnresolved(registry)` returns every declared identifier the registry
  cannot satisfy. This is the check that stops a scenario shipping with missing anatomy, and it
  is exercised in the CI self-checks.

## 5. Loading model

The full anatomy library is never loaded. A scenario loads:

1. its `requiredStructureIds`;
2. as many `referenceStructureIds` as the device memory budget allows;
3. the shared environment for that scenario.

How the loading is implemented (additive scenes, Addressables, or asset bundles) is a Task 002
decision; the data contract above does not depend on it. The one requirement fixed now: the
loader reads `ScenarioAssetSet`, not a hand-maintained scene.

## 6. Visibility and isolation

`AnatomicalStructure.SetVisible(bool)` toggles the renderers of one structure. Because every
structure has its own metadata and its own component, isolation ("show only the appendix and the
caecum") is a filter over the registry, not a scene edit.

## 7. Surgical interaction readiness

Fixed now so assets are produced with it in mind:

- A structure that will be cut needs a **separate interaction collider** from its visual mesh.
- Surgical states are declared in metadata before geometry for them exists; a structure with
  `surgicalStates = ["intact", "incised"]` tells the modeller that the incised form is expected.
- Nothing in Task 001 implements cutting, retraction or suturing.

## 8. Licensing

Every structure carries at least one `SourceRecord`. A structure is releasable only when every
source allows commercial use; `HasCommercialLicence` computes that. Share-alike sources are
flagged because they constrain the distribution of the whole model (MEHR is a subscription
product, so this matters).
