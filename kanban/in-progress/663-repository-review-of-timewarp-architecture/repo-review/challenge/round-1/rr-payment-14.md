# RR-payment-14 by grok-4.7 (reviewer-grok)

I'll judge only RR-payment-14 against the review standard, the finding, and the cited code.

The finding claims two texts disagree with the code. I'll read those sources and RR-payment-01 before judging the trigger and the remedy.

RR-payment-14 Revise

The Design clause is stale. The walkthrough is a separate, already-filed code defect, so it does not belong in this drift finding.

`tip-environment-application.cs:12-13` says mainnet `RequiresFacilitatorAuth` is left to config, and that operators set both `Network` and `RequiresFacilitatorAuth` for `eip155:8453`. `ApplyFromEnvironment` does not do that. After the optional `TIP_NETWORK` overlay, lines 100-103 set `RequiresFacilitatorAuth` true whenever the resolved network is exactly `eip155:8453`. `web-server-settings.cs:63` runs that method in `PostConfigure`, so an appsettings network and `TIP_NETWORK` both hit it, and a configured `false` is overwritten. The flag is not cleared for any other network. `submit-tip-tests.cs` `Mainnet_Sets_RequiresFacilitatorAuth_And_Cdp_Auth` expects `true`, and task 104-009 Results describe the same force. Those outrank the Design sentence. The same paragraph is right about `HasFacilitatorAuth`: lines 90-93 set it only when both `CDP_API_KEY_ID` and `CDP_API_KEY_SECRET` are present.

Impact: a reader who follows the Design treats the flag as operator-controlled on mainnet and may remove lines 100-103. With the flag left false, mainnet still fails closed. `payment-config-evaluator.cs:84-89` returns misconfigured when the flag is true and facilitator auth is absent, which is the 503 the walkthrough’s section 1 already states. Checkout and the metered capability do not force the flag; this sentence is only about the tip overlay.

The walkthrough does not support the second half. Section 1 states that mainnet 503 rule and does not tell the operator to set `RequiresFacilitatorAuth`. Section 2 matches the current offer: `payment-challenge-builder.cs:42-51` writes `price`, and `payment-accept.cs:7-8` records that the eip155 accept keeps `Price` and leaves `Amount` null. Section 3’s `@x402/fetch` buyer and expected 200 fail for the reason RR-payment-01 already records. That guide describes the intended settle. Evidence policy treats drift as a document that disagrees with valid code; this one disagrees with the broken offer. Leaving it unedited is right, and it is not a second defect. After that fix, the sentence to re-check is section 2’s `price` line, because the accept shape changes.

Corrected claim: Opportunity (drift). In `source/container-apps/web/features/tip/tip-environment-application.cs:12-13`, replace the clause that says mainnet `RequiresFacilitatorAuth` is left to config. `ApplyFromEnvironment` (`:100-103`) sets it true when the resolved network is `eip155:8453`. Keep the `HasFacilitatorAuth` clause. Recurrence is the existing mainnet test. Drop `documentation/developer/guides/x402-sepolia-walkthrough.md` from this finding.

ORACLE_RESULT: Done

Status: complete
