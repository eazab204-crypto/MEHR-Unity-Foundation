# Clinical validation and provenance

Task 002, deliverable 5. Status: **accepted by the project owner on 29 December 2026**, merged into `main` as `4738a8f`. The corrections applied before acceptance are recorded in deliverable 7. Clinical and anatomical review is still outstanding (D1), so nothing here is a clinical approval.

Two promises have to be true for MEHR to be sellable: that the anatomy is right, and that MEHR is
allowed to use every asset it ships. Neither can be proven by software. This document defines the
workflow that makes both auditable, and the language MEHR may and may not use about them.

## 1. The validation ladder

Four statuses, inherited unchanged from Task 001, each with a named reviewer and a date.

| Status | Meaning | Who may raise it | What it does **not** mean |
| --- | --- | --- | --- |
| `Unverified` | the record exists; nothing has been checked | nobody - it is the default | nothing |
| `StructurallyValidated` | geometry and metadata pass every automated check | CI only | that the anatomy is correct |
| `AnatomicallyReviewed` | a named anatomist or clinician has checked nomenclature, relations and proportions against cited references | the anatomical reviewer | that it is surgically usable |
| `ClinicallyReviewed` | a named surgeon has checked it in the operative context of a declared scenario | the clinical reviewer | that it is validated as a medical device or for patient care |

Only a named person raises a status, and the reviewer's name and date are part of the record. An
automated run can never raise anything above `StructurallyValidated`.

**Owner decision D1:** the anatomist and the surgeon are appointed separately, before the review gates
that need them. No reviewer name is invented anywhere in this package, and no structure may be
described as anatomically or clinically approved until a real named person has signed it. The ladder is
built for that reality: technical work reaches `StructurallyValidated` on its own, and the two human
levels simply stay empty until a reviewer exists. An empty level is honest; a filled one with a
fictional name would be the most damaging thing this project could ship.

## 2. The six review stages

| Stage | Question | Reviewer | Evidence produced |
| --- | --- | --- | --- |
| **V1 Reference verification** | Do the cited sources exist, and do they actually say what the record claims? | medical researcher | source list with page-level citations |
| **V2 Structural and spatial review** | Is the shape, proportion and orientation right? | anatomist | landmark deviations, relation checklist, screenshots |
| **V3 Clinical relevance review** | Does it matter, in the way the record says it matters? | clinician (surgeon) | criticality sign-off, danger-structure list |
| **V4 Visual quality review** | Does it read as the tissue it represents, at the distances it is viewed? | art lead | render set at three distances, material check |
| **V5 Technical validation** | Does it pass every automated check, in CI? | CI + engineer | validation report artifact |
| **V6 Surgical-context validation** | Does it hold up inside the scenario it was built for? | surgeon + engineer | in-scene review notes against the scenario's structure list |

V1-V4 and V6 are human. V5 is the only fully automated stage. A structure that is
`AnatomicallyReviewed` but has never been through V6 can be used for study content and not for a
surgical scenario, and the library says so.

## 3. What automation can and cannot prove

| Claim | Automation can establish | Only a human can establish |
| --- | --- | --- |
| The mesh is watertight and correctly oriented | yes | - |
| The structure is the size the references describe | yes, against the cited range | whether the cited range is the right one |
| The structure is the appendix | no | yes |
| The mesoappendix is between the appendix and the caecum | no | yes |
| The material reads as serosa | partially (parameters in range) | yes (does it look like serosa) |
| The licence permits commercial distribution | yes (fields complete, flags consistent) | whether the licence interpretation is right |
| The asset is safe to use in a training scenario | no | yes |

This table is the honest boundary, and it is the reason the report of `07` refuses to call anything
clinically validated.

## 4. Defect severity

| Severity | Definition | Required response | Who may accept |
| --- | --- | --- | --- |
| **S1 - critical** | anatomically wrong in a way that would teach an error or endanger a trainee's understanding (wrong structure, mirrored laterality, wrong relation, missing danger structure) | asset blocked from the library; fixed and re-reviewed from V2 | clinical reviewer |
| **S2 - major** | correct anatomy, materially wrong proportion or relation tolerance; missing variation that the scenario claims | blocked from the scenario it was built for; may stay in library as `AnatomicallyReviewed` with a defect note | anatomical reviewer |
| **S3 - minor** | shading, seam, texture density, naming polish | fix in the next revision; does not block | art lead |
| **S4 - cosmetic** | a blemish nobody would notice at viewing distance | backlog | art lead |

A defect is recorded with severity, description, the check or reviewer that found it, and the
resolution. A structure with an open S1 or S2 defect cannot be used in a scenario, whatever its
validation status says.

## 5. Acceptance criteria for one structure

A structure is accepted into the library when all of these hold:

1. Every automated check A1-A16 passes.
2. V1 is complete: at least one T1/T2 reference with page-level citation, and at least one licensed
   source if any T4 geometry contributed.
3. V2 is complete: landmark deviations within tolerance, relation checklist signed.
4. V3 is complete if the structure is marked anatomically critical.
5. No open S1 or S2 defect.
6. The provenance record is complete (section 6).
7. The reviewer names and dates are in the record.

A structure is accepted **into a scenario** only when V6 is also complete for that scenario.

## 6. Provenance and licensing register

Every structure carries a provenance record; the register is the union of those records, generated,
not maintained by hand.

| Field | Rule |
| --- | --- |
| `assetOrigin` | `original`, `derived`, or `licensed-third-party` |
| `author` / `source` | a named person or a named dataset, never "internet" |
| `sourceUrl` | the exact page the asset or data came from, with the retrieval date |
| `licence` | the licence identifier as published (for example `CC BY 4.0`, `CC BY-SA 4.0`, `proprietary`, `reference-only`) |
| `licenceVersion` | the version of the licence text in force at retrieval |
| `licenceSnapshot` | the licence text or a hash of it, stored in the repository, because licences change |
| `attribution` | the exact attribution string the licence requires, ready to render |
| `modifications` | what MEHR changed, if the source is derived |
| `allowsCommercialUse` | boolean, from the licence, not from hope |
| `shareAlike` | boolean; a share-alike source constrains the distribution of the whole derivative work |
| `restrictions` | anything else the licence imposes (no medical use claims, no redistribution of source data, ...) |
| `medicalReferences` | the T1-T3 citations the anatomy rests on |
| `validationStatus` | the ladder status |
| `reviewRecord` | reviewer names, dates, defect history |

### 6.1 Licensing rules

1. **A source that does not permit commercial use cannot enter a release build.** It may exist in a
   research branch, flagged, and the release build refuses it.
2. **Share-alike is not introduced.** Owner decision D3: no CC BY-SA or other share-alike-derived
   geometry enters the production library, because it would oblige MEHR to license its derivative
   library on the same terms. The register still records share-alike flags, because a reference or a
   texture could raise the question later and the answer must be visible rather than assumed.
3. **Publicly downloadable is not the same as usable.** Every third-party dataset is reviewed before
   use; "it was free on the internet" is not a provenance record.
4. **Licences change.** BodyParts3D's downloadable data moved from CC BY-SA 2.1 Japan to **CC BY 4.0**
   (LSDB Archive licence page, last updated 2025-02-27), while the lifeseciencedb.jp site states
   CC BY-SA 2.1 Japan for its content. Both statements were true of different things at different
   times, which is exactly why the register stores the licence text and the retrieval date per asset
   instead of a remembered licence name.
5. **Attribution is a build artifact.** The required attribution strings are collected by the register
   and rendered in the product's credits; a structure with a missing attribution string fails CI.
6. **No licence laundering through a pipeline.** A model derived from a share-alike dataset does not
   become permissively licensed by being re-meshed in Blender.

### 6.2 What the register deliberately does not do

It does not attempt to interpret licences automatically. It records what the licence says and flags
what needs a human decision. Legal interpretation is a human task with a named owner.

## 7. Language discipline

What MEHR may say, and may not say, about an asset:

| Allowed | Not allowed |
| --- | --- |
| "Anatomically reviewed by Dr X on date Y against references R1, R2" | "clinically validated" (unless a clinical validation process exists, which it does not) |
| "Structurally validated by automated checks A1-A16 on run N" | "medically accurate" as a bare claim |
| "Built for surgical training" | "approved for clinical use" |
| "Reviewed for the open appendectomy scenario" | "safe for training" as a guarantee |

These sentences are the difference between a product that describes its evidence and one that
overclaims. The report of `07` follows the same discipline.

## 8. Audit trail and cadence

- Every review is a record in the structure's JSON (reviewer, date, level, notes), committed with the
  asset, so the history is the repository history.
- The library index reports counts by validation status, so "how much of this library is unreviewed"
  is a query, not an opinion.
- Reviews expire when the asset's geometry changes: a new `contentHash` resets `AnatomicallyReviewed`
  to `StructurallyValidated` until re-reviewed. This is deliberate - a review of a mesh that has since
  changed is not a review of the current mesh.
- The owner receives a status report per release: structures by status, open S1/S2 defects, licences
  pending decision.

## 9. Unresolved decisions this document raises

1. **When the named reviewers are appointed** (D1 settles that they are not invented; the date is
   still open). Until then the ladder stops at `StructurallyValidated`, and the product says so.
2. **Whether a formal medical-device regulatory position is needed.** MEHR is currently a training
   product, not a medical device; if that changes, the validation workflow changes with it.
3. **What happens to existing structures if a reviewer later rejects one.** The workflow assumes
   re-review from V2; the commercial consequence of pulling an asset from a shipped scenario is a
   product decision, not a documentation one.

Settled by the owner and no longer open: third-party production geometry (D2 - not used), share-alike
sources (D3 - not introduced), and who may be named as a reviewer (D1 - a real appointment, never a
placeholder).
