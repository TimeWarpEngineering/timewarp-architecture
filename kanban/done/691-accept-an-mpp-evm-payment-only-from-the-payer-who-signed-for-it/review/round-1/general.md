# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: e66a7961e00a7ce9aa5a061ea95403b2c82137d8..a699ff7395b2c85f5516e604a9005603c065f97f
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: open

- Location: source/container-apps/web/projects/web-spa/wwwroot/llms.txt:99

Violation. The buyer documentation served by every host still describes the removed hash flow. llms.txt:99 says MPP evm takes the `hash` credential only and to "send the ERC-20 transfer yourself, then retry"; llms.txt line 97 also says evm is "Base or Base Sepolia USDC". auth.md:430 names the `hash` credential and says the evm client sends the transfer. host-discovery-skill-server.cs:157-158 generates the same instruction. Trigger (produced): any agent that reads these discovery files and pays by MPP evm. arch.timewarp.work and generated apps serve them. Impact: the buyer sends USDC, then gets invalid-payload `payload_not_supported` and has no way to claim the payment. That is the loss the task's requirement 3 says to warn about before payment. Only the maintainer walkthrough and the tw-deploy notes were updated, and buyers see neither. Fix: rewrite all three to describe the `authorization` credential: sign the EIP-3009 TransferWithAuthorization for this challenge (payload fields from, to, value, validAfter, validBefore, nonce, signature; validBefore equals the challenge expiry; nonce is the challenge hash), and the facilitator submits it. State that only Base Sepolia native USDC is offered. State that manual transfers, exchange withdrawals, relayed transfers and contract-wallet signatures cannot pay, and never to send funds first. Recurrence: build the credential name in the discovery skill from EvmChargeOptions.AuthorizationCredentialType, and add a discovery test that the served llms.txt, auth.md and skill name that credential and do not offer `hash` for evm.

### M2 — Severity: bug — Status: open

- Location: source/libraries/timewarp-402/mpp/evm/evm-charge-method.cs:163

Violation. SettleAsync is called with the caller's cancellationToken, which comes from the HTTP request. Trigger (produced): the buyer's client times out or disconnects while the facilitator is submitting and waiting for the transaction. The facilitator still completes the transfer, but the await throws before `Settlements[replayKey]` is written, so the transaction hash is lost. A retry with the same credential calls the facilitator again, the nonce is already used on chain, and the buyer is refused after paying. Impact: this breaks the Design rule that a retry can check the same transaction without submitting again. With the old hash credential the buyer could simply present the hash again, so this loss is new. The Limits section names restarts, replica changes and lost facilitator responses, but not a client disconnect, which the server can avoid. Fix: once verification passes, call SettleAsync with CancellationToken.None (the HttpClient timeout still bounds it) and record the hash before observing the caller's token again. Recurrence: a rail test whose facilitator cancels the caller's token during settle and then returns success; the retry must settle with SettleCalls equal to 1.

### M3 — Severity: suggestion — Status: open

- Location: source/libraries/timewarp-402/mpp/evm/evm-charge-method.cs:181

Opportunity. One try block covers both the facilitator calls and the RPC receipt read, so a facilitator outage or timeout is reported as `receipt_lookup_failed` or `receipt_lookup_timeout`. The facilitator's InvalidReason and ErrorReason are also dropped at lines 160 and 168, while the x402 path in PaymentGate returns them. Trigger (produced): x402.org is unreachable or returns an error, or the buyer has insufficient USDC. Impact: the operator is sent to check the RPC node when the facilitator failed. A buyer whose settlement is uncertain cannot tell that from a lagging RPC, although the walkthrough gives different advice for each case (retry, or check the chain before signing again). Fix: handle the facilitator calls separately from the receipt read, with distinct reasons for verify failure and uncertain settlement, and include the facilitator's own reason. Recurrence: rail tests for a facilitator that throws on verify, one that throws on settle, and one that returns an InvalidReason.

### M4 — Severity: suggestion — Status: open

- Location: source/container-apps/web/features/tip/submit-tip/submit-tip-handler-application.cs:24

Opportunity (documentation drift and dead code). The task asked for the Design regions to be updated, and two still state the old behavior. submit-tip-handler-application.cs:24 says "method evm, hash credential", and the walkthrough points maintainers to this region. evm-networks.cs:8 says any chain other than Base and Base Sepolia "needs an explicit token address", but every chain other than Base Sepolia is now refused whatever token is given. The BaseMainnetChainId arm of EvmNetworks.DefaultUsdc (evm-networks.cs:42-48) is also unreachable: its only caller, MppSettings.ToEvmChargeOptions, returns null for unsupported chains first. Impact: the next reader is told that hash credentials and other chains work. Fix: update both regions, then delete DefaultUsdc and use EvmNetworks.BaseSepoliaUsdc directly in MppSettings. Recurrence: with one configured token constant there is no per-chain default left to drift.

### M5 — Severity: nit — Status: open

- Location: tests/container-apps/web/web-server-integration-tests/features/payment/mpp-challenge-secret-tests.cs:128

Opportunity. The closing brace of the foreach loop sits on the same line as the last assertion (`ShouldContain("TipOptions:MppSettings:RpcUri");    }`). Trigger: reading the test. Impact: readability only. Fix: move the brace to its own line. Recurrence: running dotnet format on the file.

## Reviewer notes

I reviewed the full branch diff against the task, the goal restatement and the walk's stop rule, plus the code it reaches: the payment gate, metered gate, checkout service, facilitator client, service registration, the section validators and TIP_NETWORK overlay, the JSON-RPC receipt reader, and the public discovery documents.

Payer proof: correct. The rail authenticates the challenge by HMAC before the method runs. EvmAuthorization requires the recipient, amount and deadline to equal the challenge's, accepts either the draft's packed nonce or the mppx JSON nonce, recovers the signer over the Base Sepolia USDC domain, and rebuilds the facilitator body from checked fields. A forged source, a missing or wrong signature, or a copied payload fails before any facilitator call or spend. The receipt check then requires the Transfer log's sender to equal the signer. The random nonce in the challenge opaque value makes two challenges for the same resource in the same second distinct, which the authorization nonce depends on. I compared the client payload, challenge hash and typed-data message with the current mppx source on GitHub and they match.

Network rule: enforced in the library for offers, issuing, replay key and verification, and at startup through the options validators on post-override values. The startup test covers the tip section only; the metered and checkout sections use the same Resolves check.

Stop rule: respected. The facilitator submits the signed transfer and no server key was added. The restriction is its own first commit.

Tests: the new cases cover the checklist in the library and on the tip, metered and checkout routes. Changed assertions follow the deliberate credential change and do not weaken a check. The recorded gate results cover the change. I ran no gates and no targeted command against the product.

Problems: the buyer-facing discovery documents still instruct the refused and money-losing flow (M1), a client disconnect during settlement loses a paid transfer (M2), facilitator failures are mislabelled (M3), two Design regions and one default are stale (M4), and there is one formatting slip (M5).
