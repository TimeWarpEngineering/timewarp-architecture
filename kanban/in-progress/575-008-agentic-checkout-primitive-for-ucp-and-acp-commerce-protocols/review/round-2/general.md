# Round 2 — general
**Date:** 2026-12-11
**Scope reviewed:** fix delta `ec7b0e152..baf993a36` (product files in that commit) and the updated `## Results` / `### How to validate`. Prior findings M1, M2, and M3. Compared `## Goal (implementer restatement)` with Requirements 1–4.

## Summary

The fix points `dev.ucp.shopping` and `dev.ucp.shopping.checkout` at the ucp.dev REST OpenAPI and checkout schema, adds `ucp.payment_handlers` on every UCP session response, and freezes the cart inside `TryBeginComplete`. M1 and M3 match the round 1 suggestions. M2's missing member is present, and the error envelope still omits it, which matches the UCP error example. The handler object that was copied onto the session uses `version` `"2"`. `payment_handler.json` `response_schema` requires the entity version pattern `YYYY-MM-DD`, so a strict check of `response_checkout_schema` still rejects the session. The new test only checks that the version string is non-empty. Build, test, and audit were not re-run. The fix-pass record covers the six product files in the delta.

## Resolved prior

### M1 — fixed
`RenderProfile` sets `dev.ucp.shopping.schema` to `https://ucp.dev/2026-08-25/services/shopping/rest.openapi.json` and `dev.ucp.shopping.checkout.schema` to `https://ucp.dev/2026-08-25/schemas/shopping/checkout.json`. Those are the URLs in the checkout REST binding example. No `dev.ucp.*` entity points at `/ucp/v1/schemas/checkout-session.json`. `agent-readiness-commerce-tests.cs` requires the ucp.dev URLs and host `ucp.dev`, and still checks that the local session schema returns 200.

### M2 — fixed
`Session` builds `ucp` with `SessionEnvelope`, which includes `payment_handlers`. Create and complete responses are both asserted. `Error` still uses `ErrorEnvelope` (`version`, `status: error`, `capabilities`) and does not include `payment_handlers`. The checkout REST error example and `ucp.json` `$defs/error` match that shape. The handler value itself is M4.

### M3 — fixed
`TryBeginComplete` captures `Lines` under the same lock that moves the session to `CompleteInProgress`. `ReplaceLines` assigns a new list, so the captured list stays the cart that was frozen. The buyer check, `PayAsync` total, `SettleAsync` credit sum, and `FinishComplete` all use that snapshot. A credit pack with no buyer returns 401 before `PaymentGate`, and `finally` calls `AbortComplete`, which returns only `CompleteInProgress` to `ReadyForPayment`. `FinishComplete` sets `Completed` first, so the success path is left completed. `CreditsGranted` is set from `creditsApplied`, which stays 0 unless `ApplyAsync` returns. The 401 test reads the session back as `ReadyForPayment` with `creditsGranted` 0.

## Issues

### Issue 1 — Severity: bug
- File: source/container-apps/web/features/agentic-checkout/ucp-checkout-adapter-server.cs:144
- Description: `PaymentHandlers` sets each handler's `version` to `"2"`. `SessionEnvelope` (line 332) and the profile (line 120) both publish that object. `response_checkout_schema` in `https://ucp.dev/2026-08-25/schemas/ucp.json` requires `payment_handlers` whose items match `https://ucp.dev/2026-08-25/schemas/payment_handler.json#/$defs/response_schema`. That schema includes the entity `version` pattern `^\d{4}-\d{2}-\d{2}$`. `"2"` fails it. The checkout REST binding examples use `"2026-08-25"` on every handler. The UCP schema-authoring guide states the same date format for payment handlers. The profile's business handler fails the same pattern. `ShouldCarryOfficialCheckoutMembers` (agentic-checkout-tests.cs:349) only requires a non-empty version, so the suite cannot see the rejection. Targeted check, no build or test: those three ucp.dev documents and `https://ucp.dev/specification/shopping/checkout/rest/`, fetched 2026-12-11, to verify the M2 handler against `response_schema`.
- Suggestion: Set the handler `version` to `2026-08-25` (the checkout entity version). Keep the x402 generation in `config` if it still needs to be recorded. Assert the date pattern in `ShouldCarryOfficialCheckoutMembers`.
- Status: open
