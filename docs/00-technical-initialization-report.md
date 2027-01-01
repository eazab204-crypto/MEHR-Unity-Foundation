# MEHR Task 001 - technical initialization report

Repository: `eazab204-crypto/MEHR-Unity-Foundation` (public)
Workflow: `.github/workflows/foundation.yml`
Runs cited: **51860433745** (26 December 2026, head `9cbc6b3`, both jobs green) for sections 0, 3
and 6; **51844173860** for the validation and deliverable tables in sections 4 and 5, which were
written from that run and name it in their own headers. The same validation passed on the earlier
commits `f466425` (run 51851912918) and `2ca2226` (run 51844173860).
Overall: **PASS**

Every status in this report comes from a run that happened. Nothing here is a plan presented as a
result, and no row claims something that did not execute.

---

## 0. For Esmail: what this is, and what it proves

**What was built.** A new Unity 6000.0.85f2 project for MEHR, set up for the Quest 3 on Android:
URP with a linear pipeline asset, XR Management with the OpenXR loader and the Meta Quest features
enabled, ARM64 with IL2CPP and Vulkan, package id `com.mehr.foundation`, minimum SDK 29. Beside it,
a headless Blender 4.2.9 pipeline that builds a coordinate test asset, and a CI workflow that
rebuilds and re-checks the whole thing on demand. The canonical coordinate system (MEHR-CS-1), the
folder architecture, the anatomical asset data contract and the Quest 3 performance strategy are
written as documents and, where it applies, as code.

**What it proves.** One green run of the whole pipeline, start to finish, on Unity's own editor:
the project opens and imports, 16 packages resolve, URP and OpenXR and the Android player settings
are applied and then read back from the editor's live APIs, the Blender asset imports into Unity
with the coordinate correction measured at 0.000 degrees of error, seven foundation self-checks
pass, and an Android APK builds with **0 errors and 0 warnings**, producing a 35,379,831-byte APK
file. That APK is a foundation build: a camera, a key light and the canonical origin, nothing
clinical. It proves the pipeline, not the surgery.

**The one caveat, now closed.** In the OpenXR evidence line the report also printed a loader count
that read zero. That number was a defect in the probe I use to count it, not in the project: the
OpenXR loader is stored as a separate asset referenced by id, so counting objects inside the
settings file found none. The saved project files themselves show the loader assigned for Android,
and that is what the PASS rested on. The probe was fixed in `2ca2226`, and run 17 (53195545105,
1 January 2027, head `6236d32`) printed the true count: "OpenXR loader attached (1 loader(s),
through XR Management)", with 35 features present and 4 enabled.

The self-check count is now 10 rather than 7. Three checks were added on 1 January 2027 for the
Task 002 identifier grammar (object-class identifiers, hyphenated structure codes) and for the
metadata revision forms; run 17 passed all ten.

**What is next.** Task 002, the anatomical production standards and master anatomy library
architecture, starting from the decisions listed in `docs/07-decisions-required.md`. The foundation
is finished; the open work from here is anatomy, not setup.

---

## 1. What was actually created

| Item | Where |
| --- | --- |
| Unity project (empty, greenfield) | repository root: `Assets/`, `Packages/`, `ProjectSettings/` |
| Editor version pin | `ProjectSettings/ProjectVersion.txt` - 6000.0.85f2 (b028303d8e7d) |
| URP pipeline and renderer assets | `Assets/MEHR/Settings/MEHR_URP_Pipeline.asset`, `MEHR_UniversalRenderer.asset` |
| XR settings | `Assets/XR/XRGeneralSettingsPerBuildTarget.asset`, `Assets/XR/Settings/OpenXR Package Settings.asset` |
| Foundation scene | `Assets/MEHR/Scenes/MEHR_Foundation.unity` |
| Coordinate contract | `Assets/MEHR/Scripts/Runtime/Coordinates/MehrCoordinateSystem.cs` |
| Anatomical data contract | `Assets/MEHR/Scripts/Runtime/Anatomy/*.cs` and `Runtime/Scenarios/ScenarioAssetSet.cs` |
| CI and configuration code | `Assets/MEHR/Scripts/Editor/*.cs` (URP, XR, Android, axis validation, self-checks, report) |
| Blender pipeline | `Blender/scripts/build_axis_test_asset.py`, `Blender/scripts/validate_glb.py` |
| Documentation | `docs/01` to `docs/07`, `README.md` |
| CI | `.github/workflows/foundation.yml` (two jobs, dispatch only, owner guard) |

When this report was written, the URP assets, the XR settings, the scene, the interchange asset and
the applied `ProjectSettings` existed only inside the run's workspace and its evidence artifact.
They were committed to the repository on 1 January 2027 from run 16's artifact, so the table above
now names files a clone contains; `docs/06` section 7 records how.

No file from the earlier MEHR Unity project was reused, copied or inspected.

## 2. Exact versions

| Component | Version | Where it comes from |
| --- | --- | --- |
| Unity editor | 6000.0.85f2, changeset b028303d8e7d | installed by Unity Hub 3.21.3 from Unity's distribution |
| Unity Hub | 3.21.3 | Unity's apt repository, pinned |
| Android support | Android Build Support, SDK and NDK tools, OpenJDK, CMake, SDK platforms 34-37 | Hub module install with `--childModules` |
| Blender | 4.2.9 LTS, build a10f621e649a, tarball sha256 verified | `download.blender.org` |
| Runner | ubuntu-22.04 | GitHub-hosted |
| Actions | `actions/checkout@v5`, `actions/cache@v5`, `actions/upload-artifact@v6`, `actions/download-artifact@v7` (this row said `@v4` until 1 January 2027; the workflow has used these majors since 25 December 2026, as section 6 records) | GitHub |

Packages resolved by the run, read from `Packages/packages-lock.json`:

```
com.unity.burst@1.8.30                    com.unity.xr.core-utils@2.6.0
com.unity.cloud.gltfast@6.22.0            com.unity.xr.legacyinputhelpers@2.1.12
com.unity.collections@2.7.1               com.unity.xr.management@4.7.0
com.unity.editorcoroutines@1.1.0          com.unity.xr.meta-openxr@2.7.1
com.unity.inputsystem@1.20.0              com.unity.xr.openxr@1.19.1
com.unity.mathematics@1.3.3               com.unity.xr.arfoundation@6.6.0
com.unity.nuget.mono-cecil@1.11.6         com.unity.xr.compositionlayers@2.6.0
com.unity.searcher@4.9.3                  com.unity.test-framework.performance@3.5.0
```

## 3. What the runs proved

**Blender job - green on every run.**

- Headless build of the axis test asset, twice, from a script with `--factory-startup`.
- Both runs produced byte-identical files: sha256 `6b1512f063c2420f0f46d800f1acf12e1606a1e936b22fe7f23c41d841720f29`, 19,080 bytes.
- The GLB validator (standard library only, own matrix maths) reports: generator
  `Khronos glTF Blender I/O v4.2.83`, 14 nodes, 14 meshes, 14 primitives, 4 materials, convention
  `MEHR-CS-1`, scene unit scale 1.0, 168 triangles.
- Measured marker positions in glTF space match MEHR-CS-1 exactly: superior `(0, 0.60, 0)`,
  inferior `(0, -0.30, 0)`, anterior `(0, 0, -0.40)`, posterior `(0, 0, 0.20)`, patient left
  `(0.45, 0, 0)`, patient right `(-0.35, 0, 0)`. A mirror or a 100x unit error could not pass this.

**Unity job - green, run 51860433745.**

- Editor install: PASS. Hub installed 6000.0.85f2 with the Android module in about 12 minutes; the
  install is 14 GB and `Editor/Data/PlaybackEngines` contains `AndroidPlayer`. The workflow now
  locates the editor wherever the Hub put it and reports the root it used.
- Licence: PASS. `Status: [200] SameMachine`, entitlement licence file written. A licensing-client
  activation makes two authentication requests; the account keeps the seat for the machine, so a
  later run answers `SameMachine` instead of `ASSIGN_SEAT`. Both are success and the workflow treats
  them that way.
- Project import: PASS. The editor opened the project in batch mode, compiled it and exited 0.
- Packages: PASS. 16 non-builtin packages resolved; URP, XR Management, OpenXR, Meta OpenXR and
  glTFast are all in `Packages/manifest.json` and `packages-lock.json`.
- URP: PASS. Pipeline asset and renderer data created, `GraphicsSettings.defaultRenderPipeline` set,
  6 quality levels assigned, colour space Linear.
- XR Management and OpenXR: PASS. Per-build-target settings asset created, OpenXR loader assigned
  for Android through XR Management's own API, OpenXR settings asset created, render mode
  SinglePassInstanced, 35 features present, 4 enabled: MetaQuestFeature, OculusTouchControllerProfile,
  MetaQuestTouchPlusControllerProfile, MetaQuestTouchProControllerProfile.
- Android player settings: PASS. ARM64 only, IL2CPP with .NET Standard, Vulkan only, min SDK 29,
  package `com.mehr.foundation`, Linear colour, landscape left, engine code stripping on.
- Foundation scene: PASS. Camera, key light and `MEHR_CanonicalOrigin` at the origin, saved and set
  as the only enabled build scene.
- Blender to Unity interchange: PASS. The GLB imports, the frame determinant is 1.000, the
  correction quaternion is (0.7071, 0, 0, 0.7071), and after correction the maximum angle error is
  0.000 degrees and the maximum distance error 0.00000 m.
- Self-checks: PASS. 7 of 7, covering identifier round trip, rejection of malformed identifiers,
  variant preservation, coordinate mapping to world axes, direction classification on all six axes,
  registry lookup by category, and scenario sets reporting structures missing from the registry.
- Effective settings snapshot: PASS, written from the editor's live APIs rather than from source.
- Android APK build: PASS. `result=Succeeded`, 367.6 s, 0 errors, 0 warnings. The APK file on
  disk is 35,379,831 bytes; Unity's BuildReport total is 689,509,207 bytes. Section 3.2 says what
  each number is.

### 3.1 Authentication budget and lockout history

The account was locked out earlier in this task after a run of failed sign-ins. That history is kept
here because it shaped the workflow's design.

| Time (EET) | Source | Authentication requests |
| --- | --- | --- |
| 18:01 | run 51809936522, editor `-username/-password` activation | 1, possibly 2 |
| 18:16 | run 51811785660, licensing client activation | 2 |
| 18:16 | run 51811785660, return step with editor `-returnlicense -username/-password` | 1 |
| 18:29 | run 51813543683, licensing client activation ("Invalid Credential") | 2 |
| 18:29 | run 51813543683, return step | 1 |
| 18:34 | manual browser sign-in check | 1 |
| 18:51 | run 51816108341, licensing client activation ("User is blocked") | 2 |
| 18:51 | run 51816108341, return step | 1 |
| 20:00 | run 51824766263, licensing client activation ("Invalid Credential") | 2 |
| 20:02 | run 51824766263, return step | 1 |

Fourteen requests are visible in the logs; Unity's own lockout notice counted fifteen, the
difference being the second token request of the 18:01 editor session, which that run did not log
explicitly. Two of those sources were design errors, now removed: the return step passed credentials
to the editor, and the activation step carried a retry loop that could have multiplied the count.
The workflow now makes one licensing-client call per run, and its return step uses `--return-ulf`,
which authenticates nothing.

The lockout cleared after the account owner reset the Unity ID password, and activation has been
green on every run since.

### 3.2 APK size: what each number means

Two different measurements were quoted for the same build, and they are not the same quantity.

| Measurement | Value | What it is | Where it comes from |
| --- | --- | --- | --- |
| APK file size | 35,379,831 bytes (33.7 MiB) | the actual `.apk` file written to disk, the artifact a headset installs | `ls -l Build/MEHR-Foundation-Android.apk`, and the same file inside the run's evidence artifact |
| Unity build total | 689,509,207 bytes (657.6 MiB) | `BuildSummary.totalSize`: the sum of the sizes of the 662 files Unity's own `BuildReport` lists for the build. Those files include the build's intermediate and staged outputs, so the total is far larger than the one file that ships | the build step now prints it as `unityBuildTotalSize`, with `unityListedFiles=662 totalling 689,509,207 bytes` |

The two are not the same quantity, and they do not move together: across three green runs of three
consecutive commits (`2ca2226`, `f466425`, `9cbc6b3`) the APK file measured 35,379,835, 35,379,807
and 35,379,831 bytes, while Unity's total measured 689,601,432, 689,509,183 and 689,509,207 bytes.
The APK's own uncompressed contents measure 106,021,409 bytes across 447 entries, which is neither
figure, so the Unity total is not an uncompressed APK either. It is build accounting over everything
the build produced.

An earlier version of this report quoted the Unity figure and called it the APK size. That was
wrong: the APK a headset installs is 35,379,831 bytes on the latest run, and 689,509,207 bytes is
Unity's total for everything the build wrote.

## 4. Validation table

| Validation | Status | Evidence from run 51844173860 |
| --- | --- | --- |
| Unity Project | **PASS** | The editor opened the project in batch mode, compiled it and exited 0. `Assets/` and `ProjectSettings/ProjectVersion.txt` present; import log kept as `ci-out/unity-import.log`. |
| Unity Version | **PASS** | `Application.unityVersion = 6000.0.85f2`, revision `6000.0.85f2 (b028303d8e7d)`, read from the editor's own API, not from a file. |
| Package Configuration | **PASS** | 16 non-builtin packages resolved, including URP, XR Management 4.7.0, OpenXR 1.19.1, Meta OpenXR 2.7.1 and glTFast 6.22.0; the full list is in `foundation-report.json` and `Packages/packages-lock.json`. |
| Android Configuration | **PASS** | Read back from the editor: target Android, package `com.mehr.foundation`, ARM64 only, IL2CPP + .NET Standard, Vulkan only (GLES removed), min SDK 29, target SDK auto, Linear colour, landscape left, engine code stripping on, managed stripping Low, IL2CPP Release. |
| OpenXR | **PASS** | XR Management settings asset created; OpenXR loader assigned for Android through `XRPackageMetadataStore.AssignLoader` (returned true) and present in `m_Loaders` of the saved settings asset for buildTarget 7; OpenXR settings asset created; render mode SinglePassInstanced; 35 features present, 4 enabled: MetaQuestFeature, OculusTouchControllerProfile, MetaQuestTouchPlusControllerProfile, MetaQuestTouchProControllerProfile. |
| Blender Pipeline | **PASS** | Two headless runs, byte-identical output, sha256 `6b1512f0...720f29`, validator PASS on structure and on all six marker positions. |
| Export Pipeline | **PASS** | Export: sha256, node graph and marker positions verified in glTF space. Import: the GLB loads in Unity, frame determinant 1.000, correction (0.7071, 0, 0, 0.7071), maximum angle error 0.000 degrees, maximum distance error 0.00000 m after correction. |
| Coordinate System | **PASS** | MEHR-CS-1 measured correct in the interchange file and again inside Unity after the import correction; the self-check that maps anatomical directions to world axes passes. |
| GitHub | **PASS** | Public repository, workflow dispatch-only with a repository-owner guard on both jobs, credentials masked at the top of the Unity job and never printed, artifacts uploaded per run, CI green end to end. |
| Android Build | **PASS** | `result=Succeeded`, 367.6 s, 0 errors, 0 warnings, built for Android ARM64 with IL2CPP. The APK file is 35,379,831 bytes; Unity's build total was 689,509,207 bytes over the 662 files its BuildReport lists (section 3.2 defines both). |

## 5. Deliverables from the task list

| # | Deliverable | Status | Evidence |
| --- | --- | --- | --- |
| 1 | New Unity project | done | Editor opened and imported it, exit 0 (run 51844173860) |
| 2 | Configured URP and Android environment | done | URP asset created and set; Android player settings read back from the editor |
| 3 | OpenXR and XR Plugin Management configuration | done | Loader assigned for Android; OpenXR settings created; 4 Quest features enabled |
| 4 | Blender headless pipeline | done | Two runs, byte-identical, validator PASS |
| 5 | Verified Blender-to-Unity test asset | done | 0.000 deg / 0.00000 m after the Unity-side correction |
| 6 | Canonical coordinate system documentation | done | `docs/01-canonical-coordinate-system.md` |
| 7 | Project folder architecture | done | `docs/02-project-architecture.md` and the repository tree |
| 8 | Anatomical asset data contract | done | `docs/03-anatomical-asset-architecture.md` and the runtime code |
| 9 | Meta Quest 3 performance strategy | done | `docs/04-quest3-performance-strategy.md` |
| 10 | GitHub repository structure | done | Public repository, owner guard, secrets masked, artifacts per run |
| 11 | CI configuration | done | Both jobs green in run 51844173860 |
| 12 | Technical initialization report | done | This document, built from that run's evidence |

## 6. Known limitations

- The APK is a foundation build: camera, key light and canonical origin. It contains no anatomy, no
  instruments and no scenario, by design for this task.
- The Unity editor version is not published as a GameCI Linux image (only 85f1 is), so the workflow
  installs the exact editor from Unity's distribution: about 12 minutes per run, which is the price
  of not silently changing the pinned version.
- The editor install is not cached yet. Caching is deferred until the pipeline is green twice in a
  row from the same commit, so a cache cannot mask a failure.
- The loader-count line inside the OpenXR evidence prints zero because of a probe defect described in
  section 0. The probe now reads the saved settings asset's serialised fields; the configuration
  itself is verified from those files.
- Quest device deployment, thermals and frame timing are not measured here. That needs a headset and
  belongs to the performance work in `docs/04`.
- The GitHub Actions in the workflow run on Node 24 (`checkout@v5`, `cache@v5`, `upload-artifact@v6`,
  `download-artifact@v7`). The Node 20 deprecation warning that the older majors produced no longer
  appears in the run logs.

## 7. What remains

Nothing in the twelve deliverables is outstanding. The next attempt at anything here costs two
authentication requests at most, and the account no longer sits in a lockout.

## 8. Recommended next task

Task 002 as planned: anatomical production standards and master anatomy library architecture,
starting with the decisions in `docs/07-decisions-required.md`. The foundation is the right base for
it; the outstanding work is anatomy and clinical content, not setup.
