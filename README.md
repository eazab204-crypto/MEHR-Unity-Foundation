# MEHR - Unity foundation (Task 001)

The technical foundation for MEHR, a VR surgical training project targeting Meta Quest 3.
This repository starts from nothing: no scene, script, model or setting from any earlier MEHR
Unity work is reused.

What is here:

| Path | Content |
| --- | --- |
| `Assets/MEHR` | runtime contracts (coordinates, anatomical identifiers and metadata), editor CI code, empty art structure |
| `Packages` | package manifest and lock file |
| `ProjectSettings` | project settings, editor version pinned to 6000.0.85f2 |
| `Blender` | headless asset pipeline, pinned Blender 4.2.9 LTS |
| `docs` | coordinate system, architecture, data contract, performance strategy, CI, open decisions |
| `.github/workflows` | the CI that configures, validates and builds |

## Running the pipeline

The CI workflow is manual. From the repository's Actions tab, run **MEHR foundation**. It:

1. builds the Blender axis test asset headless, twice, and proves the export is deterministic;
2. installs the pinned Unity editor with Android support, activates the licence from repository
   secrets, opens the project, resolves packages;
3. configures URP, XR Management with OpenXR for Quest, and the Android player;
4. validates the Blender to Unity axis and scale contract in the editor;
5. runs the foundation self-checks and builds an Android APK;
6. publishes `foundation-report.md`, the logs, the effective settings and the APK as artifacts.

Required repository secrets: `UNITY_EMAIL`, `UNITY_PASSWORD`.

## Reading order for a reviewer

1. `docs/01-canonical-coordinate-system.md` - the one decision everything else depends on.
2. `docs/02-project-architecture.md` - what lives where, and why anatomy is not the hierarchy.
3. `docs/03-anatomical-asset-architecture.md` - the data contract for every future structure.
4. `docs/04-quest3-performance-strategy.md` - what is budgeted now and what must be measured.
5. `docs/05-blender-pipeline.md` and `docs/06-ci-and-reproducibility.md` - how assets and builds
   are produced reproducibly.
6. `docs/07-decisions-required.md` - what needs a decision before Task 002.
