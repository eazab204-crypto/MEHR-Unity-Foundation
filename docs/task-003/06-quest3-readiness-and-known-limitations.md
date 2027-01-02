# Quest 3 readiness and known limitations

Status: Stage B. This document lists what is verified and what is not, and it does not round a
limitation up to a capability.

## 1. Verification vocabulary

| Status | Means |
| --- | --- |
| Implemented | the code exists and is committed |
| Automated Test Verified | an assertion in CI checks the behaviour and passes |
| Build Verified | the editor built it in CI, with the pinned editor and the Android ARM64 player |
| Device Verified | it ran on a Quest 3, with a person, on hardware |

The owner has no Quest 3 attached to this work. Nothing in Task 003 is Device Verified, and no row
says so.

## 2. Where Task 003 actually stands

| Area | Status | Note |
| --- | --- | --- |
| Addressables pinned and configured | Build Verified | settings, core group and labels are created and verified in the run |
| Addressables content build | Build Verified | the build runs; it packs no content because the library is empty |
| Addressables runtime load and release | Automated Test Verified | the loader loads and releases the labelled fixture in the editor session; the fixture is a cube, not anatomy |
| A built bundle loaded on a device | not verified | no hardware, and nothing here claims it |
| Metadata validation | Automated Test Verified | 15 metadata assertions plus the data gate |
| Deterministic generation | Automated Test Verified | signature-based, second pass writes nothing |
| Registry integration | Automated Test Verified | the Task 001 gate runs again over generated assets |
| Dependency resolution | Automated Test Verified | closure, cycles, missing members, shared structures |
| Residency and reference counting | Automated Test Verified | against the loader seam, with a fake loader |
| Blender to GLB validation and export | Automated Test Verified | 12 checks on the fixture plus 5 negative checks that prove the checks reject a broken scene |
| Unity import and metadata join | Automated Test Verified | the GLB the anatomy job exports is imported, checked and removed again |
| Android ARM64 build | Build Verified | the APK is built by the existing step; the size is reported from the run |
| Frame rate, thermals, battery, comfort | not verified | no hardware |
| Controller, hand tracking, haptics | not verified | no hardware |
| Real memory pressure behaviour | not verified | the pressure path is tested logically, not under a real budget |

## 3. Provisional numbers are labelled

The Quest 3 strategy of `docs/task-002/06` is a set of design targets: 72 Hz first, 90 Hz later, 120 Hz
not required, and the clinical-detail priority order. Task 003 implements no budget enforcement
because there is nothing to measure: a triangle count on an empty library would be a number invented
to fill a table. When content exists, the budgets become measurable and the report will say what was
measured and on what.

## 4. Known limitations

1. **The library is empty.** Every anatomy row passes vacuously. The checks are proven against
   fixtures, and the report says "0 record(s)" rather than implying coverage of content that does not
   exist.
2. **No addressable anatomy.** The only addressable content is one labelled cube fixture standing
   in for a structure. The `mehr.anat.gi-abd` group exists because the fixture occupies it, and it
   holds nothing else.
3. **The loader is exercised in the editor, not on a device.** Loading runs through Addressables in
   the editor session, which proves the handle lifecycle and the residency rules. A bundle built by
   the content build being loaded and released in a player stays unverified until there is hardware.
4. **The lock file needs two runs.** Resolution and stability are separate facts, and the second run
   is the one that proves stability.
5. **The anatomy job is dispatch only.** No path filter, no push trigger. A dispatch that clears
   `run_anatomy_validation` skips it, which is the approved behaviour and also a way to skip a check.
6. **The first run after the package pin is slower.** The Library cache key includes the manifest, so
   the first Task 003 run reimports the project and saves a new Library cache. That is measured and
   reported, not estimated.
7. **Group packing settings are defaults.** Compression and bundle mode are decisions that need
   content to measure against.
8. **The data gate overlaps the editor checks.** It is a fast pre-check, not a second authority, and
   `docs/task-003/05` says which rules live where. If the two ever disagree, the editor result wins.
