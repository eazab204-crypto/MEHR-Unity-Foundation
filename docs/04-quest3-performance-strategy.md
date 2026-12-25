# Meta Quest 3 performance strategy

Everything numeric below is marked for what it is. **No figure in this document is a measurement
of MEHR content**, because no MEHR content exists yet. The strategy is about how budgets will be
set and enforced, not about claiming numbers.

## 1. The frame budget is arithmetic, not a hardware claim

A standalone headset must complete a frame within the display period:

| Refresh | Frame budget |
| --- | --- |
| 72 Hz | 13.9 ms |
| 90 Hz | 11.1 ms |
| 120 Hz | 8.3 ms |

That budget is shared by the CPU (culling, animation, physics, script, submit) and the GPU
(shadows, opaque, transparent, post). MEHR targets **72 Hz first** and treats 90 Hz as an
optimisation goal, because 72 Hz leaves the most headroom for the anatomical detail that is the
product's whole value. The choice is recorded as a decision to confirm on device.

## 2. Render pipeline configuration

- **URP** with the renderer created by the CI (`Assets/MEHR/Settings/MEHR_UniversalRenderer.asset`).
- **Single Pass Instanced** stereo rendering: one pass for both eyes, which roughly halves the CPU
  cost of draw submission compared with multi-pass.
- **Vulkan only**. OpenGL ES is removed from the graphics API list so a configuration that cannot
  support multiview is not silently selected.
- **Linear colour space**.
- Shadows: one directional shadow caster with a tight cascade budget, or none, in surgical scenes
  where a static operating light is baked. To be decided per scenario with profiling.
- Post-processing: bloom and vignette only if the profile shows headroom; no motion blur.

## 3. Draw calls, batching and mesh complexity

- **SRP Batcher** is on by default with URP; it requires materials to share shader variants, which
  is why materials are shared assets under `Art/Shared/Materials`, not per-structure copies.
- **GPU instancing** for repeated props (instruments, drapes), not for unique anatomy.
- Draw calls are budgeted per scenario, not per organ: the scenario's `ScenarioAssetSet` defines
  what is on screen, so the draw-call budget is a property of the scenario.
- LOD strategy: **LOD0** for the structure under the surgeon's focus, **LOD1** for adjacent
  structures, **LOD2** for the reference layer. Transition heights live in metadata
  (`lods[].screenRelativeTransitionHeight`) so the numbers can be tuned without touching meshes.
- No arbitrary triangle budget is imposed here. The budget will be derived from a profiled
  baseline (empty URP scene, then the OR environment, then the anatomical layer) on the target
  device, and recorded in Task 002.

## 4. Texture memory

- ASTC compression for all textures; no uncompressed textures in the build.
- Texture memory is measured, not assumed: the profile records texture memory per scenario.
- Shared textures (skin, fascia) live in `Art/Shared/Textures` and are referenced, never copied
  per structure.

## 5. Occlusion and culling

- Frustum culling is free; occlusion culling needs baked data and only pays off in the OR
  environment (walls, equipment), not in an open abdominal cavity.
- Per-structure bounds come from `AnatomicalStructure.TryGetWorldBounds`, so a future culling
  layer can work on anatomical units.
- Cameras sit close to the anatomy in a surgical scenario, so most structures are on screen most
  of the time. The main lever is therefore LOD and loading, not culling.

## 6. Scenario-based loading and memory

- Only the active scenario's structures are resident (see `ScenarioAssetSet`).
- Reference structures are droppable: the loader unloads them under memory pressure before it
  unloads anything required.
- Runtime memory is reported per scenario in the profile. Managed allocations in the surgical loop
  must be zero per frame; that is a code rule from Task 002 onwards.

## 7. What is measured today, and what is not

| Item | Status |
| --- | --- |
| Frame budget arithmetic | stated above |
| Single Pass Instanced configured | verified in the CI report |
| Vulkan only configured | verified in the CI report |
| APK builds for ARM64 | verified in the CI report |
| On-device frame time, draw calls, texture memory | **not measured**: needs the headset and a scenario; Task 002 or later |
| Triangle and draw-call budgets | **not set**: they follow the profiled baseline, they do not precede it |
