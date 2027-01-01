# Review round 3 — merged

Written by the host from review/round-3/verdict.json.

- Scope reviewed: 5d504c492725eebfc38dddf14552563d5a0554ca..47566ae311e839a8e90490b2eca902b5fc8a4fa9
- Round: 3
- Axis: merged
- Reviewer: reviewer-codex (gpt-6.3-astra)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 8 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: kanban/in-progress/727-rfc-fiat-stripe-saa-s-billing-alongside-time-warp-402/rfc/rfc.md:66

Violation. Requiring amount_paid on Checkout Sessions prevented legitimate pack grants. The RFC and child specifications now distinguish Session payment_status and amount_total from Invoice status and amount_paid, with offline positive and negative cases.

### M2 — Severity: bug — Status: fixed

- Axis: general
- Location: kanban/in-progress/727-rfc-fiat-stripe-saa-s-billing-alongside-time-warp-402/rfc/rfc.md:430

Violation. Delayed responses could overwrite newer subscription snapshots. The resolution captures a revision before fetching, compares it under the write lock and retries conflicts outside the transaction. Child tests cover delayed responses and first-insert conflicts.

### M3 — Severity: bug — Status: fixed

- Axis: general
- Location: kanban/in-progress/727-rfc-fiat-stripe-saa-s-billing-alongside-time-warp-402/rfc/rfc.md:451

Violation. A missed webhook and missing redirect could leave a paid pack unrecoverable. Reconciliation now retrieves unresolved server-created Checkout Sessions, with an offline exactly-once recovery case.

### M4 — Severity: bug — Status: fixed

- Axis: general
- Location: kanban/in-progress/727-rfc-fiat-stripe-saa-s-billing-alongside-time-warp-402/rfc/rfc.md:415

Violation. Refund replay could recompute a different shortfall after a balance change. A unique persisted refund effect preserves the original debit and shortfall in the ledger transaction. Child tests cover replay after partial and zero debits.

### M5 — Severity: bug — Status: fixed

- Axis: general
- Location: kanban/in-progress/727-rfc-fiat-stripe-saa-s-billing-alongside-time-warp-402/rfc/rfc.md:402

Violation. The entitlement contract omitted quota interpretation for the requested plan shapes. The reader and catalog now specify flat, quantity and tiered quotas, denied states, quantity limits and offline boundary cases.

### M6 — Severity: bug — Status: fixed

- Axis: general
- Location: kanban/in-progress/727-rfc-fiat-stripe-saa-s-billing-alongside-time-warp-402/rfc/rfc.md:474

Violation. The platform pin rewrite excludes billing packages, which could make SmokeBilling restore released versions. The resolution and child checklist require a separate billing rewrite to 2.0.0-smoke, missing-pin failures and preservation of the 11 platform pins.

### M7 — Severity: bug — Status: fixed

- Axis: general
- Location: kanban/in-progress/727-rfc-fiat-stripe-saa-s-billing-alongside-time-warp-402/work.md:55

Violation. The original validation record omitted template smoke despite changes to packed content. The record now reports successful SmokeDefault and SmokeNoPostgres runs, including generated default-app tests.

### M8 — Severity: bug — Status: fixed

- Axis: general
- Location: kanban/in-progress/727-rfc-fiat-stripe-saa-s-billing-alongside-time-warp-402/rfc/fixtures/invoice-paid.json:7

Violation. The positive subscription invoice fixture had inconsistent amounts and lacked a subscription association. The corrected fixture has amount_due and amount_paid of 100, zero remaining and overpaid amounts, and matching subscription ids on the invoice parent and recurring line. All three child checklists now require offline assertions for the amounts and shared identity.

## Reviewer summary

Round 3 is clean. All eight findings are fixed. The corrected invoice fixture has consistent paid amounts and matching subscription identities, and all three child tasks require offline checks for both. The recorded build and audit passed. Earlier template smoke and targeted tests passed. No gates were rerun. The review disposition is recorded in work.md and left unstaged for the host.
