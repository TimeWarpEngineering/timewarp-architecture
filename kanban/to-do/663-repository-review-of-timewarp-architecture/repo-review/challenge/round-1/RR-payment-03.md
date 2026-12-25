# RR-payment-03 by grok-4.7 (reviewer-grok)

I'll judge only RR-payment-03 against the review standard, the finding's evidence, and the cited code. Reading those sources first.

The finding claims metered and checkout facilitator settings are ignored and mainnet keys are never sent. I'll read the host wiring and the option types it cites.

RR-payment-03 Uphold

The host builds one facilitator client, and metered and checkout base URLs do not choose it. `WebServerPaymentServices` registers a singleton `HttpFacilitatorClient` whose base is the tip URL, then the metered URL, then `https://x402.org/facilitator` (`web-server-payment-services.cs:47-57`). `TipOptions.FacilitatorBase` defaults to that public URL (`tip-options-application.cs:49`) and `appsettings.json` sets the same value, so the metered branch does not run. `CheckoutOptions.FacilitatorBase` (`checkout-options-application.cs:32`) is copied into `PaymentOptions` and checked only for non-empty (`payment-config-evaluator.cs:76-81`, `checkout-options-validator-application.cs:36`). `PaymentGate.EvaluateAsync` already holds that `PaymentOptions` and still calls `VerifyAsync` / `SettleAsync` with no URL (`payment-gate.cs:164-186`). `IFacilitatorClient` has nowhere to pass one.

Trigger, produced. Set `MeteredCapabilityOptions:FacilitatorBase` or `CheckoutOptions:FacilitatorBase` to a different host. Both surfaces are bound at startup (`web-server-settings.cs:37-46`). An x402 exact payment on either surface is posted to the tip's base. Set `TIP_NETWORK=eip155:8453` and both `CDP_API_KEY_ID` and `CDP_API_KEY_SECRET`, with `TIP_FACILITATOR_URL` unset. `TipEnvironment.ApplyFromEnvironment` (`tip-environment-application.cs:90-103`), run from `PostConfigure` (`web-server-settings.cs:63`), sets `HasFacilitatorAuth`, forces `RequiresFacilitatorAuth`, and points the tip base at `https://api.cdp.coinbase.com/platform/v2/x402`. The key strings are not stored. The client is constructed with no `createAuthHeaders`, and `ApplyAuthAsync` returns immediately when that factory is null (`http-facilitator-client.cs:176-183`). `PaymentConfigEvaluator` then sees both flags true and returns Ready (`payment-config-evaluator.cs:84-92`), so the gate answers 402. The signed retry is `POST …/x402/verify` and `…/settle` with no `Authorization` header. Coinbase's CDP x402 client marks verify and settle as authenticated, and CDP's server-to-server auth is a Bearer JWT from those two key values. The same singleton sends metered and checkout x402 calls to that CDP host too.

Impact. The configured metered or checkout facilitator host is not the host that verifies or settles. On that mainnet setup the buyer can sign and the facilitator call is unauthenticated, so CDP refuses it. `PaymentOptions` states the rule those flags are supposed to enforce: missing facilitator authentication is misconfiguration, HTTP 503, never 402 (`payment-options.cs:12-17`). `HasFacilitatorAuth` is only "both variables were non-empty," so Ready is reachable with no header factory. The same absence of keys on `eip155:8453` does return 503, because `RequiresFacilitatorAuth` is set and `HasFacilitatorAuth` stays false.

Counterexamples that do not close it. MPP and the x402 Lightning accept never call this client (`payment-gate.cs:115-161`). An empty facilitator string still fails validation or evaluation. The tip's own base URL is the one the client uses. Those leave the two triggers above intact.

Remedy. The gate already has each surface's `FacilitatorBase`, so verify and settle have to use that URL instead of the singleton chosen at startup. Until a host passes `createAuthHeaders`, a network that requires CDP authentication has to stay misconfigured. Readiness has to be the factory actually passed into `HttpFacilitatorClient`, not a boolean set from the presence of the two variables. The factory belongs on the client: `PaymentOptions` says the keys are not stored on the options object.

ORACLE_RESULT: Done

Status: complete
