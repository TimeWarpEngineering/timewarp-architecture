# Send a complete USDC offer that a standard x402 buyer can pay

## Description

The USDC offer in the `PAYMENT-REQUIRED` header leaves out fields that x402 v2 requires. A standard buyer cannot sign it, so tips, metered calls and checkout cannot be paid in USDC through x402. Lightning and MPP offers are complete and are not affected.

Findings: RR-payment-01, from the repository review in task 663 (candidate T7).

## Propagation

likely

## Depends on

- 682

## Evidence

The cited code was read on master at `201bac505` (2026-12-25), and the problem is still there.

- `source/libraries/timewarp-402/protocol/payment-challenge-builder.cs:42-51` fills `price` but not `amount`, `maxTimeoutSeconds` or `extra`. `asset` is null in the default options and is then omitted.
- `source/libraries/timewarp-402/protocol/payment-accept.cs:7-9` records the omission as intended. The type makes `price` required and the required x402 fields optional.
- `source/libraries/timewarp-402/gate/payment-gate.cs:164-173` sends the same incomplete object to the facilitator.
- x402 v2 requires `amount`, `asset`, `payTo` and `maxTimeoutSeconds`. The EIP-3009 method also needs `extra.name` and `extra.version`. `price` is not a v2 field.
- The tests use a facilitator that never reads the requirements, so they pass today.

Read first: `kanban/to-do/663-repository-review-of-timewarp-architecture/repo-review/challenge/round-1/rr-payment-01.md`. Each gives the full reasoning and the counterexamples already ruled out.

## Requirements

- Fill `asset` from the configured token, else from `EvmNetworks.DefaultUsdc`. Fill `amount` with `EvmChargeMethod.ToBaseUnits` at the token's decimals.
- Fill `extra.name` and `extra.version` for each known token and network. Check them against the token contract, because the name differs between Base mainnet and Base Sepolia.
- Add a payment timeout and stop sending `price`.
- A network or custom token whose details are unknown is a configuration error. The surface answers 503 and never sends a partial offer.
- Make `Amount`, `Asset` and `MaxTimeoutSeconds` required on `PaymentAccept`, so an incomplete offer does not compile. The Lightning offer already sets them.

## Checklist

- [ ] Complete the offer and make the members required.
- [ ] Test the decoded header for Base mainnet and Base Sepolia against the example in the x402 v2 specification.
- [ ] Test that an unknown network answers 503 on the tip, metered and checkout surfaces.
- [ ] Make the mock facilitator reject incomplete requirements.
- [ ] Record one settlement on Base Sepolia by a standard x402 client, and update `documentation/developer/guides/x402-sepolia-walkthrough.md`.
- [ ] `dev build` has 0 warnings and 0 errors, the affected suites pass, and `ganda repo audit` passes.

## Notes

- The Base Sepolia proof needs a funded test wallet. If none is available, stop and say so. Do not use mainnet, and do not put keys in the repository.
- It depends on 682 only because both edit `payment-gate.cs` and its tests.
- Task 646 (Cardano) adds another offer in the same place. It should come after this task.

## Session

- Created: 3354096 (2026-12-25)
