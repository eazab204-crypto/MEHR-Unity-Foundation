# Dependency resolution and loading

Status: implemented in Stage B. The resolver and the residency manager are exercised by the assertion
suite; the Addressables loader is compiled but has never loaded a bundle, because no addressable
anatomy exists yet.

## 1. Manifests

An assembly manifest is the shape `docs/task-002/02` section 4.1 defines:

```json
{
  "id": "MEHR-ASM-GI-ABD-ILEOCAECAL",
  "displayName": "Caecum, appendix and ileocaecal junction",
  "structures": ["MEHR-GI-ABD-CAECUM-00", "MEHR-GI-ABD-APPENDIX-00"],
  "requires": ["MEHR-ASM-AR-ABD-ILIOCAECAL-ARCADE"],
  "optional": ["MEHR-ASM-NE-ABD-AUTONOMIC"]
}
```

A scenario manifest is the closed set a scenario needs:

```json
{
  "id": "MEHR-SCN-OPEN-APPENDECTOMY",
  "displayName": "Open appendectomy",
  "required": ["MEHR-ASM-GI-ABD-ILEOCAECAL"],
  "reference": []
}
```

`requires` is a directed edge and `optional` is not. A structure that the task cannot be completed
without is `required`; a structure shown for orientation is `reference` and is droppable.

## 2. Resolution

`AnatomyDependencyResolver` closes the graph before anything loads:

1. A declared identifier is looked up as a structure record first, then as an assembly.
2. An assembly expands into its `structures` (carrying the caller's priority), its `requires`
   (transitive, same priority) and its `optional` (always reference).
3. A cycle in `requires` is reported, not followed.
4. An identifier that is neither a record nor an assembly is reported, not skipped.
5. Required wins: anything reachable both ways is loaded as required, so a structure is never demoted
   because another declaration mentioned it as orientation.
6. The result is a closed set with a stable order: required sorted, then reference sorted, plus the
   assembly expansion order.

The resolver takes plain dictionaries and returns a plain object. It has no Unity dependency, which is
what makes "testable independently of Unity rendering" true rather than aspirational: the suite drives
it with fixtures and in-memory manifests.

Manifest validation is separate from resolution: repeated declarations inside one manifest, members
that resolve to nothing, and assembly cycles are reported before a scenario is ever resolved.

## 3. Residency

`AnatomyResidencyManager` enforces docs/task-002/02 section 5:

- Required structures load first and are never unloaded while the scenario is active, including under
  memory pressure.
- Reference structures load after them and are released first under pressure, in reverse order.
- A structure loaded by two consumers is unloaded when the last one releases it.
- A structure outside the active scenario's closed set cannot be acquired at all, which is the
  mechanism that stops the whole library loading because it happens to exist.
- A required load failure stops activation. A reference load failure drops that structure and the
  scenario still runs.
- Deactivation reports any consumer that still holds a structure instead of quietly clearing it, so a
  leak shows up as a failed assertion rather than as memory that never comes back.
- `BuildReport` states what is resident, what is resident that should not be, and what is still held.

## 4. The loader seam

`IAnatomyAssetLoader` is the only thing residency knows about. `AddressablesAnatomyLoader` is the
production implementation: the address of a structure is its anatomical identifier, one handle per
identifier, released exactly once.

The seam exists so the residency rules are tested against a fake loader that can fail on demand. That
is how the suite proves a required failure stops activation and how it proves a duplicate load cannot
happen, without a bundle, a headset or a frame of rendering.

## 5. What is verified, and what is not

| Claim | Status |
| --- | --- |
| a scenario closes over its assemblies transitively | Automated Test Verified |
| required beats reference | Automated Test Verified |
| a missing member, a cycle and a repeated declaration are reported | Automated Test Verified |
| two scenarios share a structure without interfering | Automated Test Verified |
| reference counting, no premature unload, no duplicate load, leak reporting | Automated Test Verified |
| the Addressables loader loads and releases a real bundle | not verified; no addressable anatomy exists |
| residency on a Quest 3 under real memory pressure | not verified; no hardware |

Nothing in this document is Device Verified, and no row of the CI report claims it is.
