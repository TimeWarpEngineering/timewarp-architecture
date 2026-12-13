# Review framework — task 608

**Date:** 2026-12-13
**Host task:** kanban/in-progress/608-persist-payment-state-in-postgres-and-require-a-shared-mpp-challenge-secret/
**Diff scope:** Round 1 reviewed branch `task/608-persist-payment-state-in-postgres-and-require-a` vs `master` (merge-base `93968571`). Round 2 reviews only the delta since that round: `e6ae4cca7` (debit idempotency) and `1f1f201c9` (session line on `task.md`).
**Plan / brief:** With postgres on and a connection string set, spent MPP references and prepaid credits move into Postgres. With the flag off, or on without a connection, the in-memory stores stay. Outside Development, a host that turns MPP on refuses to start without `Mpp:ChallengeSecret`. A configured secret shorter than 32 UTF-8 bytes fails. Round 2 checks the fix for round 1 M1: a debit is idempotent by operation id.
**Effort:** round 1 was 3; round 2 is 2 (general only)
**Reviewer roster:** general
**Session IDs:** implementer `c57efe3e-62db-4d5c-9968-2433b051036b`; fix implementer `f1656c6d-4da2-44bd-9f0a-1a9730663545`; round 1 reviewer `01a26f85-b0e3-7452-9003-960d99fe6b83`; round 2 reviewer `01a26f99-defe-75c2-aa80-80162d8fde59`

## Budget (by-diff)

- Lines changed: 476
- Effort: 2
- TCB hits: none
- Roster axes: general
- Turn cap: 120 (--max-turns; cursor uncapped)

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/` and the task kitchen (`task.md` Results, Session, Learnings)
- Severity: bug | suggestion | nit — Status starts as open
- Do not invent issues to fill space; zero issues is a valid outcome
- Address the diff and surrounding call sites; re-verify falsifiable claims by reading the diff and the kitchen `## Results` and `### How to validate` record
- Do not re-run a full build, a full test run, an audit, or the hooks; those belong to the implementer's recorded results, the host audit node, and CI
- Exception: one targeted command may check one suspected bug; the finding names the command and the reason. A full build, full test run, or audit is never that command
- A missing or thin recorded result is a finding, not a reason to run the gates
- Prior rounds are immutable; new work goes in `round-(N+1)/`

## Round 2

**Date:** 2026-12-13
**Diff scope:** `e6ae4cca7` and `1f1f201c9` only. `review/round-1/` stays as written.
**Roster:** general
**Session:** `01a26f99-defe-75c2-aa80-80162d8fde59`
