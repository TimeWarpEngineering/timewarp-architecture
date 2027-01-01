# RFC: Fiat / Stripe SaaS Billing Alongside TimeWarp.402

## Description

Commercial SaaS applications generated from `timewarp-architecture` frequently serve two complementary payment models: human and organizational customers paying in fiat currency through recurring subscriptions (flat, tiered, or seat/unit-metered), hosted checkout, and self-service billing portals, alongside autonomous agents and programmatic callers paying per request or purchasing prepaid credit packs via HTTP 402.

Today `timewarp-architecture` ships agentic HTTP-402 and prepaid credit infrastructure, with zero fiat or Stripe SaaS billing:

- `source/libraries/timewarp-402/` (packed as `TimeWarp.402` in `Directory.Packages.props`) — HTTP 402 / x402 (USDC) and MPP (Lightning / NWC NIP-47) payment gating (`gate/payment-gate.cs`), prepaid credit ledger abstraction (`ledger/i-credit-ledger.cs`, `in-memory-credit-ledger.cs`), and payment reference deduplication (`mpp/i-payment-reference-store.cs`).
- `source/container-apps/web/platform/payment/` (`http-payment-http-context-server.cs`, `open-api-payment-responses-server.cs`, `open-api-mpp-payment-info-server.cs`, `credit-merge-step-application.cs`) and `source/container-apps/web/projects/web-server/web-server-payment-services.cs`.
- `source/container-apps/web/platform/postgres/` (`credit-balance-domain.cs`, `credit-debit-domain.cs`, `credit-receipt-domain.cs`, `consumed-payment-reference-domain.cs`, `ef-credit-ledger-infrastructure.cs`, `ef-payment-reference-store-infrastructure.cs`) and `source/container-apps/web/features/agentic-checkout/credit-pack-checkout-tests.cs`.
- Zero Stripe checkout, subscription state management, webhook ingestion, customer billing portal, or fiat refund support exists in `source/` or `Directory.Packages.props`.

This RFC designs from first principles an opt-in fiat / Stripe SaaS billing architecture that coexists cleanly with `TimeWarp.402`:

1. **Stripe Checkout & Subscriptions:** Flat-rate, tiered, and quantity-based (per-seat / per-unit) plans, plus optional fiat credit-pack top-ups into `ICreditLedger`.
2. **Idempotent Stripe webhook ingestion:** Cryptographically verified, replay-safe, out-of-order-resilient webhook processing and state reconciliation.
3. **Customer Billing Portal:** Self-service plan changes, payment-method updates, invoice access, and cancellation flows.
4. **Refunds & guarantee lifecycle hooks:** Policy-driven trial, grace-period, and refund / guarantee revocation hooks.
5. **Consolidated parent-child & optional Stripe Connect boundaries:** Clean extension seams for hierarchical customer billing or platform payouts without complicating single-account SaaS apps.

## Propagation

likely

## Open decisions for RFC ballot

Resolve the following numbered architectural decisions in `rfc/rfc.md` using `tw-rfc-ballot` (`ganda task work 727 --routine rfc`):

1. **Decision 1 — Module and package boundary vs `TimeWarp.402`:**
   - Decide whether fiat/Stripe capabilities live in a sibling library and platform module (keeping `TimeWarp.402` focused strictly on HTTP 402 / x402 / MPP protocols) and where shared entitlement or credit-grant abstractions belong.
2. **Decision 2 — Official `Stripe.net` NuGet SDK vs lean typed `HttpClient` REST client:**
   - Compare adopting `Stripe.net` in `Directory.Packages.props` against a focused typed `HttpClient` + source-generated `System.Text.Json` contract layer and HMAC-SHA256 `Stripe-Signature` verifier across `.NET 11` trimming/AOT readiness, dependency surface, Stripe API-version pinning, and deterministic Jaribu testing.
3. **Decision 3 — Unified entitlement, subscription, and credit-ledger model across fiat and `TimeWarp.402`:**
   - Define how product features query plan entitlements, quotas, and prepaid credits uniformly regardless of payment rail, including principal-merge handling alongside `credit-merge-step-application.cs` and billing ownership by either an individual `PrincipalId` or a tenant/organization entity.
4. **Decision 4 — Webhook idempotency, out-of-order convergence, and drift reconciliation:**
   - Compare event-log deduplication + Stripe resource snapshot fetch/projection vs ordered state-machine transitions when webhooks arrive out of order or race browser post-checkout redirects, and define operator/background reconciliation for missed webhooks.
5. **Decision 5 — Refund / guarantee hooks and consolidated parent-child / Stripe Connect seam:**
   - Define clean domain lifecycle states and policy hooks for trials, past-due dunning, refund guarantees, and optional parent-pays-for-children or Stripe Connect flows.
6. **Decision 6 — Opt-in `.template.config/template.json` flag and local Aspire / CI verification:**
   - Decide template symbol boundaries, `SmokeNoPostgres` behavior, and deterministic offline Jaribu webhook/checkout test harnesses vs optional local `stripe listen` developer tooling.

## Requirements

- Author `rfc/rfc.md` under this task folder following `tw-rfc-ballot` (`ganda task work 727 --routine rfc`):
  - Ground an evidence matrix in `source/libraries/timewarp-402/`, `source/container-apps/web/platform/payment/`, `platform/postgres/`, `features/agentic-checkout/`, `Directory.Packages.props`, and `.template.config/template.json`.
  - Separate objective invariants (PCI scope minimization via hosted Checkout/Portal, mandatory webhook signature & timestamp verification, zero regression to `TimeWarp.402`) from Decisions 1–6.
  - Present first-principles options, trade-offs, and an author lean for each decision.
  - Collect independent multi-reviewer ballots (including an adversarial reviewer) under `## Reviewer opinions`, re-verify falsifiable claims against the codebase, and complete the tally table.
- Fold accepted decisions into authoritative artifacts on this host task (Design regions, skill/ADR guidance, or foundational contracts as appropriate, plus child implementation tasks created via `ganda kanban reserve --parent 727 --title "..."` with `Lands-with: 727` for multi-slice implementation — never a separate "Apply RFC resolutions" task).
- Record ballot outcomes, child task breakdown / deferrals, and validation steps in `work.md` (`## Results`).

## Out of scope

- Raw card-number (PAN) handling on application servers (card entry remains delegated to Stripe-hosted surfaces).
- Additional fiat payment processors (Adyen, Braintree, Paddle) in the initial design.
- Double-entry general-ledger ERP accounting beyond billing events and Stripe Tax hooks.

## Checklist

- [x] Verify evidence matrix in `rfc/rfc.md` against `source/libraries/timewarp-402/`, `source/container-apps/web/platform/payment/`, `platform/postgres/`, and `features/agentic-checkout/`
- [x] Separate objective security/protocol invariants from numbered Decisions 1–6 with first-principles options, trade-offs, and author leans in `rfc/rfc.md`
- [x] Collect independent multi-reviewer ballots (including adversarial review) in `rfc/rfc.md` and re-verify falsifiable claims against the repo
- [x] Complete tally table and resolve any dissent in `rfc/rfc.md`
- [x] Fold accepted decisions into authoritative artifacts on this task and reserve child implementation tasks (`ganda kanban reserve --parent 727 --title "..."`) where implementation spans multiple slices
- [x] Record summary, child task breakdown / deferrals, and validation commands in `work.md` (`## Results`)

## Notes

- Existing HTTP-402 & credit ledger paths: `source/libraries/timewarp-402/`, `source/container-apps/web/platform/payment/`, `source/container-apps/web/platform/postgres/ef-credit-ledger-infrastructure.cs`, and `source/container-apps/web/features/agentic-checkout/credit-pack-checkout-tests.cs`.
- Coordinate customer/subscription ownership abstractions with the Opt-In Multi-Tenancy RFC so billing subjects work cleanly for both single-principal and organization-scoped apps.

## Session

- Created: adb1dba7-bdb0-4920-b8b2-4a261e622d90 (2026-12-31)
