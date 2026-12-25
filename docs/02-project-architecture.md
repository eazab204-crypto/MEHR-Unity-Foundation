# Project architecture

The repository is one Unity project, created for MEHR Task 001 and used by every later task.
Nothing from the earlier MEHR Unity project is reused, copied or referenced.

## 1. Top level

```
Assets/            Unity assets (runtime code, editor code, art, scenes)
Packages/          package manifest and lock file (dependency declaration)
ProjectSettings/   version-controlled project settings
Blender/           headless asset pipeline: scripts and pinned version
docs/              architecture and decision documents
tools/ci/          CI helper scripts
.github/workflows/ CI
```

`Library/`, `Temp/`, `Build/`, `Logs/` and `obj/` are ignored; see `.gitignore`.

## 2. Assets tree

```
Assets/MEHR/
  Art/
    Anatomy/
      Skeleton/  Organs/  Arteries/  Veins/  Nerves/
      Lymphatics/  Muscles/  Fascia/  Peritoneum/
    Instruments/
    Environments/
    Shared/Materials/  Shared/Textures/  Shared/Interchange/
  Prefabs/
  Scenes/
  Scripts/
    Runtime/Coordinates/   MEHR-CS-1 code
    Runtime/Anatomy/       identifiers, metadata, registry, structure component
    Runtime/Scenarios/     scenario asset sets (what a scenario loads)
    Editor/                CI, configuration and validation
  Settings/                URP pipeline and renderer assets (generated, then committed)
  Tests/EditMode/          reserved for Task 002
  UI/  Audio/  Animations/
  XR/                      reserved for XR interaction content
```

The folders exist now and are empty of content on purpose: Task 001 establishes the structure,
Task 002 fills it.

## 3. Separation that matters

**Anatomical relationships are not Unity transform parents.** A vein is not a child of the organ
it drains in the hierarchy, because:

- transform parenting couples spatial movement: moving the liver would drag the portal vein;
- scene parenting is per-scene state, while anatomy is project-wide truth;
- surgical interaction needs to move structures independently (retraction, resection).

Instead: every structure carries an `AnatomicalAssetMetadata` asset with `parentAnatomicalId` and
`spatialRelations`, and the scene hierarchy is only a rendering convenience. The registry
(`AnatomicalRegistry`) is the lookup from identifier to metadata.

## 4. Runtime code

| File | Responsibility |
| --- | --- |
| `Runtime/Coordinates/MehrCoordinateSystem.cs` | MEHR-CS-1 constants and conversions |
| `Runtime/Anatomy/AnatomicalId.cs` | stable identifier format, parse/create, validation |
| `Runtime/Anatomy/AnatomicalCategory.cs` | category and validation-status enums |
| `Runtime/Anatomy/AnatomicalAssetMetadata.cs` | metadata data contract (ScriptableObject) |
| `Runtime/Anatomy/AnatomicalStructure.cs` | scene handle: metadata reference, visibility, bounds |
| `Runtime/Anatomy/AnatomicalRegistry.cs` | identifier to metadata lookup |
| `Runtime/Scenarios/ScenarioAssetSet.cs` | which structures a scenario loads, and what is missing |

Editor code under `Scripts/Editor` is CI and configuration machinery. It talks to URP, XR
Management and OpenXR through reflection so a package update can never break compilation; a
missing API becomes a reported step instead of a build failure.

## 5. What is deliberately absent

- No anatomical geometry, no operating room, no instruments: out of scope for Task 001.
- No anatomical database: `AnatomicalRegistry` is a flat lookup, not a database. Task 002 owns
  the database design and the production standards.
- No AI coaching, no surgical interaction: later tasks.
