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

## 4. Cost per run

The workflow is manual (`workflow_dispatch`) on purpose. Push-triggered runs on a private
repository would spend the free minute allowance on documentation commits. A full run is roughly
40 Actions minutes; the run report records the actual job durations.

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
- Package versions resolved by Unity and **committed** in `Packages/packages-lock.json`.
- Blender pinned by version and SHA-256.
- GitHub Actions pinned by major tag (`@v4`); pinning by commit SHA is a hardening step for later.
- Generated configuration (URP assets, XR settings, scene, ProjectSettings) is committed after the
  first successful run, so the project in the repository is the project that was built and a later
  run starts from real settings rather than from an empty folder.
