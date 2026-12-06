# MPP Machine Payment Protocol discovery and 402 rail alongside TimeWarp 402

## Description

Add **Machine Payment Protocol (MPP — `https://mpp.dev`)** OpenAPI payment discovery and HTTP `402` rail support alongside `TimeWarp.402` in `timewarp-architecture`, so AI agents speaking Stripe/Tempo/Lightning MPP can discover and pay for metered endpoints automatically and `checks.commerce.mpp` passes honestly on `isitagentready.com`.

## Propagation

likely

## Parent

575

## Depends on

- 575-001

## Requirements

1. **Root `/openapi.json` discovery route:**
   - Expose anonymous `GET /openapi.json` on `web-server` returning HTTP `200` with the same OpenAPI v1 JSON document as `/openapi/v1.json` (never HTTP `402`), keeping `/openapi/v1.json` intact for existing clients and Scalar.
2. **Code-generated `x-payment-info` OpenAPI extensions (`draft-payment-discovery-00`):**
   - Attach MPP `x-payment-info` extensions dynamically via OpenAPI document/operation transformer (from endpoint/payment configuration — never hand-maintained JSON) on payable operations (`/api/tip`, `/api`, `/api/demo/metered-capability`).
   - Each `x-payment-info` declares:
     - `intent` (`"charge"` or `"session"`)
     - `method` (only payment methods actually configured/supported by the app's MPP rail, e.g., `tempo`, `stripe`, `lightning`, `card`)
     - `amount` (and optional `currency`, `description`)
   - Optionally emit top-level `x-service-info` with service categories derived from brand/app metadata.
3. **Honest MPP HTTP `402` rail support:**
   - Extend `TimeWarp.402` (or add a clean MPP payment rail adapter beside x402) so payable endpoints support MPP `402` challenge/credential verification for the configured `method`(s) without breaking existing x402 v2 `PAYMENT-REQUIRED` headers and `/platform/v2/x402/discovery/resources`.
   - Preserve the existing safety invariant: free and discovery routes never return `402`; disabled or unconfigured payment rails return `503` on paid routes.
4. **Discovery docs and tests:**
   - Update `llms.txt`, `auth.md`, `/.well-known/api-catalog`, `host-discovery/SKILL.md` (+ `index.json` digest), and `web-server-open-api-excluded-routes.cs` as needed.
   - Add unit + integration tests verifying `/openapi.json` returns `200`, `x-payment-info` is present and valid on payable ops only, x402 headers remain intact, and disabled config returns `503`.
   - Extend the agent-readiness integration test suite from `575-001`.

## Checklist

- [ ] Map `GET /openapi.json` serving the OpenAPI v1 document (never 402)
- [ ] Emit `x-payment-info` (and `x-service-info`) dynamically on payable operations from payment configuration
- [ ] Implement MPP HTTP 402 challenge/verification rail alongside x402 (preserving x402 v2 + 503-when-disabled behavior)
- [ ] Update `llms.txt`, `auth.md`, `host-discovery/SKILL.md`, and `index.json` digest
- [ ] Add unit + integration tests and extend agent-readiness integration tests
- [ ] Gates: `./bin/dev build` (0 warnings/0 errors), targeted `./bin/dev test`, `./bin/dev template-smoke`, `ganda repo audit`

## Notes

- Scanner validation criteria: `checks.commerce.mpp.status == "pass"`.
- Spec references: `https://mpp.dev` and `https://paymentauth.org/draft-payment-discovery-00.txt`.
- Coordinate with `kanban/backlog/309-bring-x402-pay-per-call-into-timewarp-architecture/task.md` (which tracks multi-rail Lightning/Cardano parity) so payment rail abstractions stay unified.

## Session

- Created: 635345 (2026-12-06)
