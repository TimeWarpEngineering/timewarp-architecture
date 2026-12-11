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
  (`/ucp/v1/checkout-sessions[...]`) and spec/schema URLs that answer.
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

## Notes

- Scanner validation criteria:
  - `checks.commerce.ucp.status == "pass"`
  - `checks.commerce.acp.status == "pass"`
- Coordinate with `kanban/backlog/118-add-real-domain-showcase-flag-agentic-ai-marketplace-as-in-tree-dogfood-domain.md` so the checkout primitive composes cleanly if a marketplace showcase is enabled later.
- Respect `#if` feature flags (TWA0008 / TWA0010) and verify `./bin/dev template-smoke` passes cleanly.

## Session

- Created: 635345 (2026-12-06)
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 360a7f2e-ec26-48c7-ab57-c375e8b7bfd3, max-turns 500, Done — 2026-12-11T14:33:34Z

## Results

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

Follow-up: no test yet covers the bearer path, where a settled credit-pack checkout credits the agent ledger.
Only the 401 path (no bearer) is tested.
