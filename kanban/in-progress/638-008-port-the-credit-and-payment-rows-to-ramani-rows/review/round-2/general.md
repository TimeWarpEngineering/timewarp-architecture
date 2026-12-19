# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: fde868b825a8bbd9e11cf1a5f7d79b3d6ec93a54..81c6d0a0ef7d0f7e8fde2ec80a54ec7c2be902fe
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-5)
- Answer: Done

## Findings


### M1 — Severity: suggestion — Status: fixed

- Location: source/container-apps/web/platform/postgres/ledger-model.cs:7

Reconciling the Design regions lost a note. The deleted EF configurations said that EfCreditLedger and EfPaymentReferenceStore name these schema, table and column names in SQL text, and that the EF payment-state tests run that SQL. Fixed in f49c4d81c: LedgerModel's Design region now says a rename there must update the SQL in both stores, and that the EF payment-state tests run it against a migrated database.

## Reviewer notes

Reviewed the fix delta 4ba9d36a3..81c6d0a0e. It adds three Design-region lines to ledger-model.cs plus the Session and Results notes in work.md. The new sentence names both stores that hold SQL text: EfCreditLedger and EfPaymentReferenceStore, and I confirmed both exist under platform/postgres. It also names the EF payment-state tests that run that SQL against a migrated database, which resolves M1. The comment is inside the Design region (TWA0053). The implementer recorded a passing build with 0 warnings, 11 of 11 ef-payment-state-tests cases passing, and audit --fix with 47 checks passing; that covers a comment-only change. No new findings. The restatement still matches the task. Disposition: clean.
