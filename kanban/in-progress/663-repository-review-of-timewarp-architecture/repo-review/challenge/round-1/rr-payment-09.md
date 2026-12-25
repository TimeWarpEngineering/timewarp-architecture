# RR-payment-09 by grok-4.7 (reviewer-grok)

I'll judge only RR-payment-09 against the review standard, the finding's evidence, and the cited code. Reading those sources first.

The finding says a Lightning payment near the deadline is kept and then refused. I'll read the cited scheme, charge method, rail, and the test that names that case.

RR-payment-09 Revise

The loss is real on both rails, and the reference store does not record it. The x402 remedy, as written, drops the replay bound that the in-memory store still needs.

x402. `SettleAsync` compares the invoice expiry to the current time and returns `expired` before `TryConsumeAsync` (`source/libraries/timewarp-402/lightning/lightning-exact-scheme.cs:257-270`). `Expired_invoice_is_refused_even_when_paid` pays at the fixture clock, moves a 10-minute invoice to +11 minutes, and expects `expired` (`tests/libraries/timewarp-402-tests/lightning-exact-scheme-tests.cs:112`, `:289-300`). `FakeExactWallet.Pay` stores `SettledAt` at pay time (`:68`, `:57-64`). The scheme never reads that field. `NwcInvoiceLookup.Settled` is also true when only `State` is `settled` (`nwc-invoice-lookup.cs:22-23`). `INwcClient` has no pay method (`nwc/i-nwc-client.cs:2`), so the sats stay in the wallet. A later presentation hits the same check. A presentation that already consumed the key is `payment_reference_already_used` first (`lightning-exact-scheme.cs:220-222`).

`lightning-exact-options.cs:13-15` states the rule: a retry after the invoice has expired is refused, and that refusal also bounds replay after the in-memory store restarts. `IPaymentReferenceStore` says that store reopens old payments after a restart unless the method has its own time check (`mpp/i-payment-reference-store.cs:12-14`). The in-memory store is what `web-server-payment-services.cs:75` registers. Postgres replaces it only when that flag is on (`postgres-db-module-server.cs:143-144`). The flag defaults on (`.template.config/template.json:222-226`) and can be off. Checking `SettledAt` instead of the current time on every host leaves a settled invoice acceptable forever. After an in-memory restart the empty store grants it again. A durable row does not cover this case either: the refused attempt never inserts one.

MPP. `InvoiceMargin` is 60 seconds (`lightning-charge-method.cs:34`). `IssueRequestAsync` asks for the challenge lifetime plus that margin (`:90`). It keeps an invoice whose expiry is at or after the challenge (`:115`). It does not require the full 60 seconds. `Challenge_carries_a_fresh_bolt11_beside_evm` only checks expiry at or after the challenge (`lightning-charge-tests.cs:105`). `MppRail.VerifyAsync` returns `payment-expired` when `now > challenge.Expires`, before the preimage is checked and before consume (`mpp-rail.cs:164-166`, `:186-202`). `Expired_challenge_is_payment_expired` submits a valid preimage at +6 minutes on a 5-minute challenge and expects `payment-expired` (`lightning-charge-tests.cs:219-229`). A buyer who pays the invoice in that extra life, which the server asked the wallet to leave open, cannot get the call. Accepting a valid preimage until the invoice's own expiry would grant that call and would also grant it after the `Expires` value the challenge publishes.

Corrected claim. Opportunity. A Lightning payment that has already settled is refused when it is shown after the server's deadline. The receive-only wallet keeps the sats, the refusal does not spend the reference, and there is no refund.

x402 keeps `expiresAt < now` on the in-memory store. Where `EfPaymentReferenceStore` is registered, accept a lookup whose `SettledAt` is present and not after the invoice expiry. A settled lookup with no `SettledAt` stays `expired`. A key that was already inserted stays `payment_reference_already_used`.

MPP stops requesting a full extra minute. It keeps only the slack that stops `ExpiresAt < expiresAt` from dropping the method, and it still refuses a preimage shown after the challenge `Expires`.

Recurrence: on the durable store, a presentation after expiry of an invoice settled before expiry settles; on the in-memory store that same presentation is `expired`; an MPP preimage shown after the challenge `Expires` is `payment-expired` even when the invoice expires later.

Status: complete
