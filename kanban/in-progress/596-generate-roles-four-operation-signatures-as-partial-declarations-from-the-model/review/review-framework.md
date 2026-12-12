# Review framework

## Budget (by-diff)

- Lines changed: 597
- Effort: 2
- TCB hits: none
- Roster axes: general
- Turn cap: 120 (--max-turns; cursor uncapped)

## Framework — task 596

**Date:** 2026-12-12
**Host task:** kanban/in-progress/596-generate-roles-four-operation-signatures-as-partial-declarations-from-the-model/
**Diff scope:** branch `task/596-generate-roles-four-operation-signatures-as` vs merge-base with `master` (commits 75118c311, 3907802d4 plus kanban lands)
**Plan / brief:** task.md Description, `## Goal (implementer restatement)`, and the 2026-12-12 resume note (option A: collection parameters are `string` with `0..*`, emitted as `IEnumerable<T>`)
**Effort:** 2
**Reviewer roster:** general
**Session IDs:** review oracle, claude (Opus 5.5) under ganda task work; implementer sessions are on task.md `## Session`

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/`
- Severity: bug | suggestion | nit — Status starts as open
- Do not invent issues to fill space; zero issues is a valid outcome
- Address the diff and surrounding call sites; re-verify falsifiable claims by reading
  the diff and the kitchen `## Results` and `### How to validate` record
- Do not re-run a full build, a full test run, an audit, or the hooks; those belong to
  the implementer's recorded results, the host audit node, and CI
- Exception: one targeted command may check one suspected bug; the finding names the
  command and the reason. A full build, full test run, or audit is never that command
- A missing or thin recorded result is a finding, not a reason to run the gates
- Prior rounds are immutable; new work goes in `round-(N+1)/`
