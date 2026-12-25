# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: a699ff7395b2c85f5516e604a9005603c065f97f..a0973d53bf1494913d8df2f8c840d45997df2c67
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 1 | 2 | 0 |
| suggestion | 1 | 1 | 0 |
| nit | 2 | 1 | 0 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/wwwroot/llms.txt:99

Violation, fixed in 9bb4d067a. The buyer documents described the removed hash flow. llms.txt, auth.md and the generated host-discovery skill now describe the `authorization` credential, limit the offer to native USDC on Base Sepolia, say never to send funds first, and list the transfers that cannot pay. The documented nonce (Keccak-256 of challenge ID followed by realm) matches an encoding EvmAuthorization accepts. The skill takes the credential name from EvmChargeOptions, and agent-readiness-tests.cs checks all three served documents.

### M2 — Severity: bug — Status: fixed

- Axis: general
- Location: source/libraries/timewarp-402/mpp/evm/evm-charge-method.cs:172

Violation, fixed in 9bb4d067a. A client disconnect cancelled the facilitator settle call and lost the transaction hash. SettleAsync now gets CancellationToken.None, and the hash is stored before the caller's token is observed. Disconnect_during_submission_preserves_the_transaction_for_retry covers a retry made after the first call has ended. A retry that overlaps the first call is a separate finding, M6.

### M3 — Severity: suggestion — Status: open

- Axis: general
- Location: source/libraries/timewarp-402/mpp/evm/evm-charge-method.cs:183

Opportunity, partly fixed. Thrown facilitator errors now give `facilitator_verify_failed` or `settlement_uncertain`, and the facilitator's own reasons are returned. What remains is the case where the facilitator answers with an HTTP error. HttpFacilitatorClient does not throw for that: for an empty or non-JSON body it returns InvalidReason or ErrorReason `facilitator_http_<status>` from both calls. Trigger (produced): x402.org or its proxy answers /settle with a 502 or 504 page after accepting the submission. Impact: the reason is the same text as a verify failure, where nothing was submitted, and it does not say that the settlement is uncertain. A 200 with an empty body gives `empty_settle_response`, which has the same problem. The walkthrough tells the buyer to check the chain before signing again only when settlement is uncertain, so this buyer can sign a new challenge and pay twice. Fix: treat a settle reply without a readable facilitator result as `settlement_uncertain`, for example by having HttpFacilitatorClient mark it with a typed value instead of matching on the reason text. Keep real facilitator refusals as they are, and make the verify-stage HTTP failure name its stage. Recurrence: a rail test using HttpFacilitatorClient with a stub handler that returns a 502 HTML page, once on verify and once on settle, expecting different reasons.

### M4 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/libraries/timewarp-402/mpp/evm/evm-networks.cs:7

Opportunity, fixed in 9bb4d067a. The Design regions in submit-tip-handler-application.cs and evm-networks.cs now state the current rule. DefaultUsdc is deleted, MppSettings uses EvmNetworks.BaseSepoliaUsdc directly, and no caller of DefaultUsdc is left.

### M5 — Severity: nit — Status: fixed

- Axis: general
- Location: tests/container-apps/web/web-server-integration-tests/features/payment/mpp-challenge-secret-tests.cs:129

Opportunity, fixed in 9bb4d067a. The closing brace of the foreach loop is on its own line.

### M6 — Severity: bug — Status: open

- Axis: general
- Location: source/libraries/timewarp-402/mpp/evm/evm-charge-method.cs:151

Violation. Two overlapping requests with the same credential both submit it. `Settlements` is written only after SettleAsync returns (line 188), and nothing records a submission that is still running. Trigger (produced): the buyer's connection drops while the facilitator is waiting for the transaction, and the client retries at once with the same credential. After the M2 fix the first submission keeps running, so the retry finds no entry at line 151 and calls verify and settle again. Impact: the facilitator is asked to spend an authorization that is already in use. The retry can then be refused with a facilitator reason such as a used nonce, although the first payment succeeds. This breaks the Design rule that a retry checks the same transaction without asking the facilitator to spend an already-used authorization. The refusal comes with a fresh challenge, so a client may sign again and pay twice. Found by reading the code; not reproduced with a test. Fix: keep one in-flight submission per replay key, for example a ConcurrentDictionary of Lazy<Task<...>> that covers verify and settle. Later requests await the same task with their own cancellation token (WaitAsync). Remove the entry when the submission fails so a later retry can try again, and keep the successful entry until expiry as now. Verify must then not depend on the first caller's token either. Recurrence: a rail test whose facilitator holds settle on a TaskCompletionSource. Cancel the first caller, start the retry, release settle, and expect the retry to settle with SettleCalls equal to 1.

### M7 — Severity: nit — Status: open

- Axis: general
- Location: source/container-apps/web/projects/web-spa/wwwroot/llms.txt:99

Opportunity. The three buyer documents list the payload fields but not their JSON types or the signing domain. EvmAuthorization.Field accepts only JSON strings, so `validBefore` sent as a number is refused with `invalid_payer_authorization`. The domain (name `USDC`, version `2`, chain 84532, the Base Sepolia USDC contract) is in neither the documents nor the challenge. The old text had a literal payload example, and the new text has none. Trigger (produced): an agent that builds the credential from llms.txt, auth.md or the discovery skill instead of using mppx. Impact: it is refused with a reason that does not explain why. No money is lost, because the refusal comes before submission. Fix: in all three documents say that every payload value is a JSON string and give the EIP-712 domain, with one short payload example in llms.txt. Recurrence: extend the existing agent-readiness check to look for the domain version and the string rule.

### M8 — Severity: nit — Status: open

- Axis: general
- Location: kanban/in-progress/691-accept-an-mpp-evm-payment-only-from-the-payer-who-signed-for-it/work.md:127

Opportunity. The fix pass changed template content (host-discovery-skill-server.cs, mpp-settings-application.cs, llms.txt, auth.md) and the TimeWarp.402 library. `Fix pass gates` records build, three test files and audit, but no template smoke. AGENTS.md asks for `dev template-smoke` when template output changes, and the recorded matrix run is older than these edits. Trigger (produced): this commit. Impact: the record does not show that generated apps still build, and the earlier matrix run did catch an unused import in this task. Fix: run `./bin/dev template-smoke` after the next fix pass and record the result. Recurrence: CI's template-smoke job covers the default variant on the pull request.

## Reviewer summary

Round 2 review of task 691 at a0973d53b, covering the fix pass in commit 9bb4d067a.

Four of the five round 1 findings are fixed. The three buyer documents now describe the signed authorization and warn against sending funds first (M1). A client disconnect no longer cancels the submission, and the transaction hash is saved for a retry (M2). The stale Design regions and the unused mainnet default are gone (M4). The test brace is fixed (M5).

Four findings are open:
- M6 (bug, new): the transaction hash is saved only after the facilitator answers. A buyer who disconnects and retries straight away, while the first submission is still running, triggers a second submission. That one can be refused although the first payment goes through. The new test only retries after the first call has finished.
- M3 (suggestion, partly fixed): thrown network errors are now reported by stage. An HTTP error with an empty or non-JSON body from the facilitator still gives the same reason for verify and settle, so an uncertain payment is not marked as uncertain.
- M7 (nit, new): the buyer documents leave out that every payload field must be a JSON string, and do not give the signing domain.
- M8 (nit, new): template content changed in the fix pass, but no template smoke run is recorded after it.

I found M3 and M6 by reading the code and did not reproduce them with a test. I ran no build, test or audit gates. The recorded fix-pass gates are a clean build, three test files and the 46-check audit. No live payment has been made. The goal restatement matches the task, so there is no misread to record. I added a round 2 note to work.md; the final disposition is still to be written.

## Reviewer detail

fix pass needed for open findings M3, M6, M7, M8
