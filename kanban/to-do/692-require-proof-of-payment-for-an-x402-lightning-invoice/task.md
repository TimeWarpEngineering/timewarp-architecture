# Require proof of payment for an x402 Lightning invoice

## Description

When a buyer pays an x402 Lightning invoice, the server asks its own wallet whether the invoice was paid. It does not ask the caller for anything that only the payer knows. Someone who holds the invoice text could claim the paid call before the payer does, and the payer is then refused with `payment_reference_already_used`.

**This is low priority.** The invoice is created for one request and is sent only in that response. Unlike an EVM transfer, it is not public. An attacker needs a leaked invoice, for example from a log, a proxy or a shared screen.

Found on 2026-12-25 while filing task 691, which fixes the same kind of weakness for MPP EVM payments. It is not a finding of review 663.

## Propagation

likely

## Evidence

Read on master on 2026-12-25. This was read in the code, not reproduced.

- `source/libraries/timewarp-402/lightning/lightning-exact-scheme.cs:160-273`: `SettleAsync` checks the version, network, invoice and amount, looks the invoice up in the wallet, and spends the payment hash. The only thing the caller supplies is the invoice.
- The Design region of the same file says that settling never reads the preimage, because it is a bearer secret, and that a Lightning payment names no payer.
- `source/libraries/timewarp-402/mpp/lightning/lightning-charge-method.cs:174-193`: the MPP Lightning method does require the preimage, which the payer's wallet receives when it pays.

## Requirements

- First find out what the x402 Lightning `exact` scheme says about proof, and what standard clients can send. Record the sources.
- If clients can send the preimage, require it and check it against the payment hash before the reference is spent. A missing or wrong preimage is refused, and the payer can still claim afterwards.
- If they cannot, do not invent a private field that breaks standard buyers. Compare other ways to bind the invoice to the caller that received it, and bring the choice to Steven.
- Never log or store the preimage.
- The invoice text must not appear in logs or telemetry.
- One paid invoice still buys one call across x402 and MPP.

## Checklist

- [ ] Record the specification and client evidence, and the chosen design.
- [ ] Implement it, and correct the Design region.
- [ ] Test: a caller who has only the invoice of a paid payment is refused, and the payer can still claim it.
- [ ] Test: the honest payer succeeds once, and a second use is refused.
- [ ] Test: no log line contains the invoice or the preimage.
- [ ] `dev build` has 0 warnings and 0 errors, the payment suites pass, and `ganda repo audit` passes.

## Notes

- Related: task 691 requires payer proof for MPP EVM payments. It is more urgent, and neither task depends on the other. Reuse its approach to refusing before spending.
- Task 684 changes when a payment reference is spent and credited in the same method. Whichever lands second merges.
- The x402 Lightning rail is off unless a wallet connection is configured.

## Session

- Created: fdc653bf-ebac-493e-9e49-98a6d18b882b (2026-12-25)
