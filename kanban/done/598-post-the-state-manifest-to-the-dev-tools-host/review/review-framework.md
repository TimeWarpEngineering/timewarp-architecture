# Review framework

## Budget (by-diff)

- Lines changed: 287
- Effort: 2
- TCB hits: none
- Roster axes: general
- Turn cap: 120 (--max-turns; cursor uncapped)

# Review framework — task 598

**Date:** 2026-12-12
**Host task:** kanban/in-progress/598-post-the-state-manifest-to-the-dev-tools-host/
**Diff scope:** branch `task/598-post-the-state-manifest-to-the-dev-tools-host` vs `master` (a0e70ed84 feat + kanban commits)
**Plan / brief:** register `AddTimeWarpStateDevToolsManifest(web-spa assembly)` beside the span exporter in `WebServerStateDevTools.AddExport`, Development + endpoint only; tests; docs; Manifest tab screenshot.
**Effort:** 2 (by-diff budget)
**Reviewer roster:** general
**Session IDs:** review oracle, Claude Code (claude-opus-5-5), headless ganda task work

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/`
- Severity: bug | suggestion | nit — Status starts as open
- Do not invent issues to fill space; zero issues is a valid outcome
- Re-verify falsifiable claims by reading the diff and the kitchen `## Results` and `### How to validate` record
- No full build, full test run, audit, or hooks; those belong to the implementer record, the host audit node, and CI
- Prior rounds are immutable; new work goes in `round-(N+1)/`
