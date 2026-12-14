# Review framework — task 611

**Date:** 2026-12-14
**Host task:** kanban/in-progress/611-treat-a-retried-consume-insert-that-finds-its-own-row-as-spent-by-this-call/
**Diff scope:** branch `task/611-treat-a-retried-consume-insert-that-finds-its-own` vs merge-base `39d78dad` (master). Three commits. Product delta: `consume-id-ids.cs`, consumed-payment-reference entity and EF configuration, `EfPaymentReferenceStore.TryConsumeAsync`, migration `20261213235612_AddConsumedPaymentReferenceConsumeId` plus snapshot, and `ef-payment-state-tests.cs`.
**Plan / brief:** Task 611. A Postgres retry that finds the consume row its own first attempt committed must report spent by this call. A different call, a null `ConsumeId` from before the column, and an HTTP resend stay refused.
**Effort:** 3 (by-diff, 1102 lines). Roster axes: general only.
**Reviewer roster:** general
**Session IDs:** reviewer grok `01a271d9-fa54-7bd3-acaa-0b0592980dab` (2026-12-14). Implementer session `fc344366-566d-4340-9b7a-012c879bb488` is on `task.md`.

## Budget (by-diff)

- Lines changed: 1102
- Effort: 3
- TCB hits: none
- Roster axes: general
- Turn cap: 200 (--max-turns; cursor uncapped)

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/`
- Severity: bug | suggestion | nit — Status starts as open
- Do not invent issues to fill space; zero issues is a valid outcome
- Address the diff and surrounding call sites; re-verify falsifiable claims by reading the diff and the kitchen `## Results` and `### How to validate` record
- Do not re-run a full build, a full test run, an audit, or the hooks; those belong to the implementer's recorded results, the host audit node, and CI
- Exception: one targeted command may check one suspected bug; the finding names the command and the reason. A full build, full test run, or audit is never that command
- A missing or thin recorded result is a finding, not a reason to run the gates
- Prior rounds are immutable; new work goes in `round-(N+1)/`
