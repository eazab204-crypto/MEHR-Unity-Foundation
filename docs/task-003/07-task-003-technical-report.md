# Task 003 technical report

Written at the end of Stage E from the run that validated the final commit, not from notes. Every
number below comes from that run or from the repository at that commit.

## 1. Baseline and branch

| Item | Value |
| --- | --- |
| Repository | `eazab204-crypto/MEHR-Unity-Foundation` |
| Baseline | `main` at `4312251da975e3545c1401fcf42aacd05e5a0f8d` |
| Branch | `task-003` (renamed from `task-003-anatomy-infrastructure` at the owner's suggestion, same commits) |
| Commits above the baseline | 8 |
| Files changed | 85: 76 added, 9 modified, 0 deleted |
| Merged into main | no, by instruction: Task 003 merges when the owner says so |

## 2. The run that validates it

| Item | Value |
| --- | --- |
| Run | 53297925883 |
| Conclusion | success, attempt 1 |
| Wall clock | 8 min 11 s (12:33:04 to 12:41:15 UTC) |
| Report rows | 42, all PASS, 0 FAIL, 0 BLOCKED, 0 NOT TESTED |
| Artifact | `mehr-foundation-evidence` and `mehr-anatomy-evidence` |

Runs before it, kept on the record rather than tidied away: 29 (red, a compile error in the resolver
signature), 30 (red, the loader measured record depth from the wrong root so the fixture library
loaded nothing), 31 (green, Stage B), 32 (red, the anatomy group had no schemas so the content build
packed nothing), 33 (green, Stage C), 34 (green, Stage D), 35 (green, this one).

## 3. Packages

| Item | Value |
| --- | --- |
| Unity | 6000.0.85f2 (b028303d8e7d), unchanged |
| Addressables | `com.unity.addressables` 2.10.4, pinned exactly in `Packages/manifest.json` |
| Lock | `Packages/packages-lock.json`, resolved by the editor and committed |
| Added by Addressables | `com.unity.profiling.core` 1.0.2, `com.unity.scriptablebuildpipeline` 2.6.3 |
| Unchanged | `com.unity.test-framework` stays at 1.6.0 |
| Blender | 4.2.9 LTS, the same tarball and sha256 as the foundation job |

**Lock verification.** Run 30 resolved the package and its artifact lock was byte-identical to the
committed one. Run 31 re-resolved against the committed lock and its artifact lock was again
byte-identical. Runs 33, 34 and 35 each returned the lock unchanged. Resolution and stability are two
separate recorded facts, not one claim.

## 4. Addressables configuration

| Item | Value |
| --- | --- |
| Groups | 2: `mehr.core` (always resident) and `mehr.anat.gi-abd` |
| Labels | 9: `layer:D0` to `layer:D4`, `cap:T-static`, `cap:T-interactive`, `cap:T-manipulable`, and Addressables' own built-in `default` |
| Entry labels | `sys:GI-ABD`, `reg:ABD`, `layer:D1`, `cap:T-interactive` |
| Addressable entries | 1: the fixture at address `MEHR-GI-ABD-APPENDIX-00` |
| Content build | Succeeded, 1 bundle, 127,048 bytes under `Library/com.unity.addressables/aa` |
| Committed configuration | 32 files under `Assets/AddressableAssetsData` |
| Committed generated assets | 7 files under `Assets/MEHR/Anatomy` (the registry, the generator manifest, the fixture prefab) |

Group and label names are produced by `AnatomyAddressablesNames` and by nothing else. A name outside
the approved scheme fails the configuration step.

## 5. Metadata and registry

Schema version 2 of `docs/task-002/03` section 4, read with a strict JSON parser so a missing member
and a null one are different findings and every error carries a line and a column. Twenty issue codes
cover the rules of section 7 and the field rules of section 4.1; `docs/task-003/02` lists them.

The record tree holds 0 structure records, because Task 003 ships no production anatomy. The
generated index matches it, the generator writes nothing, and the registry gate passes over the empty
library. Those rows are honest about it: they report "0 record(s)" rather than implying coverage.

## 6. Validation, by identifier

| Set | Count | Result |
| --- | --- | --- |
| `T003-DATA-001` to `011`, the editor-free data gate | 11 | 11 PASS |
| `T003-META-001` to `015`, metadata parsing and rules | 15 | 15 PASS |
| `T003-GEN-001` to `003`, generation and index | 3 | 3 PASS |
| `T003-DEP-001` to `006`, dependency closure | 6 | 6 PASS |
| `T003-RES-001` to `006`, residency and reference counting | 6 | 6 PASS |
| `T003-ADR-001` to `002`, Addressables naming | 2 | 2 PASS |
| `A1` to `A12`, Blender pipeline | 12 | 11 PASS, 1 SKIP (A6, no cited range) |
| `A-NEG-A1` to `A-NEG-A8`, negative twins | 5 | 5 PASS |
| **Total** | **60** | **59 PASS, 1 SKIP, 0 FAIL** |

The machine-readable report is `ci-out/task-003-test-report.json` inside the run artifact. It is this
project's own format, it states that it is not NUnit, and it counts a skipped check as a skip.

## 7. Android

| Item | Value |
| --- | --- |
| APK | `Build/MEHR-Foundation-Android.apk`, **36,512,239 bytes** |
| Build result | Succeeded, 0 errors, 1 warning, 74.0 s |
| Difference from main | +1,130,188 bytes: the Addressables runtime and the one fixture bundle |
| Task 001 rows | unchanged and green: URP, XR single manager, Android player settings, scene, interchange, OpenXR after build, 10 of 10 self-checks |

## 8. Build Verified and Device Verified

Build Verified: the pinned editor built the APK in CI with the Addressables runtime and the fixture
bundle in it. Automated Test Verified: the assertion suites, the data gate, the Blender checks and the
import check.

Device Verified: **nothing.** There is no Quest 3. No bundle has been loaded in a player, no frame has
been rendered on hardware, and no performance number in this project is measured on a device.
`docs/task-003/06` lists each unverified item.

## 9. Owner decisions still required

1. The merge word for `task-003`.
2. Where an object-class manifest lives (`Anatomy/assemblies/`, `Anatomy/scenarios/`). Task 002 gives
   a path rule for structure records only; Stage B chose the smallest rule and recorded it in
   `docs/task-003/02` rather than inventing a broader one.
3. Group packing settings (compression, bundle mode) are Addressables' defaults. Changing them needs
   content to measure against.
4. The anatomical reviewer names of `docs/07` item 7, still the one thing that blocks any clinical
   claim.

## 10. What is not done

Stage F is this document, and it is done. The Blender pipeline exists but no production structure has
been through it. The library is empty, so every anatomy row passes over nothing. Nothing was merged,
nothing was closed, and Task 004 was not started.
