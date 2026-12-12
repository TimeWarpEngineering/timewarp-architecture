# Review framework

## Budget (by-diff)

- Lines changed: 150
- Effort: 1
- TCB hits: none
- Roster axes: general
- Turn cap: 80 (--max-turns; cursor uncapped)

## Framework — task 607

**Date:** 2026-12-12
**Host task:** kanban/in-progress/607-make-dev-db-add-migration-work-with-the-compile-only-ramani-assembly/
**Diff scope:** branch `task/607-make-dev-db-add-migration-work-with-the-compile` vs `master` (merge base; HEAD 5167e315e)
**Plan / brief:** copy the compile-only `TimeWarp.Ramani.Classes.dll` next to web-infrastructure output for EF design-time, never publish it, strip it from web-server publish; pin with a test
**Effort:** 1 (general only)
**Reviewer roster:** general
**Session IDs:** review oracle claude-opus-5-5 (print mode, no session id exposed)

### Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/`
- Severity: bug | suggestion | nit — Status starts as open
- Do not invent issues to fill space; zero issues is a valid outcome
- Address the diff and surrounding call sites; re-verify claims against the diff and the kitchen `## Results` / `### How to validate`
- No full build, test run, audit, or hooks; one targeted command per suspected bug only (none run this round)
- Prior rounds are immutable; new work goes in `round-(N+1)/`
