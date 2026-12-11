# Round 2 — merged findings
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
- File: source/container-apps/web/features/agentic-checkout/ucp-checkout-adapter-server.cs:93
- Description: Round 1: both `dev.ucp.*` schemas pointed at this host. Round 2: `dev.ucp.shopping.schema` is the ucp.dev REST OpenAPI and `dev.ucp.shopping.checkout.schema` is the ucp.dev checkout schema. The local session schema is still served and is not named by a `dev.ucp.*` entity. The commerce test requires the ucp.dev URLs and still checks that the local schema returns 200.
- Suggestion: none remaining.
- Source: general
- Disposition notes: Verified in round 2 against the checkout REST binding example and `agent-readiness-commerce-tests.cs`.

### M2 — Severity: bug — Status: fixed
- File: source/container-apps/web/features/agentic-checkout/ucp-checkout-adapter-server.cs:332
- Description: Round 1: session `ucp` omitted `payment_handlers`. Round 2: `SessionEnvelope` adds `payment_handlers` on every session response. The error envelope stays `version` + `status: error` + `capabilities`, which matches the REST error example and `ucp.json` `$defs/error`. The handler version value is M4.
- Suggestion: none remaining for the missing member.
- Source: general
- Disposition notes: Verified in round 2. `ShouldCarryOfficialCheckoutMembers` runs on the create response and the completed response.

### M3 — Severity: bug — Status: fixed
- File: source/container-apps/web/features/agentic-checkout/checkout-service-application.cs:144
- Description: Round 1: the buyer check and `TryBeginComplete` used separate locks, so an update could swap the cart before payment. Round 2: `TryBeginComplete` freezes the cart list in that lock. Buyer check, price, settlement, and `FinishComplete` use the snapshot. A credit pack with no bearer returns 401 before `PaymentGate` and `AbortComplete` restores `ReadyForPayment`. `CreditsGranted` records only credit after `ApplyAsync` returns.
- Suggestion: none remaining.
- Source: general
- Disposition notes: Verified in round 2. `ReplaceLines` replaces the list reference, so the frozen list cannot be mutated in place. The 401 test reads `ReadyForPayment` and `creditsGranted` 0.

### M4 — Severity: bug — Status: fixed
- File: source/container-apps/web/features/agentic-checkout/ucp-checkout-adapter-server.cs:144
- Description: `PaymentHandlers` sets `version` to `"2"`. The profile and every session response publish that object. `response_checkout_schema` items must match `payment_handler.json` `response_schema`, whose entity `version` pattern is `^\d{4}-\d{2}-\d{2}$`. `"2"` fails it. REST examples and the schema-authoring guide use a date (`2026-08-25`). The new assertion only checks that the version is non-empty.
- Suggestion: Set the handler `version` to `2026-08-25`. Keep the x402 generation in `config` if it still needs to be recorded. Assert the date pattern in `ShouldCarryOfficialCheckoutMembers`.
- Source: general
- Disposition notes: Implement-fix-3 (2026-12-11): handler `version` is `Version` (`2026-08-25`); the x402 generation is `config.x402_version` (2). `ShouldCarryOfficialCheckoutMembers` and `ShouldBeUcpProfile` assert `^\d{4}-\d{2}-\d{2}$` on each handler `version`. Awaiting round 3 verification.

## Duplicates / conflicts

- M2 and M4 share `PaymentHandlers`. M2 is the missing member. M4 is the version value inside that member. They stay separate.

## Evidence

The review prompt listed no screenshots under `evidence/`. This task folder has no `evidence/` directory and no image files. No screenshot was viewed.

## Goal restatement

The updated `## Goal (implementer restatement)` matches Requirements 1–4. The round 1 misread (a host URL as the `dev.ucp.*` schema, and a session envelope without `payment_handlers`) is corrected in that restatement. No new misread.

## Recorded gates

The fix-pass block in `## Results` records `./bin/dev build` (0 errors, 0 warnings) and one `./bin/dev test` call for `agentic-checkout-tests.cs` and `agent-readiness-commerce-tests.cs` (2 passed, 0 failed). Those two files cover the six product files in the delta. `./bin/dev deps check` is recorded as skipped because no package reference changed. `template-smoke` and `ganda repo audit` stay on PR CI and the host audit node, as in round 1. No gate was re-run. The only out-of-tree reads were the four ucp.dev pages named in M4.
