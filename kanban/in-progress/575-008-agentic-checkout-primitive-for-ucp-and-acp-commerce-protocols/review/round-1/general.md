# Round 1 — general
**Date:** 2026-12-11
**Scope reviewed:** branch `task/575-008-agentic-checkout-primitive-for-ucp-and-acp` vs `master`. Shared checkout primitive, UCP and ACP adapters, discovery registration, and the recorded `## Results`.

## Summary

The slice is a real in-memory checkout for two digital offers, with neutral `api/checkout` contracts and thin UCP and ACP adapters. Discovery registration, OpenAPI exclusion, the 402/503 split, and the recorded test list match the task. Two UCP conformance holes remain, and the credit-pack buyer check is not atomic with the cart that gets paid. Build, test, and audit were not re-run; the implementer's recorded gates cover the files they name, and template-smoke and `ganda repo audit` are left to CI and the host audit node.

## Issues

### Issue 1 — Severity: bug
- File: source/container-apps/web/features/agentic-checkout/ucp-checkout-adapter-server.cs:74
- Description: `RenderProfile` sets both `dev.ucp.shopping` and `dev.ucp.shopping.checkout` `schema` to this host's `/ucp/v1/schemas/checkout-session.json`. The UCP overview (authority binding, fetched 2026-12-11) says a platform must reject an entity whose `schema` origin does not match the name: `dev.ucp.*` binds only to host `ucp.dev` (or a label-aligned subdomain). A conformant platform will not fetch that local schema and will treat the service and the checkout capability as absent. The same URL is also the wrong document for the service: the REST binding example uses the OpenAPI at `https://ucp.dev/2026-08-25/services/shopping/rest.openapi.json`, and the capability schema is `https://ucp.dev/2026-08-25/schemas/shopping/checkout.json` (fetched; it answers). `agent-readiness-commerce-tests.cs` locks the local URL in at lines 77 and 82, so the suite cannot see the rejection.
- Suggestion: Point `dev.ucp.shopping.schema` at the ucp.dev REST OpenAPI and `dev.ucp.shopping.checkout.schema` at the ucp.dev checkout schema. Keep a locally served schema only on an entity whose name is the reversed request host, not under `dev.ucp.*`. Update the commerce assertions to require those ucp.dev schema URLs, and keep a separate check that any local schema URL this host still publishes returns 200.
- Status: open

### Issue 2 — Severity: bug
- File: source/container-apps/web/features/agentic-checkout/ucp-checkout-adapter-server.cs:320
- Description: Checkout responses build `ucp` with `version` and `capabilities` only (`Envelope`). The official checkout schema refs `response_checkout_schema` in `https://ucp.dev/2026-08-25/schemas/ucp.json`, and that definition requires `payment_handlers`. Every session this adapter returns is invalid against the schema for `dev.ucp.shopping.checkout` at version `2026-08-25`. The profile document does include `ucp.payment_handlers`; the session object does not. `ShouldCarrySchemaRequiredMembersAsync` checks the host's own schema, whose `ucp.required` list omits `payment_handlers`, so the gap is not tested.
- Suggestion: Put `payment_handlers` on every checkout response `ucp` object, using the response shape from `payment_handler.json` `response_schema` (at least the handler id, version, and the x402 config the profile already publishes). Assert that member in the UCP adapter test against the official required list, not only against `UcpCheckoutSchema.Json`.
- Status: open

### Issue 3 — Severity: bug
- File: source/container-apps/web/features/agentic-checkout/checkout-service-application.cs:146
- Description: `CompleteAsync` decides whether a buyer is required from `CurrentLines`, then later calls `TryBeginComplete` under a separate lock. `Update` can `ReplaceLines` in that gap, because the session is still `ReadyForPayment`. `PayAsync` then prices and settles whatever the cart is after the swap. `SettleAsync` credits the ledger only when `buyerPrincipalId` is set, but `FinishComplete` still stores `credits` from the paid lines. A complete that started on a tip-only cart can therefore finish a credit pack with no agent bearer, record `CreditsGranted` as if the ledger was credited, and take payment. The design says there is no charge without an owner for the credit. The 401 test covers only a cart that already holds the pack at the start of the call.
- Suggestion: Freeze the lines in the same lock as `TryBeginComplete`. If that frozen cart has `CreditAmount > 0` and there is no buyer, abort and return 401 before `PaymentGate`. Price, settle, and `FinishComplete` from that same snapshot, and store only credits `ApplyAsync` actually applied.
- Status: open
