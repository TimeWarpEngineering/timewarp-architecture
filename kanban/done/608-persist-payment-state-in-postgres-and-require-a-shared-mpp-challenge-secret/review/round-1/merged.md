# Round 1 — merged findings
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
- File: source/container-apps/web/platform/postgres/ef-credit-ledger-infrastructure.cs:111
- Description: `DebitAsync` subtracts with `UPDATE ... SET "Balance" = "Balance" - {0} ... RETURNING`, and `PostgresDbModule` builds that context with `PostgresRetryPolicy` (`EnableRetryOnFailure`). The policy replays a statement when the connection drops after Postgres has committed it and before the client reads `RETURNING`. The replay subtracts the amount again whenever the balance still covers it, and the caller is handed the twice-reduced balance as success. When the replay finds the balance too small, `DebitAsync` throws `InsufficientCreditException` even though the first attempt already took the credit. `PostgresRetryPolicy` says a replayed body has to be safe to run again; a relative balance update is not. Credit is safe because the receipt primary key makes the replay a no-op, and consume-once is safe because `ON CONFLICT DO NOTHING` returns false. `operationId` is the idempotency key already passed by `MeteredCapabilityGate.ApplySettlementThenDebitAsync` (`metered:{receiptId}`), and `DebitAsync` ignores it. The prepaid path passes `operationId: null` (`source/libraries/timewarp-402/gate/metered-capability-gate.cs:81`), so honoring the argument still leaves that call unprotected. The Design region and `## Results` name this double debit and treat it as the cost of having no operation key. That record does not make the replay safe on the retry policy this context always uses. The conditional `WHERE` and the `Balance >= 0` check stop a negative balance; they do not stop a second successful subtraction.
- Suggestion: Apply the balance change in the same statement that inserts a debit operation key, and change the balance only when that insert happens, the same shape as the receipt credit. Use `operationId` when the caller supplies one, and have the prepaid debit in `MeteredCapabilityGate` supply a key for that request so the retry of one call no-ops. A replay should return the current balance. Keep `PostgresRetryPolicy` on the context.
- Source: general
- Disposition notes: Fixed in the implement-fix pass. `DebitAsync` is one statement: the conditional balance update also requires that no `payments.credit_debits` row has the operation id, and feeds an insert of that row, so the row exists exactly when the balance moved. A replay or repeat with the same id returns the current balance; a concurrent duplicate loses on the key's unique violation and reads the balance. `EfCreditLedger` mints an id when none is passed, and `MeteredCapabilityGate` now passes `credit:{guid}` on the prepaid debit. `InMemoryCreditLedger` follows the same rule. `PostgresRetryPolicy` stays on the context. New tests in `ef-payment-state-tests.cs` (replay on a new context, concurrent same-id debits, insufficient debit keeps its id) and `credit-ledger-tests.cs`.

## Evidence

No screenshots were listed for this task. The diff does not change a page, and `## Results` says no UI changed. None were viewed.

## Duplicates / conflicts

- One reviewer. Nothing to collapse.
