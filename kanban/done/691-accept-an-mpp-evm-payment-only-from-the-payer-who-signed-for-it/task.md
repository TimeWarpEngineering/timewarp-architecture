# Accept an MPP EVM payment only from the payer who signed for it

## Description

The MPP `evm` payment method accepts a transaction hash as proof of payment. Transfers are public, so anyone can read that hash. Someone who already holds a live challenge for the same token, recipient and amount can present another person's transfer first. They get the goods or the credit, and the real payer is refused with `payment_reference_already_used`.

Steven decided this on 2026-12-25 for finding RR-payment-11 of the repository review in task 663 (candidate T12): **require proof from the payer.** Only documenting the limit was rejected, because real money would be exposed at once.

The server must grant a payment only to a caller who proves, with a signature, that they control the address that paid.

## Propagation

required

## Evidence

Read on master at `201bac505` (2026-12-25). The problem is still there.

- `source/libraries/timewarp-402/mpp/evm/evm-charge-method.cs:190-250`: `Check` compares chain, success, confirmations, block time, token, recipient and amount. It returns the transfer's `from` address as the payer and never compares it to the caller.
- `source/libraries/timewarp-402/mpp/evm/evm-charge-method.cs:107-110`: the replay key is `evm:<chainId>:<hash>`, so the first presenter spends it.
- `source/libraries/timewarp-402/mpp/mpp-rail.cs:180-182` and `:202-204`: the second presenter, who may be the real payer, is refused.
- `source/libraries/timewarp-402/mpp/mpp-credential.cs:16`: `Source` is parsed and nothing reads it. The caller sets it, so checking it alone proves nothing.
- `source/libraries/timewarp-402/gate/metered-capability-gate.cs:135-141`: the credit goes to the caller's account, whoever paid.
- The resource is only in the challenge, not in the transfer. A tip and a metered call both cost `$0.10`, so a transfer meant for one matches the other when both use the same recipient.
- The timing check does not help. The challenge lives for 300 seconds with 30 seconds of clock skew, so an attacker can take a challenge first and wait for a matching transfer.

Read first: `kanban/to-do/663-repository-review-of-timewarp-architecture/repo-review/challenge/round-1/rr-payment-11.md`.

What the MPP draft says (`https://paymentauth.org/draft-evm-charge-00.html`, read through a summarising tool on 2026-12-25, so check the wording):

- Section 6.4 asks for no signature with a `hash` credential. Section 10.4 says that the server cannot prove the payment was made for a specific challenge.
- The draft's `permit2` and `authorization` credentials carry an EIP-712 signature by the payer, bound to the challenge (sections 5.2.3, 5.3.1, 6.1 and 6.2).
- The draft does not mention ERC-1271 contract wallets.

## Requirements

**Payer proof**

- Grant a payment only when a signature proves control of the paying address, which is the `from` of the verified transfer.
- The signature covers the server's own challenge: challenge id, resource, amount, token, recipient, chain and expiry. It is useless for any other challenge, resource, amount or site.
- Refuse a missing, malformed, expired or wrong signature before the payment reference is spent. A thief's attempt must never use up the payer's payment.
- Checking the self-declared `source` field is not enough.
- Whatever cannot be proved is refused. No setting accepts an unsigned hash.
- The rule holds on every surface that uses the method: tips, the metered capability and checkout. Put it in the library, so that no host can leave it out.

**No unsafe default**

- Do this first, as its own commit: without payer proof, the method can be offered only on known test networks. Today that is Base Sepolia (`eip155:84532`).
- The allowed test networks are a fixed list in `TimeWarp.402`. An unknown chain counts as real money.
- The library never offers the method, or accepts a credential for it, on any other chain. Generated apps get this rule through the package.
- `MppSettingsValidator` stops the host at startup with a message that names the setting. This applies in every environment, Development included, because a development host can be public.
- `Network` and `MppSettings:RpcUri` on each payment section turn the method on. For tips, the `TIP_NETWORK` environment variable also changes the network (`source/container-apps/web/features/tip/tip-environment-application.cs`). The check runs on the final values, after that override, and no setting overrides the rule.
- The rule for real networks is lifted only for credentials that carry payer proof.

**Settle these with evidence, and record the answers in `work.md` and the Design region**

1. What the current MPP specification says about payer proof, and which credentials standard clients can send. Compare two designs: replace `hash` with the draft's signed credentials (`authorization` or `permit2`), or add a signature to `hash`. Prefer the standard one. A private extension that no client can send does not meet the goal for real buyers. The signed credentials make the server submit the transaction and pay its fee. `source/libraries/timewarp-402/mpp/evm/evm-charge-options.cs:11-13` rejected them for that reason: the server would need a wallet key with funds. Check whether a facilitator can submit it instead, as x402 does. Do not add a server wallet key without asking Steven.
2. Smart-contract wallets. The transfer's `from` may be a contract with no key. Either verify with ERC-1271 on the same chain, or refuse.
3. Exchange and relayed transfers, where the payer cannot sign. Refuse them. Tell the buyer before they pay, in the offer or its documentation, because a refused transfer has already been sent.

If question 1 has no workable answer, land the test-network rule on its own, leave the method off for real networks, and report back.

## Checklist

- [x] Limit the method to known test networks in the library, and fail at startup for any other network.
- [x] Answer the three questions with sources.
- [x] Verify the payer's signature before the reference is spent.
- [x] Test: a caller who is not the payer, with a valid challenge of their own, is refused. The real payer can still claim the same transfer afterwards.
- [x] Test: a missing signature, a wrong signer, and a forged `source` are refused, and the reference stays unspent.
- [x] Test: a valid signature is refused for another challenge, resource, amount, recipient or chain, and after expiry.
- [x] Test: the honest payer succeeds once, and a second use is refused.
- [x] Run these cases through the tip, metered and checkout routes.
- [x] Test: Base mainnet (also when set through `TIP_NETWORK`) and an unknown chain stop the host at startup without payer proof, and the library makes no offer for them.
- [x] Update the Design regions, `skills/tw-deploy/references/parameter-notes.md` and `documentation/developer/guides/x402-sepolia-walkthrough.md`.
- [x] `dev build` has 0 warnings and 0 errors, the payment suites and `dev template-smoke` pass, and `ganda repo audit` passes.

## Notes

- This has no prerequisites and can be done now.
- Overlaps, not dependencies:
  - Task 682 deletes unused code in the same library.
  - Task 683 completes the x402 USDC offer.
  - Task 684 changes when the reference is spent and credited in `mpp-rail.cs`. If that task lands first, finishing an interrupted credit must also require payer proof.
  - Task 646 adds Cardano through x402, not through this method.
- Where it is on today: Development settings only (`source/container-apps/web/projects/web-server/appsettings.Development.json`, tips and the metered capability). `https://arch.timewarp.work` runs those settings and offers the method publicly on Base Sepolia, which carries no real money.
- x402 USDC payments do not have this problem: the payer signs the transfer authorization itself, and the facilitator verifies it.
- Use test keys only, and never put a key in the repository.

## Session

- Created: fdc653bf-ebac-493e-9e49-98a6d18b882b (2026-12-25)

## Resume note

2026-12-25

```text
Stop rule for this walk (2026-12-25, request relayed for Steven):

- Do not add a funded wallet key to the server, in code, configuration or documentation.
- Settle question 1 before building the payer proof. If payer proof needs a funded server wallet, or a facilitator cannot submit the signed payment, stop there. Do not pick another design yourself.
- When you stop: keep the test-network rule committed on the task branch, do not mark the task done, and report the walk as blocked so that it does not merge. This replaces the card's instruction to land that rule on its own.
- Write the choice for Steven in `work.md` in plain words: what was found, the options, what each one costs or risks, and a recommendation.
```
