# Quest 3 performance strategy for anatomical content

Task 002, deliverable 6. Status: **accepted by the project owner on 29 December 2026**, merged into `main` as `4738a8f`. The corrections applied before acceptance are recorded in deliverable 7. Clinical and anatomical review is still outstanding (D1), so nothing here is a clinical approval.

Task 001 established the platform configuration and the principle: no number is a measurement of MEHR
content until MEHR content has been measured. This document keeps that discipline and adds what Task
002 must add - a budget *framework* with proposed starting numbers, each labelled, each with the
method that will confirm or replace it.

## 1. Device facts

| Fact | Value | Source |
| --- | --- | --- |
| SoC | Qualcomm Snapdragon XR2 Gen 2 | manufacturer specification, widely published |
| Memory | 8 GB LPDDR5 | manufacturer specification |
| Display | 2064 x 2208 per eye, LCD | Meta Quest 3 product page |
| Refresh | 72 / 80 / 90 / 120 Hz (120 experimental) | manufacturer specification |
| Rendering | single-pass instanced stereo via OpenXR | configured and verified in Task 001's run |
| Graphics API | Vulkan only | configured and verified in Task 001's run |

These are the only hardware numbers this document asserts. Everything else below is arithmetic or a
labelled proposal.

## 2. Frame budget

| Refresh | Frame budget | Verdict for MEHR |
| --- | --- | --- |
| 72 Hz | 13.9 ms | **sustained acceptance target** (owner decision D4) |
| 90 Hz | 11.1 ms | subsequent optimisation objective (D4), once the first scenario holds 72 on device |
| 120 Hz | 8.3 ms | not an acceptance requirement (D4) |

D4 also forbids the other half of the claim: no frame rate, draw-call count or memory figure in this
document is a statement about MEHR on real hardware until it has been measured on a physical Quest 3.
Everything numeric below is a proposal with a validation path, and that stays true after approval.

The budget is shared by CPU (culling, animation, physics, script, submit) and GPU (shadows, opaque,
transparent, post). A workable split for a surgical scene, proposed: **CPU 5.0 ms / GPU 8.0 ms** at
72 Hz, with 0.9 ms of headroom held back. It is a proposal, not a measurement.

## 3. How budgets are derived (the method)

No universal polygon limit is asserted anywhere in this project, because there is no such thing: the
right number depends on how much of the frame the anatomy occupies, how many materials it needs and
how the device is thermally throttled after ten minutes. The method instead:

1. **Measure the floor.** Scene B0 (empty URP scene, XR rig, no content) establishes the cost of the
   engine, the compositor and single-pass submission on the device.
2. **Measure the environment.** Scene B1 (OR shell only) establishes the cost of the non-anatomy
   content every scenario pays for.
3. **Allocate the remainder to anatomy.** Whatever is left of the frame is the anatomy budget, and it
   is split across the scenario's structure count by visual importance, not equally.
4. **Measure a representative anatomy load.** Scene B2 (one system, LOD0 for a focus structure, LOD1
   for neighbours) tests the allocation.
5. **Measure the real scenario.** Scene B3 (the appendectomy structure set, at the reveal states the
   operation uses) is the acceptance scene: it must hold the frame at 72 Hz for a 15-minute thermal
   soak.
6. **Record, then publish the number as a budget.** Only after step 5 does a number become a standard
   in this document.

## 4. Proposed initial budgets (to be confirmed by section 3)

Every number in this table is **PROPOSED**. None has been measured; no MEHR content exists.

| Resource | Proposed target per scenario | Proposed hard ceiling | Basis of the proposal |
| --- | --- | --- | --- |
| Frame time (GPU) | 8.0 ms at 72 Hz | 11.1 ms (90 Hz budget) | arithmetic from the frame budget, with headroom for thermal drift |
| Frame time (CPU) | 5.0 ms | 8.0 ms | leaves room for future interaction, which is CPU-heavy |
| Draw calls | 300 | 450 | single-pass stereo roughly halves submission cost versus multi-pass; 300 unique-material-and-mesh combinations is a realistic count for a 40-60 structure scenario; the ceiling exists to catch a material explosion |
| Visible triangles (all LODs, whole scene) | 1.5 M | 2.5 M | mobile XR2-class GPUs sustain a few million triangles per frame at these resolutions; the anatomy share of that is roughly half |
| Unique materials on screen | 12 | 20 | one per anatomical class, plus environment; beyond that, SRP Batcher efficiency drops and variants multiply |
| Texture memory (anatomy) | 1.0 GB | 1.4 GB | ASTC-compressed; a 2048 set per major structure at ~5.5 MB each, 20 structures resident, plus shared tissue textures |
| Total app memory | 3.0 GB | 3.5 GB | 8 GB total minus OS, compositor and the guard band other applications need; **assumption to verify on device** |
| Structures resident | the scenario's closed set | closed set + 5 reference | the architecture in `02` makes anything else a defect |
| Managed allocation per frame | 0 B | 0 B | a code rule, not a budget: GC spikes are unacceptable in a surgical loop |

Each ceiling is set above its target on purpose: a scenario that exceeds the target is a warning to
investigate, a scenario that exceeds the ceiling fails the build gate.

### 4.1 Per-structure triangle allocation

Rather than a universal cap, the anatomy budget is divided by role within a scenario:

| Role in scenario | Share of triangle budget | Example |
| --- | --- | --- |
| Focus structure (operated on) | 30% | appendix, mesoappendix |
| Adjacent structures (1-3) | 30% | caecum, terminal ileum, appendicular artery |
| Context anatomy (the rest of the closed set) | 30% | abdominal wall layers, ascending colon |
| Reserve | 10% | reveal of a structure not anticipated |

With the proposed 1.5 M target and a 40-structure appendectomy set, that is roughly 11 k triangles for
each context structure, 110 k for the focus and its neighbours together. Those are proposals for
planning, not limits to model to; the LOD system is what makes them survivable.

## 5. Rendering strategy

Inherited from Task 001 and extended for anatomy:

| Lever | Setting | Why it matters for anatomy |
| --- | --- | --- |
| Stereo | single-pass instanced | halves CPU submission versus multi-pass |
| Graphics API | Vulkan only | multiview support is guaranteed |
| Colour space | Linear | correct subsurface and translucency behaviour |
| Pipeline | URP, custom renderer as needed | keeps the shader surface small |
| Batching | SRP Batcher, shared class materials | anatomy is many meshes, few materials - exactly the SRP Batcher's case |
| Instancing | environment props only | anatomy is unique geometry; instancing gains nothing |
| Shadows | one directional caster, tight cascade, or baked in the OR | a cavity lit by a headlight does not need dynamic shadow maps |
| Post | bloom and vignette only if profiling shows headroom | no motion blur, no depth of field in a surgical view |
| Transparency | only anatomically translucent structures | transparency is the most expensive thing anatomy can do |
| Subsurface | only classes that justify it, only after profiling | the top candidate for a quality tier switch |
| ASTC | all textures | mandatory; uncompressed textures fail the build |

### 5.1 Quality tiers

Two tiers are proposed, because a headset that throttles must degrade predictably:

Owner decision D5 fixes the order in which quality is given up, and it is not the obvious one. When
performance degrades, MEHR reduces environment and optional effects first and **never silently
downgrades the anatomy the trainee is learning from**:

| Order | What is reduced | What is never reduced without a clinical decision |
| --- | --- | --- |
| 1 | environment detail: OR props, non-essential geometry, decorative textures | the focus structure |
| 2 | non-essential lighting and shadows: shadow cascades, extra lights, baked-quality upgrades | clinically important danger structures |
| 3 | bloom and optional post effects | the anatomical information a teaching objective depends on |
| 4 | reference and context geometry detail (LOD2 substitution) | - |
| 5 | only then, and only with a recorded clinical sign-off, anatomy LOD reduction | - |

| Tier | Differences | Trigger |
| --- | --- | --- |
| **High** | LOD0 focus, subsurface on for mucosa and skin, bloom on, environment at full detail | default when frame time is under target |
| **Sustained** | environment reduced, shadows and bloom off, reference structures at LOD2, **focus and danger structures keep LOD0 and their material quality** | entered when p95 frame time exceeds target for 30 s, or when the device reports thermal throttling |

Two consequences that production must plan for. First, the environment has to be authored with a
degradable version, because that is what gives way. Second, if the sustained tier cannot hold 72 Hz
with the focus anatomy at full fidelity, that is a content problem to be solved by profiling and by
reducing the scenario, not by quietly making the appendix coarser: D5 makes anatomy reduction a
clinical decision, and the tier switch is not allowed to make it.

The tier switch itself is a runtime policy, not a re-authored asset: it changes which LODs and which
shader keywords are active, and which environment objects are resident.

## 6. Benchmark scenes and measurement protocol

| Scene | Content | What it establishes |
| --- | --- | --- |
| **B0** | empty URP scene, XR rig, black background | the floor: engine, compositor, submission |
| **B1** | OR shell only, no anatomy | the environment cost every scenario pays |
| **B2** | one system (GI abdomen), focus + neighbours + context | whether the per-role allocation holds |
| **B3** | the appendectomy closed set at its reveal states | the acceptance scene for the first surgical scenario |

Protocol for each scene:

1. Build from the accepted foundation's CI, installed on device, not in the editor.
2. Capture with the device metrics tool and the Unity Profiler over a 5-minute scripted camera path
   that reproduces the scenario's viewing distances.
3. Record p50 and p95 frame time, GPU and CPU split, draw calls, triangles, texture memory, and the
   thermal state at start and end.
4. Repeat after a 15-minute soak to catch throttling.
5. Record the numbers in the scenario's performance record; a budget in this document changes only
   when a measurement replaces it, and the replacement cites the run.

## 7. Loading and streaming budgets

- **Scenario open:** the closed set must be resident and visible within a target of **8 s** on device
  from a warm start. Proposed; measured at B3.
- **Structure reveal:** a reveal that is already resident must be a visibility change, not a load -
  that is the architectural reason `02` keeps layers resident but hidden.
- **Streaming:** anatomy does not stream during surgery. Everything the operation needs is resident
  before the trainee starts; the loader is allowed to stall the start screen, not the incision.

## 8. What is measured today, and what is not

| Item | Status |
| --- | --- |
| Frame budget arithmetic | stated, section 2 |
| Single-pass instanced, Vulkan only, ARM64 IL2CPP | **verified** in Task 001's CI runs |
| APK builds for Android ARM64 | **verified** in Task 001's CI runs |
| Draw calls, triangles, texture memory, frame time on device | **not measured**: no anatomical content exists, and no device run has been made |
| Thermal behaviour over a 15-minute session | **not measured** |
| Load time for a scenario closed set | **not measured** |

## 9. Risks

| Risk | Effect | Mitigation |
| --- | --- | --- |
| Anatomy budgets are guessed before content exists | first production asset set may not fit | budgets are provisional until B2/B3 measurements; the framework, not the number, is the deliverable |
| Subsurface scattering is expensive | visual quality versus frame time | per-class allowance, tier switch, measured at B2 |
| Material explosion from per-structure materials | draw calls, variants, memory | material classes are enumerated; a material outside the list fails CI |
| Thermal throttling in a 15-minute session | frame drops mid-scenario | sustained tier, soak test as an acceptance gate |
| Texture memory growth with library size | load failures on device | per-scenario budget plus residency report; the library architecture makes over-residency visible |

## 10. Decisions this document needs from the owner

1. **Whether to build the benchmark scenes** before the first real scenario, which costs time but
   converts every proposed number here into a measured one.
2. **Which structures count as clinically important for the D5 protection list**, per scenario. The
   appendectomy inventory in `02` section 6.4 proposes the focus complex plus the five danger
   structures; the clinical reviewer confirms it.

Settled by the owner and no longer open: the sustained acceptance target (D4 - 72 Hz, with 90 Hz as a
later optimisation and 120 Hz not required) and the direction of quality degradation (D5 - environment
and effects first, anatomy last and only with clinical sign-off).
