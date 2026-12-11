# Agentic checkout primitive for UCP and ACP commerce protocols

## Description

Add a clean, minimal **Agentic Checkout** slice to `timewarp-architecture` (purchasing digital offers such as prepaid metered-API credit packs or voluntary tips) with thin adapters and discovery manifests for both **Universal Commerce Protocol (UCP — `/.well-known/ucp`)** and **Agentic Commerce Protocol (ACP — `/.well-known/acp.json`)**, preparing generated apps for Google/Shopify and OpenAI/Stripe agent-to-agent commerce.

## Propagation

likely

## Parent

575

## Depends on

- 575-001

## Requirements

1. **Minimal real Agentic Checkout primitive:**
   - Implement a clean domain/application slice under `source/container-apps/web/` (following `tw-slice-isolation` and `tw-web-api-contracts`) modeling:
     - Public digital offer catalog (e.g., prepaid metered-API credit pack and voluntary tip offer — no fake physical shipping inventory).
     - Checkout session lifecycle: create session, get session, update/confirm session, complete payment (bridging to configured `TimeWarp.402` / test-sandbox settlement rail; returning `503` when commerce/payment is disabled or unconfigured), and cancel session.
   - Keep contracts neutral with `[Operation]` (`TWA0035`) and full serialization/validator coverage.
2. **Universal Commerce Protocol (UCP — `GET /.well-known/ucp`):**
   - Serve anonymous `GET /.well-known/ucp` returning HTTP `200`, `Content-Type: application/json`, never HTTP `402`.
   - Dynamically derive absolute URLs from request origin and publish valid UCP profile metadata (`protocol_version`, `services`, `capabilities`, and `endpoints`) pointing to the live UCP checkout adapter routes and reachable spec/schema URLs per `https://ucp.dev/specification/overview/`.
   - Implement the matching UCP checkout adapter routes over the shared checkout primitive.
3. **Agentic Commerce Protocol (ACP — `GET /.well-known/acp.json`):**
   - Serve anonymous `GET /.well-known/acp.json` returning HTTP `200`, `Content-Type: application/json`, never HTTP `402`.
   - Dynamically derive absolute `api_base_url` from request origin and publish valid ACP discovery metadata (`protocol: { "name": "acp", "version": "<version>" }`, `api_base_url`, non-empty `transports`, non-empty `capabilities.services`) per `https://agenticcommerce.dev`.
   - Implement the matching ACP checkout adapter routes over the shared checkout primitive.
4. **Discovery registration, OpenAPI exclusions, and tests:**
   - Register both UCP and ACP in ARD (`/.well-known/ai-catalog.json`), `/.well-known/api-catalog`, `llms.txt`, `sitemap.xml`, `host-discovery/SKILL.md` (+ `index.json` digest), and exclude `/.well-known/ucp` and `/.well-known/acp.json` in `web-server-open-api-excluded-routes.cs`.
   - Add integration tests verifying `/.well-known/ucp` (including reachable schema/spec URLs), `/.well-known/acp.json`, and an end-to-end checkout session create → inspect → complete/cancel flow for both adapters.
   - Extend the agent-readiness integration test suite from `575-001`.

## Goal (implementer restatement)

Give every generated app a small, real checkout for digital offers that machine agents can drive
through two commerce protocols, so `checks.commerce.ucp` and `checks.commerce.acp` pass honestly.

- **Shared primitive** (`features/agentic-checkout/`): a fixed catalog of digital offers (a
  voluntary tip and a prepaid metered-API credit pack, no shipping), and a checkout session with
  a lifecycle (create, get, update items, complete with payment, cancel). Neutral generated
  contracts under `api/checkout/...` carry `[Operation]`. Completion pays through TimeWarp.402
  (`PaymentGate`): unpaid → 402 with `PAYMENT-REQUIRED`, settled → completed, payment disabled
  or unconfigured → 503 (never 402). Sessions live in memory with a lifetime and a cap.
- **UCP:** anonymous `GET /.well-known/ucp` → 200 `application/json`, absolute URLs from the
  request origin, with `protocol_version`, `services`, `capabilities`, `endpoints` (plus the
  spec's `ucp` envelope), pointing at live UCP REST routes
  (`/ucp/v1/checkout-sessions[...]`) and spec/schema URLs that answer. UCP authority binding
  ties a `dev.ucp.*` schema to `ucp.dev`, so the service schema is the ucp.dev REST OpenAPI and
  the checkout capability schema is the ucp.dev checkout schema, never a URL on this host. Every
  checkout session response carries `ucp.payment_handlers` (required by the official
  `response_checkout_schema`), and each handler's `version` is a `YYYY-MM-DD` date, as
  `payment_handler.json` `response_schema` requires (the x402 generation goes in `config`).
- **Complete safety:** the cart that is priced and settled is the cart frozen when the session
  enters complete; a credit pack in that frozen cart with no agent bearer is 401 before any
  charge, and the session reports only credit that was actually applied to a ledger.
- **ACP:** anonymous `GET /.well-known/acp.json` → 200 `application/json` with
  `protocol {name: acp, version}`, absolute `api_base_url`, non-empty `transports` and
  `capabilities.services`, pointing at live ACP routes (`/acp/v1/checkout_sessions[...]`).
- **Discovery:** both documents are in the ARD catalog, the API Catalog, `llms.txt`,
  `sitemap.xml`, the `host-discovery` skill (with its `index.json` digest), and the OpenAPI
  excluded-routes list (documents and adapter routes).
- **Tests:** integration tests for both documents and an end-to-end create → get → complete
  and create → cancel flow through each adapter; the agent-readiness suite covers both
  documents.

Done when the build is clean, the new and touched test files pass, and no discovery route can
answer 402.

## Checklist

- [x] Design and implement the shared digital-offer and checkout-session primitive (with `[Operation]` contracts + tests)
- [x] Implement UCP checkout adapter endpoints and `GET /.well-known/ucp`
- [x] Implement ACP checkout adapter endpoints and `GET /.well-known/acp.json`
- [x] Register UCP and ACP in ARD, API Catalog, `llms.txt`, `sitemap.xml`, `host-discovery/SKILL.md`, `index.json` digest, and `web-server-open-api-excluded-routes.cs`
- [x] Add end-to-end checkout integration tests and extend agent-readiness integration tests
- [ ] Gates: `./bin/dev build` (0 warnings/0 errors), targeted `./bin/dev test`, `./bin/dev template-smoke`, `ganda repo audit`

## Review

- Round 1: Blocked — open M1, M2, M3
- Fix pass 2026-12-11: M1, M2, M3 addressed (see Results); review round 2 next
- Round 2: Blocked — open M4
- Fix pass 2026-12-11: M4 addressed (see Results); review round 3 next
- Round 3: Done
## Notes

- Scanner validation criteria:
  - `checks.commerce.ucp.status == "pass"`
  - `checks.commerce.acp.status == "pass"`
- Coordinate with `kanban/backlog/118-add-real-domain-showcase-flag-agentic-ai-marketplace-as-in-tree-dogfood-domain.md` so the checkout primitive composes cleanly if a marketplace showcase is enabled later.
- Respect `#if` feature flags (TWA0008 / TWA0010) and verify `./bin/dev template-smoke` passes cleanly.
- Review round 1 (2026-12-11): `review/round-1/merged.md` had open findings M1, M2, and M3. The implement-fix pass the same day addressed them.
- Review round 2 (2026-12-11): `review/round-2/merged.md`. M1, M2, and M3 verified fixed. M4 is open: the UCP payment handler `version` is `"2"`, and the entity schema requires `YYYY-MM-DD`.
- Review round 3 (2026-12-11): `review/round-3/merged.md`. M4 verified fixed. Disposition `review/disposition.md` is clean.

## Session

- Created: 635345 (2026-12-06)
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 360a7f2e-ec26-48c7-ab57-c375e8b7bfd3, max-turns 500, Done — 2026-12-11T14:33:34Z
- Review oracle: grok 4.7, session 01a26586-1d4e-70b1-94f0-b938afeacf5e, effort 3, roster general, turn cap 200, round 1 open (M1 M2 M3) — 2026-12-11
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a26586-1d4e-70b1-94f0-b938afeacf5e, max-turns 200, artifacts general.md, merged.md — 2026-12-11T14:42:36Z
- Implement-fix oracle (round 1 findings): implementer-claude (claude-opus-5-5), fixed M1 M2 M3 — 2026-12-11
- Implement oracle: implement-fix-2 by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session ea9287cc-8713-4915-9ead-5079d341d899, max-turns 500, Done — 2026-12-11T14:49:36Z
- Review oracle round 2: grok 4.7, session 01a26594-d1fe-77b2-9258-b13dc0720ad9, effort 2, roster general, turn cap 120, M4 open — 2026-12-11
- Implement-fix oracle (round 2 findings): implement-fix-3 by implementer-claude (claude-opus-5-5), addressed M4 — 2026-12-11
- Implement oracle: implement-fix-3 by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session acb8db6c-b2be-45c3-8aa4-24743cec5c15, max-turns 500, Done — 2026-12-11T15:01:04Z
- Review oracle round 3: grok 4.7, session 01a2659f-4c2c-7390-b42f-b575caf06045, effort 1, roster general, turn cap 80, disposition clean — 2026-12-11

## Results

Audit fix (2026-12-11). The two checkout test runfiles no longer carry a `#:property NoWarn` line.
Both compile with 0 warnings without it, so the 11 suppressions the `analyzer-suppressions` check
flagged are gone and the baseline is unchanged.

Review round 2 fix (2026-12-11). M4: the UCP x402 payment handler `version` is now the UCP
version date `2026-08-25` instead of `"2"`, because `payment_handler.json` `response_schema`
requires `YYYY-MM-DD`; the x402 generation moved to `config.x402_version` (2). The profile and
every checkout session response carry the same handler. Both test files now assert the date
pattern on each handler `version`.

Review round 1 fixes (2026-12-11). M1: the UCP profile now names the official ucp.dev schemas
(`https://ucp.dev/2026-08-25/services/shopping/rest.openapi.json` for `dev.ucp.shopping`,
`https://ucp.dev/2026-08-25/schemas/shopping/checkout.json` for `dev.ucp.shopping.checkout`), as
UCP authority binding requires; this host's session schema stays served as a plain document and no
`dev.ucp.*` entity points at it. M2: every UCP checkout session response carries
`ucp.payment_handlers` (the x402 handler with the profile's config), which the official
`response_checkout_schema` requires; the error envelope is unchanged. M3: `TryBeginComplete`
freezes the cart in the same lock that moves the session to complete-in-progress; the buyer check,
price, settlement, and stored credit all use that snapshot, a credit pack with no bearer aborts
with 401 before the payment gate, and `CreditsGranted` records only credit actually applied.

The web server now has an agentic checkout primitive for digital offers. It has six anonymous
`[Operation]` contracts under `api/checkout/...`: list offers, create, get, update, complete, and
cancel a checkout session. One `CheckoutService` holds the cart rules, session expiry, the open
session cap, and the payment step. Completing a session goes through the TimeWarp.402
`PaymentGate`: it returns 402 with `PAYMENT-REQUIRED` until a payment signature settles, and 503
when `CheckoutOptions:Enabled` is false. It never returns 402 when payment is off. A credit-pack
line needs an agent bearer (401 before any charge), and settlement credits that agent's ledger.
Two protocol adapters call the same mediator commands. UCP serves the profile at
`GET /.well-known/ucp` (version 2026-08-25), REST routes under `/ucp/v1/checkout-sessions`, and a
local JSON Schema. ACP serves discovery at `GET /.well-known/acp.json` (version 2026-01-30) and
REST routes under `/acp/v1/checkout_sessions`. Both protocols are listed in the API Catalog
linkset, the ARD (`ai-catalog`), `llms.txt`, `sitemap.xml`, the host-discovery skill (with its
`index.json` digest), and the OpenAPI excluded routes. The OpenAPI document shows the 402 and 503
responses on the neutral complete route only. Adapter request bodies are read with a 64 KB cap,
including chunked bodies that have no Content-Length.

### How to validate

Smoke (with `./bin/dev run` up, against the web server origin):

1. `curl -s $ORIGIN/.well-known/ucp | jq '.protocol_version, .services, .capabilities, .endpoints'`
2. `curl -s $ORIGIN/.well-known/acp.json | jq '.protocol, .api_base_url, .transports, .capabilities'`
3. `curl -s $ORIGIN/api/checkout/offers`
4. `curl -s -X POST $ORIGIN/ucp/v1/checkout-sessions -H 'Content-Type: application/json' -d '{"line_items":[{"item":{"id":"tip"},"quantity":1}]}'`, then `POST /ucp/v1/checkout-sessions/{id}/complete` with no payment data.
5. Restart with `CheckoutOptions__Enabled=false` and repeat step 4's complete call.

Expect:

- Steps 1 and 2 return absolute URLs on the request origin (forwarded headers are honored), with `Access-Control-Allow-Origin: *`.
- Step 3 lists `tip` and `metered-api-credit-pack` in USD.
- Step 4 returns 201 with status `ready_for_complete`, then 402 with a `PAYMENT-REQUIRED` header.
- Step 5 returns 503 and never 402. Discovery documents return 200 in both modes.

Gates (each run once on the committed tree):

- `./bin/dev build`: PASS, 0 errors, 0 warnings.
- `./bin/dev regenerate-generated`: ran; `goldens/ingress/WebServerApiRoutePrefixes.g.cs` gained `api/checkout` (committed).
- `./bin/dev deps check`: not run; no package reference changed.
- `./bin/dev test` on the files below (one call, 26 files): PASS, 28 passed, 0 failed. `agentic-checkout-tests.cs` was run again after the last body-read fix: PASS.
  - `source/container-apps/web/features/agentic-checkout/agentic-checkout-tests.cs`: PASS
  - `source/container-apps/web/features/agentic-checkout/checkout-contracts-tests.cs`: PASS
  - `source/container-apps/web/features/tip/submit-tip/submit-tip-tests.cs`: PASS
  - `tests/container-apps/web/web-server-integration-tests/agent-readiness-tests.cs`: PASS (csproj integration test, not a runfile)
  - `tests/container-apps/web/web-server-integration-tests/agent-readiness-commerce-tests.cs`: PASS (csproj integration test, not a runfile)
  - `tests/container-apps/web/web-server-integration-tests/platform/agent-discovery/mcp-endpoint-tests.cs`: PASS
  - `tests/container-apps/web/web-server-integration-tests/platform/agent-discovery/agent-site-search-tests.cs`: PASS
  - `tests/container-apps/web/web-server-integration-tests/open-api-*-tests.cs` (all of them, including the served-route coverage, payment responses, and root tags classes): PASS
- `./bin/dev template-smoke` and `ganda repo audit`: not run in this pass. The host audit step and PR CI own them.
- Screenshots: none. The change has no page, Razor, CSS, or SPA script, and `.timewarp/ganda.jsonc` has no `walkEvidence` globs.

Fix pass gates (review round 1, tree committed after this pass):

- `./bin/dev build`: PASS, 0 errors, 0 warnings.
- `./bin/dev test source/container-apps/web/features/agentic-checkout/agentic-checkout-tests.cs tests/container-apps/web/web-server-integration-tests/agent-readiness-commerce-tests.cs` (one call): PASS, 2 passed, 0 failed.
  - `source/container-apps/web/features/agentic-checkout/agentic-checkout-tests.cs`: PASS (UCP sessions checked against the official required members and `ucp.payment_handlers`; the 401 credit-pack complete leaves the session `ReadyForPayment` with no credit granted)
  - `tests/container-apps/web/web-server-integration-tests/agent-readiness-commerce-tests.cs`: PASS (csproj integration test, run with its partial class `AgentReadiness_.WebServer_Given_`; schema URLs must be the ucp.dev ones, and the local session schema must answer 200)
- `./bin/dev deps check`: not run; no package reference changed.

Fix pass gates (review round 2, M4, tree committed after this pass):

- `./bin/dev build`: PASS, 0 errors, 0 warnings.
- `./bin/dev test source/container-apps/web/features/agentic-checkout/agentic-checkout-tests.cs tests/container-apps/web/web-server-integration-tests/agent-readiness-commerce-tests.cs` (one call): PASS, 2 passed, 0 failed.
  - `source/container-apps/web/features/agentic-checkout/agentic-checkout-tests.cs`: PASS (session `ucp.version` and each payment handler `version` match `^\d{4}-\d{2}-\d{2}$` on the create and completed responses)
  - `tests/container-apps/web/web-server-integration-tests/agent-readiness-commerce-tests.cs`: PASS (csproj integration test; each profile payment handler `version` matches the date pattern)
- `./bin/dev deps check`: not run; no package reference changed.

Fix pass gates (host audit, `analyzer-suppressions`, tree committed after this pass):

- `./bin/dev build`: PASS, 0 errors, 0 warnings.
- `./bin/dev test source/container-apps/web/features/agentic-checkout/checkout-contracts-tests.cs`: PASS, 1 passed, 0 failed.
- `./bin/dev test source/container-apps/web/features/agentic-checkout/agentic-checkout-tests.cs`: PASS, 1 passed, 0 failed.
- `./bin/dev deps check`: not run; no package reference changed.

Follow-up: no test yet covers the bearer path, where a settled credit-pack checkout credits the agent ledger.
Only the 401 path (no bearer) is tested.

Review round 2 (2026-12-11), effort 2, roster general. M1, M2, and M3 verified fixed. M4 is open: each UCP payment handler `version` is `"2"`, and `payment_handler.json` `response_schema` requires `YYYY-MM-DD`. Disposition is not written while M4 is open. Paths: `review/review-framework.md`, `review/round-2/general.md`, `review/round-2/merged.md`. Gates were not re-run. The fix-pass `## Results` block covers the delta. One targeted spec read is named in M4.

Review round 3 (2026-12-11), effort 1, roster general. M1, M2, M3, and M4 are fixed. No new findings. Disposition is clean (0 open, no wontfix). Final counts: bug 4 fixed; suggestion 0; nit 0. Paths: `review/review-framework.md`, `review/round-3/general.md`, `review/round-3/merged.md`, `review/disposition.md`. Gates were not re-run. The round 2 fix-pass block covers the delta. One targeted spec read is named in round 3 M4.

## Learnings

Round 1 misread, corrected in the restatement and the fix: the first restatement treated a session schema served by this host as the UCP schema for `dev.ucp.shopping` and `dev.ucp.shopping.checkout`. The task requires a valid profile per `https://ucp.dev/specification/overview/`, which binds a `dev.ucp.*` schema to the `ucp.dev` origin. Round 2 compared the updated `## Goal (implementer restatement)` with Requirements 1–4. They match. No new misread. Round 3 compared that restatement with Requirements 1–4 again. They still match. No new misread.
