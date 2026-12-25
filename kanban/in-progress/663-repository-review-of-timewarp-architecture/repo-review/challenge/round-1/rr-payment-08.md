# RR-payment-08 by grok-4.7 (reviewer-grok)

I'll judge only RR-payment-08 against the review standard, the finding's evidence, and the cited code.

The finding claims an MPP Lightning tip is labeled as USDC. I'll read the gate, the tip mapper, and the tests that cover that path.

RR-payment-08 Uphold

The produced path is real, and the 200 body reports the USDC offer. `SettleMppAsync` (`source/libraries/timewarp-402/gate/payment-gate.cs:237-249`) copies `MppRailSettled.Reference` and `Payer` and sets `FacilitatorSettleResult.Network` from `paymentOptions.Network`. `MppRailSettled` (`mpp-rail-outcome.cs:9`) has method, reference, payer, and receipt only. Lightning verification (`lightning-charge-method.cs:196`) returns the payment hash and an empty receipt. The issued request is what carries `amount` `"100"`, `currency` `"sat"`, and `methodDetails.network` `"mainnet"` (`lightning-charge-options.cs:20-26`).

`MapSettled` (`submit-tip-handler-application.cs:158-165`) treats the payment as Lightning only when that network equals `TipOptions.LightningSettings.ToLightningExactOptions()?.Network`, the x402 CAIP-2 id `bip122:000000000019d6689c085ae165831e93` (`lightning-exact-options.cs:24`). Otherwise it returns `tipOptions.Price` and `tipOptions.Network`. The MPP test sets those to `"$0.10"` and `"eip155:84532"` and sets `MppSettings.LightningSettings.PriceSats` to 100 (`submit-tip-lightning-tests.cs:200-210`). Those are also the type defaults (`tip-options-application.cs:43-45`). Contract JSON is camelCase, so the body is `"amount": "$0.10", "network": "eip155:84532"`. The paid test checks `Tip` and the receipt's `method` `"lightning"` and never reads amount or network (`submit-tip-lightning-tests.cs:114-138`).

x402 Lightning is the contrast, not a counterexample. Its settle result uses the bip122 id (`lightning-exact-scheme.cs:273-277`), and `Paid_Invoice_Settles_Through_Lookup_Invoice_Then_Replay_Is_402` expects `"100 sats"` and `Bip122Mainnet`. MPP EVM is not a counterexample either: the same stamp is the chain that was paid. Checkout does not offer this method (`includeLightning: false`).

The receipt does not mislabel the rail. It records `method`, `reference`, `challengeId`, `status`, and `timestamp` (`mpp-rail.cs:207-213`) and omits amount and network. `PAYMENT-RESPONSE` is empty for MPP, so the wrong network is only in the body.

Carrying the verified amount, currency, and network on `MppRailSettled` and using those in `MapSettled` is the fix. Writing MPP's `"mainnet"` into `FacilitatorSettleResult.Network` alone still fails the bip122 comparison and still returns the USDC price. Asserting amount and network in `submit-tip-lightning-tests.cs` matches the gap.

Status: complete
