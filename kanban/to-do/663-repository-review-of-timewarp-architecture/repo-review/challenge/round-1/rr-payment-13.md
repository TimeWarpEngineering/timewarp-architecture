# RR-payment-13 by grok-4.7 (reviewer-grok)

I'll judge only RR-payment-13 against the review standard, the finding's evidence, and the cited code.

The finding names three dead spots. I'll check the tier enum and every caller of those members in the master tree.

RR-payment-13 Uphold

Trigger. A settle calls `SettlementFundingService.ApplyAsync`, which always credits, then `TryPromoteToFundedAsync`. The product host builds `PaymentGate` with the facilitator, `MppRail`, and `LightningExactScheme` (`web-server-payment-services.cs:95-98`). Tip, checkout, and the meter call `EvaluateAsync` with `PaymentCredentials` (`submit-tip-handler-application.cs:117-118`, `checkout-service-application.cs:198-201`, `metered-capability-gate.cs:90-92`). Nothing in `source/` calls `GetSupportedAsync`.

The ordinal guard is dead for every tier the writers store. `TrustTier` is `None=0`, `Provisional=1`, `Keyed=2`, `Funded=3`, `Established=4` (`trust-tier.cs:26-36`). Lines 91-94 already return for `Funded` and `Established`. `Create` starts at `Provisional`; `Promote`, `RecordCredentialAttached`, and `ApplyTrustAtLeast` store only defined members (`principal.cs:61-76`, `:99-117`, `:120-125`, `:158-168`). After line 94, every such value is below `Funded`, so lines 101-104 do not run. That compare is the shape `trust-tier.cs:7-10` forbids.

Lines 120-128 read the principal and return false on both sides of the `if`. `PromotedToFunded` is false either way. The retry is the empty `catch` when `attempt == 0` (`:115-117`), which loops and reads again at line 82. The loop’s final `return false` (`:132`) is also unreachable: attempt 1 returns or throws on every path. No test in `settlement-funding-service-tests.cs` hits either site.

`GetSupportedAsync` (`i-facilitator-client.cs:15`) is implemented (`http-facilitator-client.cs:55-69`) and called from `http-facilitator-client-tests.cs:84`. The other five mentions are the interface and test fakes. Open task 646’s scope item 3 is a cached `/supported` probe and names this method (`kanban/to-do/646-add-cardano-ada-support-to-time-warp-402/task.md:103`, `:136-138`). Leaving it for that task is the right call.

The one-argument and two-argument `PaymentGate` constructors (`payment-gate.cs:58-66`) and `EvaluateAsync(PaymentOptions, string?)` (`:75-79`) appear only in `tests/libraries/timewarp-402-tests/`. The lightning fixture uses the three-argument constructor (`lightning-exact-scheme-tests.cs:88-91`).

Impact. The dead promote guards cannot change a produced settle: credit still applies, and `PromotedToFunded` is already false for `Funded`, `Established`, quarantine, and a missing principal. The extra read can still throw after credit, which fights Design point 6 (“do not fail the payment”). The short gate forms add public overloads whose only in-repo callers are tests. Each fake must implement `GetSupportedAsync` until task 646 calls it.

Counterexamples. An undefined tier at or above 3 would pass line 94 and hit line 101, and `Promote(Funded)` would then throw because the target is not strictly higher (`principal.cs:111-115`). No writer stores that value, and the entity configuration persists the enum with no out-of-range converter (`principal-entity-type-configuration-infrastructure.cs:39`). A constructed corrupt row is not a produced caller. `MeteredCapabilityGate` has its own string overload (`metered-capability-gate.cs:47-52`); the product meter passes `PaymentCredentials` and does not use `PaymentGate`’s string form.

Remedy. Delete lines 101-104. In the second `ConcurrencyConflictException` catch, delete the re-read and return false. Delete the unreachable return after the loop. Delete the two short constructors and the string `EvaluateAsync`; point those tests at the three-argument constructor and `PaymentCredentials`. Leave `GetSupportedAsync` for task 646.

Status: complete
