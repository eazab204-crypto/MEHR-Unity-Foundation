# Decisions required before Task 002

Each item is a decision only the project owner can take. None of them blocks Task 001.

1. **Unity patch version.** The project is pinned to 6000.0.85f2 as instructed. GameCI publishes a
   Linux image for 6000.0.85f1 but not for 85f2, and it does publish 6000.0.87f1, so the CI
   installs the editor from Unity's distribution to stay exact. Options: keep 85f2 and accept the
   longer CI install; move to 87f1 and use the published image; stay on 85f2 until the store
   build, then move to 6.3 LTS on a branch.

2. **Blender version alignment.** CI pins 4.2.9 LTS. A newer Blender on the workstation may export
   different bytes for the same script. Align the workstation to the pin, or accept that CI is the
   reference.

3. **Repository secrets.** `UNITY_EMAIL` and `UNITY_PASSWORD` must be added to this repository for
   the Unity job to activate a licence. Without them the job stops at the activation step.

4. **Target refresh rate.** 72 Hz first with 90 Hz as an optimisation goal, or 90 Hz as the
   requirement from the start. This changes the frame budget for every later content decision.

5. **Android target SDK policy.** The project uses Unity's automatic target (highest installed).
   Meta's store requirements should be checked against current Meta documentation before
   submission, and pinned if the automatic value drifts.

6. **Scenario loading implementation.** Additive scenes, Addressables or asset bundles. The data
   contract (`ScenarioAssetSet`) does not depend on the answer, but Task 002 needs one.

7. **Anatomical review path.** Who signs off `AnatomicallyReviewed` and `ClinicallyReviewed`.
   Until a name exists every structure stays `Unverified`, which is honest but blocks any clinical
   claim.

8. **Structure identifier table.** The system and region codes in the identifier format need
   approval before Task 002 issues identifiers that are meant to be immutable.

9. **Source and licensing policy for anatomy.** The foundation assumes every structure carries
   source and licence records with a commercial-use flag. Whether MEHR produces anatomy from
   licensed atlases or from scratch changes what those records contain.

10. **Actions budget.** A full foundation run costs roughly 40 minutes. Confirm the monthly
    allowance that may be spent, so the number of verification runs per task is planned rather
    than discovered.
