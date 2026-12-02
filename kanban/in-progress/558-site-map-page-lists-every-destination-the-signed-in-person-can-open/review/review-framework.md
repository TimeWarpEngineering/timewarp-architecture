# Review framework

## Budget (by-diff)

- Lines changed: 1127
- Effort: 3
- TCB hits: none
- Roster axes: general
- Turn cap: 200 (--max-turns; cursor uncapped)

## Scope

**Date:** 2026-12-02
**Host task:** kanban/in-progress/558-site-map-page-lists-every-destination-the-signed-in-person-can-open/
**Diff scope:** branch `task/558-site-map-page-lists-every-destination-the-signed`, task commits
`e5570d71b..HEAD` (d70a1735b, 6ddefa034, plus kanban commits). Local `master` is behind origin, so
the merge-base diff also shows tasks 556 and 557; those are out of scope.
**Plan / brief:** `## Goal (implementer restatement)` and `## Requirements` in task.md.
**Effort:** 3, roster `general` (single reviewer, done inline by the review oracle).
**Session IDs:** review oracle (Claude Opus 5.5, ganda task work review node), session id not exposed.

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/`
- Severity: bug | suggestion | nit — Status starts as open
- Do not invent issues to fill space; zero issues is a valid outcome
- Re-verify falsifiable claims by reading the diff and the kitchen `## Results` and `### How to validate`
- No full build, full test run, audit, or hooks; one targeted command may check one suspected bug
- Prior rounds are immutable; new work goes in `round-(N+1)/`
