# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 9c10894470040cc7d9f255eac2940230adad8c55..fd3286b72103c73b4c21102061708338c499dbb6
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 2 | 0 |
| suggestion | 0 | 1 | 0 |
| nit | 0 | 1 | 1 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: .github/scripts/nightly-alert.py:63

Violation, now fixed. Repeat failures only rewrote the issue body, which was not expected to notify Steven. When the issue already exists, report() now also posts a comment to issues/{n}/comments with the run link, conclusion, variants and tests. api() uses PATCH only for issues/<number> and POST otherwise. The offline test asserts the PATCH and the POST comment for failure, cancellation and timeout. work.md records how the notification is expected to work and that delivery to a real inbox was not tested.

### M2 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-infrastructure/global-usings.cs:28

Violation, now fixed. NoPostgres apps failed to compile with CS0246 on ChatKeyMergeStep after task 678. Master is merged in 0639b1191 and the AgentChats using now sits outside the postgres block. Hosted nightly run 51859692284 succeeded on 06b88acdc, and only the task's work.md changed after that commit. work.md cites the break as evidence for the possible pull request check, which still needs Steven's agreement.

### M3 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/libraries/timewarp-identity/settings/scope-instructions-rules.cs:31

Opportunity, resolved by the follow-up route the finding allowed. The code is unchanged: the default Ask scope text still suggests /Feedback in apps without Postgres. Task 694-001 is filed in to-do with a Lands-with: 694 line. It covers the relay default, both settings contracts and a test for each variant, and work.md links it.

### M4 — Severity: nit — Status: fixed

- Axis: general
- Location: .github/scripts/nightly-alert.py:30

Opportunity, now fixed. A FAILED line without a Smoke name now adds the text after the dash as the failure. This covers the dotted-name app, UserSecretsId and ingress-port lines that template-smoke-runner.cs writes. The offline test covers Contoso.Shop and template UserSecretsId values.

### M5 — Severity: nit — Status: wontfix

- Axis: general
- Location: tests/container-apps/web/web-spa-playwright-tests/design-system-catalog-playwright-tests.cs:29

Opportunity. An intermittent failure is recorded without a cause or a follow-up task. Trigger (produced): the local SmokeNoPostgres app-test run in work.md, where Catalog_Should_DeepLink_Filter_And_Reject_An_Unknown_Slug waited for the app bar after an unhandled error at /DesignSystem. Impact: if it recurs, a nightly fails, and the page itself may have a defect. This test grants the Developer role right after sign-in, the same order the dark-theme tests used before 0012c8948, but nothing shows that this caused the error. Fix: on the next occurrence, capture the browser console and server log, then file a task. Recurrence: have PlaywrightPageLoad include browser console errors in its timeout message. Rationale for wontfix: I found no saved log to diagnose from, the test passed 3/3 in isolation, it did not fail in the two later hosted matrix runs, and the new alert will name it if it returns.

## Reviewer summary

Round 2 review of fd3286b72, covering the changes since round 1. All four round 1 findings are resolved and none are open. I recorded one new nit as wontfix, so the disposition is accepted-exceptions.

What I checked:
- **Alert (M1, M4).** Each repeat failure now updates the open issue and also posts a comment, and a failed check without a variant name is reported by its reason. The offline alert test passes. I also ran the log parser on two real failed logs. It named both failing variants and their test in run 51828884399, and all seven failing variants in scheduled run 51801946209.
- **NoPostgres compile break (M2).** Master is merged and the `AgentChats` import now sits outside the postgres block. Hosted nightly run 51859692284 succeeded on 06b88acdc, and only the task's `work.md` changed after that commit. Master is one commit ahead, and that commit touches only this task's kanban files.
- **Settings redaction test.** The change is a real wait, not a weaker check. In the failed run, the Settings summary held only the word "Passkeys". The test now waits for the credential row, rejects the fingerprint on every sample, and keeps both original assertions.
- **Ask scope text (M3).** Follow-up task 694-001 is filed, as the finding allowed. Until it is done, a NoPostgres app can still point people to `/Feedback` in that text.
- **Goal restatement.** It matches the task, so there is no misread to record.

Remaining risks:
- **M5.** `work.md` records one local failure of the design system catalog test, after an unhandled error at `/DesignSystem`. The cause is unknown and I found no saved log. It did not appear in the final hosted run.
- **Delivery to Steven.** Nobody has confirmed that a GitHub notification reaches a real inbox. The first scheduled failure after the merge will be the first live test.
- **Alert test.** As round 1 noted, CI does not run the offline alert test.

I ran no build, test suite or audit. I wrote the disposition in `work.md` and `review/disposition.md`, and left both unstaged for the host.
