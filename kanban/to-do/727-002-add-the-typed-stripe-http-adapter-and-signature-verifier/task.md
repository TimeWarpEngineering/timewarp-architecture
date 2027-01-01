# Add the typed Stripe HTTP adapter and signature verifier

Lands-with: 727

## Description

Add the packable library `TimeWarp.Billing.Stripe` (`source/libraries/timewarp-billing-stripe/`). It is the only project that speaks to Stripe. A typed `HttpClient` and source-generated `System.Text.Json` contracts. No `Stripe.net` and no `Newtonsoft.Json`. The binding is Decision 2 of task 727. Locate `rfc/rfc.md` with `find kanban -type f -path '*/727-rfc-fiat-stripe-saa-s-billing-alongside-time-warp-402/rfc/rfc.md'` (exactly one match).

`PackageId` is `TimeWarp.Billing.Stripe`. It must not match `PlatformPinIncludeFragments`. The template host does not reference this project. Do not add a `ProjectReference` from `web-server`, `web-application`, or `web-spa`. Add the project to `timewarp-architecture.slnx`. `Stripe.net` may replace this library's client interface later. It is not a dependency of this task.

## Checklist

- [ ] The verifier is a pure function of the raw body bytes, the `Stripe-Signature` header, the configured `whsec_` values, and a clock. HMAC-SHA256 over the exact `t` substring, a `.`, and those bytes. `t` is the delivery time, not `event.created`. Compare with `CryptographicOperations.FixedTimeEquals` on equal-length decoded bytes. Any one `v1` match succeeds. Every other comma-separated entry is ignored. Each configured secret is tried. A missing, empty, or non-`whsec_` secret fails closed. The window is 300 seconds. A failed check does not parse the body
- [ ] Jaribu signature vectors, no network: a re-serialized body fails, a wrong signature fails, a missing header fails, a non-numeric `t` fails, a future `t` and a stale `t` fail, no `v1` fails, a second `v1` can succeed, an extra non-`v1` entry is ignored, an empty secret fails
- [ ] The client base address is `https://api.stripe.com`. Redirects are off. The secret key is sent only to that host. `livemode` on the event and on the fetched snapshot must match the key (`sk_live_` versus `sk_test_`)
- [ ] Form posts send only keys that method sets. No method can send a PAN, a CVC, or `card[number]`. `Stripe-Version` is one constant. A snapshot is refetched under that version. The event's `data.object` is not parsed as today's shape. This is the snapshot-event path, not thin events
- [ ] Offline parse of `rfc/fixtures/checkout-session-paid.json` and `rfc/fixtures/invoice-paid.json` (beside task 727's `rfc/rfc.md`), no network. The session document is `object` `checkout.session`, has `payment_status` and `amount_total`, and has no `amount_paid` property. Parsing it does not fail for that absence. The invoice document is `object` `invoice`, has `status` and `amount_paid`, and has no `payment_status` property. The parse checks `amount_due` 100, `amount_paid` 100, `amount_remaining` 0, `amount_overpaid` 0, and that `parent.subscription_details.subscription` equals `lines.data[0].parent.subscription_item_details.subscription`. Session retrieve asks for `expand[]=line_items`. Unknown JSON fields are ignored. A required field that the grant rule names, when missing, fails the projection
- [ ] The library does not reference EF Core, ASP.NET, or `TimeWarp.402`. It does not call `ICreditLedger`. Purpose and Design regions on every new file

## Notes

Webhook intake, Checkout redirects, and the portal live on the web host (727-003). This library returns the verified payload and the fetched snapshot.
