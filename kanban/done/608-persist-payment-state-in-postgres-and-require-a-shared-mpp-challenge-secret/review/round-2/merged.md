# Round 2 — merged findings
**Date:** 2026-12-13
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 1 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues

### M1 — Severity: bug — Status: fixed
- File: source/container-apps/web/platform/postgres/ef-credit-ledger-infrastructure.cs:127
- Description: `DebitAsync` used to subtract with a relative `UPDATE ... RETURNING` on a context that uses `PostgresRetryPolicy`. A replay after a committed statement whose reply was lost could subtract again. The fix pass makes the debit one statement: the balance moves only when no `credit_debits` row has that operation id, and the same statement inserts the row. A replay or a repeat returns the current balance. A debit that was too large leaves no row. `MeteredCapabilityGate` passes `credit:{guid}` on the prepaid debit, and `EfCreditLedger` mints an id when the caller passes none. `InMemoryCreditLedger` honors the same rule. Round 2 re-read that delta. The insert CTE is unreferenced by the outer select; Postgres still runs a data-modifying CTE that has no `RETURNING`. The migration `20261213132607_AddPaymentState` creates `payments.credit_debits` with `OperationId` as the primary key, and the raw SQL uses those column names. No new defect on this delta.
- Suggestion: None. The fix matches the round 1 suggestion.
- Source: general
- Disposition notes: Fixed in `e6ae4cca7`. Round 2 verified the post-fix code and the recorded fix-pass results. Left fixed.

## Evidence

No screenshots were listed for this task. The round 2 delta does not change a page, and `## Results` says no UI changed. None were viewed.

## Duplicates / conflicts

- One reviewer. M1 is the round 1 id, carried forward as fixed. No new ids.
