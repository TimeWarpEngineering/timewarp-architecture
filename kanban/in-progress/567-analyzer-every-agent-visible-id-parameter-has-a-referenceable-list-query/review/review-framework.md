# Review framework — task 567

**Date:** 2026-12-05
**Host task:** kanban/in-progress/567-analyzer-every-agent-visible-id-parameter-has-a-referenceable-list-query/
**Diff scope:** branch `task/567-analyzer-every-agent-visible-id-parameter-has-a` vs merge-base `d2561135e` (master). Commits: `1ebc7fa01` (move to in-progress), `8ad7f5f73` (TWA0055), `787e5a46b` (land task 567). 10 files, +590 / −33.
**Plan / brief:** task 567 — analyzer so every agent-visible catalog action's typed-id parameter has a `[ReferenceableResource]` list query, or an explicit handler-stamped exemption. Implementer restatement in `task.md`.
**Effort:** 2 (general only; host budget by diff, 623 lines)
**Reviewer roster:** general
**Session IDs:** review oracle grok `d8d1da3f-a1ef-49a1-8a4b-536ea4159efa`; implementer claude `914d8fef-9ce0-4062-8902-3240c59d86a7`

## Budget (by-diff)

- Lines changed: 623
- Effort: 2
- TCB hits: none
- Roster axes: general
- Turn cap: 120 (--max-turns; cursor uncapped)

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/`
- Severity: bug | suggestion | nit — Status starts as open
- Do not invent issues to fill space; zero issues is a valid outcome
- Address the diff and surrounding call sites; re-verify falsifiable claims by reading the diff and the kitchen `## Results` and `### How to validate` record
- Do not re-run a full build, a full test run, an audit, or the hooks; those belong to the implementer's recorded results, the host audit node, and CI
- Exception: one targeted command may check one suspected bug; the finding names the command and the reason. A full build, full test run, or audit is never that command
- A missing or thin recorded result is a finding, not a reason to run the gates
- Prior rounds are immutable; new work goes in `round-(N+1)/`
