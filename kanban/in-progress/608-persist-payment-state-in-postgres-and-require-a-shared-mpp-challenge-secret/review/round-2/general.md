# Round 2 — general
**Date:** 2026-12-13
**Scope reviewed:** Delta since round 1. Commit `e6ae4cca7` (debit idempotency by operation id) and `1f1f201c9` (session line on `task.md`). Not the whole branch.

## Summary

Round 1 M1 is fixed. `EfCreditLedger.DebitAsync` changes the balance and inserts `payments.credit_debits` in one statement, and only when that operation id is new and the balance covers the amount. A replay or a repeat returns the current balance. `MeteredCapabilityGate` passes an operation id on the prepaid debit, and `InMemoryCreditLedger` follows the same rule. The fix-pass `## Results` record covers `./bin/dev build` and the three test files that exercise this delta. No new defect.

The implementer restatement still matches the original task. No misread.

## Resolved prior

### M1 — Severity: bug — Status: fixed
- File: source/container-apps/web/platform/postgres/ef-credit-ledger-infrastructure.cs:127
- Description: Re-read `DebitAsync`, migration `20261213132607_AddPaymentState`, `InMemoryCreditLedger`, and `MeteredCapabilityGate`. The conditional update requires that no `credit_debits` row has the operation id, and the same statement inserts that row from the updated balance. Postgres runs that insert even though the outer select only reads the update: a data-modifying CTE with no `RETURNING` still executes. A unique violation on a concurrent duplicate rolls the statement back, and the catch returns the current balance. A debit that does not apply leaves no row, so a later debit can reuse the id. A null or blank id is minted before the command, so an EF retry of that call reuses it. `PostgresRetryPolicy` is unchanged. The new tests cover a replay on a new context, an insufficient debit that keeps its id, and concurrent debits that share one id.
- Status: fixed

## Issues

None.

## Evidence

No screenshots were listed under `evidence/`. None were viewed. The delta does not change a page.
