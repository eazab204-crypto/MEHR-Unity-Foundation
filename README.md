# MEHR - Unity foundation and anatomy standards

MEHR is a VR surgical training project for Meta Quest 3. This repository holds its Unity project
and the written standards that govern how that project is built and extended. It started from
nothing: no scene, script, model or setting from any earlier MEHR Unity work is reused.

## Where the project stands

| Task | What it is | State |
| --- | --- | --- |
| Task 001 | Greenfield Unity 6 foundation: coordinate system, CI, Android and Quest configuration | Done and accepted; the record is `docs/00-technical-initialization-report.md` |
| Task 002 | Anatomical production standards and master anatomy library architecture (documents only) | Accepted by the project owner on 29 December 2026, merged into `main` as `4738a8f`; the seven documents are in `docs/task-002/` |
| Task 003 | Anatomy library infrastructure, Addressables integration and the automated validation pipeline | In progress on branch `task-003-anatomy-infrastructure`, started from `main` at `4312251`. Stage B delivered the pinned Addressables configuration, the metadata schema and validator, deterministic registry generation, dependency and residency foundations, the assertion suites and the anatomy CI job. The documents are in `docs/task-003/` |

## What is in the repository

| Path | Content |
| --- | --- |
| `Assets/MEHR` | runtime contracts (coordinates, anatomical identifiers and metadata, registry, scenarios), editor CI code, the URP pipeline and renderer assets, the foundation scene, and the art tree |
| `Assets/XR` | XR Management and OpenXR settings, and the loader assigned for Android |
| `Packages` | package manifest and package lock file, as the build resolved them |
| `ProjectSettings` | the project settings the build applies, and the editor version pinned to 6000.0.85f2 |
| `Blender` | headless asset pipeline, pinned Blender 4.2.9 LTS |
| `docs` | the Task 001 documents, the Task 002 documents under `docs/task-002/`, and the Task 003 documents under `docs/task-003/` |
| `Anatomy` | the anatomy records by system and region, `identifier-registry.json` (the official identity table), the generated `index.json`, and the object-class manifests under `assemblies/` and `scenarios/` |
| `LICENSE` | All rights reserved, Esmail Medhat Azab |
| `.github/workflows` | the CI that configures, validates and builds the project |

The project in the repository is the project that was built. The lock file, the URP and XR settings
assets, the foundation scene, the interchange test asset and the applied `ProjectSettings` were
committed from the evidence artifact of run 16 (`9cbc6b3`, both jobs green) on 1 January 2027.
A later run regenerates them; the regenerated files are committed the same way, so a clone always
opens as the project the reports describe. The APK, `Build/`, `Library/`, `Temp/` and `ci-out/` are
never committed.

## Running the pipeline

The workflow is manual. From the repository's Actions tab, run **MEHR foundation**. It:

1. builds the Blender axis test asset headless, twice, and proves the export is deterministic;
2. installs the pinned Unity editor with Android support, activates the licence from repository
   secrets, opens the project, resolves packages;
3. configures URP, XR Management with OpenXR for Quest, and the Android player;
4. validates the Blender to Unity axis and scale contract in the editor;
5. runs the foundation self-checks and builds an Android APK;
6. publishes `foundation-report.md`, the logs, the effective settings and the configured project as
   artifacts.

The repository is public, so Actions minutes are not metered. The workflow is still
`workflow_dispatch` only, with a repository-owner guard on both jobs: nothing starts a forty-minute
Unity run by itself, and a fork cannot run it against another account.

Required repository secrets: `UNITY_EMAIL`, `UNITY_PASSWORD`.

## Reading order for a reviewer

1. `docs/01-canonical-coordinate-system.md` - the one decision everything else depends on.
2. `docs/02-project-architecture.md` - what lives where, and why anatomy is not the hierarchy.
3. `docs/03-anatomical-asset-architecture.md` - the data contract for every future structure.
4. `docs/04-quest3-performance-strategy.md` - what is budgeted now and what must be measured.
5. `docs/05-blender-pipeline.md` and `docs/06-ci-and-reproducibility.md` - how assets and builds
   are produced reproducibly.
6. `docs/07-decisions-required.md` - the owner decisions, which of them are settled and which are
   still open. `Anatomy/README.md` states the identity and layout rules that follow from them.
7. `docs/task-002/01` to `07` - the anatomy production standards, the library architecture, the
   identifier and metadata contract, the Blender to Unity pipeline, clinical validation and
   provenance, the Quest 3 performance strategy, and the Task 002 technical report.
8. `docs/task-003/01` to `07` - the Addressables implementation, the metadata and registry
   implementation, dependency resolution and loading, the Blender to Unity validation pipeline
   (not yet implemented), CI and automated testing, Quest 3 readiness and known limitations, and
   the Task 003 technical report (written at the end of the task).

## Licence

All rights reserved. See `LICENSE`. This is not an open-source repository: the code is readable,
and no permission to use, copy or redistribute it is granted.
