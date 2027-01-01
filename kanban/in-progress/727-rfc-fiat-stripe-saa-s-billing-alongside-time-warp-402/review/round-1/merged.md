# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: cc9301d996fb84ced609fe04433f25fc22d845c1..f42e7f58f0b18cde6978b4a86caffcf9532b3dda
- Round: 1
- Axis: merged
- Reviewer: reviewer-codex (gpt-6.3-astra)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 7 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: open

- Axis: general
- Location: kanban/in-progress/727-rfc-fiat-stripe-saa-s-billing-alongside-time-warp-402/rfc/rfc.md:66

Violation. A paid payment-mode Checkout Session exposes payment_status and amount_total, while amount_paid belongs to the Invoice. Requiring amount_paid on both snapshots prevents the one-time pack grant. Define separate validation rules for each resource in the invariant and child contracts. Add offline fixtures using the actual [Checkout Session](https://docs.stripe.com/api/checkout/sessions/object) and [Invoice](https://docs.stripe.com/api/invoices/object) response shapes.

### M2 — Severity: bug — Status: open

- Axis: general
- Location: kanban/in-progress/727-rfc-fiat-stripe-saa-s-billing-alongside-time-warp-402/rfc/rfc.md:421

Violation. Concurrent snapshot requests can complete in reverse order. A delayed response containing an older subscription state can receive the later fetch timestamp and overwrite a newer committed state. The resolution supplies no reliable resource version or concurrency check. Capture the projection revision before fetching, compare it under the write lock, and retry a conflicting fetch outside the transaction. Define first-insert conflicts too. Require a delayed-response concurrency test in 727-003.

### M3 — Severity: bug — Status: open

- Axis: general
- Location: kanban/in-progress/727-rfc-fiat-stripe-saa-s-billing-alongside-time-warp-402/rfc/rfc.md:426

Violation. A paid one-time pack whose webhook exhausts retries and whose buyer never returns cannot be recovered by the operator command. The command only retrieves subscriptions and invoices, while invariant 5 permits this grant exclusively from the Checkout Session. Include unresolved server-created session IDs in reconciliation and require an offline missed-webhook and missing-redirect test that grants exactly once.

### M4 — Severity: bug — Status: open

- Axis: general
- Location: kanban/in-progress/727-rfc-fiat-stripe-saa-s-billing-alongside-time-warp-402/rfc/rfc.md:403

Violation. A refund of 10 against a balance of 4 debits 4 and records a shortfall of 6. Another event or reconciliation processing the same refund now sees zero and can record a shortfall of 10. The ledger operation ID protects only the debit, and the zero-balance path never uses it. Require a unique persisted refund effect containing the original debit and shortfall, checked before recomputation in the same transaction. Test replay after partial and zero debits with a changed balance.

### M5 — Severity: bug — Status: open

- Axis: general
- Location: kanban/in-progress/727-rfc-fiat-stripe-saa-s-billing-alongside-time-warp-402/rfc/rfc.md:394

Violation. Decision 3 requires a uniform way to query quotas, and the task explicitly includes flat, tiered and quantity-based subscriptions. The resolution and 727-001 define status, feature access and pack grants but leave quota calculation and tiered plan interpretation unspecified. Define the catalog and entitlement read contract for these plan shapes, including quantity and quota boundaries, and add representative offline acceptance cases to the child task.

### M6 — Severity: bug — Status: open

- Axis: general
- Location: kanban/in-progress/727-rfc-fiat-stripe-saa-s-billing-alongside-time-warp-402/rfc/rfc.md:449

Violation. SmokeBilling packs both libraries at 2.0.0-smoke, but the resolution excludes their IDs from PlatformPinIncludeFragments. PlatformPinRules.RewritePins at lines 217–226 consequently leaves billing references at the stamped release version. SmokeBilling can restore a released package or fail instead of testing the local build. Specify a separate opt-in billing pin rewrite in 727-003 and test that both billing references resolve to the smoke version while the existing platform pin count remains unchanged.

### M7 — Severity: bug — Status: open

- Axis: general
- Location: kanban/in-progress/727-rfc-fiat-stripe-saa-s-billing-alongside-time-warp-402/work.md:55

Violation. The validation record says template output did not change. The template project includes source/**/* and stamps the version from source/Directory.Build.props. This branch changes that version and Design regions in generated web files. The repository requires template smoke when output changes. Run the default template smoke during the fix pass and record its result for SmokeDefault and SmokeNoPostgres. No new billing matrix variant is required on this RFC task.

## Reviewer summary

Reviewed task 727, its six RFC decisions, three independent ballots, child specifications, Design changes, and recorded validation. The goal restatement matches the task. Seven open findings require a fix pass. The recorded build, targeted tests, and audit passed. Template smoke was skipped despite changes to packed content. No gates were rerun. Review disposition was recorded in work.md and left unstaged.

## Reviewer detail

fix pass needed for open findings M1, M2, M3, M4, M5, M6, M7
