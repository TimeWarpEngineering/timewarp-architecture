# Disposition — task 542

**Date:** 2026-11-30
**Outcome:** clean
**Rounds:** 4
**Final open count:** 0

## Summary

Round 1 (effort 3, roster general) raised four findings: M1 (bug), M2 (bug), M3 (suggestion), and M4 (nit). Fix pass fa0210f7d fixed all four, and round 2 confirmed that. Round 3 raised M5 (nit): the pre-fix test runs had dropped out of `### How to validate`. It fixed M5 in the kitchen.

PR #726 then failed `ci (integration)`. The in-proc sign-out host did not register `NavigationPromptGate`, the dependency the M3 fix added to the sign-out handler. Round 4 reviewed c6ab396a1, which registers the gate on that host, the same way the product and `StaticRenderHost` do. No assertion changed and the handler is unchanged. Round 4 also reviewed the audit pin refresh d8d66ac60, which matches master. It found no new findings.

The M3 trade-off is an accepted design choice, not a wontfix: sign-out discards unsaved edits without asking, the same way it drops agent drafts. Final counts (round 4): bug 0 open / 2 fixed, suggestion 0 / 1, nit 0 / 2, and no wontfix.

## Exception log (if accepted-exceptions)

None.

## Escalations

- None.
