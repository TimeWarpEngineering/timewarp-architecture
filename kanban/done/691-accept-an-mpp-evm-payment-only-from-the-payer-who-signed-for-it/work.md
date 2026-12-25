## Goal (implementer restatement)

The server must grant a payment only to a caller who proves, with a signature, that they control the address that paid.
- `source/libraries/timewarp-402/mpp/evm/evm-charge-method.cs:190-250`: `Check` compares chain, success, confirmations, block time, token, recipient and amount. It returns the transfer's `from` address as the payer and never compares it to the caller.
- `source/libraries/timewarp-402/mpp/evm/evm-charge-method.cs:107-110`: the replay key is `evm:<chainId>:<hash>`, so the first presenter spends it.
- `source/libraries/timewarp-402/mpp/mpp-rail.cs:180-182` and `:202-204`: the second presenter, who may be the real payer, is refused.
- `source/libraries/timewarp-402/mpp/mpp-credential.cs:16`: `Source` is parsed and nothing reads it. The caller sets it, so checking it alone proves nothing.
- `source/libraries/timewarp-402/gate/metered-capability-gate.cs:135-141`: the credit goes to the caller's account, whoever paid.
- The resource is only in the challenge, not in the transfer. A tip and a metered call both cost `$0.10`, so a transfer meant for one matches the other when both use the same recipient.
- The timing check does not help. The challenge lives for 300 seconds with 30 seconds of clock skew, so an attacker can take a challenge first and wait for a matching transfer.
- Section 6.4 asks for no signature with a `hash` credential. Section 10.4 says that the server cannot prove the payment was made for a specific challenge.
- The draft's `permit2` and `authorization` credentials carry an EIP-712 signature by the payer, bound to the challenge (sections 5.2.3, 5.3.1, 6.1 and 6.2).
- The draft does not mention ERC-1271 contract wallets.
- Grant a payment only when a signature proves control of the paying address, which is the `from` of the verified transfer.
- The signature covers the server's own challenge: challenge id, resource, amount, token, recipient, chain and expiry. It is useless for any other challenge, resource, amount or site.
- Refuse a missing, malformed, expired or wrong signature before the payment reference is spent. A thief's attempt must never use up the payer's payment.
- Checking the self-declared `source` field is not enough.
- Whatever cannot be proved is refused. No setting accepts an unsigned hash.
- The rule holds on every surface that uses the method: tips, the metered capability and checkout. Put it in the library, so that no host can leave it out.
- Do this first, as its own commit: without payer proof, the method can be offered only on known test networks. Today that is Base Sepolia (`eip155:84532`).
- The allowed test networks are a fixed list in `TimeWarp.402`. An unknown chain counts as real money.
- The library never offers the method, or accepts a credential for it, on any other chain. Generated apps get this rule through the package.
- `MppSettingsValidator` stops the host at startup with a message that names the setting. This applies in every environment, Development included, because a development host can be public.
- `Network` and `MppSettings:RpcUri` on each payment section turn the method on. For tips, the `TIP_NETWORK` environment variable also changes the network (`source/container-apps/web/features/tip/tip-environment-application.cs`). The check runs on the final values, after that override, and no setting overrides the rule.
- The rule for real networks is lifted only for credentials that carry payer proof.
1. What the current MPP specification says about payer proof, and which credentials standard clients can send. Compare two designs: replace `hash` with the draft's signed credentials (`authorization` or `permit2`), or add a signature to `hash`. Prefer the standard one. A private extension that no client can send does not meet the goal for real buyers. The signed credentials make the server submit the transaction and pay its fee. `source/libraries/timewarp-402/mpp/evm/evm-charge-options.cs:11-13` rejected them for that reason: the server would need a wallet key with funds. Check whether a facilitator can submit it instead, as x402 does. Do not add a server wallet key without asking Steven.
2. Smart-contract wallets. The transfer's `from` may be a contract with no key. Either verify with ERC-1271 on the same chain, or refuse.
3. Exchange and relayed transfers, where the payer cannot sign. Refuse them. Tell the buyer before they pay, in the offer or its documentation, because a refused transfer has already been sent.
If question 1 has no workable answer, land the test-network rule on its own, leave the method off for real networks, and report back.
- Limit the method to known test networks in the library, and fail at startup for any other network.
- Answer the three questions with sources.
- Verify the payer's signature before the reference is spent.
- Test: a caller who is not the payer, with a valid challenge of their own, is refused. The real payer can still claim the same transfer afterwards.
- Test: a missing signature, a wrong signer, and a forged `source` are refused, and the reference stays unspent.
- Test: a valid signature is refused for another challenge, resource, amount, recipient or chain, and after expiry.
- Test: the honest payer succeeds once, and a second use is refused.
- Run these cases through the tip, metered and checkout routes.
- Test: Base mainnet (also when set through `TIP_NETWORK`) and an unknown chain stop the host at startup without payer proof, and the library makes no offer for them.
- Update the Design regions, `skills/tw-deploy/references/parameter-notes.md` and `documentation/developer/guides/x402-sepolia-walkthrough.md`.
- `dev build` has 0 warnings and 0 errors, the payment suites and `dev template-smoke` pass, and `ganda repo audit` passes.
- This has no prerequisites and can be done now.
- Overlaps, not dependencies:
- Where it is on today: Development settings only (`source/container-apps/web/projects/web-server/appsettings.Development.json`, tips and the metered capability). `https://arch.timewarp.work` runs those settings and offers the method publicly on Base Sepolia, which carries no real money.
- x402 USDC payments do not have this problem: the payer signs the transfer authorization itself, and the facilitator verifies it.
- Use test keys only, and never put a key in the repository.
- Created: fdc653bf-ebac-493e-9e49-98a6d18b882b (2026-12-25)
- Do not add a funded wallet key to the server, in code, configuration or documentation.
- Settle question 1 before building the payer proof. If payer proof needs a funded server wallet, or a facilitator cannot submit the signed payment, stop there. Do not pick another design yourself.
- When you stop: keep the test-network rule committed on the task branch, do not mark the task done, and report the walk as blocked so that it does not merge. This replaces the card's instruction to land that rule on its own.
- Write the choice for Steven in `work.md` in plain words: what was found, the options, what each one costs or risks, and a recommendation.

## Session

2026-12-25. Implement the test-network restriction first and settle the facilitator question before any payer proof work.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-25T09:52:09Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 1519b407-74a8-4cfb-a87c-7aac77ce1f0c, max-turns 200, artifacts verdict.json — 2026-12-25T09:55:26Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-25T10:03:12Z
- Implement oracle: implement-fix-3 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-25T10:25:06Z

## Design decisions

1. [EVM charge draft §§5.3.1, 6.2, 6.4 and 10.4](https://paymentauth.org/draft-evm-charge-00.html) gives hash and transaction no challenge signature. Permit2 binds a witness and requires allowance. EIP-3009 authorization binds the challenge ID and realm through the nonce. The [mppx client](https://github.com/wevm/mppx/blob/main/src/evm/client/Charge.ts) sends authorization for USDC. A private signed hash needs a new buyer client and leaves buyers sending money before verification. Choose authorization. The [mppx server](https://github.com/wevm/mppx/blob/main/src/evm/server/Charge.ts) delegates to [x402 exact verify and settle](https://github.com/wevm/mppx/blob/main/src/x402/server/EvmCharge.ts). The facilitator submits and pays gas. No funded server wallet is needed. This adds facilitator availability and settlement latency. The [SDK nonce](https://github.com/wevm/mppx/blob/main/src/evm/Types.ts) hashes a compact JSON pair, while the published draft packs strings. Check both against the authenticated challenge. [Base Sepolia token domain](https://github.com/wevm/mppx/blob/main/src/x402/Assets.ts) is USDC version 2.
2. Require direct EIP-712 signer recovery to the paying address. Decline [ERC-1271](https://eips.ethereum.org/EIPS/eip-1271) contract signatures. There is no contract signature call in this flow.
3. Refuse exchange withdrawals and third-party transfers. A [TransferWithAuthorization](https://eips.ethereum.org/EIPS/eip-3009) signed by the payer can be submitted by the facilitator. Buyers must sign before any transfer and should never send tokens manually.

## Results

MPP EVM now requires an EIP-3009 authorization signed by the account that paid. Tips, metered calls and checkout check a fresh, server-bound challenge, recover the signer, delegate submission to the x402 facilitator and verify the USDC transfer sender before consuming the transaction hash. The library and startup validators restrict the offer to native USDC on Base Sepolia. Existing hash clients must upgrade. No server wallet is required. All three buyer guides warn against sending funds first. On the same replica, overlapping retries share one facilitator submission even if the first caller disconnects. Later retries check the saved transaction. Errors distinguish facilitator verification, uncertain settlement and receipt lookup.

### How to validate

- Smoke a 402 on each paid route with Base Sepolia USDC and an RPC URL. Sign the offered authorization with an ephemeral buyer, present a copied payload on another challenge, then send the original and retry it.
- Expect the copy, forged source, missing or incorrect signature and wrong payment terms to fail before submission. Expect one payment receipt for the original and no second grant. Checkout rejects a second completion with 409. Expect startup failure for a mainnet or unknown network, including a TIP_NETWORK override.
- Smoke the package in generated apps with the template matrix. Expect the build and generated-app checks to pass.

- Smoke discovery by reading `/llms.txt`, `/auth.md` and `/.well-known/agent-skills/host-discovery/SKILL.md`. Expect the authorization credential and a warning against sending funds first on each.
- Cancel the caller during mock settlement and retry the credential. Expect one submission. Simulate facilitator failures and expect the stage or refusal reason before any receipt read.

### Gate record

- Network restriction commit 32f6db7e0 passed `./bin/dev build` with zero errors and warnings, the startup and rail suites in one `./bin/dev test` call, and `ganda repo audit --fix` with 46 checks passed.
- `./bin/dev build` passed with 0 warnings and 0 errors after correcting naming, nullable and formatting diagnostics.
- `./bin/dev test` passed all 28 groups in one invocation with the files below. The library and web-server integration files are project tests without standalone guards. The three route files are Jaribu runfiles. Fixture and global-using files compile with their owning suites.
- `source/container-apps/web/features/agentic-checkout/agentic-checkout-tests.cs` passed.
- `source/container-apps/web/features/metered-capability/invoke-metered-capability/invoke-metered-capability-tests.cs` passed.
- `source/container-apps/web/features/tip/submit-tip/submit-tip-mpp-tests.cs` passed.
- `tests/container-apps/web/web-server-integration-tests/features/payment/lightning-invoice-limiter-tests.cs` passed.
- `tests/container-apps/web/web-server-integration-tests/features/payment/mpp-challenge-secret-tests.cs` passed.
- `tests/container-apps/web/web-server-integration-tests/features/payment/payment-state-registration-tests.cs` passed.
- `tests/libraries/timewarp-402-tests/bazaar-discovery-tests.cs` passed.
- `tests/libraries/timewarp-402-tests/bolt11-invoice-tests.cs` passed.
- `tests/libraries/timewarp-402-tests/credit-ledger-tests.cs` passed.
- `tests/libraries/timewarp-402-tests/http-facilitator-client-tests.cs` passed.
- `tests/libraries/timewarp-402-tests/json-canonicalizer-tests.cs` passed.
- `tests/libraries/timewarp-402-tests/lightning-charge-tests.cs` passed.
- `tests/libraries/timewarp-402-tests/lightning-exact-scheme-tests.cs` passed.
- `tests/libraries/timewarp-402-tests/metered-capability-gate-tests.cs` passed.
- `tests/libraries/timewarp-402-tests/mpp-challenge-tests.cs` passed.
- `tests/libraries/timewarp-402-tests/mpp-rail-tests.cs` passed.
- `tests/libraries/timewarp-402-tests/nwc-client-tests.cs` passed.
- `tests/libraries/timewarp-402-tests/nwc-connection-tests.cs` passed.
- `tests/libraries/timewarp-402-tests/nwc-crypto-vector-tests.cs` passed.
- `tests/libraries/timewarp-402-tests/payment-challenge-builder-tests.cs` passed.
- `tests/libraries/timewarp-402-tests/payment-config-evaluator-tests.cs` passed.
- `tests/libraries/timewarp-402-tests/payment-gate-mpp-tests.cs` passed.
- `tests/libraries/timewarp-402-tests/payment-gate-tests.cs` passed.
- `tests/libraries/timewarp-402-tests/settlement-funding-service-tests.cs` passed.
- `tests/libraries/timewarp-402-tests/tip-payment-path-tests.cs` passed.

- Local interoperability probe passed using mppx 0.24.2 and viem with an ephemeral account. The SDK parsed the actual Payment challenge header and signed its authorization. The built library returned MppRailSettled with the fake facilitator and a matching fake Transfer log. No live payment was submitted.
- `./bin/dev check-version` passed.
- `./bin/dev lint-skills` passed.
- `./bin/dev template-smoke --matrix` passed seven variants. SmokeNoWeb reported an unused import (IDE0005). Moved the wallet imports into the existing web block.
- `./bin/dev template-smoke --variant SmokeNoWeb` passed after that fix, including the generated CLI build, 5 standalone tests and 14 aggregator tests.
- `ganda repo audit --fix` passed all 46 checks with 0 failures and 0 warnings.

### Limits

This change does not enable real networks. Only the verified Base Sepolia USDC domain is configured. The pending transaction cache supports receipt retries on the submitting replica until the challenge expires. A restart, replica change or lost facilitator response may require reconciliation before signing again. The permanent consume-once check still uses the shared transaction hash store.

### Round 1 fixes

- M1 updated the buyer instructions and checked all three served documents against the library credential name.
- M2 kept submission independent of request cancellation and saved the result before observing cancellation.
- M3 separated facilitator errors from receipt errors and returned the facilitator's refusal reasons.
- M4 corrected both Design regions and removed the unused network default selector.
- M5 moved the loop brace to its own line.

#### Fix pass gates

- `./bin/dev build` passed with 0 errors and 0 warnings.
- `./bin/dev test` ran the following three project test files together. None is a standalone runfile.
- `tests/container-apps/web/web-server-integration-tests/agent-readiness-tests.cs` passed.
- `tests/container-apps/web/web-server-integration-tests/features/payment/mpp-challenge-secret-tests.cs` passed.
- `tests/libraries/timewarp-402-tests/mpp-rail-tests.cs` passed with the updated `mock-facilitator.cs` test helper.
- `ganda repo audit --fix` passed all 46 checks with 0 failures and 0 warnings.

### Round 2 fixes

- M3 marks unreadable HTTP replies separately from explicit refusals. Smoke a 502 HTML page at verify and settle, then an empty 200 at settle. Expect `facilitator_verify_failed` at verify and `settlement_uncertain` at settle.
- M6 shares verification and settlement by replay key. Cancel the first caller while settlement is pending, start a retry and release the facilitator. Expect one verify, one settle and a receipt for the retry. Failed submissions leave the cache.
- M7 documents the JSON string requirement and Base Sepolia USDC signing domain on all three discovery surfaces. Expect an example payload in `/llms.txt`.

#### Round 2 gates

- `./bin/dev build` passed with 0 errors and 0 warnings after correcting the cache lookup and naming diagnostics.
- `./bin/dev test tests/libraries/timewarp-402-tests/{http-facilitator-client-tests,mpp-rail-tests}.cs tests/container-apps/web/web-server-integration-tests/agent-readiness-tests.cs` ran all three project files together. None is a standalone runfile.
- `tests/libraries/timewarp-402-tests/http-facilitator-client-tests.cs` passed with the injectable facilitator in `mpp-fixture.cs`.
- `tests/libraries/timewarp-402-tests/mpp-rail-tests.cs` passed with the pending settlement in `mock-facilitator.cs`.
- `tests/container-apps/web/web-server-integration-tests/agent-readiness-tests.cs` passed.
- M8 `./bin/dev template-smoke` passed the default variant, generated CLI build, standalone and aggregate tests.
- `ganda repo audit --fix` passed all 46 checks with 0 failures and 0 warnings.

### Review

- Round 1 (effort 3, roster `general`, commit `a699ff739`): not yet dispositioned. Open: 2 bugs (M1, M2), 2 suggestions (M3, M4), 1 nit (M5). Findings are in `review/round-1/`. The payer proof held up under review. The open bugs are buyer documentation that still says to send the transfer first, and a settlement lost when the client disconnects.
- Round 2 (effort 2, roster `general`, commit `a0973d53b`): not yet dispositioned. M1, M2, M4 and M5 are fixed. Open: M3 (suggestion, an HTTP error page from the facilitator gives the same reason for verify and settle), M6 (bug, a retry that arrives while the first submission is still running submits again and is refused), M7 (nit, buyer documents omit the field types and signing domain), M8 (nit, no template smoke recorded after the fix pass).
- Round 3 (effort 2, roster `general`, commit `7345bb0ea`): M3, M6, M7 and M8 are fixed and there are no new findings. Final counts: 3 bugs, 2 suggestions and 3 nits raised over three rounds, all fixed, 0 open, 0 wontfix. **Disposition: clean.** The framework is `review/review-framework.md` and the last merged findings are `review/round-3/merged.md`.

## Review

- Round 1: Blocked — open M1, M2, M3, M4, M5
- Round 2: Blocked — open M3, M6, M7, M8
- Round 3: Done
