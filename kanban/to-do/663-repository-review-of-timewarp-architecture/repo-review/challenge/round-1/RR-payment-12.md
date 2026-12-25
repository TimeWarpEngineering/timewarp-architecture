# RR-payment-12 by grok-4.7 (reviewer-grok)

I'll judge only RR-payment-12 against the review standard, the finding's evidence, and the cited code.

The finding claims three copies of payment-result mapping and rail settings. I'll read those sites and compare them.

RR-payment-12 Revise

The unpaid metered records do copy the gate outcomes, and three hosts do repeat the header and status writes. The rail-settings half, the task 646 impact, and the single section type do not hold.

`MeteredCapabilityUnavailable`, `MeteredCapabilityChallenge`, and `MeteredCapabilityRejected` (`metered-capability-outcome.cs:22-49`) repeat `PaymentUnavailable`, `PaymentChallenge`, and `PaymentRejected` (`payment-gate-outcome.cs:24-51`), including `ToErrorPayload`. `MeteredCapabilityGate` copies each member across (`metered-capability-gate.cs:97-114`). `MeteredCapabilityGranted` (`metered-capability-outcome.cs:51-61`) is the debit result. `PaymentSettled` is turned into that granted value (`:115-119`, `:143-149`) and is not a metered outcome. Returning `Granted` or one of those three unpaid gate outcomes removes the second field list and still keeps `PaymentSettled` unrepresentable.

The three hosts write the same four header operations and the same 402 and 503 statuses: `TipPaymentMapper` (`submit-tip-handler-application.cs:121-219`), `InvokeMeteredCapability.Handler` (`invoke-metered-capability-handler-application.cs:71-151`), and `CheckoutService.PayAsync` (`checkout-service-application.cs:204-329`). A new response header has to be added in each of those writers, and a new member on the challenge or rejection is dropped on the metered path unless both the mirror and the copy change. There is no failing input today. That maintenance step is the produced trigger.

The bodies are already different on purpose. The tip rewrites a disabled surface to `tips_disabled` and sets `tip` (`submit-tip-handler-application.cs:200-218`). Checkout rewrites it to `checkout_payment_disabled`, sets `checkout` and `error`, and its 402 detail stays an x402 sentence when MPP headers are present (`checkout-service-application.cs:295-329`, Design at `:8-12`). The meter passes through `payment_disabled` and sets neither flag (`invoke-metered-capability-handler-application.cs:138-150`). Success is a different rule at each site: the tip thank-you depends on the settled network (`submit-tip-handler-application.cs:158-165`), the meter returns a balance (`:104-107`), and checkout credits the ledger and finishes the session (`checkout-service-application.cs:234-254`).

A new rail is not added in every copy. x402 Lightning is appended in `PaymentGate.WithLightningAcceptAsync` (`payment-gate.cs:207-223`) only when `PaymentOptions.LightningExactOptions` is set, and only `TipOptions.ToPaymentOptions` sets it (`tip-options-application.cs:105`). The meter does not (`metered-capability-options-application.cs:48-63`). Checkout passes `includeLightning: false` (`checkout-options-application.cs:60`) and its validator refuses a Lightning block (`checkout-options-validator-application.cs:25-27`). Open task 646 adds Cardano through `PaymentChallengeBuilder.WithAccept` and the tip jar (`kanban/to-do/646-add-cardano-ada-support-to-time-warp-402/task.md`, scope item 6). `MppSettings.ToMppOptions` is already one conversion (`mpp-settings-application.cs:41-67`). The three `ToPaymentOptions` methods repeat the payee, network, facilitator, asset, and auth assignments, and they also differ by recorded choices: Bazaar and resource origin on the tip, `Payment-Authorization` on the meter and checkout, and a per-session price and resource on checkout (`checkout-options-application.cs:9-11`). `AddFluentValidatedOptions` binds each section by type name, so the three section types stay.

Corrected claim. Opportunity. The unpaid metered outcomes repeat the payment-gate records, and the tip, the meter, and checkout each write the payment headers and the 402 and 503 statuses. Delete `MeteredCapabilityUnavailable`, `MeteredCapabilityChallenge`, and `MeteredCapabilityRejected`, and return the matching `PaymentGateOutcome` beside `MeteredCapabilityGranted`. One helper writes `PAYMENT-REQUIRED`, `WWW-Authenticate`, `PAYMENT-RESPONSE`, and `Payment-Receipt` and fills status 402 or 503, taking the surface title, detail, extension flag, and disabled error code. Leave `TipOptions`, `MeteredCapabilityOptions`, and `CheckoutOptions` as separate sections.

ORACLE_RESULT: Done

Status: complete
