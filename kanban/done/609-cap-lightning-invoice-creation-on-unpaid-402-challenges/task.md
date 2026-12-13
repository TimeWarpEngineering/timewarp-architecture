# Cap Lightning invoice creation on unpaid 402 challenges

## Description

Since 575-009 (PR #812), every unpaid call to a Lightning-enabled paid route (`/api/tip`
and its `/api` alias, `/api/demo/metered-capability`) makes a real BOLT11 invoice on the
operator's Alby Hub through NWC before the 402 goes out. `/api/tip` is anonymous. The only
bound today is the `PaymentChallenge` abuse window (30 per 60 s per remote IP,
`platform/abuse/abuse-rate-limit-options-application.cs`), which was sized when a 402 body
was cheap. Anyone can drive wallet invoice creation at that rate, and each one is a Nostr
round trip of up to `InvoiceTimeoutSeconds` (8 s) holding a request open.

This task puts a separate, tighter cap on invoice creation. When the cap is hit, the 402
still goes out with the x402 and `evm` challenges and simply leaves out `lightning`, the
same degrade path 575-009 already uses when the wallet is down. Paying clients are never
blocked: a retry that carries a credential never makes an invoice (575-009 builds MPP
challenges only for a 402 outcome).

## Requirements

1. **Invoice limiter options** in `AbuseRateLimitOptions` (new `LightningInvoice` key):
   - a per-partition sliding window, default 5 per 60 s;
   - a process-wide concurrency cap on in-flight `make_invoice` calls, default 4, with no
     queue (a call that cannot get a slot skips Lightning at once).
   `Enabled = false` turns both off, as for the other windows. Validator ranges like the
   existing ones.
2. **Enforce at invoice time, not route time.** The check sits where the `lightning`
   method issues its per-challenge request (`IssueRequestAsync` path), so only calls that
   would create an invoice count. A denied slot means "no `lightning` challenge on this
   402", never a 429 or a 503.
3. **Partition** by the same remote-IP key the abuse module uses. The Design region must
   say that behind a shared ingress without trusted forwarded headers all clients share
   one partition, so the window then acts as a global cap (acceptable, same posture as
   104-015).
4. **Discovery unchanged:** `x-payment-info` keeps listing the `lightning` offer; the 402
   challenge is authoritative (draft-payment-discovery-01).
5. **Log** a skipped invoice at Information with the reason (window or concurrency), never
   the NWC connection.

## Goal (implementer restatement)

An unpaid call to a Lightning-enabled paid route must not let anyone drive the operator's
wallet to create invoices at the 402 challenge rate. Add a second, tighter limit that applies
only at the moment the `lightning` method would ask the wallet for an invoice.

Acceptance:

- `AbuseRateLimitOptions:LightningInvoice` binds a per-client sliding window (default 5 per
  60 s) and a process-wide in-flight cap (default 4, no queue); the validator rejects
  non-positive values; `Enabled = false` turns both off.
- The check wraps the lightning method's `IssueRequestAsync`. A denied window permit or
  concurrency slot returns no lightning request, so the 402 still goes out with x402 and
  `evm`. Never a 429 or 503. A denied concurrency slot returns at once (no waiting).
- The window partition is the abuse module's remote-IP key, and the Design regions say a
  shared ingress without trusted forwarded headers makes it one global partition.
- Paying retries carry a credential and never reach the limiter (proved by a test).
- `x-payment-info` still lists the `lightning` offer, and discovery makes no invoice.
- A skipped invoice logs at Information with the reason (window or concurrency) and never the
  NWC connection.

## Checklist

- [x] `LightningInvoice` options + validator, defaults 5 / 60 s window and 4 concurrent
- [x] Limiter at the invoice issue point; denied → 402 without `lightning`, other challenges intact
- [x] Paying retries never touch the limiter (test)
- [x] Design regions: abuse options and the lightning method name the cap and the shared-partition caveat
- [x] Tests: window exhaustion drops `lightning` only; concurrency cap with a slow fake wallet drops `lightning` without waiting; `Enabled=false` lifts both; `/openapi.json` offers unchanged
- [x] Gates: `./bin/dev build`, targeted `./bin/dev test` (template-smoke runs in PR CI; `ganda repo audit` is the walk's host audit step)

## Depends on

- 608

## Review

- Round 1: Done

## Notes

- Found in 575-009's Results (PR #812); Steven asked to file it 2026-12-13.
- Depends on 608 because both edit the payment service wiring in web-server
  (`web-server-payment-services.cs`).

## Results

Unpaid 402s on Lightning-enabled routes no longer let a caller drive the operator's wallet at
the challenge rate. CI integration run 49176653547 failed one test:
`Limiter_Given_.Defaults_Should_Be_Five_Per_Minute_And_Four_In_Flight_And_Validate` expected
PascalCase FluentValidation property names, and the shared integration process had FastEndpoints'
camelCase `PropertyNameResolver` installed. The assertion now matches those member paths
ordinal-ignore-case, so a standalone run and the full integration process agree. A new `AbuseRateLimitOptions:LightningInvoice` section (default 5 invoices
per 60 s per remote IP, and at most 4 `make_invoice` calls in flight across the process, no
queue) is enforced by `LightningInvoiceLimiter`
(`source/container-apps/web/platform/abuse/lightning-invoice-limiter-server.cs`). It is
registered as the `lightning` `IMppMethod` in front of `LightningChargeMethod`, so only
`IssueRequestAsync` (the invoice issue point of a 402) is limited. When a permit is denied, the
402 leaves `lightning` out and still carries x402 and `evm`. It never returns a 429 or 503, and
a call turned away by the in-flight cap returns at once. Each skip logs at Information with the
reason (`window` or `concurrency`) and nothing else. Paying retries build no challenge, so they
never count, and `x-payment-info` still lists the `lightning` offer. The window partitions on
the abuse module's remote-IP key (`AbuseRateLimitingModule.ClientKey`, now shared). The Design
regions say that behind a shared ingress without trusted forwarded headers, the window is one
global cap. `Enabled = false` turns both limits off. `WebServerPaymentServices` now also calls
`AddHttpContextAccessor` so the limiter resolves in host-free registrations.

Gates (one run on the committed tree):

- `./bin/dev build`: PASS, 0 errors, 0 warnings
- `./bin/dev test tests/container-apps/web/web-server-integration-tests/features/payment/lightning-invoice-limiter-tests.cs …` (one call, four files):
  - `tests/container-apps/web/web-server-integration-tests/features/payment/lightning-invoice-limiter-tests.cs` (suite file, `Limiter_Given_`, 5 tests): passed
  - `tests/container-apps/web/web-server-integration-tests/features/payment/payment-state-registration-tests.cs` (suite file, covers the payment wiring): passed
  - `source/container-apps/web/features/tip/submit-tip/submit-tip-lightning-tests.cs` (runfile; `SubmitTipLightning_Given_` 5 tests and new `SubmitTipLightningCap_Given_` 2 tests): passed
  - `source/container-apps/web/platform/abuse/abuse-rate-limiting-tests.cs` (runfile, covers the shared `ClientKey`): passed
- `./bin/dev deps check`: not run (no package reference changed)
- `./bin/dev template-smoke`: not run here. PR CI runs the default variant. The change has no `#if` flag regions.

CI fix gates (assertion only, this pass):

- `./bin/dev build`: PASS, 0 errors, 0 warnings, 212.9s
- `./bin/dev test tests/container-apps/web/web-server-integration-tests/features/payment/lightning-invoice-limiter-tests.cs`: PASS, `LightningInvoiceLimit_.Limiter_Given_` (5 tests), 12.2s

### How to validate

Smoke: run `./bin/dev test source/container-apps/web/features/tip/submit-tip/submit-tip-lightning-tests.cs tests/container-apps/web/web-server-integration-tests/features/payment/lightning-invoice-limiter-tests.cs`.

Expect:

- `SubmitTipLightningCap_Given_.Window_Full_Drops_Lightning_Only_And_A_Paying_Retry_Does_Not_Count`: with a window of 2, the first and second unpaid `GET /api/tip` carry `evm` and `lightning`. A preimage-paid retry between them returns 200 and makes no invoice. The third unpaid call is still 402 with `PAYMENT-REQUIRED` and only an `evm` Payment challenge.
- `OpenApi_Json_Keeps_The_Lightning_Offer_Under_The_Cap`: offers are `evm` and `lightning`, and no invoice is made.
- `Limiter_Given_`: the window skips the wallet and logs `window`. A full in-flight cap returns null synchronously while a slow wallet call is held, and logs `concurrency`. `Enabled=false` lets every call through. The defaults are 5 / 60 s / 4 and pass validation, and zero values fail. Web-server registers `LightningInvoiceLimiter` as the `lightning` method.

Manual (optional): with a real NWC connection in `TipOptions:MppSettings:Lightning`, send six
unpaid `GET /api/tip` within a minute from one IP. The sixth 402 has no `lightning`
`WWW-Authenticate`, and the log shows `MPP lightning challenge left out: the Lightning invoice
window limit is full`.

### Review

Round 1, effort 2, roster general. Counts: bug 0 open / 0 fixed / 0 wontfix, suggestion 0, nit 0. Final open count 0. Disposition: clean. The goal restatement matches the task; no misread. Gates were not re-run; the implementer's recorded build and targeted tests cover the diff.

Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`, `review/disposition.md`.

## Session

- Created: from 575-009 follow-ups (2026-12-13)
- 2026-12-14 implement: limiter decorator, options, tests; build and targeted tests green.
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 2d671471-2154-4937-8947-ffd5b021a46a, max-turns 500, Done — 2026-12-13T22:55:48Z
- 2026-12-14 CI fix: property-name assertion ignores case so the integration process's camelCase resolver does not fail the defaults test (run 49176653547).
- Reviewer: grok session 01a2719e-a319-7aa1-94fd-2798f6e086f4 (2026-12-14), effort 2, roster general, round 1, disposition clean
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a2719e-a319-7aa1-94fd-2798f6e086f4, max-turns 120, artifacts general.md, merged.md, disposition.md — 2026-12-13T23:05:10Z
