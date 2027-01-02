# CI and reproducibility

## 1. Why everything runs in CI

There is no local Unity or Blender in the loop, by design: the project must not depend on one
workstation. GitHub Actions runs both tools at pinned versions.

## 2. Workflow

`.github/workflows/foundation.yml`, two jobs:

**`blender-asset`** (ubuntu-22.04, about 5 minutes)
1. download and checksum the pinned Blender;
2. build the axis asset twice, compare SHA-256;
3. validate the GLB structurally and geometrically;
4. upload the GLB and both reports as the `mehr-axis-test` artifact.

**`unity-foundation`** (ubuntu-22.04, about 35 minutes)
1. free disk space (the editor plus Android support needs roughly 15 GB);
2. install Unity Hub 3.21.3 from Unity's apt repository, then the pinned editor 6000.0.85f2 with
   the Android module and its child modules;
3. activate the Personal licence from repository secrets;
4. open and import the project (this is the "project opens" evidence);
5. install and resolve the packages, then assert they reached the manifest;
6. take the Blender artifact and place the GLB in the project;
7. configure URP, XR and Android, validate the interchange, run the self-checks, snapshot the
   effective settings, build the APK;
8. upload `ci-out/` (reports, logs, effective settings, configured project) and `Build/`.

## 3. Why the editor is installed rather than pulled from a GameCI image

The project is pinned to **6000.0.85f2**. GameCI publishes Linux images for `6000.0.85f1` but not
for `85f2`, so using an image would mean silently changing the editor patch version. The workflow
installs the exact pinned editor from Unity's own distribution instead and activates the same kind
of Personal licence the earlier CI used. The trade-off is a longer install step per run; the
benefit is that the editor version in the report is the version the project declares.

## 4. Why the workflow is manual

The workflow is manual (`workflow_dispatch`) on purpose, and the reason is not cost: the repository
is public, so Actions minutes are not metered. A full run is still roughly 40 minutes of wall clock
and a 15 GB editor installation, and a documentation commit has no reason to start one. Dispatch
only, with a repository-owner guard on both jobs, also means a fork cannot run the workflow against
another account. The run report records the actual job durations.

## 5. Secrets

| Secret | Purpose |
| --- | --- |
| `UNITY_EMAIL` | Unity account that holds the Personal licence |
| `UNITY_PASSWORD` | password for that account |

Both must be set on the repository itself. GitHub never exposes a secret's value, and secrets do
not carry across repositories, so a new repository always starts without them. The workflow fails
with an explicit message when they are missing rather than failing later inside a build.

## 6. Reproducibility rules

- Editor version pinned in `ProjectSettings/ProjectVersion.txt` and in the workflow.
- Package versions resolved by Unity and **committed** in `Packages/packages-lock.json`, taken from
  run 16's artifact on 1 January 2027.
- Blender pinned by version and SHA-256.
- GitHub Actions pinned by major tag (`@v5`, `@v6`, `@v7`, the majors the workflow uses); pinning by
  commit SHA is a hardening step for later.
- Generated configuration (URP assets, XR settings, scene, ProjectSettings) is committed, so the
  project in the repository is the project that was built and a later run starts from real settings
  rather than from an empty folder. Section 7 records when that was done and from which run.

## 7. The repository and the run artifact

Every run copies the project it configured into `ci-out/configured-project/` inside the
`mehr-foundation-evidence` artifact: `ProjectSettings/`, `Packages/`, `Assets/XR/`,
`Assets/MEHR/Settings/`, `Assets/MEHR/Scenes/` and `Assets/MEHR/Art/Shared/Interchange/`. That copy
is what the run actually applied, read back from the editor, not what the sources asked for.

Artifacts expire after 14 days. The repository copy does not. On 1 January 2027 the configured
project from run 16 (`9cbc6b3`, both jobs green, artifact produced 2026-12-25T23:13Z) was committed
to the repository unchanged, and that commit is the state a clone opens. Run 17 (53195545105,
`6236d32`) then opened exactly that committed project and built it green, so the committed copy is
proven buildable end to end and not merely described.

Not committed, and excluded by `.gitignore`: the APK, `Build/`, `Library/`, `Temp/` and `ci-out/`.
The run produced no custom materials; the scene uses Unity's built-in skybox and light cookie only.

**What a run rewrites.** The editor scripts configure the project rather than reading a frozen
configuration, so a run ends with four files different from the ones it started with, and run 17
showed exactly which:

| File | What changes between runs |
| --- | --- |
| `Assets/MEHR/Scenes/MEHR_Foundation.unity` | the scene is rebuilt each run: same three objects, new local file IDs and object order |
| `ProjectSettings/GraphicsSettings.asset` | the URP global settings entry points at a GUID Unity creates per editor session; that asset is created by URP inside the editor and is not collected by the run |
| `Assets/XR/Settings/OpenXR Package Settings.asset` | one setting (`m_optimizeBufferDiscards`) is written differently by the configuration pass |
| `Assets/XR/XRGeneralSettingsPerBuildTarget.asset` | see below: the configuration pass adds a second Android XR manager and general settings pair when the asset already exists |

The last one was a defect, and it is fixed in `XrConfiguration`. `Apply` asked XR Management for the
Android general settings, got null even though the committed asset already had an Android entry
(run 17), and created a new manager unconditionally, so the run appended a second "Android XR
Manager Settings" and "Android XR General Settings" pair and repointed the build target at it. The
build stayed green (one loader, 35 features, 4 enabled), but committing run 17's copy would have
baked the duplicate in and every later run would have added another. That is why the committed copy
of `XRGeneralSettingsPerBuildTarget.asset` is run 16's.

`Apply` now reads the asset for the existing Android general settings when the package's own lookup
returns null, reuses the manager that general settings already points at, and leaves an OpenXR
loader that is already assigned alone. A new step, "XR settings hold one Android manager", fails the
run when the asset holds more than one general settings or more than one manager, when the manager
does not carry exactly one OpenXR loader, or when the general settings does not point at that
manager. The duplicate cannot come back without a red run.

The URP global settings asset had the same shape of problem for a smaller reason: URP creates
`Assets/UniversalRenderPipelineGlobalSettings.asset` on first import, `GraphicsSettings` points at it
by GUID, and the run never collected it, so every run created it afresh and the committed project
referenced a file that only existed inside one run's workspace. The collect step now copies it and
its `.meta` with the rest of the configured project, the run that fixed it wrote the pair into the
repository, and two checks keep it that way:

- in the workflow, before the editor is installed, "Verify the committed project carries every asset
  its settings reference" fails the run when `ProjectSettings/GraphicsSettings.asset` names a GUID
  that no `.meta` under `Assets/` provides;
- after collection, "Verify the configured project carries every asset it references" fails the run
  when the project it is about to hand over does the same.

A run now starts from a global settings asset that exists, keeps its GUID, and hands back the same
file.

## 8. Task 003: the anatomy data gate

Task 003 adds one job to this workflow, `anatomy-validation`, and it adds it without touching the two
jobs above:

- it carries the same repository-owner guard;
- it runs no editor and takes no licence seat, so it costs seconds and cannot disturb the licensing
  budget the Unity job is careful about;
- it is selected from the existing dispatch inputs (`run_anatomy_validation`, default on), because this
  workflow is dispatch only and a path filter on a dispatch-only workflow would never fire;
- it fails on the data-level faults only: a record that does not parse, an identifier that disagrees
  with its file or folder, an identifier the registry does not hold, a missing mandatory member, an
  example record in the production tree, an index that no longer matches the records, a manifest
  member that resolves to nothing, and build output that was committed.

The authoritative metadata rules run in the Unity job, against the same records, in
`AnatomyRecordValidator`. `docs/task-003/05` says which rule lives where and why the two hosts do not
make two authorities.

The Unity job also collects two new trees into its artifact, for the same reason the URP global
settings asset is collected: `Assets/AddressableAssetsData`, which the editor creates on first open,
and `Assets/MEHR/Anatomy`, which the generator writes during the run. The GUID gate that proves the
committed project carries every asset its settings reference now runs over the Addressables
configuration as well, accepting a reference that resolves inside the collected project or inside an
installed package.
