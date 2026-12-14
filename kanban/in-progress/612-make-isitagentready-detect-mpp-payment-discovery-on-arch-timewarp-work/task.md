# Make isitagentready detect MPP payment discovery on arch.timewarp.work

## Description

575-007 added MPP discovery: `GET /openapi.json` carries `x-payment-info` on the payable
operations (`source/container-apps/web/platform/payment/open-api-mpp-payment-info-server.cs`).
On 2026-12-14 the live site ran current master (608, 609 and 611 included) with a real
Base Sepolia `PayTo` and MPP on. The isitagentready scan
(`POST https://isitagentready.com/api/scan`, `{"url":"https://arch.timewarp.work"}`) reported:

- level 5, Agent-Native
- `checks.commerce.mpp`: `neutral`, "MPP payment discovery not detected (not a commerce site)".
  Its only evidence line: `GET /openapi.json` → 200, "/openapi.json found but no operations
  with x-payment-info".

The document does carry it. `/api/tip` GET and POST and `/api/demo/metered-capability` GET
each have `x-payment-info` in the multi-offer form, and each declares a `402` response:

```json
{"offers": [{"intent": "charge", "method": "evm", "amount": "100000",
  "currency": "0x036CbD53842c5426634e7929541eC2318f3dCF7e", "description": "…"},
  {"intent": "charge", "method": "lightning", "amount": "100", …}]}
```

The scanner's own guide, https://isitagentready.com/.well-known/agent-skills/mpp/SKILL.md,
says: "Each `x-payment-info` must declare `intent` (charge or session), `method` (tempo,
stripe, lightning, card), and `amount`". It also suggests an optional top-level
`x-service-info` with categories, and cites `draft-payment-discovery-00`. Our shape follows
`draft-payment-discovery-01` (https://paymentauth.org/draft-payment-discovery-01.txt), which
added the `offers` array and says clients MUST accept both the multi-offer form and the
single-offer flat form.

Likely causes, most likely first:

1. The scanner reads only the flat draft-00 form (`intent`, `method` and `amount` directly on
   `x-payment-info`) and does not look inside `offers`.
2. Its `method` list (`tempo`, `stripe`, `lightning`, `card`) has no `evm`, so an
   `evm`-only operation (`/api/demo/metered-capability`) never counts.
3. Size: the document is 445 KB (74 paths) and the first `x-payment-info` starts about 125 KB
   in. A capped read would miss it.

## Requirements

- A walk cannot re-scan: the scanner needs a public URL, and the live host serves the master
  checkout, not the claim worktree. So fix causes 1 and 2 together in code (3 only if cheap,
  for example ordering the payable operations first), and leave the live re-scan to the
  operator step below.
- Fix it in the template so every generated app with payments on passes, not only this host.
  Any shape we emit must stay valid under draft-01 (the flat single-offer form is allowed by
  both drafts). Keep `x-payment-info` generated from the payment options (575-007), never
  hand-written.
- An operation that offers more than one method must not lose methods for spec-following
  clients. If the flat form is needed, decide how a multi-method operation is described, and
  record the decision and the reason in the generator's Design region.
- Add top-level `x-service-info` if the scanner or the draft uses it, generated from options.
- A test pins the emitted shape.
- Results ends with an operator step: after merge, rebuild the live `web-server` resource,
  run the scan, and expect `checks.commerce.mpp.status` = `pass`. The launcher session runs
  that step and records the full scan (level and every check's status) in 575's Notes.

## Goal (implementer restatement)

The isitagentready MPP check reports "no operations with x-payment-info" on our OpenAPI
document even though three operations carry it. The goal is to change the template's
`x-payment-info` generator so that check counts our payable operations, in every generated app
with payments on, without making the document invalid under draft-payment-discovery-01 and
without dropping a payment method for a client that follows the draft.

Acceptance:

- `x-payment-info` is still built from the payment options (MppRail offers), never hand-written.
- Every emitted `x-payment-info` matches the draft-01 Appendix schema: either one flat offer
  object or `{ "offers": [...] }` with nothing beside `offers`.
- A multi-method operation keeps every method; the choice of shape is written, with its reason,
  in the generator's Design region.
- Payable paths come first in the document (cheap fix for the size cause).
- A top-level `x-service-info` with `categories` is emitted from options when categories are
  configured (the draft defines it; the scanner reports `categories`).
- Tests pin the emitted shapes (flat for one offer, `offers` for several, schema-valid members,
  `x-service-info`, payable paths first).
- Results ends with the operator re-scan step.

## Checklist

- [x] Template fix, generated from options, valid under draft-01
- [x] Multi-method decision recorded in the Design region
- [x] Test pins the emitted shape
- [x] Operator re-scan step written in Results

## Results

The isitagentready MPP check reads only the single-offer shorthand of `x-payment-info`
(`intent`, `method` and `amount` directly on the extension), not the draft-01 `offers` array.
Scans on 2026-12-14 showed this. parallelmpp.dev serves the shorthand and passed. dripstack.xyz
puts `tempo` and `stripe` offers inside `offers` and got our exact "/openapi.json found but no
operations with x-payment-info". The template generator (`OpenApiMppPaymentInfo`) now writes an
operation with one MPP offer in the shorthand and keeps `{"offers": [...]}` for an operation with
two or more. Both shapes match the draft-01 Appendix D schema. A mixed shape (shorthand members
beside `offers`) is not allowed there, and the shorthand alone would drop a method. The decision
and its reason are in the generator's Design region. The same document transformer moves the
paths that have a payable operation to the front of `paths` (the cheap fix for cause 3). When the
new `MppDiscoveryOptions:Categories` lists categories, it also writes the top-level
`x-service-info {categories}` (draft-01 section 4.3; the scanner reports `categories`). The list
is validated on start: lowercase hyphenated values, at most 5. It is empty in `appsettings.json`
and `["developer-tools"]` in `appsettings.Development.json`. Everything is still generated from
the payment options.

Risk for the live re-scan: on arch.timewarp.work the tip offers evm and lightning, so it keeps the
`offers` form, and the scanner sees only `GET /api/demo/metered-capability` (a shorthand `evm`
offer). The scanner's guide lists methods `tempo, stripe, lightning, card`. If it enforces that
list (cause 2), the check stays neutral, because no template change can rename `evm` (the 402
challenge's method id) without lying. In that case the remaining fix is outside this repo: the
scanner would have to read `offers` or accept `evm`.

- Gate `./bin/dev build`: PASS, 0 warnings, 0 errors.
- Gate `./bin/dev test --no-build source/container-apps/web/features/tip/submit-tip/submit-tip-mpp-tests.cs`: PASS (5/5).
- Gate `./bin/dev test --no-build source/container-apps/web/features/tip/submit-tip/submit-tip-lightning-tests.cs`: PASS (5/5, with SubmitTipLightningCap_Given_ 2/2).
- Gate `./bin/dev test --no-build tests/container-apps/web/web-server-integration-tests/agent-readiness-commerce-tests.cs`: PASS (AgentReadiness_.WebServer_Given_, 26/26; csproj partial class, not a standalone runfile).
- Covering test `./bin/dev test --no-build tests/container-apps/web/web-server-integration-tests/open-api-payment-responses-tests.cs`: PASS (`OpenApiPaymentResponses.Register` changed).
- `./bin/dev deps check`: not run, no package reference changed.

### How to validate

Smoke: `./bin/dev test tests/container-apps/web/web-server-integration-tests/agent-readiness-commerce-tests.cs`
and the two tip runfiles above.

Expect:

- On the Development host, `GET /openapi.json` gives `paths./api/tip.get.x-payment-info` = `{intent: charge,
  method: evm, amount: "100000", currency, description}` with no `offers`.
- Every `x-payment-info` is either one offer's members or `offers` alone, with at least 2 offers.
- The payable paths come first.
- `x-service-info.categories` = `["developer-tools"]`.
- With Lightning on, the tip's `x-payment-info` is `{offers: [evm, lightning]}` and nothing else.

Operator step (after merge; the launcher session runs it): rebuild the live `web-server`
resource in the Aspire `dev run` on the WSL host (master checkout). Then run
`curl -s -X POST https://isitagentready.com/api/scan -H 'Content-Type: application/json' -d '{"url":"https://arch.timewarp.work"}'`
and expect `checks.commerce.mpp.status` = `pass`. Record the full scan (level and every check's
status) in 575's Notes. If it is still `neutral` with "no operations with x-payment-info", the
scanner is rejecting the `evm` method (see the risk above). To get `x-service-info` there, the
host needs `MppDiscoveryOptions:Categories` set in its environment's configuration.

### Review

Round 1, effort 2, roster general. Counts: bug 0, suggestion 0, nit 0 (open 0). Disposition: clean. No wontfix and no escalation. The task says to fix causes 1 and 2 together. The restatement's acceptance list specifies the draft-01 shape and leaves cause 2 unnamed. That misread is under `## Learnings` and is not an open finding. Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`, `review/disposition.md`. Build, test, and audit were not re-run; they stay with the recorded Results, the host audit node, and CI.

## Learnings

- Misread: the requirements say to fix causes 1 and 2 together in code. Cause 2 is that the scanner's method list (`tempo`, `stripe`, `lightning`, `card`) has no `evm`, so an `evm`-only operation never counts. `## Goal (implementer restatement)` accepts the draft-01 shape (shorthand for one offer, `offers` for several), payable paths first, and `x-service-info` when categories are configured, and it does not name cause 2. The generator follows the requirements that can be met together: the method id stays the 402 challenge's `evm`, a multi-method operation keeps every method, and Appendix D forbids shorthand members beside `offers`. Results already state the live residual: with lightning on, the tip stays in the `offers` form, and the shorthand operation the scanner can read is `evm`. No product change from review.

## Depends on

- 611

## Review

- Round 1: Done

## Notes

- 2026-12-14 scan, other checks: 18 pass. Fail by decision (2026-12-11): `oauthDiscovery`,
  `oauthProtectedResource`, `authMd`. Neutral as "not a commerce site": `x402`, `mpp`, `ap2`.
  The x402 check probes only `/`, `/api/v1`, `/api` and the Bazaar API, never `/api/tip`.
- Lightning is configured on the live host (receive-only NWC, 100 sats), but the Alby Hub has
  no inbound channel, so `make_invoice` fails with `LiquidityRequestFailed` and the 402
  leaves `lightning` out. Steven declined to buy a channel (2026-12-14). Discovery still lists
  the `lightning` offer.
- Live host: Aspire `dev run` from the master checkout on the WSL host. After a code change
  lands, the `web-server` resource needs a rebuild there before a re-scan reflects it.

## Session

- Created: 8617ceed-affd-42a4-9e40-3771671ae1d6 (2026-12-14)
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session a23ef035-9ac1-406e-a231-73015e23aa57, max-turns 500, Done — 2026-12-14T04:41:59Z
- Review oracle: Grok 4.7, headless ganda task work, print mode, effort 2, roster general, round 1, clean (2026-12-14). No vendor session id was on the prompt.
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a272db-9549-7193-a1aa-81590566109e, max-turns 120, artifacts general.md, merged.md, disposition.md — 2026-12-14T04:50:05Z
