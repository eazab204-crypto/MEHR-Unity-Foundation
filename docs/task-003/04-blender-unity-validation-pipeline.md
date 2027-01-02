# Blender to Unity validation pipeline

Status: **not implemented in Stage B.** This document is a placeholder so the set of seven is complete
and so nothing here can be read as a description of work that exists.

Stage B delivered the Addressables configuration, the metadata schema and validation, registry
integration, dependency resolution, residency contracts, the assertion suites and the CI job. The
pipeline stages S0 to S8 of `docs/task-002/04` are Stage D work:

- S0 to S3 headless Blender validation (units, naming, transforms, manifold, UV, material classes)
- S4 deterministic GLB export with hashes
- S5 and S6 Unity import validation and the metadata join
- S7 the human review boundary
- S8 library registration

Until that exists, the checks A1 to A18 of `docs/task-002/04` section 6 are unimplemented, and no row
of any report claims otherwise.
