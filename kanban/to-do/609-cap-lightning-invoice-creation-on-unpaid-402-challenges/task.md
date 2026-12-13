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

## Checklist

- [ ] `LightningInvoice` options + validator, defaults 5 / 60 s window and 4 concurrent
- [ ] Limiter at the invoice issue point; denied → 402 without `lightning`, other challenges intact
- [ ] Paying retries never touch the limiter (test)
- [ ] Design regions: abuse options and the lightning method name the cap and the shared-partition caveat
- [ ] Tests: window exhaustion drops `lightning` only; concurrency cap with a slow fake wallet drops `lightning` without waiting; `Enabled=false` lifts both; `/openapi.json` offers unchanged
- [ ] Gates: `./bin/dev build`, targeted `./bin/dev test`, `./bin/dev template-smoke`, `ganda repo audit`

## Depends on

- 608

## Notes

- Found in 575-009's Results (PR #812); Steven asked to file it 2026-12-13.
- Depends on 608 because both edit the payment service wiring in web-server
  (`web-server-payment-services.cs`).

## Session

- Created: from 575-009 follow-ups (2026-12-13)
