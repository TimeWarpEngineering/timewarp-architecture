# Treat a retried consume insert that finds its own row as spent by this call

## Description

`EfPaymentReferenceStore.TryConsumeAsync` (task 608) spends an MPP reference with one
`INSERT ... ON CONFLICT ("Reference") DO NOTHING` and returns `inserted == 1`. When the
connection drops after the insert committed, `PostgresRetryPolicy` (`EnableRetryOnFailure`)
replays the insert. The replay finds the row its own first attempt wrote, gets 0 rows, and
returns false. `MppRail` (`source/libraries/timewarp-402/mpp/mpp-rail.cs`, the
`TryConsumeAsync(replayKey)` call) then refuses a payer who paid, and the reference is now
spent, so the payment can never buy the call. The 608 Design region calls this "fails closed".
It loses a real payment.

Fix it the way 608 fixed the debit (M1): give each consume call an id that the retry cannot
change, and treat a conflict on a row carrying that id as this call's own spend.

Scope is the in-request retry only. A client that lost the HTTP reply after the call ran and
sends the same credential again still gets a refusal. That call already ran, and a second run
would be two calls for one payment.

## Requirements

- Add a `ConsumeId` (uuid) column to `payments.consumed_payment_references`, made once per
  `TryConsumeAsync` call before the SQL runs (outside the retry), and written by the insert.
- On 0 rows inserted, read the row's `ConsumeId` in the same call. Equal to this call's id →
  return true. Different → false (a real replay). Keep it one round trip if a single
  statement can do it (for example `INSERT ... ON CONFLICT DO NOTHING RETURNING`, falling back
  to a `SELECT`). The insert is still the authority, and there is still no lock.
- An EF migration adds the column. Rows already in the table get a fresh, never-matching value
  or NULL, and both mean "not this call".
- `IPaymentReferenceStore` keeps its signature, so the published `TimeWarp.402` package needs
  no API change. `InMemoryPaymentReferenceStore` is unchanged, because it has no retry.
- Rewrite the Retry paragraph of the `EfPaymentReferenceStore` Design region to say what the
  code now does. Update the class-model golden or the regenerated files if the migration
  touches them (`dev regenerate-generated`).
- A test proves the retry case: the same `ConsumeId` inserted twice returns true both times,
  and a different call on the same reference returns false. It runs under the postgres lane
  the 608 store tests use.

## Checklist

- [ ] `ConsumeId` column and migration
- [ ] `TryConsumeAsync` returns true on a conflict with its own `ConsumeId`
- [ ] Design region rewritten
- [ ] Test for own-retry true and foreign replay false
- [ ] `dev build` clean; postgres store tests green

## Depends on

- 608

## Notes

- Found when reporting 608 (PR #813): its Results say "a consume replay fails closed".
- Same pattern as `EfCreditLedger.DebitAsync` and its `credit_debits` operation id
  (`source/container-apps/web/platform/postgres/`).

## Session

- Created: 8617ceed-affd-42a4-9e40-3771671ae1d6 (2026-12-13)
