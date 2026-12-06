# Round 2 — general
**Date:** 2026-12-06
**Scope reviewed:** branch `task/571-move-agent-visible-guid-id-parameters-to-typed-ids` vs merge-base `b3e5a216d`, with the CI fix `a972e70cf` read in full, checked against the task and `## Goal (implementer restatement)`, the recorded `## Results`, and the evidence screenshots. Round 1 had no findings.

## Summary

The CI fix keeps a `[CommandPaletteOptOut]` reason when the name binds to an inaccessible `CommandPaletteOptOutAttribute` from a referenced assembly. `web-ids` runs the architecture generators under the same root namespace, so it ships that internal attribute, and the SPA transform was treating the binding as someone else's attribute and dropping every reason. The generator now skips a binding only when the bound type is a real type and accessible from the compiling assembly. A generator test compiles a referenced assembly that declares the internal attribute and expects the reason in the roster. The two SPA test edits follow the typed ids: `IdTypeName` is `FeedbackItemId`, and `PendingRenameCredentialId` is `CredentialId`, which is the component parameter type. That is the contract this task asked for, and `## Results` names the build and those tests as passing. The restatement matches the task and the 2026-12-06 shared-ids decision. The viewed pages match their titles, placement, and copy. No product defect in the fix delta or on the pages.

## Issues

None.
