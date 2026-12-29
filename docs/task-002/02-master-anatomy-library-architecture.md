# Master anatomy library architecture

Task 002, deliverable 2. Status: **proposal, pending owner approval**.

The library is the product's long-term asset: hundreds of structures, several systems, many
scenarios, one headset. The architecture below exists to answer three questions at any moment:
*what is in the library*, *what is loaded right now*, and *what depends on what*.

## 1. Principles

1. **The structure is the atom.** One structure, one identifier, one metadata record, one asset per
   LOD. Everything else is composition.
2. **Loading follows the scenario, never the library.** The library is a catalogue; a scenario is a
   working set.
3. **Dependencies are declared, not discovered.** A scenario, an assembly and a structure all
   declare what they need; nothing is pulled in implicitly by a prefab reference.
4. **Nothing is duplicated on disk or in memory.** Shared sub-structures and shared materials are
   referenced once.
5. **Every level is inspectable without Unity.** Manifests are plain text; the library can be
   audited, diffed and validated in CI without opening the editor.
6. **Capability is declared, not assumed.** A structure says whether it is static, interactive or
   manipulable, and the runtime reads that rather than guessing from the mesh.

## 2. Library layers

```
Master Anatomy Library
├── L0  Identity + metadata      one record per structure (see 03), no geometry
├── L1  Structure assets         <AnatomicalId>_LOD0..2.glb  + interaction mesh
├── L2  Assemblies               named groups of structures that belong together
│                                 (e.g. GI-ABD-CAECUM-ASSEMBLY: caecum + appendix + ileocaecal junction)
├── L3  Systems                  region-scoped collections (GI-ABD, VS-ABD, NS-LUMB, SK-PELV ...)
├── L4  Scenario sets            the declared working set of a scenario (ScenarioAssetSet)
└── L5  Shared environment       OR shell, instruments, lighting rigs, UI anchors (not anatomy)
```

Only L1 is anatomical geometry. L0 is data, L2-L4 are composition, L5 is everything that is not
anatomy. A scenario references L2-L5 and never L1 directly, so a structure can be re-assembled
without touching scenarios.

## 3. Depth layers and progressive reveal

Anatomy is layered from deep to superficial. The library models that explicitly, because a surgical
approach is a sequence of layers and an educational scenario is often a sequence of reveals.

| Layer | Content | Typical reveal order |
| --- | --- | --- |
| `D0` deep | prevertebral and posterior structures, deep vessels and nerves | last out, first in |
| `D1` cavity | organs, visceral peritoneum, retroperitoneal structures | after the wall opens |
| `D2` wall-deep | transversalis fascia, muscle layers, transversus abdominis, internal oblique | peeled in reverse order |
| `D3` wall-superficial | external oblique, subcutaneous fat, Scarpa's fascia | first to be divided |
| `D4` skin | epidermis and dermis | first incision, first to be retracted |

Each structure carries a `depthLayer` field. A scenario can then:

- reveal or hide a whole layer (`showLayer("D3")`);
- reveal from deep to superficial for study, or superficial to deep for an approach;
- keep a layer resident but invisible, so a reveal does not stall on a load.

Reveal is a visibility and loading policy, not a geometry operation. It is the runtime's job to make
it smooth; the library's job is to make it expressible.

## 4. Dependency-aware loading

### 4.1 Declared dependencies

```yaml
# assembly: caecum + appendix + ileocaecal junction
id: MEHR-ASM-GI-ABD-ILEOCAECAL
structures:
  - MEHR-GI-ABD-CAECUM-00
  - MEHR-GI-ABD-APPENDIX-00
  - MEHR-GI-ABD-ILEUM-TERMINAL-00
requires:                      # assemblies or shared assets this one cannot do without
  - MEHR-ASM-VS-ABD-ILIOCAECAL-ARCADE
optional:
  - MEHR-ASM-NS-ABD-AUTONOMIC
```

`requires` is a directed edge. The loader closes the graph transitively before loading, so a
scenario cannot end up with an appendix and no blood supply because someone forgot a line.

### 4.2 Load pipeline

```
ScenarioAssetSet
      │  required[] + reference[]
      ▼
Dependency resolver  ──►  closed set of structure ids (cycle check, missing check)
      ▼
Group resolver       ──►  Addressables labels: sys:GI-ABD, reg:ABD, layer:D1, scen:appendectomy
      ▼
Loader               ──►  load required (blocking, budgeted), then reference (opportunistic)
      ▼
Residency manager    ──►  refcount per structure; unload reference before required under pressure
```

### 4.3 Packaging: Addressables

**Decision (proposed):** Unity Addressables, with groups aligned to library layers, not to scenarios.

| Group | Content | Packing rationale |
| --- | --- | --- |
| `mehr.core` | scripts, shaders, shared materials, UI | always resident, small |
| `mehr.anat.gi-abd` | GI abdominal structures, all LODs | one system per group keeps a system load to one bundle |
| `mehr.anat.vs-abd` | abdominal vessels | loaded when a scenario needs supply anatomy |
| `mehr.anat.ns-...` | nerves | as above |
| `mehr.asm.*` | assemblies that combine several structures | only when an assembly crosses system groups |
| `mehr.env.or` | operating room shell, instruments | scenario-independent |
| `mehr.scen.appendectomy` | scenario definition, layout, UI anchors | never contains anatomy |

Group-per-system is chosen over group-per-scenario because scenarios overlap heavily: the appendix
appears in an appendectomy scenario, in a general abdominal exam and in a future right hemicolectomy.
Duplicating it per scenario would triple its disk and memory cost and guarantee divergence between
copies.

Alternatives considered are in section 9.

## 5. Residency and memory

- **Reference counting per structure.** A structure loaded by two consumers is unloaded when the last
  one releases it.
- **Priority classes.** `required` structures are never unloaded while their scenario is active.
  `reference` structures are unloaded first under pressure, in reverse order of last visibility.
- **Budgets.** The memory ceiling and per-scenario targets are in `06-quest3-performance-strategy.md`.
  The library architecture's obligation is to make the budget enforceable: every structure's memory
  cost is known from its LOD triangle count and texture footprint before it is loaded.
- **No hidden residency.** A structure that is not in the active scenario's closed set must not be in
  memory; the residency report lists anything that is, and that report is part of the on-device test
  protocol.

## 6. Surgical simulation readiness

Task 002 does not implement surgery. It fixes how an asset declares what surgery it will support, so
that geometry is produced in a form the future system can use instead of being rebuilt.

### 6.1 Capability tiers

| Tier | What the asset supports | What it must contain | Runtime cost |
| --- | --- | --- | --- |
| **T-static** | look, identify, isolate, reveal | render mesh, materials, metadata | low |
| **T-interactive** | collide, retract, be probed, be highlighted | render mesh + interaction mesh + tissue properties + attachment points | moderate |
| **T-manipulable** | be incised, divided, resected, deformed | the above + watertight cuttable region + layer structure + surgical states | high, only where needed |

Every structure declares its tier. **Most of the library will be T-static**, and that is the point:
a caecum that is only ever looked at does not need a cutting mesh.

### 6.2 What a manipulable asset must declare

- `incisionRegions` - named regions where a cut may begin (a McBurney incision crosses skin,
  subcutaneous fat, Scarpa's fascia, external oblique aponeurosis, internal oblique, transversus
  abdominis, transversalis fascia, peritoneum: eight layers, each its own structure with its own
  region).
- `dissectionPlanes` - the planes a surgeon develops (for example between transversus abdominis and
  transversalis fascia).
- `attachmentGraph` - what is attached to what, and how firmly; the mesoappendix is not the same
  attachment as the appendicular artery.
- `tissueProperties` - the physical class of the tissue (see `03`), which drives how it responds.
- `surgicalStates` - the states the asset is authored to support (`intact`, `incised`, `retracted`,
  `divided`, `resected`), as declared in Task 001's contract and extended here.
- `vascularSupply` / `innervation` - which structures supply it, so bleeding and nerve preservation
  can be modelled against the graph rather than invented per scenario.

### 6.3 The appendectomy as an architectural validation reference

Open appendectomy through a McBurney incision is used as a *reference scenario* to test whether the
architecture can express a real operation. It is not modelled in this task. It demands, at minimum:

- a layered abdominal wall (D2-D4) where each layer is a separate structure with its own cuttable
  region;
- the peritoneal cavity opened at D1 with the caecum and terminal ileum identifiable;
- the appendix with its mesoappendix, and the appendicular artery as a separate structure inside it;
- the ileocolic vessels as supply anatomy, at `reference` priority;
- danger structures at `context` priority: the lateral cutaneous nerve of the thigh and the
  ilioinguinal nerve in the field, the ascending colon medially;
- reveal order that matches the operation: skin, fat, aponeurosis, muscle split, transversalis
  fascia, peritoneum, cavity, appendix.

If the architecture cannot express that list without special cases, the architecture is wrong. It
can: the list is a scenario set plus layer tags plus a dependency graph, with no new mechanism.

## 7. Versioning and dependency tracking

- Every structure record carries `revision` (monotonic integer) and `contentHash` (hash of the GLB
  set at that revision).
- Assemblies and scenarios pin structure revisions in their manifests. A scenario that wants "latest
  caecum" says so explicitly; the default is pinned.
- The library index is generated, never hand-edited: `tools/anatomy/index.json` is produced from the
  manifests and committed, so a diff shows exactly what entered the library.
- Breaking a structure's geometry (a new topology, a moved origin) increments its major revision and
  requires the assemblies that pin it to be re-validated. That check runs in CI.

## 8. Failure modes this architecture is designed to prevent

| Failure | Prevention |
| --- | --- |
| A scenario ships with missing anatomy | `ScenarioAssetSet.FindUnresolved` (already in Task 001) plus the dependency closure check |
| The whole body loads for one organ | scenario-declared closed set; residency report fails the test if anything else is resident |
| Two copies of the same structure diverge | one structure asset, referenced by identifier; duplicates fail CI |
| An asset is licensed for study but not for a subscription product | licence gate in the manifest (see `05`); a structure without a commercial-use source cannot enter a release build |
| A model is quietly wrong and reviewed as fine | validation status ladder with named reviewers; unreviewed structures are visible as such in the build report |
| Refactoring a scenario breaks anatomy | scenarios reference assemblies and identifiers, never raw assets or scene objects |

## 9. Alternatives considered

| Option | Why not chosen |
| --- | --- |
| **Additive scenes per system** | simple to author, but scene loading is coarse, hard to reference-count, and a scene cannot express "these three structures but not those two". Retained only for the OR environment, which is monolithic anyway. |
| **Raw AssetBundles without Addressables** | maximum control, minimum tooling: no dependency tracking, no reference counting, no catalogue. Rebuilding that tooling is not where MEHR's value is. |
| **One prefab per scenario with everything baked in** | the fastest first scenario and the slowest tenth; guarantees duplication and divergence. |
| **Resources folder** | loads into memory with the scene, no unloading, no dependency graph. Rejected outright. |
| **Group-per-scenario Addressables** | duplicates shared anatomy across scenarios; see 4.3. |

Addressables is chosen because it already provides the catalogue, dependency resolution, reference
counting and label-based grouping that this architecture would otherwise have to invent, and because
it is a first-party Unity package that works with the pinned editor version.

**Dependency to confirm:** Addressables is not installed in the accepted foundation. Adding it is a
Task 003 action (one package, then the existing package step in CI verifies resolution). Task 002
does not install it, because installing a package changes the accepted project and is out of scope.

## 10. What this document does not decide

- The exact bundle granularity inside a system (per structure or per assembly). It is a profiling
  question and the first real answer comes from measuring load times on device.
- Whether LODs ship in the same bundle as LOD0 or in separate bundles. Same reason.
- Compression per group (LZ4 versus LZMA). Default LZ4 for anatomy, revisit with measurements.
