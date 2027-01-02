# Anatomy fixtures

These files exist so the Task 003 infrastructure can be tested without inventing anatomy.

They are **not anatomy**. Every record sets `exampleOnly: true`, carries no measurement, declares no
geometry, and is deliberately kept out of `Anatomy/` and out of `Assets/`: the production record tree
and the identifier registry never see them. The suite builds its own registry in memory for the same
reason, because an identifier enters the official registry by a recorded decision and not by a test.

`library/` mirrors the production layout so the same loader, validator and resolver read it:

```
library/<SYS>/<REG>/<AnatomicalId>.json     structure records
library/assemblies/<id>.json                assembly manifests
library/scenarios/<id>.json                 scenario manifests
```

The dependency cases the suite needs beyond this tree (a cycle, a missing member, a duplicated
declaration) are built in memory by the suite from JSON text, so a broken fixture cannot be mistaken
for a broken library.
