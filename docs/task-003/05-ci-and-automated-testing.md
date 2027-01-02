# CI and automated testing

Status: implemented in Stage B. This document describes what runs, where, and what it proves.

## 1. Two hosts, one set of rules

Task 003 validates in two places, and the split is deliberate:

| Where | What runs | Why there |
| --- | --- | --- |
| `anatomy-validation` job (no editor, no licence) | the data gate: 11 checks over the record tree, the registry, the manifests and the index | seconds instead of twenty minutes, and no editor seat spent on a broken JSON file |
| the existing Unity job, inside `FoundationCI.Run` | the authoritative validator, generation, the registry gate, the assertion suites, the Addressables build | the same editor version that builds the player |

The data gate is a pre-check, not a second implementation of the rules. It reads the same files and
checks the data-level faults: parse, path and identity agreement, registry membership, mandatory
members, example records in the production tree, index agreement, manifest resolution, and whether
build output was committed. The semantic rules of `docs/task-002/03` section 7 run in the editor
against the same records, in `AnatomyRecordValidator`, and that is the authoritative result.

## 2. The workflow is dispatch only, on purpose

`.github/workflows/foundation.yml` has no `push` and no `pull_request` trigger, and Task 003 did not
add one. The anatomy job runs on every dispatch unless the dispatcher clears `run_anatomy_validation`
in the dispatch inputs. That is the approved implementation: there is no path filter in this workflow
and none is claimed, because a path filter on a workflow that only runs when a person dispatches it
would never fire.

Both jobs keep the repository-owner guard, so a fork or a copy of the file cannot run them.

## 3. Check identifiers

Every check carries a stable identifier in one namespace, so a result can be looked up rather than
re-diagnosed from prose.

| Prefix | Owner |
| --- | --- |
| `T003-DATA-001` to `T003-DATA-011` | the data gate job, `tools/anatomy/validate_library.py` |
| `A1` to `A12`, `A-NEG-A1` to `A-NEG-A8` | the Blender pipeline job, `Blender/scripts/anatomy_pipeline_check.py` |
| `T003-META-001` to `T003-META-015` | metadata parsing and validation, `Task003SelfChecks` |
| `T003-GEN-001` to `T003-GEN-003` | index generation and generation refusal |
| `T003-DEP-001` to `T003-DEP-006` | dependency closure and manifest faults |
| `T003-RES-001` to `T003-RES-006` | residency, reference counting and leak reporting |
| `T003-ADR-001` to `T003-ADR-002` | Addressables group and label naming |
| `T003-SUITE-*` | a suite that threw instead of reporting |

## 4. The machine-readable report

`ci-out/task-003-test-report.json` is written by the checks themselves, inside the editor session, and
uploaded with the rest of the evidence. Each entry carries:

```json
{
  "id": "T003-META-004",
  "name": "Geometry that is not MEHR original is rejected",
  "status": "PASS",
  "expected": "one ANAT-GEOMETRY-ORIGIN issue",
  "actual": "a record with one deliberate fault produced ANAT-GEOMETRY-ORIGIN at geometryOrigin",
  "failure": "",
  "context": "unity 6000.0.85f2; platform LinuxPlayer; batch mode; project /home/runner/work/..."
}
```

Status is `PASS`, `FAIL` or `SKIP`. A check that could not run is `SKIP` with its reason and is never
counted as a pass. A failing check makes the step fail, which makes the run fail through the exit code
the foundation run already uses.

This is the project's own format. It is not NUnit XML, it does not claim NUnit compatibility, and the
project still has no test framework package and no asmdef. `ci-out/task-003-test-report.md` is the same
result as a readable table, and the foundation report gains one summary row per suite.

## 5. What the suites assert

Metadata: a clean fixture library validates with zero issues; a missing mandatory member, an undefined
enum, a foreign geometry origin, an unregistered identifier, a name that does not correspond to the
identifier, a malformed revision, a manipuable tier without an interaction mesh, an uncited dimension,
a record with no T1 or T2 source, malformed JSON, a duplicated identifier, an unresolved reference and
a content hash that does not match the files are each rejected with the expected code. Both revision
forms the Task 001 contract accepts are accepted here.

Generation: index text is identical across two passes; the committed index is current for the real
library and stale for the fixture library, which is what proves the comparison is sensitive; an
invalid library produces no assets.

Dependencies: the scenario closes over two assemblies; required beats reference; a missing member, a
cycle and a repeated declaration are reported; two scenarios share a structure without interfering.

Residency: a structure survives the first of two releases; pressure drops reference content and keeps
required content; a structure outside the closed set cannot be acquired; an outstanding hold is
reported on deactivation; a structure is requested once per activation; a required load failure stops
activation.

Naming: a record maps to `mehr.anat.gi-abd` with the four expected labels; four unapproved names are
refused.

## 6. The Blender checks, and why the negative ones are there

The anatomy job builds two scenes: the fixture, which must pass A1 to A12, and a deliberately broken
twin (unapplied scale of 2, no UV map, wrong collection, a name that is not an identifier). For each
of A1, A2, A3, A4 and A8 the run asserts that the check rejects the broken scene. Those assertions
carry their own identifiers, `A-NEG-A1` and so on, so a check that cannot tell a good scene from a
broken one is a reported failure rather than a quiet pass.

A6 reports `SKIP` on the fixture with its reason: the record cites no dimension range and inventing
one is forbidden. The full pipeline is described in `docs/task-003/04`.

## 7. Fixtures

`tools/anatomy/fixtures/library/` mirrors the production layout with three records, two assemblies and
two scenarios. Every record sets `exampleOnly: true`, carries no measurement and declares no geometry.
They sit outside `Anatomy/` and outside `Assets/`, and the suite builds its own identifier registry in
memory, because an identifier enters the official registry by a recorded decision and not by a test.

Cases the fixtures do not cover cleanly (a duplicate, a cycle, a missing member, a repeated
declaration) are built in memory from JSON text, so a deliberately broken input can never be mistaken
for a broken library.

## 8. Package lock verification

The lock file cannot be produced without an editor. The sequence, and the runs that carry it:

1. pin the package in `Packages/manifest.json`;
2. run: the editor resolves the package and the artifact carries `Packages/packages-lock.json`;
3. commit that lock file unchanged;
4. run again: the editor resolves the same set and the committed lock does not change.

Only step 4 makes the lock "stable", and the technical report cites the run that proves it. One run
proves resolution, not stability.
