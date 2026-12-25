# MEHR Task 001 - technical initialization report

Repository: `eazab204-crypto/MEHR-Unity-Foundation` (public, created for this task)
Workflow: `.github/workflows/foundation.yml`
Latest run cited: 51813543683 (25 December 2026)
Overall status: **foundation built and reproducible; the Unity half is BLOCKED on a Unity
account credential, not on the code.**

Every status below comes from a real run. Nothing in this report is a plan presented as a result.

---

## 1. What was actually created

| Item | Where |
| --- | --- |
| Unity project (empty, greenfield) | repository root: `Assets/`, `Packages/`, `ProjectSettings/` |
| Editor version pin | `ProjectSettings/ProjectVersion.txt` - 6000.0.85f2 (b028303d8e7d) |
| Package manifest | `Packages/manifest.json` - built-in modules only; URP, XR Management, OpenXR, Meta OpenXR and glTFast are resolved by the package step so Unity picks versions that exist for this editor |
| Coordinate contract | `Assets/MEHR/Scripts/Runtime/Coordinates/MehrCoordinateSystem.cs` |
| Anatomical data contract | `Assets/MEHR/Scripts/Runtime/Anatomy/*.cs` (identifier, metadata, registry, structure) and `Runtime/Scenarios/ScenarioAssetSet.cs` |
| CI and configuration code | `Assets/MEHR/Scripts/Editor/*.cs` (URP, XR, Android, axis validation, self-checks, report) |
| Blender pipeline | `Blender/scripts/build_axis_test_asset.py`, `Blender/scripts/validate_glb.py` |
| Documentation | `docs/01` to `docs/07`, `README.md` |
| CI | `.github/workflows/foundation.yml` (two jobs, dispatch only, owner guard) |

No file from the earlier MEHR Unity project was reused, copied or inspected.

## 2. Exact versions

| Component | Version | Where it comes from |
| --- | --- | --- |
| Unity editor | 6000.0.85f2, changeset b028303d8e7d | installed by Unity Hub 3.21.3 from Unity's distribution |
| Unity Hub | 3.21.3 | Unity's apt repository, pinned |
| Android support | Android Build Support, SDK and NDK tools, OpenJDK, CMake, SDK platforms 34-37 | Hub module install with `--childModules` |
| Blender | 4.2.9 LTS, build a10f621e649a, tarball sha256 verified | `download.blender.org` |
| Runner | ubuntu-22.04 (image 20261213.390.1) | GitHub-hosted |
| Actions | `actions/checkout@v4`, `actions/cache@v4`, `actions/upload-artifact@v4`, `actions/download-artifact@v4` | GitHub |
| Unity packages | not yet resolved - see row 3 of the table | `Packages/packages-lock.json` after a successful package step |

## 3. What the runs proved

**Blender job - PASS, every run.**

- Headless build of the axis test asset, twice, from a script with `--factory-startup`.
- Both runs produced byte-identical files: sha256 `6b1512f063c2420f0f46d800f1acf12e1606a1e936b22fe7f23c41d841720f29`, 19,080 bytes.
- The GLB validator (standard library only, own matrix maths) reports: generator
  `Khronos glTF Blender I/O v4.2.83`, 14 nodes, 14 meshes, 14 primitives, 4 materials, convention
  `MEHR-CS-1`, scene unit scale 1.0, 168 triangles.
- Measured marker positions in glTF space match MEHR-CS-1 exactly: superior `(0, 0.60, 0)`,
  inferior `(0, -0.30, 0)`, anterior `(0, 0, -0.40)`, posterior `(0, 0, 0.20)`, patient left
  `(0.45, 0, 0)`, patient right `(-0.35, 0, 0)`. Scale and handedness are therefore correct in the
  interchange file, and a mirror or a 100x unit error could not have passed.

**Unity job - the editor installs, then the run stops.**

- Editor installation: PASS. Unity Hub installed 6000.0.85f2 with the Android module and its child
  modules in about 7 minutes; the install is 14 GB at `/opt/unity/editors/6000.0.85f2` and
  `Editor/Data/PlaybackEngines` contains `AndroidPlayer`.
- Licence activation: **BLOCKED**. The licensing client (the mechanism GameCI itself uses for
  Personal seats) returned, verbatim:

```
An error occured during Activation. Details:
Failed getting authentication token. Unauthorized: {
  "message" : "Invalid Credential",
  "code" : "143.002"
}
Status: 401
```

- Independently checked outside CI: signing in to `login.unity.com` with the stored Unity ID
  credential gets past the email step and is rejected at the password step; the account then
  reports "You are temporarily locked out of your account due to successive login failures".
  The stored password does not authenticate.
- Everything downstream of activation has never executed: project import, package resolution, URP
  configuration, XR configuration, Android player settings, the Unity-side axis measurement, the
  self-checks, the effective-settings snapshot and the APK build.

### 3.1 Authentication budget and lockout history

Unity locks an account after a run of failed sign-ins, and a licensing-client activation makes
**two** authentication requests (assign the seat, then update the entitlement licence file). That
budget is now part of the design, not an accident:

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

Fourteen requests are visible in the logs; Unity's own lockout notice counts fifteen, the
difference being the second token request of the 18:01 editor session, which that run did not log
explicitly.

Two of those sources were design errors, now removed from the workflow:

- the **return step** passed credentials to the editor, so every run - including runs whose
  activation had already failed - spent another request on a seat that was never taken;
- the activation step had a **retry loop**. It never actually iterated, because none of the
  failures matched its transient-error pattern, but it could have multiplied the count by five.

The workflow now makes **one** licensing-client call per run (2 requests) and its return step uses
`--return-ulf`, which authenticates nothing. The editor route with `-username/-password` is gone.

## 4. Validation table

| Validation | Status | Evidence |
| --- | --- | --- |
| Unity Project | **BLOCKED** | The editor has never opened the project: activation fails before the import step. The project tree exists (Assets, Packages, ProjectSettings) but "imports successfully" is not proven. |
| Unity Version | **PASS (declaration and installation)** | `ProjectSettings/ProjectVersion.txt` pins 6000.0.85f2 (b028303d8e7d); Hub installed exactly that version and changeset; `/opt/unity/editors/6000.0.85f2` is 14 GB with `AndroidPlayer` present. The editor has not yet reported `Application.unityVersion` itself - that row is NOT TESTED. |
| Package Configuration | **NOT TESTED** | The manifest currently declares only built-in modules. URP, XR Management, OpenXR, Meta OpenXR and glTFast are resolved by the package step, which has never run, so there is no resolved version list and no `packages-lock.json` yet. |
| Android Configuration | **NOT TESTED** | `AndroidConfiguration.Apply()` has never executed. ARM64, IL2CPP, Vulkan-only, min SDK 29 and package id `com.mehr.foundation` are written in code and unverified in an editor. |
| OpenXR | **NOT TESTED** | `XrConfiguration.Apply()` has never executed. The loader assignment and the Quest feature enablement are reflection code that has never been compiled, let alone run. |
| Blender Pipeline | **PASS** | Two headless runs, byte-identical output, validator PASS (see section 3). |
| Export Pipeline | **BLOCKED (half verified)** | Export from Blender: PASS (sha256, node graph, marker positions). Import into Unity: NOT TESTED - the import step never ran. |
| Coordinate System | **BLOCKED (half verified)** | MEHR-CS-1 is correct in the glTF file (all six markers measured). The Unity-side correction and re-measurement have never run. |
| GitHub | **PASS** | Public repository, one commit authored as the project owner, clean structure, `.gitignore`/`.gitattributes`, workflow active, owner guard on both jobs, two repository secrets set and masked, artifacts uploaded per run. |
| Android Build | **NOT TESTED** | No build has been attempted; the build step is downstream of activation. |

## 5. Deliverables from the task list

| # | Deliverable | Status |
| --- | --- | --- |
| 1 | New Unity project | created; import BLOCKED |
| 2 | Configured URP and Android environment | code written; execution NOT TESTED |
| 3 | OpenXR and XR Plugin Management configuration | code written; execution NOT TESTED |
| 4 | Blender headless pipeline | done and verified |
| 5 | Verified Blender-to-Unity test asset | export verified; Unity import NOT TESTED |
| 6 | Canonical coordinate system documentation | done (`docs/01`) |
| 7 | Project folder architecture | done (`docs/02`, tree in repo) |
| 8 | Anatomical asset data contract | done (`docs/03`, runtime code) |
| 9 | Meta Quest 3 performance strategy | done (`docs/04`) |
| 10 | GitHub repository structure | done and verified |
| 11 | CI configuration | done; Blender job green, Unity job blocked at activation |
| 12 | Technical initialization report | this document |

## 6. Known limitations

- The Unity editor version is not published as a GameCI Linux image (only 85f1 is), so the workflow
  installs the exact editor from Unity's distribution. That costs about 7 minutes per run and is
  the price of not silently changing the pinned version.
- The editor install is not cached yet. Caching is deliberately deferred until a run is green, so a
  cache cannot mask a real failure.
- The editor and Android module together are 14 GB; the workflow frees disk space first.
- Everything Unity-side is written but unproven. The reflection layer that configures URP, XR and
  OpenXR has never been compiled by Unity; the first successful run is where it gets tested.

## 7. What unblocks it

One action, by the project owner: reset the Unity ID password at id.unity.com and save the new one
in the vault entry "Unity ID (Esmail)" through the vault link sent with this report. If the account
signs in with Google, a Unity password has to be created first, because the licensing client has no
federated sign-in path.

The account is also inside Unity's own lockout window after the failed attempts above; the reset page
may refuse him until that clears. Nothing in the repository needs to change, and the next attempt
costs at most two authentication requests.

## 8. Recommended next task

Task 002 as planned (anatomical production standards and master anatomy library architecture),
starting with the decisions in `docs/07-decisions-required.md`. The foundation is the right base
for it; the outstanding work here is evidence, not design.
