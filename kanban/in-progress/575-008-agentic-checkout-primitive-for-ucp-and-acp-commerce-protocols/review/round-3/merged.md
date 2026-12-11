# Round 3 — merged findings
**Date:** 2026-12-11
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 4 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues

### M1 — Severity: bug — Status: fixed
- File: source/container-apps/web/features/agentic-checkout/ucp-checkout-adapter-server.cs:95
- Description: Round 1 finding, verified fixed in round 2. `dev.ucp.shopping.schema` is the ucp.dev REST OpenAPI and `dev.ucp.shopping.checkout.schema` is the ucp.dev checkout schema. This round did not reopen it. The delta does not change those URLs.
- Suggestion: none remaining.
- Source: general
- Disposition notes: Verified in round 2. Unchanged in the round 3 delta.

### M2 — Severity: bug — Status: fixed
- File: source/container-apps/web/features/agentic-checkout/ucp-checkout-adapter-server.cs:335
- Description: Round 1 finding, verified fixed in round 2. `SessionEnvelope` includes `payment_handlers`. The error envelope stays `version`, `status: error`, and `capabilities`. This round did not reopen it.
- Suggestion: none remaining.
- Source: general
- Disposition notes: Verified in round 2. The round 3 delta keeps `payment_handlers` on the session envelope.

### M3 — Severity: bug — Status: fixed
- File: source/container-apps/web/features/agentic-checkout/checkout-service-application.cs:144
- Description: Round 1 finding, verified fixed in round 2. `TryBeginComplete` freezes the cart under the complete lock. This round did not reopen it. The delta does not touch that file.
- Suggestion: none remaining.
- Source: general
- Disposition notes: Verified in round 2. Out of the round 3 delta.

### M4 — Severity: bug — Status: fixed
- File: source/container-apps/web/features/agentic-checkout/ucp-checkout-adapter-server.cs:146
- Description: Round 2: `PaymentHandlers` set `version` to `"2"`, which fails the entity pattern `^\d{4}-\d{2}-\d{2}$`. Round 3: `version` is `Version` (`2026-08-25`). The x402 generation is `config.x402_version` (2). The profile and every session response publish that object. `ShouldCarryOfficialCheckoutMembers` and `ShouldBeUcpProfile` assert the date pattern on each handler `version`.
- Suggestion: none remaining.
- Source: general
- Disposition notes: Verified in round 3 against `ucp.json` entity `version` and `config.additionalProperties: true`.

## Duplicates / conflicts

- None this round. M2 and M4 still share `PaymentHandlers`. M2 is the missing member. M4 is the version value. Both are fixed.

## Evidence

The review prompt listed no screenshots under `evidence/`. This task folder has no `evidence/` directory and no image files. No screenshot was viewed.

## Goal restatement

The updated `## Goal (implementer restatement)` matches Requirements 1–4. It now states that each payment handler `version` is a `YYYY-MM-DD` date and that the x402 generation lives in `config`, which is the round 2 correction and matches the spec the task cites. No new misread.

## Recorded gates

The round 2 fix-pass block in `## Results` records `./bin/dev build` (0 errors, 0 warnings) and one `./bin/dev test` call for `agentic-checkout-tests.cs` and `agent-readiness-commerce-tests.cs` (2 passed, 0 failed). Those two files plus `ucp-checkout-adapter-server.cs` are the product files in the delta. `./bin/dev deps check` is recorded as skipped because no package reference changed. `template-smoke` and `ganda repo audit` stay on PR CI and the host audit node. No gate was re-run. The only out-of-tree reads were `https://ucp.dev/2026-08-25/schemas/ucp.json` and `https://ucp.dev/2026-08-25/schemas/payment_handler.json`, named under M4.
