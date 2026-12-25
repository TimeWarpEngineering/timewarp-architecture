# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: e66a7961e00a7ce9aa5a061ea95403b2c82137d8..a699ff7395b2c85f5516e604a9005603c065f97f
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 2 | 0 | 0 |
| suggestion | 2 | 0 | 0 |
| nit | 1 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: open

- Axis: general
- Location: source/container-apps/web/projects/web-spa/wwwroot/llms.txt:99

Violation. The buyer documentation served by every host still describes the removed hash flow. llms.txt:99 says MPP evm takes the `hash` credential only and to "send the ERC-20 transfer yourself, then retry"; llms.txt line 97 also says evm is "Base or Base Sepolia USDC". auth.md:430 names the `hash` credential and says the evm client sends the transfer. host-discovery-skill-server.cs:157-158 generates the same instruction. Trigger (produced): any agent that reads these discovery files and pays by MPP evm. arch.timewarp.work and generated apps serve them. Impact: the buyer sends USDC, then gets invalid-payload `payload_not_supported` and has no way to claim the payment. That is the loss the task's requirement 3 says to warn about before payment. Only the maintainer walkthrough and the tw-deploy notes were updated, and buyers see neither. Fix: rewrite all three to describe the `authorization` credential: sign the EIP-3009 TransferWithAuthorization for this challenge (payload fields from, to, value, validAfter, validBefore, nonce, signature; validBefore equals the challenge expiry; nonce is the challenge hash), and the facilitator submits it. State that only Base Sepolia native USDC is offered. State that manual transfers, exchange withdrawals, relayed transfers and contract-wallet signatures cannot pay, and never to send funds first. Recurrence: build the credential name in the discovery skill from EvmChargeOptions.AuthorizationCredentialType, and add a discovery test that the served llms.txt, auth.md and skill name that credential and do not offer `hash` for evm.

### M2 — Severity: bug — Status: open

- Axis: general
- Location: source/libraries/timewarp-402/mpp/evm/evm-charge-method.cs:163

Violation. SettleAsync is called with the caller's cancellationToken, which comes from the HTTP request. Trigger (produced): the buyer's client times out or disconnects while the facilitator is submitting and waiting for the transaction. The facilitator still completes the transfer, but the await throws before `Settlements[replayKey]` is written, so the transaction hash is lost. A retry with the same credential calls the facilitator again, the nonce is already used on chain, and the buyer is refused after paying. Impact: this breaks the Design rule that a retry can check the same transaction without submitting again. With the old hash credential the buyer could simply present the hash again, so this loss is new. The Limits section names restarts, replica changes and lost facilitator responses, but not a client disconnect, which the server can avoid. Fix: once verification passes, call SettleAsync with CancellationToken.None (the HttpClient timeout still bounds it) and record the hash before observing the caller's token again. Recurrence: a rail test whose facilitator cancels the caller's token during settle and then returns success; the retry must settle with SettleCalls equal to 1.

### M3 — Severity: suggestion — Status: open

- Axis: general
- Location: source/libraries/timewarp-402/mpp/evm/evm-charge-method.cs:181

Opportunity. One try block covers both the facilitator calls and the RPC receipt read, so a facilitator outage or timeout is reported as `receipt_lookup_failed` or `receipt_lookup_timeout`. The facilitator's InvalidReason and ErrorReason are also dropped at lines 160 and 168, while the x402 path in PaymentGate returns them. Trigger (produced): x402.org is unreachable or returns an error, or the buyer has insufficient USDC. Impact: the operator is sent to check the RPC node when the facilitator failed. A buyer whose settlement is uncertain cannot tell that from a lagging RPC, although the walkthrough gives different advice for each case (retry, or check the chain before signing again). Fix: handle the facilitator calls separately from the receipt read, with distinct reasons for verify failure and uncertain settlement, and include the facilitator's own reason. Recurrence: rail tests for a facilitator that throws on verify, one that throws on settle, and one that returns an InvalidReason.

### M4 — Severity: suggestion — Status: open

- Axis: general
- Location: source/container-apps/web/features/tip/submit-tip/submit-tip-handler-application.cs:24

Opportunity (documentation drift and dead code). The task asked for the Design regions to be updated, and two still state the old behavior. submit-tip-handler-application.cs:24 says "method evm, hash credential", and the walkthrough points maintainers to this region. evm-networks.cs:8 says any chain other than Base and Base Sepolia "needs an explicit token address", but every chain other than Base Sepolia is now refused whatever token is given. The BaseMainnetChainId arm of EvmNetworks.DefaultUsdc (evm-networks.cs:42-48) is also unreachable: its only caller, MppSettings.ToEvmChargeOptions, returns null for unsupported chains first. Impact: the next reader is told that hash credentials and other chains work. Fix: update both regions, then delete DefaultUsdc and use EvmNetworks.BaseSepoliaUsdc directly in MppSettings. Recurrence: with one configured token constant there is no per-chain default left to drift.

### M5 — Severity: nit — Status: open

- Axis: general
- Location: tests/container-apps/web/web-server-integration-tests/features/payment/mpp-challenge-secret-tests.cs:128

Opportunity. The closing brace of the foreach loop sits on the same line as the last assertion (`ShouldContain("TipOptions:MppSettings:RpcUri");    }`). Trigger: reading the test. Impact: readability only. Fix: move the brace to its own line. Recurrence: running dotnet format on the file.

## Reviewer summary

Round 1 review of task 691 at a699ff739. The core change is sound. The library accepts only an EIP-3009 authorization that recovers to the paying address. The signed nonce binds it to the server's HMAC challenge. The payment terms are rebuilt from checked fields before the facilitator sees them. The transfer log's sender must equal the signer, and the transaction hash is spent only after every check passes. The nonce, typed-data domain and deadline match the current mppx client source, which I read on GitHub. The facilitator submits and pays gas, so the stop rule about a funded server wallet is respected. The network restriction landed first as its own commit.

Five findings are open:
- M1 (bug): the public buyer documentation (llms.txt, auth.md and the generated host discovery skill) still tells buyers to send the ERC-20 transfer themselves and present its hash. The server now refuses that, so a buyer who follows it loses the money. The task required telling buyers before they pay.
- M2 (bug): the caller's cancellation token is passed to the facilitator settle call. A client that disconnects mid-settlement can be charged, and its retry is then refused.
- M3 (suggestion): facilitator failures are reported as receipt lookup failures, and the facilitator's reason is dropped.
- M4 (suggestion): two Design regions are stale and one mainnet default is unreachable.
- M5 (nit): a formatting slip in a test.

I ran no build, test or audit gates. I relied on the recorded results in work.md, which cover the change: build, 28 test groups, template matrix, skill lint and the 46-check audit. No live payment has been made; the implementer's interoperability probe used a fake facilitator. The goal restatement matches the task, so there is no misread to record. I added a short interim review note under Results in work.md; the final disposition is still to be written.

## Reviewer detail

fix pass needed for open findings M1, M2, M3, M4, M5
