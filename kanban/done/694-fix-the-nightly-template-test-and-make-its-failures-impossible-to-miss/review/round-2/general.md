# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 9c10894470040cc7d9f255eac2940230adad8c55..fd3286b72103c73b4c21102061708338c499dbb6
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: .github/scripts/nightly-alert.py:63

Violation, now fixed. Repeat failures only rewrote the issue body, which was not expected to notify Steven. When the issue already exists, report() now also posts a comment to issues/{n}/comments with the run link, conclusion, variants and tests. api() uses PATCH only for issues/<number> and POST otherwise. The offline test asserts the PATCH and the POST comment for failure, cancellation and timeout. work.md records how the notification is expected to work and that delivery to a real inbox was not tested.

### M2 — Severity: bug — Status: fixed

- Location: source/container-apps/web/projects/web-infrastructure/global-usings.cs:28

Violation, now fixed. NoPostgres apps failed to compile with CS0246 on ChatKeyMergeStep after task 678. Master is merged in 0639b1191 and the AgentChats using now sits outside the postgres block. Hosted nightly run 51859692284 succeeded on 06b88acdc, and only the task's work.md changed after that commit. work.md cites the break as evidence for the possible pull request check, which still needs Steven's agreement.

### M3 — Severity: suggestion — Status: fixed

- Location: source/libraries/timewarp-identity/settings/scope-instructions-rules.cs:31

Opportunity, resolved by the follow-up route the finding allowed. The code is unchanged: the default Ask scope text still suggests /Feedback in apps without Postgres. Task 694-001 is filed in to-do with a Lands-with: 694 line. It covers the relay default, both settings contracts and a test for each variant, and work.md links it.

### M4 — Severity: nit — Status: fixed

- Location: .github/scripts/nightly-alert.py:30

Opportunity, now fixed. A FAILED line without a Smoke name now adds the text after the dash as the failure. This covers the dotted-name app, UserSecretsId and ingress-port lines that template-smoke-runner.cs writes. The offline test covers Contoso.Shop and template UserSecretsId values.

### M5 — Severity: nit — Status: wontfix

- Location: tests/container-apps/web/web-spa-playwright-tests/design-system-catalog-playwright-tests.cs:29

Opportunity. An intermittent failure is recorded without a cause or a follow-up task. Trigger (produced): the local SmokeNoPostgres app-test run in work.md, where Catalog_Should_DeepLink_Filter_And_Reject_An_Unknown_Slug waited for the app bar after an unhandled error at /DesignSystem. Impact: if it recurs, a nightly fails, and the page itself may have a defect. This test grants the Developer role right after sign-in, the same order the dark-theme tests used before 0012c8948, but nothing shows that this caused the error. Fix: on the next occurrence, capture the browser console and server log, then file a task. Recurrence: have PlaywrightPageLoad include browser console errors in its timeout message. Rationale for wontfix: I found no saved log to diagnose from, the test passed 3/3 in isolation, it did not fail in the two later hosted matrix runs, and the new alert will name it if it returns.

## Reviewer notes

Reviewed the changes since round 1: the alert script and its offline test, the web-infrastructure global usings, the Settings redaction test, the merge of master, follow-up task 694-001 and the updated work.md. M1, M2 and M4 are fixed in code. M3 is resolved by the follow-up task the finding allowed.

Targeted commands: `python3 .github/scripts/test-nightly-alert.py`, to confirm the repeat-failure comment and the fallback for failures without a variant name (passed). I also ran the script's failures() parser on the hosted logs of runs 51828884399 and 51801946209, to look for missing or wrong variant names; none were found. GitHub reports run 51859692284 as successful on 06b88acdc, and only work.md changed after it.

The redaction test change adds a readiness condition and an extra leak check on each sample, and removes no assertion. The failed run's log supports the recorded cause: the Settings summary contained only the heading. The merge conflicted only in this task's work.md. The master changes it brought in belong to task 678, which had its own review, so I did not review them again beyond their effect on NoPostgres.

One new nit, M5, records an unexplained local failure as wontfix. No finding is open.
