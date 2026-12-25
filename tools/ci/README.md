# CI helper scripts

The workflow in `.github/workflows/foundation.yml` is deliberately self-contained: installing the
pinned editor, activating the licence and running the editor are visible step by step in the run
log, which is also the evidence the technical report cites.

Put scripts here only when a step outgrows a few lines, and keep them callable from the workflow
without hidden state.
