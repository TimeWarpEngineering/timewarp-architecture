# Add Cardano (ADA) support to TimeWarp.402

## Description

Add Cardano (ADA) as an x402 payment rail in `TimeWarp.402`, so a paid resource can offer a
Cardano `exact` accept (`cardano:mainnet` or `cardano:preprod`) beside the existing USDC
(`eip155`) and Lightning (`bip122`) accepts, and a paid retry that chose Cardano is verified
and settled through the Cardano Foundation hosted facilitator.

This is a follow-up to done task **309**, which deferred Cardano, and is relevant to backlog
task **118** (the agentic marketplace whose agent plane is paid through x402).

Filed 2026-12-21 at Steven's request (via Amina). Task creation only: no implementation has
started.

## Background / Related tasks

- **Done task 309** (`kanban/done/309-bring-x402-pay-per-call-into-timewarp-architecture/`)
  brought x402 pay-per-call (Lightning over x402, Bazaar discovery, api-server metering seam)
  into Architecture. Its Results record: "**Cardano: deferred.** It needs a second facilitator
  client routed by network (cardano402.com; CDP has no Cardano), a cached `/supported` probe so
  a down facilitator drops only the ADA accept, and a 1 ADA minimum (min-UTxO), about 10x the
  tip price. No org app or task 118 needs ADA today. The accept-list plumbing this task added
  (`PaymentChallengeBuilder.WithAccept`, network routing in `PaymentGate`) is where a later
  port plugs in." Note that cardano402.com has since shut down (see Research).
- **Backlog task 118**
  (`kanban/backlog/118-add-real-domain-showcase-flag-agentic-ai-marketplace-as-in-tree-dogfood-domain/`)
  is the in-tree agentic marketplace dogfood domain, where agents pay via x402 for quotes and
  machine time on the api-server agent plane. Cardano is an additional rail that plane could
  offer.
- **timewarp-software task 015** (`kanban/done/015-research-and-add-cardano-x402-tip-support/`)
  and `documentation/x402-tip-spike.md` in timewarp-software already implemented an ADA accept
  on `/api/tip` (`1000000` lovelace = 1 ADA, offered only when `TIP_CARDANO_PAY_TO` is set and
  the facilitator is up), originally targeting cardano402.com. Use it as the reference design
  for when the ADA accept is offered and for reporting the settled rail in the thank-you.

## Research (verified 2026-12-21)

### Trigger

- https://x.com/RealAllinCrypto/status/2134952729382400505
- Cardano Foundation's Dec 10, 2026 mainnet guide: https://cardano.org/news/2026-12-10-how-to-add-cardano-to-an-x402-api/

### Official x402 status

- Cardano `exact` scheme merged upstream in `x402-foundation/x402` (2026-09-09).
- Client SDKs: TypeScript `@x402/cardano` 2.34.0 on npm, Python merged 2026-11-12
  (`python/x402/mechanisms/cardano`), Go PR #4024 open, no NuGet package.

### .NET seller side

- No Cardano SDK needed. `TimeWarp.402` already uses `x402Version: 2`, calls `/verify`,
  `/settle`, `/supported`, and passes payloads through unchanged.

### Hosted facilitators (verified live 2026-12-21)

- Mainnet: `https://x402.mainnet.cardanofoundation.org/supported` returns `x402Version: 2`,
  `exact`, `cardano:mainnet`, transfer methods `default`/`masumi`/`script`,
  `areFeesSponsored: false`, `l1Confirmations` 0–20.
- Preprod: `https://x402.preprod.cardanofoundation.org/supported` returns the same for
  `cardano:preprod`.
- Public `x402.org` facilitator does not list Cardano.
- Note: `cardano402.com` (named in task 309 notes and `timewarp-software` task 015) shut down
  in Nov 2026 (returns 404). Re-checked 2026-12-21: `cardano402.com/supported` returns 404; the
  root now serves a static "portfolio archive" page saying the hosted API is retired.

### Self-hosting

- `https://github.com/cardano-foundation/cardano-x402-facilitator` (Java 21/Spring Boot) is
  still prerelease `1.0.0-pre1`, needs PostgreSQL + Blockfrost/yaci-store, and has no built-in
  HTTP auth/rate limiting. Use the Cardano Foundation hosted facilitator first.

### Assets & caveats

- Supports ADA (`asset: "lovelace"`) and native tokens (docs list USDM on mainnet).
- ~1 ADA min output (Cardano ledger min-UTXO), ~0.17 ADA buyer network fee, ~20–60s for 1
  confirmation, 1 in-flight payment per wallet at a time.
- `settlement_pending` with a tx hash is not a failure; retry/reconcile the same payment.

### Plug-in points in `TimeWarp.402`

- `PaymentGate` currently routes all non-Lightning payments (`Accepts[0]`) to a single
  facilitator; needs network-routed facilitator selection, cached `/supported` check, and
  Cardano accept wiring via `PaymentChallengeBuilder.WithAccept`.
- Reference: `timewarp-software` task 015 (`documentation/x402-tip-spike.md`) already
  implemented an ADA accept on `/api/tip` (originally targeting `cardano402.com`).

## Verified repo paths (origin/master 60e8dbb91, 2026-12-21)

- `source/libraries/timewarp-402/gate/payment-gate.cs` — `PaymentGate`. For a non-Lightning
  signature it serializes `challengePaymentRequiredPayload.Accepts[0]` as
  `paymentRequirements` and calls the single `FacilitatorClient` `VerifyAsync` then
  `SettleAsync`. A failed settle (`!Success`) becomes `PaymentRejected`. Lightning payloads
  are routed by `accepted.network` to `LightningExactScheme`; `WithLightningAcceptAsync`
  appends the bip122 accept only on a 402.
- `source/libraries/timewarp-402/protocol/payment-challenge-builder.cs` —
  `PaymentChallengeBuilder.Build` emits only the configured eip155 accept;
  `PaymentChallengeBuilder.WithAccept(payload, accept)` appends one accept and re-encodes the
  header.
- `source/libraries/timewarp-402/protocol/payment-accept.cs` — `PaymentAccept`.
- `source/libraries/timewarp-402/protocol/payment-required-payload.cs` — `PaymentRequiredPayload`.
- `source/libraries/timewarp-402/facilitator/i-facilitator-client.cs` — `IFacilitatorClient`
  (`GetSupportedAsync`, `VerifyAsync`, `SettleAsync`).
- `source/libraries/timewarp-402/facilitator/http-facilitator-client.cs` —
  `HttpFacilitatorClient`, bound to one base address.
- `source/libraries/timewarp-402/facilitator/facilitator-models.cs` — `FacilitatorPaymentRequest`,
  `FacilitatorVerifyResult`, `FacilitatorSettleResult` (`success`, `errorReason`,
  `transaction`, `network`, `payer`), `FacilitatorKind`, `FacilitatorSupported` (`kinds`).
- `source/libraries/timewarp-402/facilitator/facilitator-urls.cs` — `FacilitatorUrls`
  (`X402Org`, `CdpPlatform`); no Cardano facilitator constant yet.
- `source/libraries/timewarp-402/options/payment-options.cs` — `PaymentOptions` (`Network`,
  `Asset`, `FacilitatorBase`, `LightningExactOptions`, `MppOptions`, …); no Cardano options yet.
- `source/libraries/timewarp-402/lightning/lightning-exact-scheme.cs` — precedent for a second
  rail routed by `accepted.network`.
- `source/container-apps/web/features/tip/` — tip jar host (`submit-tip/`,
  `tip-options-application.cs`) that uses `PaymentGate`.
- Tests: `tests/libraries/timewarp-402-tests/payment-gate-tests.cs`,
  `tests/libraries/timewarp-402-tests/payment-challenge-builder-tests.cs`,
  `tests/libraries/timewarp-402-tests/http-facilitator-client-tests.cs`,
  `tests/libraries/timewarp-402-tests/mock-facilitator.cs`,
  `tests/libraries/timewarp-402-tests/tip-payment-path-tests.cs`.
- Doc: `documentation/developer/guides/x402-sepolia-walkthrough.md`.

## Scope

In scope:

1. **Cardano options.** Add Cardano configuration (enable flag, `cardano:mainnet` or
   `cardano:preprod`, Cardano `payTo` address, price in lovelace with `asset: "lovelace"`,
   facilitator base URL defaulting to the Cardano Foundation hosted facilitator for the chosen
   network) alongside `PaymentOptions`.
2. **Network-routed facilitator selection.** `PaymentGate` selects the facilitator by the
   payment's network (`accepted.network`, falling back to the matched accept), so a Cardano
   payment goes to the Cardano facilitator and USDC keeps going to the existing facilitator.
   `paymentRequirements` must be the accept the buyer chose, not always `Accepts[0]`.
3. **Cached `/supported` check.** Probe the Cardano facilitator's `/supported` with a cache
   (TTL), and offer the ADA accept only when it lists `exact` on the configured
   `cardano:*` network. A down or unsupported Cardano facilitator drops only the ADA accept;
   USDC, Lightning, and MPP are unaffected, and errors are surfaced in logs, not swallowed.
4. **Cardano accept wiring.** Append the Cardano `exact` accept to the 402 challenge with
   `PaymentChallengeBuilder.WithAccept`, after the configured accept, in the same way the
   Lightning accept is appended, and only on 402 outcomes.
5. **`settlement_pending`.** Treat a settle response of `settlement_pending` that carries a tx
   hash as pending, not as a failure: do not reject it as `settle_failed`; retry/reconcile the
   same payment (same tx) instead of asking the buyer to pay again, and never charge twice.
6. **Hosts.** Make the ADA accept available on the tip jar (`source/container-apps/web/features/tip/`)
   behind its options, visible when enabled and configured, following the Lightning pattern.
7. **Tests and docs.** Unit tests with a mock facilitator for routing, the cached `/supported`
   check, accept wiring, and `settlement_pending`; update the x402 docs with Cardano setup
   (mainnet and preprod), the caveats below, and how to point at another facilitator.

Out of scope: a Cardano buyer/client SDK for .NET, self-hosting the Cardano Foundation
facilitator, native-token pricing beyond what falls out of `asset` configuration, and
cardano402.com.

## Deliverables

- Cardano options and Cardano Foundation facilitator URLs in `TimeWarp.402`.
- Network-routed facilitator selection and correct chosen-accept `paymentRequirements` in
  `PaymentGate`.
- Cached `/supported` check gating the ADA accept.
- Cardano `exact` accept appended via `PaymentChallengeBuilder.WithAccept`.
- `settlement_pending` with tx hash handled as retry/reconcile.
- Tip jar opt-in for the ADA accept.
- Tests and documentation.

## Acceptance criteria

- With Cardano enabled and the facilitator supporting it, an unpaid request to a paid resource
  returns 402 whose `PAYMENT-REQUIRED` lists the Cardano `exact` accept
  (`cardano:mainnet` or `cardano:preprod`, `asset: "lovelace"`) beside the existing accepts.
- A paid retry whose `accepted.network` is `cardano:*` is verified and settled through the
  Cardano facilitator with the Cardano accept as `paymentRequirements`; USDC and Lightning
  payments behave exactly as before.
- When the Cardano facilitator's `/supported` is unreachable or lacks `exact` on the configured
  network, the 402 omits only the ADA accept; the probe result is cached.
- A settle result of `settlement_pending` with a tx hash is not reported as a failed payment;
  the same payment is retried/reconciled and is not charged twice.
- The Cardano Foundation hosted facilitators work for both `cardano:mainnet` and
  `cardano:preprod`.
- Tests cover the above with a mock facilitator; `dev build` is clean, the `timewarp-402` and
  tip tests pass, and `ganda repo audit` is clean.
- Documentation describes Cardano setup and caveats.

## Caveats / constraints

- No NuGet Cardano SDK is needed on the seller side; `TimeWarp.402` passes payloads through
  unchanged to `/verify` and `/settle`.
- `cardano402.com`, named in task 309 notes and `timewarp-software` task 015, shut down in
  Nov 2026; do not target it.
- Use the Cardano Foundation hosted facilitator first
  (`https://x402.mainnet.cardanofoundation.org`, `https://x402.preprod.cardanofoundation.org`)
  before considering self-hosting (prerelease `1.0.0-pre1`).
- ~1 ADA minimum output (Cardano ledger min-UTXO), so prices below ~1 ADA are not payable in ADA.
- ~0.17 ADA buyer network fee, paid by the buyer (`areFeesSponsored: false`).
- ~20–60s for 1 confirmation.
- 1 in-flight payment per buyer wallet at a time.
- `settlement_pending` with a tx hash is not a failure; retry/reconcile the same payment.

## Checklist

- [ ] Add Cardano options and Cardano Foundation hosted facilitator URLs (mainnet, preprod).
- [ ] Route facilitator verify/settle by network and send the chosen accept as `paymentRequirements`.
- [ ] Add the cached `/supported` check that gates the ADA accept.
- [ ] Append the Cardano `exact` accept with `PaymentChallengeBuilder.WithAccept`.
- [ ] Handle `settlement_pending` with a tx hash as retry/reconcile, not failure.
- [ ] Offer the ADA accept on the tip jar behind options.
- [ ] Add tests with a mock facilitator and update the x402 documentation.

## Session

- Created: 2195366 (2026-12-21)
