# Persist payment state in Postgres and require a shared MPP challenge secret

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

- [ ] EF payment reference store: unique-index insert as consume-once; tests for first spend, replay, and two concurrent spends of one reference (exactly one wins)
- [ ] EF credit ledger: idempotent receipts, no negative balance under concurrent debits; tests
- [ ] Registration under `postgres`; in-memory stays when off; `#if` regions intact
- [ ] Migration added with `./bin/dev db add-migration`
- [ ] Startup fails outside Development when MPP is on and `Mpp:ChallengeSecret` is missing or short; test
- [ ] `tw-deploy` and the Design regions updated
- [ ] Gates: `./bin/dev build`, targeted `./bin/dev test`, `./bin/dev template-smoke --matrix` (the `postgres` flag changes), `ganda repo audit`

## Notes

- Found in 575-007's Results (PR #811), Steven asked to file it 2026-12-13.
- A restart no longer reopens replay either way: 575-007's EVM method already rejects a tx
  mined before the challenge was issued. This task is about replicas and paid balances.

## Session

- Created: from 575-007 follow-ups (2026-12-13)
