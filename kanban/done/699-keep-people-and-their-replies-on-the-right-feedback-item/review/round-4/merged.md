# Review round 4 — merged

Written by the host from review/round-4/verdict.json.

- Scope reviewed: 27f9c42fc59009271fe509d09f2dfe762582995a..754f8adf3973e2d7f12e541be771375fc5482c7d
- Round: 4
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 4 | 0 |
| suggestion | 0 | 3 | 0 |
| nit | 0 | 2 | 0 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/feedback/feedback-state.open-feedback.cs:71

Violation, fixed. An agent reading another filing blanked the filing page the person was on. The handler now compares the requested id with the id in the live address and leaves the page state alone when they differ. Unchanged since round 3.

### M2 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/feedback/pages/FeedbackListPage.razor:389

Violation, fixed. Text typed while a report was sending was erased when it landed. A successful send now resets only the fields that still equal the submitted snapshot and removes previews only for attachments on the receipt. Unchanged since round 3.

### M3 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/application/command-palette/command-palette-runner.cs:51

Opportunity, fixed. 'List my feedback' did nothing when the person was already on /Feedback. The runner now runs the command on that page and navigates only from other pages. Unchanged since round 3.

### M4 — Severity: nit — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/admin/roles/role-state/role-state.open-new-role.cs:11

Opportunity, fixed. The role navigation Design region no longer cites OpenFeedback, and the palette runner's Design region explains why List my feedback opens its page first. Unchanged since round 3.

### M5 — Severity: suggestion — Status: fixed

- Axis: general
- Location: kanban/in-progress/699-keep-people-and-their-replies-on-the-right-feedback-item/work.md

Opportunity, fixed. The recorded test run missed suites covering the changed code. Results record the whole web-spa-integration-tests project at 802/802 before the merge, and the suites touched by the merge and by the M9 fix were rerun afterwards.

### M6 — Severity: nit — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/feedback/pages/FeedbackListPage.razor:538

Opportunity, fixed. The spinner moved the submit button while sending. It now renders before the button in the right-aligned row, so the button keeps its place. Unchanged since round 3.

### M7 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/application/command-palette/command-palette-runner.cs:57

Violation, fixed. The currentPath parameter was unused in apps generated without Postgres, which is a build error there. An #else branch discards it. The recorded SmokeNoPostgres run after the merge and the M9 fix passes.

### M8 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/feedback/feedback-state.open-feedback.cs:86

Opportunity, fixed. A failed open of another filing was silent. The person now gets the shell notification and the agent gets a generic failure result, while the addressed item stays unchanged. Unchanged since round 3.

### M9 — Severity: bug — Status: fixed

- Axis: general
- Location: tests/container-apps/web/web-spa-integration-tests/features/base/save-outcome-tests.cs:87

Violation, fixed. The SPA test project could not compile in an app generated without Postgres, because save-outcome-tests.cs used feedback types that such an app does not have. Commit 2cac04fd4 puts the six feedback tests, the feedback branch in Render and the feedback response cases inside #if postgres, and leaves the other 19 tests in every variant. The remaining feedback text outside the guards is the draft key string and the AcceptReply flag, and neither needs a feedback type. The blank lines sit inside the guards, so stripping them does not trigger IDE2000. Results record template-smoke --variant SmokeNoPostgres passing after the fix, with 19 save tests and 7 ask-rejection tests in the generated app.

## Evidence

- feedback-admin-item-page.png
- feedback-admin-list-page.png
- command-palette.png
- feedback-item-page.png
- feedback-list-page.png

## Reviewer summary

Round 4 covered the changes since round 3 (27f9c42fc..754f8adf3). The only code change is commit 2cac04fd4, which touches two SPA test files. M9 is fixed, M1 to M8 stay fixed, and there are no new findings, so the review is clean.

M9: in save-outcome-tests.cs, all six feedback tests, the feedback branch in Render and the feedback API responses are now inside `#if postgres`. The 19 other save tests stay in every variant. ask-rejection-tests.cs only had a blank line moved inside its existing guard. No assertion was loosened or removed.

I ran no build, tests, audit or targeted command; this rests on reading the diff and the implementer's record. After the fix they recorded:
- a build with 0 warnings and 0 errors
- save-outcome 25/25 and ask-rejection 8/8
- a passing SmokeNoPostgres template smoke, with 19 save tests and 7 ask-rejection tests in the generated app
- an audit with 50 passed and 0 failed

I opened all five screenshots. Titles, placement and copy fit each page. The goal restatement matches the task, so there is no misread to record. I added a short review disposition to `## Results` in work.md and left it unstaged.

Remaining risk: since the merge with master, the full SPA integration project (802/802 before the merge) and the other seven template variants have not been rerun. The suites touched by the merge and by this fix were rerun, as was SmokeNoPostgres. CI and the nightly matrix cover the rest.

Follow-up outside this task, carried from round 3 and already on master from task 700: if the first list load on /Feedback fails, running 'List my feedback' from the palette loads the rows but leaves the old load error above them.
