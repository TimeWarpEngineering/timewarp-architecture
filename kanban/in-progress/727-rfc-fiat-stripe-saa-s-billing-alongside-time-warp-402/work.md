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
- Fix pass implement-fix-2: Grok 4.7 (2027-01-01). Addressed review round 1 M1–M7 in the resolution, the two Stripe fixtures, and the three child checklists.
- Implement oracle: implement-fix-2 by implementer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a2d164-12b0-79e2-854d-d6bc9816aec1, max-turns 500, Done — 2027-01-01T13:40:32Z

- Round 2 review, general, effort 2, Codex session `01a2d17c-38cf-7f90-81d4-6aca2402d8f5`, uncapped. Read-only fixture and checklist trace by `trace`.
- Fix pass implement-fix-3: Grok 4.7 (2027-01-01). Addressed review round 2 M8: the paid subscription invoice fixture and the offline fixture test that checks its amounts and subscription id.
- Implement oracle: implement-fix-3 by implementer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a2d17d-ac11-77f3-af5c-6bf85eebf02a, max-turns 500, Done — 2027-01-01T13:52:57Z

- Round 3 review, general, effort 2, Codex session `01a2d187-a1c3-7672-b1b7-73d3d8436080`, uncapped. Read-only delta check by `read_delta`.

## Results

Fiat subscriptions stay out of `TimeWarp.402`. A new `TimeWarp.Billing` library owns principal-keyed entitlement, grant, and clawback rules, and `TimeWarp.Billing.Stripe` is a typed HTTP client rather than `Stripe.net`. A one-time pack grants from a Checkout Session's `payment_status` and `amount_total`, and a subscription credit grants from an Invoice's `status` and `amount_paid`, using the documented fixtures beside the RFC. The paid invoice fixture is a `subscription_cycle` document: `amount_due` and `amount_paid` are both 100, `amount_remaining` and `amount_overpaid` are 0, and the subscription id on `parent.subscription_details` is the same id on the recurring line. The offline fixture test checks those amounts and that shared id. Snapshot writes capture the projection revision before the fetch, compare it under the row lock, and retry a conflict outside the transaction, including a first insert. The operator command also retrieves unresolved Checkout Session ids this server stored. A refund effect records the original debit and shortfall and is not recomputed when the balance later changes. Flat, tiered, and quantity plans share one entitlement read. SmokeBilling uses a separate pin rewrite so both billing packages resolve to `2.0.0-smoke` while the platform pin count stays 11. `past_due` denies access. The `billing` template symbol defaults off. This task folds that into Design regions and three child kitchens. No Stripe package, route, or checkout call landed here.

Ballots: grok-architecture, grok-payments, and grok-adversarial (2027-01-01). Decisions 1, 2, and 4 are 3–0 for B, with the grant amount, the fetch-outside-the-lock pipeline, and the signature parser tightened against the ledger and the Stripe signature header. Decision 3 keeps B and drops the organization column: task 729 has not named an organization id. Decision 5 keeps B and denies `past_due`; architecture and payments wanted allow, and the maintainer did not adopt that because Stripe's status table says `past_due` does not guarantee another attempt. Decision 6 keeps A, a default-off `billing` symbol; the adversarial ballot wanted no symbol, which is recorded and not adopted, because both the billing core and the adapter are optional. Resolution text is in `rfc/rfc.md`.

Children, each `Lands-with: 727`:

- `727-001` adds `TimeWarp.Billing`: ports, catalog grant rules, and the access policy. No Stripe and no EF.
- `727-002` adds the typed HTTP adapter and the signature verifier. The template host does not reference it.
- `727-003` opts the web host in: symbol, postgres projection, webhook, Checkout and portal redirects, grant, clawback, dispute, merge step, and the operator reconcile command. Depends on 727-001 and 727-002.

Deferrals, not filed: Stripe Connect, parent-pays-for-children (after task 729 names an organization id), `send_invoice` subscriptions, a reconcile timer (after task 728 has a worker), `Stripe.net` as a later replacement of the adapter interface, Adyen, Braintree, Paddle, and a general ledger.

`ganda repo audit --fix` bumped `<Version>` in `source/Directory.Build.props` from `2.0.0-beta.55` to `2.0.0-beta.56` (`released-version`). That bump is in this commit.

### How to validate

Smoke:

```bash
./bin/dev build
./bin/dev template-smoke
ganda repo audit --fix
```

Expect: the build passes with 0 warnings and 0 errors. Default template smoke, with no `--matrix`, passes SmokeDefault and SmokeNoPostgres. The audit passes with 0 failures. Implement-fix-2 edited the RFC, two JSON fixtures, and the three child checklists. It did not edit a test file or production code, so the Jaribu files from the first pass were not rerun.

`./bin/dev build` passed: 0 Error(s), 0 Warning(s), in 165.7s. Summary log: `/tmp/task-727-build.log`. Full log: `artifacts/dev-logs/build.log` (`Build succeeded`, 0 Warning(s), 0 Error(s)).

`./bin/dev template-smoke` exited 0 in 675s. Log: `/tmp/task-727-template-smoke.log`. Variants were SmokeDefault and SmokeNoPostgres. SmokeDefault OK, including the generated test run. SmokeNoPostgres OK, build only, 0 Warning(s), 0 Error(s), elapsed 36.16s. The log ends `Template smoke SUCCEEDED`. No billing matrix row.

`ganda repo audit --fix` on the RFC edits: 49 passed, 0 failed, 5 warnings (`build-settings`, `gitignore-scope`, `kanban-landed` info for other live walks, `workflow-settings`, `written-paths`). It wrote nothing. A second run, after this Results section, passed the same way and wrote nothing.

The first pass's `./bin/dev test --no-build` of the six ledger and payment files (7 passed, 0 failed, 165.3s, log `artifacts/dev-logs/test.log`) still stands. Implement-fix-2 did not change those files. Each of those files except `credit-pack-checkout-tests.cs` has no `#if !JARIBU_MULTI` guard. CI runs them.

Implement-fix-3 edits `rfc/fixtures/invoice-paid.json`, the resolution sentences that describe that fixture, and the fixture checks on 727-001, 727-002, and 727-003. It does not edit packed content, a test file, or production code. Template smoke is not rerun. No Jaribu file is rerun.

`./bin/dev build` passed: 0 Error(s), 0 Warning(s), in 63.3s. Full log: `artifacts/dev-logs/build.log` (`Build succeeded`, 0 Warning(s), 0 Error(s)).

`ganda repo audit --fix` on this fix pass: 49 passed, 0 failed, 5 warnings (`build-settings`, `gitignore-scope`, `kanban-landed` info for other live walks, `workflow-settings`, `written-paths`). It wrote nothing. A second run, after this sentence, passed the same way and wrote nothing.

### Review disposition

Round 1, general, effort 2, at `f42e7f58f0b18cde6978b4a86caffcf9532b3dda`. Fix pass requested for seven open bugs (M1–M7). No suggestions, nits, fixes or exceptions. The goal restatement matches the task. This pass corrects the grant inputs, the snapshot revision, reconciliation, the refund effect, plan quotas, the SmokeBilling pin rewrite, and records template smoke. See `review/review-framework.md`, `review/round-1/merged.md` and `review/round-1/verdict.json`.

Round 2, general, effort 2, at `5d504c492725eebfc38dddf14552563d5a0554ca`. Seven bugs fixed (M1–M7), one bug open (M8), no suggestions, nits or exceptions. Fix pass requested for the paid subscription invoice fixture. The restatement matches the task. Reviewed the recorded build, smoke, audit and prior targeted tests without rerunning gates. See `review/review-framework.md`, `review/round-2/merged.md` and `review/round-2/verdict.json`.

Implement-fix-3 addresses M8. `invoice-paid.json` now has `amount_due` 100 with `amount_paid` 100, `amount_remaining` 0, and `amount_overpaid` 0. `billing_reason` `subscription_cycle` has `parent.type` `subscription_details`, and the only line is `subscription_item_details` with the same subscription id (`sub_1MowQVLkdIwHu7ixeRlqHVzs`). The line period is that subscription item's documented current period. 727-001, 727-002, and 727-003 require the offline fixture test to check the amounts and that shared id. The invoice grant rule is unchanged.

Round 3, general, effort 2, at `47566ae311e839a8e90490b2eca902b5fc8a4fa9`. Clean disposition after three rounds. All eight bugs (M1–M8) fixed, zero open, zero exceptions, no suggestions or nits. The paid invoice balances and its recurring line shares the invoice subscription id. All three child checklists require both checks. The goal restatement matches the task. Reviewed the recorded build and audit and the earlier smoke and targeted tests without rerunning gates. See `review/review-framework.md`, `review/round-3/merged.md` and `review/round-3/verdict.json`.

## Checklist additions

- Deferred: Stripe Connect, parent-pays-for-children, `send_invoice` subscriptions, a reconcile timer, `Stripe.net`, Adyen, Braintree, Paddle, and a general ledger.

## Spec corrections

- Original (Notes): "Coordinate customer/subscription ownership abstractions with the Opt-In Multi-Tenancy RFC so billing subjects work cleanly for both single-principal and organization-scoped apps." Change: this wave keys every billing row by `PrincipalId`. There is no `OrganizationId` column and no `BillingSubject` pair. Parent-pays and an organization plan wait until task 729 names an organization id. The goal is unchanged: the seam is defined, and the column is not shipped ahead of that id.
- Original (invariant 5): a grant requires the fetched snapshot to be paid and `amount_paid` to be positive, for both resources. Change: a Checkout Session grants from `payment_status` `paid` and a positive `amount_total`. An Invoice grants from `status` `paid` and a positive `amount_paid`. The documented fixtures beside `rfc/rfc.md` are the shapes the children load. The goal is unchanged: one grant per economic payment.
- Original (Decision 4 resolution): if the stored snapshot was fetched later, do not overwrite it. Change: capture the projection revision before the fetch, compare it under the write lock, and retry a conflicting fetch outside the transaction. A first insert that loses the unique resource id rolls back and does not overwrite the winner. Arrival time is not a revision.
- Original (Decision 4 reconcile): the operator command re-fetches stored subscription ids and catalog invoices. Change: it also retrieves unresolved Checkout Session ids this server stored at create time, so a paid pack whose webhook and redirect never arrive can still grant once.
- Original (Decision 3 clawback): the ledger operation id protects the debit, and a zero amount only writes a shortfall. Change: a unique refund effect stores that attempt's debit and shortfall and is checked before any recomputation. A later balance does not rewrite it.
- Original (Decision 3 resolution): the reader returns status, feature access, and pack grant amounts. Change: the same read also returns quotas for flat, tiered, and quantity prices, with the boundaries in the resolution. Prepaid credit stays on the ledger.
- Original (Decision 6 resolution): do not add `TimeWarp.Billing` to `PlatformPinIncludeFragments`. Change: that exclusion stays, and 727-003 adds a separate rewrite used only for `--billing true`, so both billing package versions become `2.0.0-smoke` while the platform pin count stays 11.
- Original (invariant 5): the invoice fixture is a paid invoice with `status` `paid`, `amount_paid` 100, and no `payment_status`. Change: that document is a `subscription_cycle` invoice whose `amount_due` is 100, whose `amount_remaining` and `amount_overpaid` are 0, and whose `parent.subscription_details.subscription` matches the recurring line. The offline fixture test checks those amounts and that shared id. The grant rule is unchanged: an invoice still grants from `status` `paid` and a positive `amount_paid`.

## Refactor proposal

None. The children add the libraries. This task does not move the credit ledger.

## Review

- Round 1: Blocked — open M1, M2, M3, M4, M5, M6, M7
- Round 2: Blocked — open M8
- Round 3: Done
