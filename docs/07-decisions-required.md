# Decisions required before Task 002 - status

Ten decisions were listed here before Task 002 started. Task 002 answered some of them, later facts
answered others, and some are still open. Each item below keeps its original text and carries the
status as it stands on 1 January 2027. Where a decision is settled, the record that settled it is
named; nothing here is settled by assumption.

**Summary: five of the ten are settled (#3, #4, #6, #8, #9), two are partly settled (#1, #7), two
are open (#2, #5), and #10 no longer applies because the repository is public.**

| # | Decision | Status |
| --- | --- | --- |
| 1 | Unity patch version | Partly settled |
| 2 | Blender version alignment | Open |
| 3 | Repository secrets | Settled |
| 4 | Target refresh rate | Settled (D4) |
| 5 | Android target SDK policy | Open |
| 6 | Scenario loading implementation | Settled (D7) |
| 7 | Anatomical review path | Partly settled (D1) |
| 8 | Structure identifier table | Settled |
| 9 | Source and licensing policy | Settled (D2, D3) |
| 10 | Actions budget | No longer applies |

None of them blocked Task 001. Task 003 needs #7 and #8 in particular: without named reviewers no
structure can pass anatomical review, and without the identifier table settled the first production
identifier is not immutable.

---

1. **Unity patch version.** The project is pinned to 6000.0.85f2 as instructed. GameCI publishes a
   Linux image for 6000.0.85f1 but not for 85f2, and it does publish 6000.0.87f1, so the CI
   installs the editor from Unity's distribution to stay exact. Options: keep 85f2 and accept the
   longer CI install; move to 87f1 and use the published image; stay on 85f2 until the store
   build, then move to 6.3 LTS on a branch.

   **Status: partly settled.** On 25 December 2026, when the CI had no image for 85f2, the owner
   chose to keep everything exact rather than change the editor, so the foundation stays on
   6000.0.85f2 and the CI installs that version. The store-release move to 6.3 LTS on a branch is
   still a later decision and is not taken.

2. **Blender version alignment.** CI pins 4.2.9 LTS. A newer Blender on the workstation may export
   different bytes for the same script. Align the workstation to the pin, or accept that CI is the
   reference.

   **Status: open.** The new build runs entirely in CI and no workstation produces MEHR assets
   today, so nothing forces the answer yet; the CI pin is the only reference that exists.

3. **Repository secrets.** `UNITY_EMAIL` and `UNITY_PASSWORD` must be added to this repository for
   the Unity job to activate a licence. Without them the job stops at the activation step.

   **Status: settled.** Both secrets are set on the repository, and run 16 (51860433745) activated
   the licence and built the APK with them. See `docs/00` section 3.

4. **Target refresh rate.** 72 Hz first with 90 Hz as an optimisation goal, or 90 Hz as the
   requirement from the start. This changes the frame budget for every later content decision.

   **Status: settled by owner decision D4** (29 December 2026): 72 Hz first, 90 Hz later, 120 Hz not
   required. Recorded in `docs/task-002/06` and in the Task 002 report, section 4.1.

5. **Android target SDK policy.** The project uses Unity's automatic target (highest installed).
   Meta's store requirements should be checked against current Meta documentation before
   submission, and pinned if the automatic value drifts.

   **Status: open.** Nothing has been checked against Meta's current requirements, and the project
   still uses the automatic target.

6. **Scenario loading implementation.** Additive scenes, Addressables or asset bundles. The data
   contract (`ScenarioAssetSet`) does not depend on the answer, but Task 002 needs one.

   **Status: settled by owner decision D7** (29 December 2026): Unity Addressables. Package
   installation and implementation are deferred to Task 003, before the first production asset.
   Recorded in `docs/task-002/02` section 4.3.

7. **Anatomical review path.** Who signs off `AnatomicallyReviewed` and `ClinicallyReviewed`.
   Until a name exists every structure stays `Unverified`, which is honest but blocks any clinical
   claim.

   **Status: partly settled by owner decision D1** (29 December 2026): named anatomist and surgeon
   reviewers are required, and they are appointed later. No name exists yet, so no structure can
   pass anatomical or clinical review, and nothing in the project may claim clinical validation.

8. **Structure identifier table.** The system and region codes in the identifier format need
   approval before Task 002 issues identifiers that are meant to be immutable.

   **Status: settled by the owner on 1 January 2027.** The table is now the official, fixed
   identifier registry, versioned in the repository at `Anatomy/identifier-registry.json`, with the
   system codes, region codes and object-class prefixes of `docs/task-002/03` section 2. Changing an
   entry is a recorded decision, not an edit in passing. Storage location, anatomical classification
   and official identity are recorded separately and none is inferred from another, and the
   foundation run fails when an identifier the project uses is not in the registry.

9. **Source and licensing policy for anatomy.** The foundation assumes every structure carries
   source and licence records with a commercial-use flag. Whether MEHR produces anatomy from
   licensed atlases or from scratch changes what those records contain.

   **Status: settled by owner decisions D2 and D3** (29 December 2026): original MEHR geometry only,
   no third-party mesh shipped or derived from, procedural generation only with traceable evidence,
   and no share-alike (CC BY-SA) derived geometry. Recorded in `docs/task-002/01`, `02`, `03`, `04`
   and `05`.

10. **Actions budget.** A full foundation run costs roughly 40 minutes. Confirm the monthly
    allowance that may be spent, so the number of verification runs per task is planned rather than
    discovered.

    **Status: no longer applies.** The repository is public, so Actions minutes are not metered;
    what a run costs is wall-clock time and attention. The workflow is still dispatch only, with a
    repository-owner guard on both jobs (`docs/06` section 4).
