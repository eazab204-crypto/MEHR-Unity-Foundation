# Anatomical identification and metadata

Task 002, deliverable 3. Status: **accepted by the project owner on 29 December 2026**, merged into `main` as `4738a8f`. The corrections applied before acceptance are recorded in deliverable 7. Clinical and anatomical review is still outstanding (D1), so nothing here is a clinical approval.

Every anatomical decision MEHR makes later - which structure to load, which to cut, which reference
justifies a shape - hangs off one thing: a stable identifier and the record attached to it. This
document defines both, and how they relate to the external standards that already exist.

## 1. Identity model

Three kinds of identifier, with three different jobs:

| Kind | Example | Job | May change? |
| --- | --- | --- | --- |
| **MEHR identifier** | `MEHR-GI-ABD-APPENDIX-00` | the primary key: file names, manifests, scenarios, save data, bug reports | never |
| **External mapping** | `fma: FMA:<id>`, `ta2: TA2:<term-id>`, `uberon: UBERON:<id>` | linking our record to the standards so a reviewer can check it | may be corrected, with a record |
| **Display name** | `Appendix`, `Appendix vermiformis` | what a human reads | may change freely |

The MEHR identifier is the only key the system depends on. External mappings are attributes: if FMA
reorganises a class, our identifier does not move, the mapping is updated and the change is recorded.

The record also states where the geometry came from. Under owner decision D2 every shipped structure
carries `geometryOrigin: "MEHR-original"`; no third-party mesh is used as production geometry and none
is derived into one. Under D3 no share-alike source enters the library. A record that cannot state
both plainly is not ready for review.

**Rule: no external identifier is ever typed from memory.** FMA classes are taken from the published
FMA release files, TA2 terms from the FIPAT terminology record, Uberon classes from the ontology
release. A mapping entered without its source release and date fails review.

## 2. Identifier grammar

Task 001 fixed the grammar; Task 002 extends the vocabularies without changing the shape.

```
MEHR-{SYS}-{REG}-{STRUCTURE}-{VARIANT}
MEHR-GI-ABD-APPENDIX-00
```

| Field | Rule |
| --- | --- |
| `SYS` | two letters: `GI` gastrointestinal, `AR` arterial, `VE` venous, `LY` lymphatic, `NE` nervous, `SK` skeletal, `MU` muscular, `FA` fascia and connective tissue, `PE` peritoneum, `UG` urogenital, `RS` respiratory, `EN` endocrine, `CV` cardiac |
| `REG` | three characters: `ABD` abdomen, `THX` thorax, `PEL` pelvis, `HND` hand, `LIM` limb, `HNK` head and neck, `WHO` whole body |
| `STRUCTURE` | upper snake case, at most 24 characters, the standard English name |
| `VARIANT` | two digits; `00` canonical, `01` upward for documented variations |

Additional object classes use the same grammar with a reserved `SYS` value:

| Prefix | Meaning | Example |
| --- | --- | --- |
| `MEHR-ASM-...` | assembly (a named group of structures) | `MEHR-ASM-GI-ABD-ILEOCAECAL` |
| `MEHR-SCN-...` | scenario | `MEHR-SCN-OPEN-APPENDECTOMY` |
| `MEHR-ENV-...` | environment | `MEHR-ENV-OR-STANDARD` |

The runtime contract implements both shapes: `AnatomicalId`
(`Assets/MEHR/Scripts/Runtime/Anatomy/AnatomicalId.cs`) accepts a structure identifier and an object
class identifier, reports which it is, and accepts a hyphenated structure code such as
`MEHR-GI-ABD-ILEUM-TERMINAL-00`. It validates the grammar only; whether a system or region code is
the right code stays a review question, because the reserved codes above are the vocabulary and a
well-formed identifier outside it is still well formed.

Rules that make the identifier trustworthy:

- **Immutable.** A renamed structure keeps its identifier and gains a new display name.
- **Never reused.** A retired identifier stays retired; it is not recycled for a new structure.
- **Never derived from the asset path or the Unity object name.** Files and objects may be
  reorganised; the identifier may not.
- **Variation is identity, not an edit.** `...-01` is a retrocaecal appendix, not a modified `...-00`.
- **Uniqueness is enforced, not assumed.** CI fails on a duplicate identifier, and on an identifier
  that does not match its manifest's declared structure name.

## 3. Mapping to external standards

| Standard | What it gives | What it costs | How MEHR uses it |
| --- | --- | --- | --- |
| **Terminologia Anatomica 2 (FIPAT, 2019)** | the international standard names and Latin terms, plus a terminology hierarchy | free to consult; the published work is copyrighted, so terms are cited, not redistributed wholesale | the source of `standardName` and `latinName`; the canonical term wins over any other |
| **FMA (Foundational Model of Anatomy)** | a machine-readable ontology of ~tens of thousands of anatomical classes with part-of relations; published under CC BY 3.0 Unported | a large ontology, OWL tooling, and a mapping effort per structure | the `fma` mapping, used for part-of cross-checking and for interoperability |
| **Uberon** | a cross-species anatomy ontology that bridges species-specific ontologies | less clinically granular than FMA for surgical detail | optional third mapping, useful where FMA is thin and where MEHR might later share data with research tools |

**Mapping strategy, explicitly:**

1. The MEHR identifier is authored first, from our own naming rules.
2. The FMA class is resolved by searching the FMA release for the TA2 term; if exactly one class
   matches, it is recorded. If several match (FMA often distinguishes parts more finely), the closest
   ancestor is recorded in `fma` and the finer classes are recorded in `fmaParts`.
3. If no FMA class matches, `fma` stays empty and the record carries `fmaStatus: "unmapped"` with a
   reason. An empty mapping is honest; a guessed one is not.
4. Mappings are validated for **shape only** in CI (the identifier exists and is well formed). Their
   *correctness* is a review item, because verifying an ontology mapping needs a human who knows the
   ontology.
5. Nothing at runtime reads FMA, TA2 or Uberon. The mappings exist for review, interoperability and
   future export. **No runtime dependency on an external ontology.**

## 4. Metadata schema (version 2)

Version 2 extends Task 001's `AnatomicalAssetMetadata` (which stays the runtime contract) with the
fields the production and review workflows need. The file of record is JSON, one file per structure;
the Unity ScriptableObject is generated from it, so there is one source of truth.

```json
{
  "schemaVersion": 2,
  "exampleOnly": true,
  "exampleNote": "Illustrative record. Every measurement is null: MEHR holds no appendix measurements, and Task 001 records appendix diameter and wall thickness as missing evidence. Do not read any number here as an anatomical value.",
  "anatomicalId": "MEHR-GI-ABD-APPENDIX-00",
  "revision": 1,
  "contentHash": "<sha256 of the GLB set at this revision>",

  "names": {
    "standard": "Appendix",
    "latin": "Appendix vermiformis",
    "aliases": ["vermiform appendix", "appendicular vermiform process"],
    "termSource": "TA2",
    "ta2": "TA2:<term-id from the FIPAT record>",
    "fma": "FMA:<class id from the FMA release>",
    "fmaParts": [],
    "fmaStatus": "mapped",
    "uberon": null
  },

  "classification": {
    "system": "GI",
    "region": "ABD",
    "category": "Organ",
    "depthLayer": "D1",
    "parentAnatomicalId": "MEHR-GI-ABD-CAECUM-00",
    "partOf": ["MEHR-GI-ABD-CAECUM-00"],
    "laterality": "none"
  },

  "relations": [
    { "type": "lies-anterior-to", "target": "MEHR-GI-ABD-ILIACUS-00", "source": "T2" },
    { "type": "supplied-by", "target": "MEHR-AR-ABD-APPENDICULAR-00", "source": "T2" },
    { "type": "attached-to", "target": "MEHR-GI-ABD-CAECUM-00", "via": "mesoappendix", "source": "T3" }
  ],

  "dimensions": {
    "lengthMm": { "value": null, "range": null, "source": null, "status": "TBD - no cited measurement recorded" },
    "diameterMm": { "value": null, "range": null, "source": null, "status": "TBD - Task 001 records appendix diameter as missing evidence" },
    "wallThicknessMm": { "value": null, "range": null, "source": null, "status": "TBD - Task 001 records appendix wall thickness as missing evidence" }
  },

  "landmarks": [
    { "name": "base", "frame": "MEHR-GI-ABD-CAECUM-00", "position": null, "toleranceMm": null },
    { "name": "tip", "frame": "self", "position": null, "toleranceMm": null }
  ],

  "criticality": {
    "anatomical": "high",
    "rationale": "Acute appendicitis is the reference scenario; identification and safe division of the mesoappendix are the operative risk points.",
    "dangerStructures": ["MEHR-AR-ABD-ILIOCAECAL-00"]
  },

  "assets": {
    "lods": [
      { "index": 0, "path": "Assets/MEHR/Art/Anatomy/GI/ABD/MEHR-GI-ABD-APPENDIX-00_LOD0.glb", "triangles": null, "screenRelativeTransitionHeight": 0.6 },
      { "index": 1, "path": ".../MEHR-GI-ABD-APPENDIX-00_LOD1.glb", "triangles": null, "screenRelativeTransitionHeight": 0.2 }
    ],
    "interactionMesh": null,
    "materials": ["anatomy.organ.serosa", "anatomy.organ.mucosa"]
  },

  "capability": {
    "tier": "T-interactive",
    "surgicalStates": ["intact", "incised", "divided", "resected"],
    "incisionRegions": [],
    "dissectionPlanes": [],
    "attachmentGraph": [
      { "to": "MEHR-GI-ABD-CAECUM-00", "via": "mesoappendix", "strength": "loose" },
      { "to": "MEHR-AR-ABD-APPENDICULAR-00", "via": "mesoappendix", "strength": "vascular" }
    ],
    "tissueProperties": { "class": "visceral-tubular", "deformable": true, "cuttable": true }
  },

  "sources": [
    {
      "tier": "T2",
      "provider": "standard anatomy reference",
      "title": "<title as cited>",
      "edition": "<edition>",
      "page": "<page>",
      "retrievedOn": "2026-12-29",
      "licence": "reference-only",
      "allowsCommercialUse": false,
      "shareAlike": false
    },
    {
      "tier": "T3",
      "provider": "operative technique literature",
      "title": "<title as cited>",
      "edition": "<edition or volume>",
      "page": "<page>",
      "retrievedOn": "2026-12-29",
      "licence": "reference-only",
      "allowsCommercialUse": false,
      "shareAlike": false
    }
  ],
  "geometryOrigin": "MEHR-original",

  "validation": {
    "status": "Unverified",
    "structural": { "checkedBy": null, "on": null },
    "anatomical": { "checkedBy": null, "on": null },
    "clinical": { "checkedBy": null, "on": null },
    "defects": []
  },

  "notes": "Metadata record only. No geometry exists for this structure in Task 002."
}
```

The example is a **metadata record, not an asset**. Every asset field is `null` or points at a path
that does not exist, deliberately: Task 002 defines the shape of the record, not its content, and a
record that claims a triangle count it never measured would be exactly the kind of fabrication this
project forbids.

The measurements are `null` for the same reason, and one step further. An earlier draft of this
document carried illustrative values - an 80 mm length, a 7 mm diameter, a 5-10 mm range - which is
exactly the failure mode a reviewer cannot see: plausible numbers in a schema example become "the
appendix is 7 mm" three documents later. Task 001 already records appendix diameter and wall
thickness as missing evidence, so this record says `TBD` and means it.

### 4.1 Field rules that matter

| Field | Rule |
| --- | --- |
| `revision` | increments on any change to the record or its geometry; a geometry break increments it by more than one and flags dependants. The file of record uses the integer form (`1`); the runtime contract `AnatomicalAssetMetadata` accepts the integer form and the dotted form (`0.1.0`) so a record written under either schema validates |
| `contentHash` | computed from the GLB files, never entered by hand; `null` until geometry exists |
| `fmaStatus` | one of `mapped`, `partially-mapped`, `unmapped`, each with a reason in `notes` |
| `dimensions[].range` | must cite its source; a dimension without a cited range fails review, and `null` is the correct value until one exists |
| `geometryOrigin` | `MEHR-original` for every shipped structure (owner decision D2). Any other value fails the licence gate |
| `landmarks[].toleranceMm` | set by the reviewer, not the modeller |
| `capability.tier` | `T-static` unless a scenario needs otherwise; upgrading a tier is a production decision with a cost |
| `sources[]` | at least one T1/T2 reference. No T4 dataset appears as a geometry source, because none contributes geometry (D2) |
| `validation.status` | only a named reviewer raises it (see `05`) |

## 5. Registry and storage

- **Identifier registry:** `Anatomy/identifier-registry.json`, the official table of system codes,
  region codes, object-class prefixes and reserved identifiers. Changing an entry is a recorded
  decision, not an edit in passing. `Anatomy/README.md` states the rules, and the foundation run
  fails when an identifier the project uses is not in it.
- **Files of record:** `Anatomy/<SYS>/<REG>/<AnatomicalId>.json`, one per structure, reviewable in a
  pull request. The folder is storage; it is not the classification and not the identity.
- **Generated index:** `Anatomy/index.json` lists every identifier with its system, region, layer,
  revision and validation status. Generated by a script, committed, never hand-edited.
- **Unity side:** the index is imported into the existing `AnatomicalRegistry` at build time. Task
  001's registry contract (identifier to metadata, rebuilt on demand) does not change; only its
  storage does.
- **Why files, not a database:** a JSON file is diffable, reviewable, mergeable, and survives a
  change of tooling. A database adds an operational dependency for a catalogue that will hold
  hundreds of records, not millions.

## 6. Relationship vocabulary

Relations are typed, not free text, because the runtime and the reviewers both need to query them:

| Type | Meaning | Used by |
| --- | --- | --- |
| `part-of` | mereological containment | hierarchy, loading closure |
| `lies-anterior-to` / `lies-posterior-to` / `lies-lateral-to` / `lies-medial-to` | orientation | spatial validation, reveal order |
| `attached-to` | attachment with a named structure between (mesentery, ligament, fascia) | dissection, retraction |
| `supplied-by` | arterial supply | bleeding model, danger structure checks |
| `drained-by` | venous and lymphatic drainage | future scenarios |
| `innervated-by` | nerve supply | nerve preservation |
| `crosses` | a structure the approach crosses or divides | incision planning |
| `at-risk-in` | the scenario in which this structure is at risk | clinical review |

Free-text `spatialRelations` from Task 001 is retained for prose, but anything the runtime or a check
needs is typed.

## 7. CI validation of metadata

These run on every pull request that touches `Anatomy/` and are cheap:

| Check | Failure condition |
| --- | --- |
| Identifier syntax | does not match the grammar |
| Identifier uniqueness | duplicate across the library |
| Identifier/name agreement | `STRUCTURE` field does not correspond to the declared standard name |
| Referential integrity | a `parentAnatomicalId`, relation target or assembly member does not exist |
| Cycle check | `part-of` or assembly `requires` forms a cycle |
| Tier coherence | `T-manipulable` without an interaction mesh or without declared states |
| Source completeness | no T1/T2 source, or a T4 dataset recorded as a geometry source rather than a visual reference |
| Licence gate | a structure whose sources do not all allow commercial use, in a release branch |
| Index freshness | `index.json` does not match the records |
| Hash coherence | `contentHash` does not match the GLB files present |

What CI cannot check: whether the anatomy is right. That is section 9 of `01` and the whole of `05`.

## 8. Migration from Task 001

Task 001 shipped `AnatomicalAssetMetadata` as a ScriptableObject with a smaller field set. Migration:

1. Schema v2 JSON becomes the source of record.
2. A generator produces the ScriptableObject, mapping v2 fields onto the existing runtime fields, so
   `AnatomicalRegistry`, `ScenarioAssetSet` and `AnatomicalStructure` keep working unchanged.
3. `validationStatus` keeps its four values and its meaning; the ladder is unchanged.
4. No Task 001 runtime API is removed. The registry's lookup contract stays exactly as it is.

That keeps the accepted foundation intact, which is a hard requirement of this task.
