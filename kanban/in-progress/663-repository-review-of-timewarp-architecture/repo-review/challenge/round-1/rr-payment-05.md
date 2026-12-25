# RR-payment-05 by grok-4.7 (reviewer-grok)

I'll judge only RR-payment-05 against the review standard, the finding's evidence, and the cited code. Reading those sources first.

The finding claims a facilitator outage becomes a 500 after a long wait, and an unclear settle reply can cause a second payment. I'll check those paths in the cited client, gate, and host.

RR-payment-05 Revise

The transport failure is real. The written claim treats every failed settle reply as a second charge, and the stated fix leaves that HTTP path in place.

Trigger. The host builds the client with `new HttpFacilitatorClient(facilitatorBase)` and no `HttpClient` (`web-server-payment-services.cs:57`). The client then does `new HttpClient { BaseAddress = ... }` and never sets `Timeout` (`http-facilitator-client.cs:38-41`). On .NET 11 that property defaults to 100 seconds. `VerifyAsync` and `SettleAsync` send with no catch (`:84-86`, `:122-124`). `PaymentGate` awaits both with no catch (`payment-gate.cs:175-190`). The tip mapper, `MeteredCapabilityGate`, the metered handler, and checkout `PayAsync` do not catch either. This host has `UseDeveloperExceptionPage` only in Development and no `UseExceptionHandler` (`program.cs:304-308`). A connection failure throws `HttpRequestException` at once. A silent peer waits until that 100 second ceiling and then throws. A buyer who is still connected gets HTTP 500 and no `PAYMENT-REQUIRED` header. Verify runs first, so a failure there has not submitted a transfer.

That is not what an HTTP error status does. An empty verify body at status 502 becomes `facilitator_http_502` (`http-facilitator-client-tests.cs:33-42`). Settle uses the same shape: a readable body is returned as-is, and only a missing body becomes `facilitator_http_{status}` or `empty_settle_response` (`http-facilitator-client.cs:126-145`). `Success == false` is `PaymentRejected` (`payment-gate.cs:188-190`), which the three handlers render as 402, "Payment rejected: … Present a valid …" (`submit-tip-handler-application.cs:188`, `invoke-metered-capability-handler-application.cs:126-127`, `checkout-service-application.cs:303`).

Counterexamples. A deserialized `success: false` is the facilitator's own rejection (`facilitator-models.cs:36-42`). A new authorization after that is a new attempt, not a second charge of a transfer the facilitator says it did not submit. EVM and Lightning do catch the analogous failure and return 402 (`evm-charge-method.cs:134-148`, `lightning-exact-scheme.cs:235-243`). They do not protect this client. A buyer who disconnects cancels the request token. That is not the 500 the connected buyer receives.

The remedy catches only thrown sends. It does not reclassify a settle response that has no facilitator verdict, which is the reply the second paragraph says invites another signature. The EVM registration it cites (`web-server-payment-services.cs:59-64`) is a 10 second receipt lookup, not a settle budget.

Corrected claim: Violation. A facilitator transport failure becomes HTTP 500, and a settle response with no verdict is told to the buyer as a rejected payment.

Trigger (produced). The buyer sends a signature and the facilitator connection fails or stays silent until the default 100 second `HttpClient` timeout. Separately, settle returns no JSON verdict: the call throws, or the body is empty or not JSON (`facilitator_http_{status}` or `empty_settle_response`).

Impact. The connected buyer gets HTTP 500 and no payment header on `/api/tip`, the metered route, and checkout. A no-verdict settle becomes 402 "Payment rejected: … Present a valid …". A new signature is a second transfer if the first settle was submitted. A parsed `success: false` stays a real rejection and is not that case. A verify failure has not submitted a transfer.

Fix. Catch connection failures and timeouts in the client, and let the caller's own cancellation propagate. For verify, return a refusal such as `facilitator_unavailable` on the existing 402 path. For settle, add an outcome-unknown result for a throw, a non-JSON body, or an empty body, and tell the buyer to resubmit the same signature. Keep a parsed `success: false` as `PaymentRejected`. Create the client with `IHttpClientFactory` and an explicit timeout. The EVM factory is the pattern; its 10 seconds is a lookup budget.

Recurrence. One client test where send throws and one where it times out, plus a gate test that an unknown settle does not use the "present a valid payment" detail. The only mapped HTTP failure today is an empty verify 502.

Status: complete
