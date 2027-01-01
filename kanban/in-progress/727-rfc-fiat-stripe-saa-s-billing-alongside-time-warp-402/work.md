# Work — 727 RFC: Fiat / Stripe SaaS billing alongside TimeWarp.402

## Goal (implementer restatement)

- Author `rfc/rfc.md` under this task folder following `tw-rfc-ballot`.
- Ground an evidence matrix in `source/libraries/timewarp-402/`, `source/container-apps/web/platform/payment/`, `platform/postgres/`, `features/agentic-checkout/`, `Directory.Packages.props`, and `.template.config/template.json`.
- Separate objective invariants (PCI scope minimization via hosted Checkout/Portal, mandatory webhook signature and timestamp verification, zero regression to `TimeWarp.402`) from Decisions 1–6.
- Present first-principles options, trade-offs, and an author lean for each decision.
- Collect independent multi-reviewer ballots (including an adversarial reviewer) under `## Reviewer opinions`, re-verify falsifiable claims against the codebase, and complete the tally table.
- Fold accepted decisions into authoritative artifacts on this host task (Design regions, skill/ADR guidance, or foundational contracts as appropriate, plus child implementation tasks created via `ganda kanban reserve --parent 727 --title "..."` with `Lands-with: 727` for multi-slice implementation — never a separate "Apply RFC resolutions" task).
- Record ballot outcomes, child task breakdown / deferrals, and validation steps in `work.md` (`## Results`).

## Session

- RFC oracle: Grok 4.7 (2027-01-01)
- Ballots, read-only, same day: grok-architecture `01a2d142-85b1-77c3-946f-7676b59b1d6d`, grok-payments `01a2d142-85b1-77c3-946f-76876c93228c`, grok-adversarial `01a2d142-85b1-77c3-946f-769dc7c9fd87`. The author did not rewrite them.

- Round 1 review, general, effort 2, Codex session `01a2d162-81b9-76f3-8966-dc43fa1902c5`, uncapped. Read-only ledger trace by `trace`.
- Review oracle: review by reviewer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 120), artifacts verdict.json — 2027-01-01T13:15:21Z

## Results

Fiat subscriptions stay out of `TimeWarp.402`. A new `TimeWarp.Billing` library owns principal-keyed entitlement, grant, and clawback rules, and `TimeWarp.Billing.Stripe` is a typed HTTP client rather than `Stripe.net`. A paid pack credits the catalog's major units through the existing ledger, with receipt ids `stripe:cs:` and `stripe:in:`, and `past_due` denies access because Stripe can leave a subscription in that status after retries end. Webhooks verify the raw body, fetch the snapshot outside any database lock, and return 200 only after the short commit. The `billing` template symbol defaults off so a postgres app does not compile the webhook. This task folds that into Design regions and three child kitchens. No Stripe package, route, or checkout call landed here.

Ballots: grok-architecture, grok-payments, and grok-adversarial (2027-01-01). Decisions 1, 2, and 4 are 3–0 for B, with the grant amount, the fetch-outside-the-lock pipeline, and the signature parser tightened against the ledger and the Stripe signature header. Decision 3 keeps B and drops the organization column: task 729 has not named an organization id. Decision 5 keeps B and denies `past_due`; architecture and payments wanted allow, and the maintainer did not adopt that because Stripe's status table says `past_due` does not guarantee another attempt. Decision 6 keeps A, a default-off `billing` symbol; the adversarial ballot wanted no symbol, which is recorded and not adopted, because both the billing core and the adapter are optional. Resolution text is in `rfc/rfc.md`.

Children, each `Lands-with: 727`:

- `727-001` adds `TimeWarp.Billing`: ports, catalog grant rules, and the access policy. No Stripe and no EF.
- `727-002` adds the typed HTTP adapter and the signature verifier. The template host does not reference it.
- `727-003` opts the web host in: symbol, postgres projection, webhook, Checkout and portal redirects, grant, clawback, dispute, merge step, and the operator reconcile command. Depends on 727-001 and 727-002.

Deferrals, not filed: Stripe Connect, parent-pays-for-children (after task 729 names an organization id), `send_invoice` subscriptions, a reconcile timer (after task 728 has a worker), `Stripe.net` as a later replacement of the adapter interface, Adyen, Braintree, Paddle, and a general ledger.

`ganda repo audit --fix` bumped `<Version>` in `source/Directory.Build.props` from `2.0.0-beta.55` to `2.0.0-beta.56` (`released-version`). That bump is in this commit.

### How to validate

```bash
./bin/dev build
./bin/dev test --no-build tests/libraries/timewarp-402-tests/credit-ledger-tests.cs tests/libraries/timewarp-402-tests/settlement-funding-service-tests.cs tests/container-apps/web/web-infrastructure-tests/ef-payment-state-tests.cs tests/container-apps/web/web-infrastructure-tests/account-merge-tests.cs tests/container-apps/web/web-server-integration-tests/features/payment/payment-state-registration-tests.cs source/container-apps/web/features/agentic-checkout/credit-pack-checkout-tests.cs
ganda repo audit --fix
```

`./bin/dev build` on the commit tree (after the version bump) passed with 0 warnings and 0 errors in 177.5s. Log: `artifacts/dev-logs/build.log`.

One `./bin/dev test --no-build` call, 7 passed, 0 failed, in 165.3s. Log: `artifacts/dev-logs/test.log`. That run was the comment tree, before the version bump. The bump does not change these tests. The rebuild above is the commit tree.

- `tests/libraries/timewarp-402-tests/credit-ledger-tests.cs`: `CreditLedger_.InMemoryCreditLedgerTests` passed in 6.8s. Not a standalone runfile (no `#if !JARIBU_MULTI`). `./bin/dev test` ran the project filtered to that class. CI runs the project.
- `tests/libraries/timewarp-402-tests/settlement-funding-service-tests.cs`: `SettlementFundingService_.ApplyAsync` passed in 6.1s. Not a standalone runfile. CI runs the project.
- `tests/container-apps/web/web-infrastructure-tests/ef-payment-state-tests.cs`: `PaymentState_.Ef.CreditLedger_Given_` passed in 36.3s, and the same file's `PaymentState_.Ef.PaymentReferenceStore_Given_` passed in 33.5s. Not a standalone runfile. CI runs the project.
- `tests/container-apps/web/web-infrastructure-tests/account-merge-tests.cs`: `PrincipalStoreContract_.Ef.AccountMergeTests` passed in 34.6s. Not a standalone runfile. CI runs the project.
- `tests/container-apps/web/web-server-integration-tests/features/payment/payment-state-registration-tests.cs`: `PaymentStateRegistration_.Selection_Given_` passed in 13.1s. Not a standalone runfile. CI runs the project.
- `source/container-apps/web/features/agentic-checkout/credit-pack-checkout-tests.cs`: passed in 34.8s. Standalone runfile (`#if !JARIBU_MULTI`).

`ganda repo audit --fix`: 49 passed, 0 failed, 5 warnings (`build-settings`, `gitignore-scope`, `kanban-landed` info for other live walks, `workflow-settings`, `written-paths`). The version bump is the only fix it wrote. A second run, after this Results section, passed the same way and wrote nothing further.

`./bin/dev template-smoke` was not run. Template output did not change. SmokeBilling is 727-003.

### Review disposition

Round 1, general, effort 2, at `f42e7f58f0b18cde6978b4a86caffcf9532b3dda`. Fix pass requested for seven open bugs (M1–M7). No suggestions, nits, fixes or exceptions. The goal restatement matches the task. The RFC and child checklists need corrections to grant inputs, concurrent snapshot handling, reconciliation, refund replay, plan quotas and smoke package selection. The validation record lacks template smoke. Reviewed the recorded gates without rerunning them. See `review/review-framework.md`, `review/round-1/merged.md` and `review/round-1/verdict.json`.

## Checklist additions

- Deferred: Stripe Connect, parent-pays-for-children, `send_invoice` subscriptions, a reconcile timer, `Stripe.net`, Adyen, Braintree, Paddle, and a general ledger.

## Spec corrections

- Original (Notes): "Coordinate customer/subscription ownership abstractions with the Opt-In Multi-Tenancy RFC so billing subjects work cleanly for both single-principal and organization-scoped apps." Change: this wave keys every billing row by `PrincipalId`. There is no `OrganizationId` column and no `BillingSubject` pair. Parent-pays and an organization plan wait until task 729 names an organization id. The goal is unchanged: the seam is defined, and the column is not shipped ahead of that id.

## Refactor proposal

None. The children add the libraries. This task does not move the credit ledger.

## Review

- Round 1: Blocked — open M1, M2, M3, M4, M5, M6, M7
