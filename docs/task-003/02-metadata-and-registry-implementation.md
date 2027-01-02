# Metadata and registry implementation

Status: implemented in Stage B on branch `task-003-anatomy-infrastructure`.

## 1. Where a record lives

```
Anatomy/identifier-registry.json          the official identity table, changed only by decision
Anatomy/index.json                        generated from the records, committed, never hand-edited
Anatomy/<SYS>/<REG>/<AnatomicalId>.json   one file of record per structure
Anatomy/assemblies/<id>.json              object-class manifest, see docs/task-003/03
Anatomy/scenarios/<id>.json               object-class manifest, see docs/task-003/03
```

Storage, classification and identity stay three separate things, as `Anatomy/README.md` states: a file
moved between folders keeps its identifier, a structure reclassified keeps its identifier, and an
identifier is never derived from a path.

The `<SYS>/<REG>` rule covers structure records, which are the only records Task 002 defines a path
for. Object-class manifests (`ASM`, `SCN`, `ENV`) have no system and region of their own in every case,
so they live in their own folders at the root of `Anatomy/`. This is a gap in Task 002 that Stage B
filled with the smallest possible rule; it is recorded here so the owner can overrule it rather than
discover it.

## 2. The record

Schema version 2 is `docs/task-002/03` section 4, unchanged. The implementation reads it as JSON, not
through `JsonUtility`, because a validator has to tell a missing member from an empty one and has to
report the line a broken file broke on. `Assets/MEHR/Scripts/Runtime/Anatomy/Library/Json.cs` is that
reader: strict RFC 8259, duplicate member names rejected, trailing commas rejected, and every error
carries a line and a column.

`AnatomyRecord` is the parsed form. One parse, one interpretation: the validator, the index generator
and the Unity generator all read the same object, so a record cannot mean one thing to the index and
another to the asset.

The runtime contract is untouched. `AnatomicalAssetMetadata` keeps its fields, its four-value
`ValidationStatus` ladder, and its rule that a revision may be an integer or dotted. The record's
`revision` is written to that field as it stands, which is why both forms validate.

## 3. Rules, and the code each one reports

`AnatomyRecordValidator` implements the checks of `docs/task-002/03` section 7 and the field rules of
section 4.1. Every finding carries a stable code, the file and the field.

| Rule | Code |
| --- | --- |
| identifier matches the grammar | `ANAT-ID-INVALID` |
| a structure record holds a structure identifier | `ANAT-ID-KIND-WRONG` |
| system, region and identifier are in the registry | `ANAT-ID-NOT-IN-REGISTRY` |
| the folder agrees with the identifier | `ANAT-ID-PATH-MISMATCH` |
| the file name equals the identifier | `ANAT-ID-FILE-NAME-MISMATCH` |
| one record per identifier | `ANAT-ID-DUPLICATED` |
| the standard name corresponds to the structure code | `ANAT-NAME-DISAGREEMENT` |
| revision is an integer or dotted form | `ANAT-REVISION-INVALID` |
| every reference resolves | `ANAT-REF-UNRESOLVED` |
| a record does not refer to itself | `ANAT-REF-SELF` |
| no part-of chain returns to itself | `ANAT-CYCLE` |
| a manipuable tier declares an interaction mesh and states | `ANAT-TIER-INCOHERENT` |
| at least one T1 or T2 source | `ANAT-SOURCE-MISSING` |
| share-alike sources are reference only (warning) | `ANAT-SOURCE-LICENCE` |
| geometry origin is `MEHR-original` | `ANAT-GEOMETRY-ORIGIN` |
| a declared content hash matches the files | `ANAT-HASH-MISMATCH`, `ANAT-HASH-WITHOUT-ASSETS` |
| a dimension with a value or range cites a source | `ANAT-DIMENSION-UNCITED` |
| a landmark tolerance is set by a reviewer (warning) | `ANAT-LANDMARK-TOLERANCE-MISSING` |
| an example record stays out of the production tree | `ANAT-EXAMPLE-RECORD` |
| the index matches the records | `ANAT-INDEX-STALE` |

The content hash is defined in code, in one place: SHA-256 over one line per LOD sorted by index, each
line carrying the index and the SHA-256 of that file. The document and the check cannot drift because
there is only one of them.

Two rules are deliberately warnings rather than failures: a share-alike source, because owner decision
D3 forbids share-alike *derived geometry* and `geometryOrigin` already covers that, and a missing
landmark tolerance, because no landmark exists yet and the reviewer, not the modeller, sets it.

The name rule is mechanical and stated plainly: the identifier's structure words must be the standard
name's words from the start, either exactly or with the name carrying more words than the code
(`Appendix` against `Appendix vermiformis`). It is a real check that catches a renamed structure with a
stale identifier, and it is not an attempt to decide whether a name is anatomically right. Nothing in
CI can do that.

## 4. Generation

`AnatomyMetadataGenerator` maps a validated record to `AnatomicalAssetMetadata`:

| Record | Runtime field |
| --- | --- |
| `anatomicalId` | `anatomicalId` |
| `names.standard`, `names.latin` | `standardName`, `latinName` |
| `classification.category` | `category`, by name, `Unclassified` if it is not a Task 001 category |
| `classification.parentAnatomicalId` | `parentAnatomicalId` |
| `validation.status` | `validationStatus` |
| `revision` | `revision` |
| `capability.surgicalStates` | `surgicalStates` |
| `sources[]` | `sources[]` (provider, licence, retrievedOn, commercial flag, share-alike flag) |
| `assets.lods[]` | `lods[]` (index, path, triangle count, transition height) |

`spatialRelations` is left empty on purpose. Task 001 keeps it as prose and the record carries typed
relations; flattening them into sentences would invent text the record does not contain.

Generated assets live under `Assets/MEHR/Anatomy/Generated/<SYS>/<REG>/` and the registry at
`Assets/MEHR/Anatomy/Generated/MEHR_AnatomicalRegistry.asset`. The path is the first marker that an
asset is generated; `generated-manifest.json` beside it is the second, and it records the signature
that produced each asset.

Determinism is by signature. The generator maps a record to a string, compares it with the signature
recorded for that asset, and writes nothing when they match. A second pass over an unchanged library
therefore leaves the tree clean, which is the property the specification asks for and which a
timestamp-based generator cannot give.

A file at a generated path that the manifest does not claim is treated as hand-authored and left
alone. A generated asset whose record has gone is deleted, and only that asset.

Generation refuses an invalid library. It does not write from a library with errors and it does not
repair a record on the way through.

## 5. Registry integration

The registry gate of Task 001 already fails when the project uses an identifier that
`Anatomy/identifier-registry.json` does not hold. Generated assets are ordinary
`AnatomicalAssetMetadata` assets, so the same gate sees them. The anatomy step runs the gate once
before generation and once after, and the second run is the one that covers generated assets.

The identifier registry stays at version 1.0.0 with the five reserved identifiers the owner set. Task
003 ships no production structure, and a fixture identifier never enters it: the fixture suite builds
its own registry in memory, which is also why `tools/anatomy/fixtures/` sits outside `Anatomy/` and
outside `Assets/`.
