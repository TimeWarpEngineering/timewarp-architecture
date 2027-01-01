# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: f42e7f58f0b18cde6978b4a86caffcf9532b3dda..5d504c492725eebfc38dddf14552563d5a0554ca
- Round: 2
- Axis: merged
- Reviewer: reviewer-codex (gpt-6.3-astra)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 1 | 7 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: kanban/in-progress/727-rfc-fiat-stripe-saa-s-billing-alongside-time-warp-402/rfc/rfc.md:66

Violation. Requiring amount_paid on Checkout Sessions prevented legitimate pack grants. The revised invariant and child specifications now distinguish Session payment_status and amount_total from Invoice status and amount_paid, with offline fixtures and negative cases.

### M2 — Severity: bug — Status: fixed

- Axis: general
- Location: kanban/in-progress/727-rfc-fiat-stripe-saa-s-billing-alongside-time-warp-402/rfc/rfc.md:430

Violation. Delayed responses could overwrite newer subscription snapshots. The resolution now captures a revision before fetching, compares it under the write lock, rolls back conflicting writes and retries outside the transaction. Child tests cover delayed responses and first-insert conflicts.

### M3 — Severity: bug — Status: fixed

- Axis: general
- Location: kanban/in-progress/727-rfc-fiat-stripe-saa-s-billing-alongside-time-warp-402/rfc/rfc.md:451

Violation. A missed webhook and missing redirect previously left a paid pack unrecoverable. Reconciliation now retrieves unresolved server-created Checkout Sessions, with an offline exactly-once recovery case.

### M4 — Severity: bug — Status: fixed

- Axis: general
- Location: kanban/in-progress/727-rfc-fiat-stripe-saa-s-billing-alongside-time-warp-402/rfc/rfc.md:415

Violation. Refund replay could recompute a different shortfall after a balance change. A unique persisted refund effect now preserves the original debit and shortfall in the ledger transaction. The child specifications cover replay after partial and zero debits.

### M5 — Severity: bug — Status: fixed

- Axis: general
- Location: kanban/in-progress/727-rfc-fiat-stripe-saa-s-billing-alongside-time-warp-402/rfc/rfc.md:402

Violation. The entitlement contract omitted quota interpretation for the requested plan shapes. The revised reader and catalog specify flat, quantity and tiered quotas, denied states, quantity limits and offline boundary cases.

### M6 — Severity: bug — Status: fixed

- Axis: general
- Location: kanban/in-progress/727-rfc-fiat-stripe-saa-s-billing-alongside-time-warp-402/rfc/rfc.md:474

Violation. The existing platform pin rewrite excludes billing packages, which could make SmokeBilling restore released versions. The resolution and child checklist now require a separate billing-only rewrite to 2.0.0-smoke, missing-pin failures and preservation of the 11 platform pins.

### M7 — Severity: bug — Status: fixed

- Axis: general
- Location: kanban/in-progress/727-rfc-fiat-stripe-saa-s-billing-alongside-time-warp-402/work.md:55

Violation. The earlier validation record omitted template smoke despite changes to packed content. The updated record reports successful SmokeDefault and SmokeNoPostgres runs, including the generated default-app tests.

### M8 — Severity: bug — Status: open

- Axis: general
- Location: kanban/in-progress/727-rfc-fiat-stripe-saa-s-billing-alongside-time-warp-402/rfc/fixtures/invoice-paid.json:7

Violation. The new positive fixture records amount_due 0, amount_paid 100, amount_remaining 0 and amount_overpaid 0. It also declares subscription_cycle while its invoice parent is null and its only line is an invoice item with a null subscription. The child tests would approve a synthetic invoice that cannot demonstrate the intended paid subscription grant. Set amount_due to 100 and supply consistent subscription parent and recurring line associations using the [Stripe Invoice object](https://docs.stripe.com/api/invoices/object) and [Invoice line item](https://docs.stripe.com/api/invoice-line-item/object) shapes. Require the offline fixture test to verify the matching subscription identity and consistent paid amounts.

## Reviewer summary

Round 2 verified all seven earlier fixes. One new bug remains in the paid subscription invoice fixture, which contains inconsistent amounts and no subscription association. The recorded build, template smoke, targeted tests, and audit passed. No gates were rerun. The review disposition is recorded in work.md and left unstaged.

## Reviewer detail

fix pass needed for open findings M8
