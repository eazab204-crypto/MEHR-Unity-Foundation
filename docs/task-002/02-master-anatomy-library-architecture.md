# Master anatomy library architecture

Task 002, deliverable 2. Status: **accepted by the project owner on 29 December 2026**, merged into `main` as `4738a8f`. The corrections applied before acceptance are recorded in deliverable 7. Clinical and anatomical review is still outstanding (D1), so nothing here is a clinical approval.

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
7. **The library is ours.** Owner decision D2: every shipped structure is original MEHR geometry,
   authored against cited references. No third-party mesh is used as production geometry and none is
   derived into one, and owner decision D3 keeps share-alike sources out of the library entirely. The
   library therefore carries no licence obligation that could later force a rebuild.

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

*Open, 2 January 2027: two identifiers in the example above use system codes the vocabulary of
deliverable 3 does not define. `VS` and `NS` do not exist there; the vocabulary has `AR` and `VE` for
arterial and venous and `NE` for nervous. The identifier registry (`Anatomy/identifier-registry.json`)
therefore does not reserve `MEHR-ASM-VS-ABD-ILIOCAECAL-ARCADE` or `MEHR-ASM-NS-ABD-AUTONOMIC`, and the
foundation run fails on either. Settling it is an owner decision: add the two codes to the
vocabulary, or correct the two identifiers.*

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

**Decision (owner decision D7):** Unity Addressables, with groups aligned to library layers, not to
scenarios. Package installation and implementation are deferred to Task 003, before the first
production anatomical asset is created; the accepted Task 001 foundation is not modified for it now.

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

### 6.4 Structure inventory for the first scenario (planning baseline)

Owner decision D8 asks for a phased structure inventory and complexity classification, and for any
effort estimate to be a separate proposal rather than a number smuggled into the architecture.

**Provenance note, stated plainly:** the review refers to a previously documented 45-structure Open
Appendectomy manifest. No such manifest exists in this repository or in the Task 001 documents - the
Task 001 appendectomy references are prose in `docs/01` and in `docs/04`, not a structure list. The
inventory below was therefore prepared for this correction pass, from the operation's anatomy.

**Owner resolution R2 (29 December 2026):** the missing manifest is not treated as an established source
and does not block progress. This 45-row inventory is the **provisional D8 planning baseline**, keeping
its four phases, complexity grades, evidence requirements, surgical capabilities and dependencies. If an
original manifest is later supplied from an external source, it is compared against this inventory and
the differences reported for owner review before anything is replaced or changed.

Complexity is graded for *production*, not for clinical difficulty:

| Grade | Meaning |
| --- | --- |
| **C1** | simple surface or sheet: low risk, few landmarks |
| **C2** | tubular or layered structure with a clear course |
| **C3** | organ with attachments, hilum and variation to represent |
| **C4** | small, variable, surgically decisive structure where the model must support interaction |

Phases: **P0** shared wall and cavity (every abdominal scenario needs it), **P1** the appendiceal
complex itself, **P2** supply and danger structures, **P3** context anatomy for orientation.

<div style="page-break-before: always"></div>

**P0 - abdominal wall and cavity (shared with every abdominal scenario)**

| No. | Structure (working name) | Phase | Geometry | Evidence needed | Surgical capability | Depends on |
| --- | --- | --- | --- | --- | --- | --- |
| 1 | Skin, right lower quadrant | P0 | C1 | T2 (layers), T3 (incision line) | incise, retract | - |
| 2 | Subcutaneous fat (Camper's layer) | P0 | C1 | T2 | incise, retract | 1 |
| 3 | Membranous layer (Scarpa's fascia) | P0 | C1 | T2 | incise | 2 |
| 4 | External oblique aponeurosis | P0 | C2 | T2, T3 (split vs divide) | incise, split | 3 |
| 5 | Internal oblique muscle | P0 | C2 | T2 | split, retract | 4 |
| 6 | Transversus abdominis muscle | P0 | C2 | T2 | split, retract | 5 |
| 7 | Transversalis fascia | P0 | C1 | T2 | incise | 6 |
| 8 | Parietal peritoneum, right iliac fossa | P0 | C1 | T2 | incise, retract | 7 |
| 9 | Greater omentum | P0 | C2 | T2 | retract, displace | 8 |
| 10 | Small intestine loops (RLQ field) | P0 | C2 | T2 | retract | 8 |
| 43 | Rectus abdominis, lateral border | P0 | C2 | T2 | retract (incision limit) | 4 |

<div style="page-break-before: always"></div>

**P1 - the appendiceal complex**

| No. | Structure (working name) | Phase | Geometry | Evidence needed | Surgical capability | Depends on |
| --- | --- | --- | --- | --- | --- | --- |
| 11 | Terminal ileum | P1 | C2 | T2, T3 | identify, retract | 10 |
| 12 | Ileal mesentery | P1 | C2 | T2 | retract | 11 |
| 13 | Ascending colon | P1 | C3 | T2 | identify, retract | 10 |
| 14 | Caecum | P1 | C3 | T2, T3 | identify, mobilise | 13 |
| 15 | Ileocaecal junction | P1 | C2 | T2 | identify | 11, 14 |
| 16 | Appendix, vermiform (canonical) | P1 | C4 | T1, T2, T3 | identify, mobilise, divide | 14 |
| 17 | Appendix, retrocaecal variation | P1 | C4 | T2 (frequency) | identify, mobilise | 16 |
| 18 | Appendix, pelvic variation | P1 | C4 | T2 (frequency) | identify, mobilise | 16 |
| 19 | Mesoappendix | P1 | C3 | T2, T3 | divide, ligate | 16 |
| 31 | Visceral peritoneum of the mesoappendix | P1 | C1 | T2 | incise | 19 |

<div style="page-break-before: always"></div>

**P2 - supply and danger structures**

| No. | Structure (working name) | Phase | Geometry | Evidence needed | Surgical capability | Depends on |
| --- | --- | --- | --- | --- | --- | --- |
| 20 | Appendicular artery | P2 | C2 | T2, T3 | identify, ligate | 19 |
| 21 | Appendicular vein | P2 | C2 | T2 | identify, ligate | 19 |
| 23 | Ileocolic artery | P2 | C2 | T2 | identify, preserve | 13 |
| 24 | Ileocolic vein | P2 | C2 | T2 | identify, preserve | 13 |
| 25 | Anterior caecal artery | P2 | C2 | T2 | identify | 23 |
| 26 | Posterior caecal artery | P2 | C2 | T2 | identify | 23 |
| 30 | Autonomic nerve fibres along the ileocolic pedicle | P2 | C2 | T2, T3 | preserve | 23 |
| 32 | Right ureter | P2 | C2 | T2, T3 | preserve (danger) | 8 |
| 33 | Right gonadal vessels | P2 | C2 | T2 | preserve (danger) | 8 |
| 36 | Inferior epigastric vessels (medial to the field) | P2 | C2 | T2, T3 | preserve (danger) | 4 |
| 37 | Lateral cutaneous nerve of the thigh | P2 | C2 | T2, T3 | preserve (danger) | 6 |
| 38 | Ilioinguinal nerve | P2 | C2 | T2, T3 | preserve (danger) | 5 |

<div style="page-break-before: always"></div>

**P3 - context anatomy for orientation**

| No. | Structure (working name) | Phase | Geometry | Evidence needed | Surgical capability | Depends on |
| --- | --- | --- | --- | --- | --- | --- |
| 22 | Appendicular lymphatics and nodes | P3 | C2 | T2 | identify | 19 |
| 27 | Superior mesenteric artery (context) | P3 | C2 | T2 | orientation only | - |
| 28 | Superior mesenteric vein (context) | P3 | C2 | T2 | orientation only | - |
| 29 | Right colic artery (context, variable) | P3 | C2 | T2 | orientation only | 23 |
| 34 | External iliac artery and vein (context) | P3 | C2 | T2 | orientation only | 8 |
| 35 | Deep circumflex iliac vessels | P3 | C2 | T2 | orientation only | 8 |
| 39 | Genitofemoral nerve (context) | P3 | C2 | T2 | orientation only | 18 |
| 40 | Psoas major | P3 | C3 | T2 | orientation, retract | 8 |
| 41 | Iliacus and iliac fascia | P3 | C2 | T2 | orientation | 40 |
| 42 | Retroperitoneal fat of the iliac fossa | P3 | C1 | T2 | retract | 8 |
| 44 | Bladder dome (low field, context) | P3 | C3 | T2 | orientation only | 8 |
| 45 | Pelvic brim peritoneum | P3 | C1 | T2 | orientation only | 8 |

Reading the table:

- **High priority** for the first scenario: rows 16-21 (the appendiceal complex and its supply) plus
  rows 1-8 (the wall the incision crosses). Everything else is orientation, and orientation can ship
  at LOD2 without weakening the teaching.
- **The three C4 structures** (the canonical appendix and its two documented variations) are where interaction cost lives;
  they are the only rows that must be `T-manipulable` in the first release.
- **Danger structures** (32, 33, 36, 37, 38) are `T-interactive` at most; they need to be visible and
  identifiable, not cuttable.
- **Sequence:** P0, then P1, then P2, then P3. P0 is shared with every future abdominal scenario, which
  is why it comes first even though it is the least interesting to build.

**No cost, duration or effort estimate is offered here.** D8 asks for any such estimate to be a
separate planning proposal, and this task has no basis for one: it has never produced an anatomical
asset, so any hour figure would be invented. The inventory is the input such a proposal would need.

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
Task 003 action (one package, then the existing package step in CI verifies resolution). Task 002 does
not install it, because installing a package changes the accepted project and is out of scope. D7
makes that ordering explicit: Addressables lands before the first production asset, not after it.

## 10. What this document does not decide

- The exact bundle granularity inside a system (per structure or per assembly). It is a profiling
  question and the first real answer comes from measuring load times on device.
- Whether LODs ship in the same bundle as LOD0 or in separate bundles. Same reason.
- Compression per group (LZ4 versus LZMA). Default LZ4 for anatomy, revisit with measurements.
