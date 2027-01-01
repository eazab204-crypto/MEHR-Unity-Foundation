# Anatomy records and the identifier registry

This directory holds the anatomy records and the identity table that governs them. The assets
themselves live in the Unity project, under `Assets/MEHR/Art/Anatomy/`.

## Storage location, anatomical classification and official identity are three separate things

| | What it is | Where it lives | What changes it |
| --- | --- | --- | --- |
| **Storage location** | where a file sits so a human and the loader can find it | `Anatomy/<SYS>/<REG>/` for records, `Assets/MEHR/Art/Anatomy/<SYS>/<REG>/` for assets | moving a file, which never changes its identity |
| **Anatomical classification** | what the structure is: organ, artery, fascia, and so on | the `category` field of the record and of `AnatomicalAssetMetadata` | a reviewed correction to the classification |
| **Official identity** | the identifier and its entry in the registry | `Anatomy/identifier-registry.json`, and the `anatomicalId` field of the record | a recorded decision, never an edit in passing |

None of the three is inferred from another. A file moved to a different folder keeps its identifier;
a structure reclassified as fascia keeps its identifier; an identifier that looks like it belongs in
another region does not move because of the folder it sits in.

## The layout

```
Anatomy/                              records, one JSON file per structure
  identifier-registry.json            the official identity table
  <SYS>/<REG>/<AnatomicalId>.json     the file of record for one structure
Assets/MEHR/Art/Anatomy/
  <SYS>/<REG>/                        the structure's assets: LOD meshes, textures, materials
```

`<SYS>` is a system code and `<REG>` a region code from the registry. The Task 001 category folders
(`Organs`, `Arteries`, `Veins`, `Nerves`, `Lymphatics`, `Muscles`, `Skeleton`, `Fascia`,
`Peritoneum`) are retired: anatomy is filed by system and region, not by category. The category is
carried in the record, not in the path.

## The identifier registry

`identifier-registry.json` is the official, fixed table. It defines the system codes, the region
codes, the reserved object-class prefixes (`ASM`, `SCN`, `ENV`) and the identifiers the project has
reserved so far. The owner made it the reference for identity on 1 January 2027, and it is versioned
for that reason.

**Changing an entry is a decision, not an edit.** An entry is added, retired or corrected only with a
recorded reason and date, in a commit whose message says which entry changed and why, with the
registry version raised. An identifier is never reused, never renumbered and never derived from a
path or an object name.

**A reserved identifier is not an asset.** Reserving an identifier fixes its meaning; it does not
claim that the geometry exists or that the structure has passed review.

## What CI enforces

The foundation run fails when:

- an asset under `Assets/MEHR/Art/Anatomy/` sits outside `<SYS>/<REG>/`, or under a code the registry
  does not define;
- a retired category folder exists under `Assets/MEHR/Art/Anatomy/`;
- an identifier used by a metadata asset or a scenario is not a valid MEHR identifier, or is not in
  the registry;
- the registry itself is missing, unparsable, or contains a code or an identifier that breaks its own
  grammar.

The check is `Assets/MEHR/Scripts/Editor/AnatomyLayoutCheck.cs` and its result is the row "Anatomy
layout and identifier registry" in the run report.
