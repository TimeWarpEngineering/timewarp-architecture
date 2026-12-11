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

- [ ] Design and implement the shared digital-offer and checkout-session primitive (with `[Operation]` contracts + tests)
- [ ] Implement UCP checkout adapter endpoints and `GET /.well-known/ucp`
- [ ] Implement ACP checkout adapter endpoints and `GET /.well-known/acp.json`
- [ ] Register UCP and ACP in ARD, API Catalog, `llms.txt`, `sitemap.xml`, `host-discovery/SKILL.md`, `index.json` digest, and `web-server-open-api-excluded-routes.cs`
- [ ] Add end-to-end checkout integration tests and extend agent-readiness integration tests
- [ ] Gates: `./bin/dev build` (0 warnings/0 errors), targeted `./bin/dev test`, `./bin/dev template-smoke`, `ganda repo audit`

## Notes

- Scanner validation criteria:
  - `checks.commerce.ucp.status == "pass"`
  - `checks.commerce.acp.status == "pass"`
- Coordinate with `kanban/backlog/118-add-real-domain-showcase-flag-agentic-ai-marketplace-as-in-tree-dogfood-domain.md` so the checkout primitive composes cleanly if a marketplace showcase is enabled later.
- Respect `#if` feature flags (TWA0008 / TWA0010) and verify `./bin/dev template-smoke` passes cleanly.

## Session

- Created: 635345 (2026-12-06)
