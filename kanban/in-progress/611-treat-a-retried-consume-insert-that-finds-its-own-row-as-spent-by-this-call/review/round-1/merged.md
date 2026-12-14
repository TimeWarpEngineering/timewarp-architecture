# Round 1 — merged findings
**Date:** 2026-12-14
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues

No findings.

## Duplicates / conflicts

- Single reviewer. Nothing to collapse.

## Evidence

No screenshots were listed for this review, and the task kitchen has no `evidence/` files. None viewed.

The check was the diff and the recorded results. `EfPaymentReferenceStore.TryConsumeAsync` mints `ConsumeId` before `SqlQueryRaw`/`ToListAsync`, so PostgresRetryPolicy's replay of that command keeps the id. The statement is `INSERT ... ON CONFLICT ("Reference") DO NOTHING RETURNING` plus `EXISTS` on that result or on a row with this reference and this id. That matches the task: one round trip, the insert stays the authority, no lock. Null `ConsumeId` (migration `AddColumn` nullable, no backfill) fails the equality. `MppRail` still treats false as `payment_reference_already_used`, so a later HTTP resend is a new id and is refused.

The retry test's interceptor reads the first boolean, disposes the reader, then throws `NpgsqlException` with an `IOException` inner. Npgsql treats that inner exception as transient, and disposing the reader consumes `ReadyForQuery`, which Postgres sends after the implicit transaction commits. A second execution is therefore a conflict on the committed row. The recorded run says that test passed, executions were 2, the first answer was true, and a later call on the same reference was false. `### How to validate` names the build and `./bin/dev test` on `ef-payment-state-tests.cs` with those outcomes. Gates were not re-run.
