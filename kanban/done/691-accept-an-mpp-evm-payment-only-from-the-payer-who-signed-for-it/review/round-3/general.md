# Review round 3 — general

Written by the host from review/round-3/verdict.json.

- Scope reviewed: a0973d53bf1494913d8df2f8c840d45997df2c67..7345bb0ea4ea40634a3672c95f3449a7d917e720
- Round: 3
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/container-apps/web/projects/web-spa/wwwroot/llms.txt:99

Violation, fixed in 9bb4d067a. The buyer documents described the removed hash flow. llms.txt, auth.md and the host-discovery skill now describe the `authorization` credential and say never to send funds first. The round 3 changes keep that text, and agent-readiness-tests.cs checks all three served documents.

### M2 — Severity: bug — Status: fixed

- Location: source/libraries/timewarp-402/mpp/evm/evm-charge-method.cs:228

Violation, fixed in 9bb4d067a. A client disconnect cancelled the facilitator settle call and lost the transaction hash. The fix still holds after the round 3 rewrite: SubmitAsync passes CancellationToken.None to both verify and settle, and the caller's token only stops that caller's wait.

### M3 — Severity: suggestion — Status: fixed

- Location: source/libraries/timewarp-402/mpp/evm/evm-charge-method.cs:235

Opportunity, fixed in 80addc235. An HTTP error page from the facilitator gave the same reason at verify and settle. HttpFacilitatorClient now sets a typed internal UnreadableResponse flag when the body is empty or is not a readable result. EvmChargeMethod maps it to `facilitator_verify_failed` at verify and `settlement_uncertain` at settle. Refusals the facilitator states itself are still returned unchanged, and the reason text used by the x402 path has not changed. Mpp_distinguishes_unreadable_verify_and_settle_replies covers a 502 HTML page at each stage and an empty 200 at settle, using the real HTTP client.

### M4 — Severity: suggestion — Status: fixed

- Location: source/libraries/timewarp-402/mpp/evm/evm-networks.cs:7

Opportunity, fixed in 9bb4d067a. The stale Design regions state the current rule, and the unused DefaultUsdc selector is deleted.

### M5 — Severity: nit — Status: fixed

- Location: tests/container-apps/web/web-server-integration-tests/features/payment/mpp-challenge-secret-tests.cs:129

Opportunity, fixed in 9bb4d067a. The closing brace of the foreach loop is on its own line.

### M6 — Severity: bug — Status: fixed

- Location: source/libraries/timewarp-402/mpp/evm/evm-charge-method.cs:158

Violation, fixed in 80addc235. Two overlapping requests with the same credential both submitted it. Settlements now holds one Lazy<Task> per payer and nonce, covering verify and settle, and later requests await that task with their own token through WaitAsync. A failed submission removes its entry, a successful one stays until expiry, and the expiry sweep skips submissions that are still running. If two requests share one result, the atomic consume of the transaction hash still allows only one grant. EvmChargeMethod and the facilitator client are singletons, so the shared task outlives the request that started it. Overlapping_retry_waits_for_the_original_submission holds settle open, cancels the first caller, and expects the retry to settle with one verify call and one settle call.

### M7 — Severity: nit — Status: fixed

- Location: source/container-apps/web/projects/web-spa/wwwroot/llms.txt:99

Opportunity, fixed in 80addc235. The buyer documents left out the field types and the signing domain. llms.txt, auth.md and the host-discovery skill now say every payload value must be a JSON string and give the EIP-712 domain. The name, version, chain and contract match the constants EvmAuthorization uses. llms.txt has an example payload, and agent-readiness-tests.cs checks the string rule, the domain and the contract address in all three documents.

### M8 — Severity: nit — Status: fixed

- Location: kanban/in-progress/691-accept-an-mpp-evm-payment-only-from-the-payer-who-signed-for-it/work.md:151

Opportunity, fixed. No template smoke was recorded after the round 1 fix pass. `Round 2 gates` now records a passing `./bin/dev template-smoke` for the default variant, including the generated CLI build and the standalone and aggregate tests.

## Reviewer notes

Reviewed the fix delta in commit 80addc235 against the four findings left open in round 2, the task and the goal restatement. The only later commit, 7345bb0ea, changes `work.md` alone.

In EvmChargeMethod I traced the shared submission through concurrent callers, caller cancellation, synchronous failure, an unexpected exception, expiry cleanup and the replay key lookup. Each authorization has one submission in flight, failures leave the cache, and the permanent consume-once check still allows a single grant. The payer signature is still checked before any submission.

In HttpFacilitatorClient I checked that the new flag is set on every path without a readable result, that it is internal and so is not part of the JSON, and that the x402 path keeps its existing reasons. I compared the buyer documents with the constants and string rule in EvmAuthorization, and they agree.

The new tests cover both code fixes, and the recorded gates cover the change with a build, three test files, a template smoke and an audit. I ran no gates and no targeted command. Conclusion: M3, M6, M7 and M8 are fixed, M1, M2, M4 and M5 stay fixed, and there are no new findings. Disposition: clean.
