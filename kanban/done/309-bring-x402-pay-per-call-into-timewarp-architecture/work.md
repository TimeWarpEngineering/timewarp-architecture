# Task 309 work log

## Goal (implementer restatement)

Close the gap between the timewarp-software tip jar and Architecture's tip jar, and leave a
metering seam on api-server for task 118. 104-009, 575-007, 575-009, and 609 already shipped the
USDC x402 rail, MPP evm and MPP lightning, the NWC client, and the invoice cap; do not redo them.

Deliver:

1. **Lightning over x402.** TimeWarp.402 gets the x402 `exact` scheme on a `bip122:` network: an
   unpaid 402 carries a second accept with a fresh BOLT11 in `extra.invoice` (made through the
   existing `INwcClient`, no second NWC client). A retry whose PAYMENT-SIGNATURE names that network
   and carries the paid invoice settles through `lookup_invoice`, not the facilitator. The tip's
   402 offers it beside USDC (x402) and MPP. Tests use a fake NWC client.
2. **Bazaar.** Paid challenges carry the x402 Bazaar discovery extension (`extensions.bazaar` with
   `info` and `schema`), starting with the tip, with a test.
3. **Cardano and settle-notify.** Decide port, stub, or defer for each and record the reason.
4. **api-server metering seam.** `generic-pipeline-behavior.cs` stops being a logger and becomes a
   metering seam for paid agent-plane calls (seam only; marketplace nouns stay in 118).
5. **Sepolia walkthrough** as a doc in this repo, plus the ported / stubbed / deferred gap list in
   Results.
6. **State.Plus** decision in Results: x402 stays out of State.Plus; a client `PaymentState` is a
   possible later module.
7. **Software 019** named as superseded in Results for Steven.

Acceptance: the tip 402 offers Lightning-x402 and a paid retry settles through `lookup_invoice`
(fake NWC); paid challenges carry Bazaar metadata (tested); the decisions are in Results; the
pipeline behavior is a metering seam; the walkthrough doc exists; `dev build` 0/0, tip, meter, and
timewarp-402 tests green, `ganda repo audit` clean.

## Results

The tip jar now offers Lightning over x402 and declares itself to x402 Bazaar, and api-server has
a metering seam in place of its logging placeholder. TimeWarp.402 gains `LightningExactScheme`
(x402 `exact` on `bip122:`): every 402 appends a second accept with a fresh BOLT11 in
`extra.invoice`, made through the existing `INwcClient`, and a retry whose `accepted.network` is
that network settles through NWC `lookup_invoice` on the server's own wallet, never the
facilitator. The replay key is `lightning:<payment hash>`, the MPP lightning key, so one paid
invoice buys one call across both rails. The 609 `LightningInvoiceLimiter` is now also the
`ILightningInvoicePermit`, so both rails share one invoice cap. `BazaarDiscovery` mirrors
`@x402/extensions/bazaar` (`extensions.bazaar` with `info` and `schema`, method narrowed to the
request's), and the challenge's `resource.url` is absolute when the host passes its origin
(`IPaymentHttpContext.PaymentOrigin`). The tip turns Lightning on with `TipOptions:LightningSettings`
(or `TIP_NWC_URL` / `TIP_LIGHTNING_SATS`), and a Lightning settle's thank-you reports `"<sats> sats"`
on the bip122 network. On api-server, `MeteringPipelineBehavior` replaces `GenericPipelineBehavior`:
calls whose `[Operation]` name is listed in `MeteringOptions:Operations` are timed and reported to
`IUsageMeter` with their outcome (default `NoOpUsageMeter`; task 118 registers the real meter). The
Sepolia walkthrough is `documentation/developer/guides/x402-sepolia-walkthrough.md`.

### Decisions

- **Cardano: deferred.** It needs a second facilitator client routed by network (cardano402.com;
  CDP has no Cardano), a cached `/supported` probe so a down facilitator drops only the ADA
  accept, and a 1 ADA minimum (min-UTxO), about 10x the tip price. No org app or task 118 needs
  ADA today. The accept-list plumbing this task added (`PaymentChallengeBuilder.WithAccept`, network
  routing in `PaymentGate`) is where a later port plugs in.
- **Settle-notify: deferred.** The software sends one email per settle through a Cloudflare
  `send_email` binding. Architecture's web-server has no outbound mail port the payment path can
  call without new configuration and a delivery policy (the email must never affect the tipper's
  response). A settle hook belongs with the first product that wants it; the funded/settled
  outcome is already observable (`PaymentSettled`, `SettlementFundingService`).
- **State.Plus: x402 stays out of TimeWarp.State.Plus**, as State recommended (2026-10-12). The
  payer is an agent, the protocol is server-side (`TimeWarp.402` + host pipeline), and there is no
  client or wallet state. A Plus client module (`PaymentState` with host-supplied `IPaymentSigner`
  / `IPaidApiClient`) is a possible later module only if browser checkout is needed.
- **Software 019 superseded (for Steven):** timewarp-software backlog
  `019-extract-x402-testnet-example-into-timewarp-architecture-repo` is superseded by this task and
  should be archived or closed with a pointer here. This walk did not edit that repo (another
  repo's work goes through its own session).
- **Invoice cost:** a 402 that offers both MPP lightning and x402 Lightning makes two invoices and
  spends two permits. Sharing one invoice across both offers is possible later (the replay key is
  already shared).

### Gap list (software tip jar vs Architecture)

| Software piece | Status |
|----------------|--------|
| USDC exact on Base via facilitator (`tip.js`) | Ported earlier (104-009) |
| 402/503 policy, `/api` alias, free routes never 402 | Ported earlier (104-009, 104-020) |
| Lightning x402 `LightningExactServerScheme`, `verifyLightning`, `settleLightning` | **Ported (this task)**, plus consume-once replay protection the software lacks |
| `CompositeTipFacilitatorClient` (route bip122 to NWC) | **Ported** as network routing inside `PaymentGate` |
| Bazaar `declareDiscoveryExtension` + `bazaarResourceServerExtension` | **Ported** (`BazaarDiscovery`, method narrowing, absolute `resource.url`) |
| Bazaar service metadata (`serviceName`, `tags`, `iconUrl`) | Deferred (optional fields; no product name to publish yet) |
| `TIP_NWC_URL`, `TIP_LIGHTNING_SATS` env names | **Ported** (`TipEnvironment`) |
| LNURL-pay / Lightning Address endpoint (`lnurl.js`, `/.well-known/lnurlp/tip`) | Deferred: `LightningAddress` is shown as `payTo` only; serving LNURL-pay is a separate free route |
| Cardano exact (`cardano.js`) | Deferred (see Decisions) |
| Settle email (`tip-notify.js`) | Deferred (see Decisions) |
| Markdown thank-you (`Accept: text/markdown`) | Not ported (contract endpoints answer JSON) |
| Buyer harness (`tools/tip-buyer/`) | Not ported; the walkthrough points at the software harness |
| MPP evm + lightning (no software equivalent) | Architecture-only (575-007, 575-009) |

### Gates

- `./bin/dev build`: PASS, 0 errors, 0 warnings.
- `./bin/dev test` (one call, the 21 files below; dev reported 23 passed, 0 failed): PASS
  - `tests/libraries/timewarp-402-tests/lightning-exact-scheme-tests.cs` (new): passed
  - `tests/libraries/timewarp-402-tests/bazaar-discovery-tests.cs` (new): passed
  - `tests/libraries/timewarp-402-tests/payment-gate-tests.cs`: passed
  - `tests/libraries/timewarp-402-tests/payment-gate-mpp-tests.cs`: passed
  - `tests/libraries/timewarp-402-tests/lightning-charge-tests.cs`: passed
  - `tests/libraries/timewarp-402-tests/payment-challenge-builder-tests.cs`: passed
  - `tests/libraries/timewarp-402-tests/tip-payment-path-tests.cs`: passed
  - `tests/libraries/timewarp-402-tests/metered-capability-gate-tests.cs`: passed
  - `source/container-apps/api/platform/metering/metering-pipeline-behavior-tests.cs` (new): passed
  - `source/container-apps/api/features/weather-forecast/get-weather-forecasts/get-weather-forecasts-tests.cs`: passed
  - `source/container-apps/web/features/tip/submit-tip/submit-tip-lightning-x402-tests.cs` (new): passed
  - `source/container-apps/web/features/tip/submit-tip/submit-tip-tests.cs`: passed
  - `source/container-apps/web/features/tip/submit-tip/submit-tip-mpp-tests.cs`: passed
  - `source/container-apps/web/features/tip/submit-tip/submit-tip-lightning-tests.cs`: passed
  - `source/container-apps/web/features/metered-capability/invoke-metered-capability/invoke-metered-capability-tests.cs`: passed
  - `source/container-apps/web/features/agentic-checkout/agentic-checkout-tests.cs`: passed
  - `source/container-apps/web/features/agentic-checkout/credit-pack-checkout-tests.cs`: passed
  - `tests/container-apps/web/web-server-integration-tests/features/payment/lightning-invoice-limiter-tests.cs`: passed
  - `tests/container-apps/web/web-server-integration-tests/features/payment/payment-state-registration-tests.cs`: passed
  - `tests/container-apps/web/web-server-integration-tests/features/program-104-sunny-paths-tests.cs`: passed
  - `tests/container-apps/web/web-server-integration-tests/open-api-payment-responses-tests.cs`: passed
- `ganda repo audit --fix`: first run failed `analyzer-suppressions` (6 ids from a `#:property NoWarn`
  line copied into the new metering test). Removed the line; the test passes without it
  (`./bin/dev test source/container-apps/api/platform/metering/metering-pipeline-behavior-tests.cs`:
  PASS, 3 of 3). Rerun: PASS, 47 passed, 0 failed, 0 warnings. `--fix` bumped
  `source/Directory.Build.props` 2.0.0-beta.42 → 2.0.0-beta.43 (`released-version`), committed with
  this work.

No UI changed (no .razor, .css, .ts, or .js), so no screenshots.

### How to validate

Smoke:

1. `./bin/dev test tests/libraries/timewarp-402-tests/lightning-exact-scheme-tests.cs tests/libraries/timewarp-402-tests/bazaar-discovery-tests.cs`
2. `./bin/dev test source/container-apps/web/features/tip/submit-tip/submit-tip-lightning-x402-tests.cs source/container-apps/api/platform/metering/metering-pipeline-behavior-tests.cs`
3. Optional by hand: follow `documentation/developer/guides/x402-sepolia-walkthrough.md` steps 1 and 2.

Expect:

- Step 1: `LightningExact_.Challenge`, `LightningExact_.Settle`, and `BazaarDiscovery_.Declaration`
  pass: the 402 lists `eip155:84532` then `bip122:000000000019d6689c085ae165831e93` with
  `amount 100000`, `asset BTC`, and a BOLT11 in `extra.invoice`; a paid invoice settles with the
  payment hash as `transaction` and no facilitator call; replay, unpaid, expired, wrong amount,
  foreign invoice, invoice mismatch, and wrong version are each refused with their reason.
- Step 2: the tip host's `PAYMENT-REQUIRED` carries both accepts, `extensions.bazaar` for GET and
  POST, and an absolute `resource.url`; a paid invoice gets `200` with `amount "100 sats"` and a
  replay gets `402 payment_reference_already_used`. The api host records one metered call for
  `weather-forecasts.list` (succeeded, then not succeeded on `Days=-1`) and none for an unlisted
  operation.
- Step 3: `curl -si https://localhost:<port>/api/tip` answers `402`; the decoded header shows
  `extensions.bazaar` and an absolute `resource.url`.

### Review

- Round 1. Roster: general. Effort: 3 (by-diff, 2324 lines).
- Counts: bug 0 open / 0 fixed / 0 wontfix; suggestion 0; nit 0. Final open count: 0.
- Disposition: **clean**. No wontfix and no escalation. The goal restatement matches the task; no misread under Learnings.
- Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`, `review/disposition.md`.
- Gates were not re-run. The implementer's recorded build, targeted tests, and audit cover the change.

## Spec corrections

- Requirement 4 and the acceptance line name `generic-pipeline-behavior.cs`. The seam replaced it,
  so the file is now `source/container-apps/api/platform/metering/metering-pipeline-behavior-server.cs`
  (type `MeteringPipelineBehavior`; kebab filename must match the type, TW0001). Same goal: the
  placeholder is a metering seam, not a logger.

## Checklist additions

- [ ] Follow-up (not filed): serve LNURL-pay for the configured Lightning Address, if the tip should
  accept plain Lightning Address payments outside x402.

## Session

- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session fdb570a9-09ad-4feb-9297-77bbebc26c3b, max-turns 500, Done — 2026-12-17T11:05:51Z
- Review oracle: general reviewer (Grok, tw-implementation-review, effort 3, roster general), round 1, disposition clean — 2026-12-17
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a283af-81b1-7002-aa6f-284190b20dec, max-turns 200, artifacts general.md, merged.md, disposition.md — 2026-12-17T11:16:04Z

## Review

- Round 1: Done
