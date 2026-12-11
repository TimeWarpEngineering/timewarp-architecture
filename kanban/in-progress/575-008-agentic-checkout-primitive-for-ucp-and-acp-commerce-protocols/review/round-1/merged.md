# Round 1 — merged findings
**Date:** 2026-12-11
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 3 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues

### M1 — Severity: bug — Status: fixed
- File: source/container-apps/web/features/agentic-checkout/ucp-checkout-adapter-server.cs:74
- Description: `RenderProfile` sets both `dev.ucp.shopping` and `dev.ucp.shopping.checkout` `schema` to this host's `/ucp/v1/schemas/checkout-session.json`. UCP authority binding (overview, fetched 2026-12-11) requires a `dev.ucp.*` schema origin of `ucp.dev` (or a label-aligned subdomain). A conformant platform must reject both entities and not call checkout. The service schema is also the wrong document: the REST binding example uses `https://ucp.dev/2026-08-25/services/shopping/rest.openapi.json`, and the capability schema is `https://ucp.dev/2026-08-25/schemas/shopping/checkout.json` (fetched; it answers). `agent-readiness-commerce-tests.cs` lines 77 and 82 require the local URL, so the suite cannot see the rejection.
- Suggestion: Point `dev.ucp.shopping.schema` at the ucp.dev REST OpenAPI and `dev.ucp.shopping.checkout.schema` at the ucp.dev checkout schema. Keep a locally served schema only on an entity whose name is the reversed request host, not under `dev.ucp.*`. Update the commerce assertions to require those ucp.dev schema URLs, and keep a separate check that any local schema URL this host still publishes returns 200.
- Source: general
- Disposition notes: Fixed: profile names the ucp.dev REST OpenAPI and checkout schema; commerce test requires them (host ucp.dev) and still checks the local session schema answers 200.

### M2 — Severity: bug — Status: fixed
- File: source/container-apps/web/features/agentic-checkout/ucp-checkout-adapter-server.cs:320
- Description: Checkout responses build `ucp` with `version` and `capabilities` only (`Envelope`). The official checkout schema refs `response_checkout_schema`, which requires `payment_handlers`. Every session this adapter returns is invalid against `dev.ucp.shopping.checkout` at version `2026-08-25`. The profile document includes `ucp.payment_handlers`; the session object does not. `ShouldCarrySchemaRequiredMembersAsync` checks the host schema, whose `ucp.required` list omits `payment_handlers`.
- Suggestion: Put `payment_handlers` on every checkout response `ucp` object (handler id, version, and the x402 config the profile already publishes). Assert that member in the UCP adapter test against the official required list, not only against `UcpCheckoutSchema.Json`.
- Source: general
- Disposition notes: Fixed: SessionEnvelope adds payment_handlers (PaymentHandlers from CheckoutOptions) to every session response; the UCP adapter test checks the official required list and each handler's id and version.

### M3 — Severity: bug — Status: fixed
- File: source/container-apps/web/features/agentic-checkout/checkout-service-application.cs:146
- Description: `CompleteAsync` decides whether a buyer is required from `CurrentLines`, then calls `TryBeginComplete` under a separate lock. A concurrent `Update` can replace the cart while it is still `ReadyForPayment`. `PayAsync` settles the cart it finds after that swap. `SettleAsync` skips the ledger credit when `buyerPrincipalId` is null, but `FinishComplete` still stores that cart's `credits`. A complete that started on a tip-only cart can finish a credit pack with no agent bearer, report `CreditsGranted`, and take payment. The design says there is no charge without an owner for the credit. The 401 test covers only a cart that already holds the pack when the call starts.
- Suggestion: Freeze the lines in the same lock as `TryBeginComplete`. If that frozen cart has `CreditAmount > 0` and there is no buyer, abort and return 401 before `PaymentGate`. Price, settle, and `FinishComplete` from that snapshot, and store only credits `ApplyAsync` actually applied.
- Source: general
- Disposition notes: Fixed: TryBeginComplete(out frozenLines) freezes the cart in the same lock; buyer check, price, settle, and FinishComplete use the snapshot; 401 aborts before PaymentGate; CreditsGranted records only applied credit. Test checks the 401 leaves the session ReadyForPayment with no credit.

## Duplicates / conflicts

- No overlap. M1 is the profile schema host. M2 is the checkout response envelope. M3 is the in-memory lifecycle.

## Evidence

No screenshots were listed in the review prompt, and the task kitchen has no `evidence/` images. `## Results` records "Screenshots: none" because the change has no page, Razor, CSS, or SPA script. None were viewed.
