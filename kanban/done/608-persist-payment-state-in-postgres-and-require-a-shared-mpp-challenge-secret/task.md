# Persist payment state in Postgres and require a shared MPP challenge secret

## Goal (implementer restatement)

With the `postgres` flag on and a connection configured, the spent-MPP-reference record and the
prepaid credit ledger move out of process memory into Postgres, so every replica sees one
consume-once set and one balance per principal, and a restart keeps paid credits. Consume-once is
one insert on a unique key (the loser of a race gets `false`, no lock). Credits stay idempotent
per receipt id, and a debit cannot drive a balance below zero even when two run at once. With the
flag off, or on without a connection, the in-memory stores stay. A new migration adds the tables.
Outside Development, a host that turns MPP on in any payment section (evm RPC or Lightning NWC)
refuses to start without `Mpp:ChallengeSecret`, naming the key; a configured secret shorter than
32 bytes also fails. Development and tests keep the ephemeral key.

Acceptance: EF store tests for first spend, replay, and concurrent spends of one reference
(exactly one wins); ledger tests for receipt idempotency and concurrent debits (no negative
balance); registration swaps under postgres with `#if postgres` intact; migration committed;
startup-validation tests for missing and short secret; `tw-deploy` and the Design regions updated.

## Description

Two pieces of payment state live only in process memory today (`web-server-payment-services.cs`):

- `InMemoryPaymentReferenceStore`, the consume-once record of spent MPP references (EVM tx
  hashes from 575-007, Lightning payment hashes from 575-009).
- `InMemoryCreditLedger`, the prepaid credits an agent bought (104-010, settle → credit in
  `SettlementFundingService`).

And the MPP challenge-binding key falls back to a random per-process key when
`Mpp:ChallengeSecret` is unset.

That is right for one instance and for tests, and wrong for a real deployment:

- **Double spend across replicas.** An agent takes a challenge from replica A and one from
  replica B, pays once, and presents the same tx hash to both. Each replica's in-memory
  store sees it for the first time, so one payment buys two calls.
- **Lost credits on restart.** An agent that paid for a credit pack loses the unspent
  credits when the process restarts or scales in. That is a paid-for balance gone.
- **Challenges die with the replica.** Without a shared secret, a challenge issued by one
  replica fails verification on another.

The template's `postgres` flag already backs identity with EF (`EfPrincipalStore`,
`features/identity/ef-principal-store-infrastructure.cs`, task 104-032). Payment state
follows the same pattern.

## Depends on

- 575-009

## Requirements

1. **EF payment reference store** (`postgres` on): a table keyed by the reference with a
   unique index; `TryConsumeAsync` is one insert that returns `false` on a unique-key
   violation, so check-and-record is atomic across replicas without a lock.
   `IsConsumedAsync` is a read. Store the method and the time consumed.
2. **EF credit ledger** (`postgres` on): balances and receipts behind `ICreditLedger` with
   the same idempotent-receipt rule the in-memory ledger has (a receipt id credits once),
   and a debit that cannot take the balance below zero under concurrent calls
   (conditional update or row version, the implementer's call, recorded in Results).
3. **Registration:** with `postgres` on, web-server registers the EF stores (scoped, as
   `EfPrincipalStore` is); with `postgres` off, the in-memory stores stay. Keep the
   `#if postgres` regions intact (TWA0008 / TWA0010).
4. **Migration** through `./bin/dev db add-migration` (works since 607).
5. **Challenge secret:** outside Development, when any options section turns MPP on
   (an `RpcUri`, or 575-009's NWC connection), a missing `Mpp:ChallengeSecret` fails
   startup with a message naming the key, the same atomic-config posture as task 600's
   `AI:*` set. Development and tests keep the ephemeral key. Minimum secret length is
   32 bytes.
6. **Docs:** `tw-deploy` names `Mpp__ChallengeSecret` as a required secret when MPP is on.
   Update the Design regions in `web-server-payment-services.cs` and
   `i-payment-reference-store.cs` that say the stores are in-memory.

## Checklist

- [x] EF payment reference store: unique-index insert as consume-once; tests for first spend, replay, and two concurrent spends of one reference (exactly one wins)
- [x] EF credit ledger: idempotent receipts, no negative balance under concurrent debits; tests
- [x] Registration under `postgres`; in-memory stays when off; `#if` regions intact
- [x] Migration added with `./bin/dev db add-migration`
- [x] Startup fails outside Development when MPP is on and `Mpp:ChallengeSecret` is missing or short; test
- [x] `tw-deploy` and the Design regions updated
- [x] Gates: `./bin/dev build`, targeted `./bin/dev test`, `./bin/dev template-smoke` (default and `SmokeNoPostgres`); `ganda repo audit` is the host audit step on this walk

## Review

- Round 1: Blocked — open M1
- Fix pass for round 1: M1 fixed (debit idempotent by operation id; `credit_debits` table)
- Round 2: Done
## Notes

- Found in 575-007's Results (PR #811), Steven asked to file it 2026-12-13.
- A restart no longer reopens replay either way: 575-007's EVM method already rejects a tx
  mined before the challenge was issued. This task is about replicas and paid balances.

## Results

With the `postgres` flag on and a connection string set, web-server now keeps MPP payment state
in Postgres: spent references in `payments.consumed_payment_references` and prepaid credits in
`payments.credit_balances`, `payments.credit_receipts`, and `payments.credit_debits` (migration
`AddPaymentState`).
`EfPaymentReferenceStore.TryConsumeAsync` is one `INSERT ... ON CONFLICT ("Reference") DO NOTHING`
on the primary key, so exactly one caller across all replicas spends a reference, with no lock.
`EfCreditLedger` credits with one statement (a CTE inserts the receipt, then upserts the balance
only if that insert happened), so a receipt id credits once. It debits with one statement too: a
conditional update (`UPDATE ... SET "Balance" = "Balance" - x WHERE "Balance" >= x AND` no
`credit_debits` row has this operation id) feeds an insert of the debit row keyed by operation id,
so an operation id debits once and a debit that was too large leaves no row. A replayed debit
(the Postgres retry policy re-running a committed statement whose reply was lost) or a second
call with the same id returns the current balance and takes nothing; two concurrent calls with one
id end with one debit (the loser hits the key's unique violation and reads the balance).
`MeteredCapabilityGate` now passes an operation id on the prepaid debit too (`credit:{guid}`), and
`EfCreditLedger` mints one when a caller passes none, so every debit is covered.
`InMemoryCreditLedger` honors the same operation-id rule, and `ICreditLedger`'s Design region
states it. The conditional update is chosen over a row-version retry loop because Postgres
re-checks the balance on the locked row and no retry is needed; a CHECK constraint
(`Balance >= 0`) backs it. `PostgresDbModule` registers both EF stores
scoped; `WebServerPaymentServices` now TryAdds the in-memory singletons, so the in-memory stores
remain whenever postgres is off or no connection string is set. `MppRail` and `PaymentGate` became
scoped so they can take the scoped store; the OpenAPI x-payment-info transformer opens a scope to
read offers. `Mpp:ChallengeSecret` is bound as `MppChallengeOptions` and validated on start:
outside Development, any surface with an MPP RpcUri or Lightning NWC connection and no secret
fails boot with a message naming `Mpp:ChallengeSecret` / `Mpp__ChallengeSecret`. A secret under
32 UTF-8 bytes fails in every environment, and the message never echoes the value. Development
keeps the ephemeral key. `tw-deploy` documents `Mpp__ChallengeSecret` and where payment state
lives. The Design regions in `web-server-payment-services.cs`, `i-payment-reference-store.cs`,
`i-credit-ledger.cs`, `PostgresDbContext`, `PostgresDbModule`, and the TimeWarp.402 overview no
longer say the stores are in-memory only. `IPaymentReferenceStore` keeps its one-argument shape:
the stored method is the replay key's prefix (`evm:`, `lightning:`), so the published
TimeWarp.402 package needs no API change.

A replay of any write is now safe on the retrying context: a credit replay is a no-op by receipt
id, a debit replay is a no-op by operation id, and a consume replay fails closed.

### How to validate

Smoke: `./bin/dev test tests/container-apps/web/web-infrastructure-tests/ef-payment-state-tests.cs`
(needs Docker or a Postgres connection string); then boot a Production web-server with
`MeteredCapabilityOptions__MppSettings__RpcUri` set and no `Mpp__ChallengeSecret`.

Expect: first spend true, replay false, 8 concurrent spends of one reference give exactly one
true. Receipts credit once, and 12 concurrent 0.01 debits against 0.05 give 5 successes and a
zero balance. A debit replayed with the same operation id on a new context returns the same
balance and leaves one `credit_debits` row; 8 concurrent debits of 0.25 with one id against 1.00
all return 0.75; an insufficient debit leaves its id free for a later debit. The Production boot fails with an `OptionsValidationException` naming
`Mpp:ChallengeSecret`. Setting a secret of 32 or more bytes lets it start.

Gates (on the committed tree):

- `./bin/dev build`: PASS, 0 Error(s), 0 Warning(s)
- `./bin/dev test tests/container-apps/web/web-infrastructure-tests/ef-payment-state-tests.cs`: PASS (6 tests, real Postgres via Testcontainers, 0 skipped; suite file, CI runs it in web-infrastructure-tests)
- `./bin/dev test tests/container-apps/web/web-server-integration-tests/features/payment/mpp-challenge-secret-tests.cs`: PASS (5 tests; suite file)
- `./bin/dev test tests/container-apps/web/web-server-integration-tests/features/payment/payment-state-registration-tests.cs`: PASS (2 tests; suite file; template-excluded when postgres is off)
- Covering tests for the changed registration and OpenAPI code, one `./bin/dev test` call, all PASS:
  - `source/container-apps/web/features/agentic-checkout/credit-pack-checkout-tests.cs`
  - `source/container-apps/web/features/metered-capability/invoke-metered-capability/invoke-metered-capability-tests.cs`
  - `source/container-apps/web/features/tip/submit-tip/submit-tip-lightning-tests.cs`
  - `source/container-apps/web/features/tip/submit-tip/submit-tip-mpp-tests.cs`
  - `tests/container-apps/web/web-server-integration-tests/agent-readiness-commerce-tests.cs`
  - `tests/container-apps/web/web-server-integration-tests/open-api-payment-responses-tests.cs`
  - `tests/container-apps/web/web-server-integration-tests/features/feedback/feedback-attachment-blob-mode-tests.cs`
- `./bin/dev template-smoke`: SUCCEEDED (default variant)
- `./bin/dev template-smoke --variant SmokeNoPostgres`: SUCCEEDED (the full `--matrix` runs nightly in CI)
- `./bin/dev deps check`: not run (no package reference changed)

Fix pass for review round 1 (M1), on the committed fix tree:

- `./bin/dev build`: PASS, 0 Error(s), 0 Warning(s)
- `./bin/dev test --no-build` with the three files below in one call: PASS
  - `tests/container-apps/web/web-infrastructure-tests/ef-payment-state-tests.cs`: PASS (`CreditLedger_Given_` 7 tests and `PaymentReferenceStore_Given_`, real Postgres via Testcontainers, 0 skipped; suite file)
  - `tests/libraries/timewarp-402-tests/credit-ledger-tests.cs`: PASS (10 tests; suite file)
  - `tests/libraries/timewarp-402-tests/metered-capability-gate-tests.cs`: PASS (covers the gate's new prepaid operation id; suite file)
- `AddPaymentState` was regenerated with `./bin/dev db add-migration AddPaymentState` (it is unreleased, so the `credit_debits` table joins it rather than a second migration).
- Template smoke not rerun in this pass: the new files sit under `platform/postgres/**`, which the `postgres`-off exclusion already covers; CI smokes the default variant.
- `ganda repo audit`: left to the host audit step for this walk

Audit fix pass (`source-file-line-cap`: `skills/tw-deploy/SKILL.md` was 514 lines, cap 500):
the per-concern parameter bullets under **Secrets and parameters** (committed vs per-machine
values, chart-baked parameters, Helm Postgres password keys, Entra, `Mpp__ChallengeSecret`,
payment state) moved verbatim to `skills/tw-deploy/references/parameter-notes.md`; the skill keeps
the per-target table and links the reference. SKILL.md is now 483 lines. No baseline entry added.

- `./bin/dev build`: PASS, 0 Error(s), 0 Warning(s)
- `./bin/dev lint-skills`: client-name scan passed; the vally lint did not run (this machine has no `@microsoft/vally-cli@0.19.0`); CI's skill-lint job runs it
- No test file covers the moved Markdown, so no test run

No UI changed, so there are no screenshots.

### Review

Round 1, roster general, effort 3. One bug (M1): `EfCreditLedger.DebitAsync` was a relative update on the retrying Postgres context, so a committed debit whose result was lost could be subtracted again.

Round 2, roster general, effort 2, reviewed the fix delta only (`e6ae4cca7`). M1 is fixed. No new findings. Final counts: bug 1 fixed, suggestion 0, nit 0, open 0. Disposition: clean. Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`, `review/round-2/general.md`, `review/round-2/merged.md`, `review/disposition.md`.

The implementer restatement matches the original task. No misread. Gates were not re-run in review; the fix-pass record in this section covers build and the targeted tests.

## Session

- Created: from 575-007 follow-ups (2026-12-13)
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session c57efe3e-62db-4d5c-9968-2433b051036b, max-turns 500, Done — 2026-12-13T13:09:19Z
- Review oracle round 1: general (grok, vendor xai, model grok-4.7), session 01a26f85-b0e3-7452-9003-960d99fe6b83, max-turns 200, open M1 — 2026-12-13
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a26f85-b0e3-7452-9003-960d99fe6b83, max-turns 200, artifacts general.md, merged.md — 2026-12-13T13:22:52Z
- Implement oracle: implement-fix-2 by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session f1656c6d-4da2-44bd-9f0a-1a9730663545, max-turns 500, Done — 2026-12-13T13:31:22Z
- Review oracle round 2: general (grok, vendor xai, model grok-4.7), session 01a26f99-defe-75c2-aa80-80162d8fde59, max-turns 120, clean, M1 fixed, no new findings — 2026-12-13
