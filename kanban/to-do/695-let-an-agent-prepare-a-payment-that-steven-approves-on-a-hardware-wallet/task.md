# Let an agent prepare a payment that Steven approves on a hardware wallet

## Description

Steven wants to tell an agent "pay that" for an x402 address, or "send this amount to this address". The agent prepares the payment. He checks it and approves it on a signing device, and then it is sent. It is for him first, and the pieces should be reusable in his other apps.

Today the repository has only the receiving side. The one buyer is a script in timewarp-software that reads a raw private key from an environment variable.

The task starts with a short study and a recommendation. No code is written until Steven has chosen.

## Propagation

likely

## Depends on

- 683

## Evidence

- `source/libraries/timewarp-402/` contains the facilitator client, gate, ledger, Lightning and MPP code for a seller. Nothing in it signs or sends a payment as the buyer over x402.
- timewarp-software `tools/tip-buyer/buy-tip.mjs` pays with `EVM_PRIVATE_KEY`. Our guide `documentation/developer/guides/x402-sepolia-walkthrough.md` names it as the reference buyer.
- timewarp-software 013-003 has one open item: the real $0.10 USDC tip on Base.

## Requirements

Security rules, which hold for every option:

- The agent and the server never see or hold a private key or seed.
- The amount, recipient and network are shown before approval, and on the device's own screen where it has one.
- Nothing is sent without Steven's approval on the device. The only exception is a separate small spending wallet with a hard limit, if that is built.
- Every payment and every refusal is recorded.
- Text in a web page or a 402 response can never raise a limit or change the recipient unseen.

Study, before any code, with links to primary documentation:

- Which device it is. It is a Trezor with no model number on it. Steven thinks it is a Model T, a couple of years old. Confirm the model with Steven before relying on what it supports.
- Whether that Trezor can sign the typed data that x402 uses for USDC (EIP-712 with an EIP-3009 transfer authorization), and whether its screen shows the amount and recipient readably. A raw hash, or an amount without its decimals, does not count as readable.
- Which library or tool talks to it on Linux, whether it is maintained, and what .NET would need.
- What a YubiKey or a passkey would need. We believe a smart-contract wallet. Check this, and check whether facilitators accept payments signed by one.
- What existing standards and wallets for agent payments already offer, so that we do not rebuild them.

Build, after Steven has chosen:

- The paying side lives in the `timewarp-402` library behind a signer interface, so that other devices can be added.
- An agent can call a command that prepares a payment and waits for approval.
- The new way replaces `EVM_PRIVATE_KEY` in the tip buyer.

## Checklist

- [ ] Confirm the device model with Steven.
- [ ] Write the study in this task's folder, with a source for each claim. Mark what was tried on the device and what was only read.
- [ ] Bring Steven a recommendation in plain words, including whether to build the small spending wallet. Stop here until he has chosen.
- [ ] Build the signer interface, the chosen device and the command.
- [ ] Test the refusals: rejected on the device, a changed recipient or amount, the wrong network, and an amount above the limit if there is one.
- [ ] Prove it on Base Sepolia first. Record the transaction.
- [ ] Steven makes the real $0.10 USDC tip on Base to timewarp.software. Record the transaction there and finish timewarp-software 013-003.
- [ ] Update the walkthrough so that it no longer points to a raw key.
- [ ] `dev build` has 0 warnings and 0 errors, the affected suites pass, and `ganda repo audit` passes.

## Notes

- 683 makes our own server send an offer that a standard buyer can pay. The Base Sepolia proof against our server needs it. The study does not.
- 691 covers the other payment protocol, MPP, where the payer must prove that the payment is theirs. Check whether the same signer can give that proof.
- timewarp-software 013-003 is changed in its own repository, in its own task worktree.
- Never write a key, seed or PIN to a file, log or task.

## Session

- Created: fdc653bf-ebac-493e-9e49-98a6d18b882b (2026-12-25)
