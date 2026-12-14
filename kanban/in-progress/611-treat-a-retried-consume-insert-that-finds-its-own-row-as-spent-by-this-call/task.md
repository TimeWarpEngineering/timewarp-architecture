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

## Goal (implementer restatement)

When Postgres's retry policy replays the MPP consume insert after a dropped connection, the replay
must recognize the row its own first attempt committed and report "spent by this call" instead of
refusing a payer who paid. Each `TryConsumeAsync` call gets an id minted before the SQL (outside the
retry); the insert writes it, and a conflict on a row carrying that same id counts as this call's
spend. A row with a different id, or with no id (rows from before the column), is a real replay and
is still refused. A client resending a credential after losing the HTTP reply is a new call and is
still refused.

Acceptance:
- `payments.consumed_payment_references` has a nullable uuid `ConsumeId` column added by an EF
  migration; old rows keep NULL, which never matches.
- `EfPaymentReferenceStore.TryConsumeAsync` answers in one statement: inserted, or the existing row
  carries this call's id → true; otherwise false. No lock; the insert stays the authority.
- `IPaymentReferenceStore` and `InMemoryPaymentReferenceStore` unchanged (no TimeWarp.402 API change).
- The store's Design region Retry paragraph describes the new behavior.
- A postgres-lane test drives a real retry (statement commits, connection "drops", policy replays)
  and gets true, and a different call on the same reference gets false.
- `dev build` clean; the EF payment-state tests green.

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

- [x] `ConsumeId` column and migration
- [x] `TryConsumeAsync` returns true on a conflict with its own `ConsumeId`
- [x] Design region rewritten
- [x] Test for own-retry true and foreign replay false
- [x] `dev build` clean; postgres store tests green

## Depends on

- 608

## Review

- Round 1: Done

## Notes

- Found when reporting 608 (PR #813): its Results say "a consume replay fails closed".
- Same pattern as `EfCreditLedger.DebitAsync` and its `credit_debits` operation id
  (`source/container-apps/web/platform/postgres/`).

## Session

- Created: 8617ceed-affd-42a4-9e40-3771671ae1d6 (2026-12-13)
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session fc344366-566d-4340-9b7a-012c879bb488, max-turns 500, Done — 2026-12-14T00:00:37Z
- Reviewer: grok session 01a271d9-fa54-7bd3-acaa-0b0592980dab (2026-12-14)
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a271d9-fa54-7bd3-acaa-0b0592980dab, max-turns 200, artifacts general.md, merged.md, disposition.md — 2026-12-14T00:09:24Z

## Results

`EfPaymentReferenceStore.TryConsumeAsync` no longer refuses a payer when Postgres's retry policy
replays the consume insert after a dropped connection whose first attempt committed. Each call now
mints a `ConsumeId` (a new `[TypedId]`, `platform/postgres/consume-id-ids.cs`, required by
TWA0056) before the SQL runs, and the insert writes it to a new nullable `uuid` column on
`payments.consumed_payment_references` (migration `20261213235612_AddConsumedPaymentReferenceConsumeId`;
rows from before the column keep NULL, which never matches). The store answers in one statement:
`WITH "Inserted" AS (INSERT ... ON CONFLICT DO NOTHING RETURNING 1) SELECT EXISTS (Inserted) OR
EXISTS (row with this Reference and this ConsumeId)`. The outer SELECT reads the statement
snapshot, so it sees the first attempt's committed row but not the CTE's own insert, which is why
both EXISTS are needed. The query is read with `ToListAsync` because a single-row operator would
wrap the data-modifying CTE in a subquery, which Postgres rejects. There is still no lock and the
insert is still the authority. `IPaymentReferenceStore` and `InMemoryPaymentReferenceStore` are
unchanged, so the published TimeWarp.402 package needs no API change. The store's Design region
Retry paragraph is rewritten, and the entity and mapping Design regions mention the column. The
class-model golden is untouched (only `-model.cs` class models feed it).

### How to validate

Smoke: `./bin/dev test tests/container-apps/web/web-infrastructure-tests/ef-payment-state-tests.cs`
(needs Docker or a Postgres connection string; CI fails rather than skips without one).

Expect: `PaymentReferenceStore_Given_` 4 passed, including
`Retried_insert_that_finds_its_own_row_is_this_calls_spend_and_a_foreign_call_is_refused` (a
`DbCommandInterceptor` lets the consume statement commit, reads its `true`, then throws a transient
`NpgsqlException`; `PostgresRetryPolicy` replays it with the same ConsumeId, the call returns true,
the statement ran twice, and a later call on the same reference returns false) and
`Row_written_before_the_consume_id_column_is_never_this_calls_spend` (a row with NULL ConsumeId is
refused). `CreditLedger_Given_` 7 passed.

Gates:
- `./bin/dev build` → PASS, 0 errors, 0 warnings.
- `./bin/dev test tests/container-apps/web/web-infrastructure-tests/ef-payment-state-tests.cs` → PASS
  (PaymentReferenceStore_Given_ 4/4, CreditLedger_Given_ 7/7, 0 skipped, Testcontainers Postgres).
- `./bin/dev deps check` not run: no package reference changed.
- Migration scaffolded with `./bin/dev db add-migration AddConsumedPaymentReferenceConsumeId`.

### Review

Round 1, effort 3, roster general (grok session 01a271d9-fa54-7bd3-acaa-0b0592980dab, 2026-12-14). Counts: bug 0, suggestion 0, nit 0, open 0. Disposition: clean. No wontfix and no escalation. The implementer restatement matches the task. Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`, `review/disposition.md`. Review did not re-run build, test, or audit.
