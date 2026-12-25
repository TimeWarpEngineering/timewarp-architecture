# RR-payment-11 by grok-4.7 (reviewer-grok)

I'll judge only RR-payment-11 against the review standard, the finding's evidence, and the cited code. Reading those sources first.

The finding claims an unbound public transaction hash. I'll read the charge method, the credential, and the intent sources that should decide who may present it.

RR-payment-11 Uphold

The hash credential is a bearer proof. `EvmChargeMethod.Check` (`evm-charge-method.cs:190-250`) accepts a confirmed receipt when the chain, success, confirmation depth, block time, token, recipient, and amount match. It never reads `MppCredential.Source`. That field is only parsed (`mpp-credential.cs:16`, `:67-70`) and has no consumer. The replay key is `evm:<chainId>:<lowercase hash>` (`evm-charge-method.cs:107-110`). The first presenter consumes it; the next gets `payment_reference_already_used` (`mpp-rail.cs:180-182`, `:202-204`).

A claimant who already holds a challenge for the same token, recipient, and amount can submit someone else's hash. `IssueRequestAsync` returns the offer unchanged, so challenges for one resource share a request. `externalId` is the resource path and is not in the `Transfer` log. Checkout's per-session path and description (`checkout-service-application.cs:180-196`) are also only in the challenge, so an equal total pays the presenting session. The on-chain `from` address is returned as `Payer` (`evm-charge-method.cs:250`) and copied onto the settle result (`payment-gate.cs:244`). Nothing compares it to the caller. The metered gate then credits the caller's `principalId` (`metered-capability-gate.cs:135-141`).

The stated order works. Default clock skew is 30 seconds and the challenge lifetime is 300 seconds (`evm-charge-options.cs:35`, `mpp-options.cs:23`, `appsettings.json:96`). A challenge taken before the transfer, then submitted while it is still live, passes `transaction_predates_challenge`. Tip and metered are both `$0.10` (`appsettings.json:88`, `:112`). Development turns MPP on for both, to the same `PayTo`.

Task 575-007's verify list (receipt, chain, success, confirmations, `Transfer` to `recipient` for the amount, consume-once, not mined before the challenge) and the method Design region (`evm-charge-method.cs:9-19`) do not say whether a non-payer may present the hash. That is an evidence gap, not a broken check. Recording the limit, or requiring a signature by the paying address over the challenge id, matches the missing decision. Checking `source` alone would not, because the claimant can set it.

Status: complete
