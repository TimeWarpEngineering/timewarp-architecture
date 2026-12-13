# Review framework — task 608

**Date:** 2026-12-13
**Host task:** kanban/in-progress/608-persist-payment-state-in-postgres-and-require-a-shared-mpp-challenge-secret/
**Diff scope:** branch `task/608-persist-payment-state-in-postgres-and-require-a` vs `master` (merge-base `93968571`), three commits. Product and kanban task move. This round's review files are untracked.
**Plan / brief:** With postgres on and a connection string set, spent MPP references and prepaid credits move into Postgres. With the flag off, or on without a connection, the in-memory stores stay. Outside Development, a host that turns MPP on refuses to start without `Mpp:ChallengeSecret`. A configured secret shorter than 32 UTF-8 bytes fails.
**Effort:** 3
**Reviewer roster:** general
**Session IDs:** implementer `c57efe3e-62db-4d5c-9968-2433b051036b`; reviewer `01a26f85-b0e3-7452-9003-960d99fe6b83`

## Budget (by-diff)

- Lines changed: 2087
- Effort: 3
- TCB hits: none
- Roster axes: general
- Turn cap: 200 (--max-turns; cursor uncapped)

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/` and the task kitchen (`task.md` Results, Session, Learnings)
- Severity: bug | suggestion | nit — Status starts as open
- Do not invent issues to fill space; zero issues is a valid outcome
- Address the diff and surrounding call sites; re-verify falsifiable claims by reading the diff and the kitchen `## Results` and `### How to validate` record
- Do not re-run a full build, a full test run, an audit, or the hooks; those belong to the implementer's recorded results, the host audit node, and CI
- Exception: one targeted command may check one suspected bug; the finding names the command and the reason. A full build, full test run, or audit is never that command
- A missing or thin recorded result is a finding, not a reason to run the gates
- Prior rounds are immutable; new work goes in `round-(N+1)/`
