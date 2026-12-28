# Review round 4 — general

Written by the host from review/round-4/verdict.json.

- Scope reviewed: 27f9c42fc59009271fe509d09f2dfe762582995a..754f8adf3973e2d7f12e541be771375fc5482c7d
- Round: 4
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/container-apps/web/projects/web-spa/features/feedback/feedback-state.open-feedback.cs:71

Violation, fixed. An agent reading another filing blanked the filing page the person was on. The handler now compares the requested id with the id in the live address and leaves the page state alone when they differ. Unchanged since round 3.

### M2 — Severity: bug — Status: fixed

- Location: source/container-apps/web/projects/web-spa/features/feedback/pages/FeedbackListPage.razor:389

Violation, fixed. Text typed while a report was sending was erased when it landed. A successful send now resets only the fields that still equal the submitted snapshot and removes previews only for attachments on the receipt. Unchanged since round 3.

### M3 — Severity: suggestion — Status: fixed

- Location: source/container-apps/web/projects/web-spa/features/application/command-palette/command-palette-runner.cs:51

Opportunity, fixed. 'List my feedback' did nothing when the person was already on /Feedback. The runner now runs the command on that page and navigates only from other pages. Unchanged since round 3.

### M4 — Severity: nit — Status: fixed

- Location: source/container-apps/web/projects/web-spa/features/admin/roles/role-state/role-state.open-new-role.cs:11

Opportunity, fixed. The role navigation Design region no longer cites OpenFeedback, and the palette runner's Design region explains why List my feedback opens its page first. Unchanged since round 3.

### M5 — Severity: suggestion — Status: fixed

- Location: kanban/in-progress/699-keep-people-and-their-replies-on-the-right-feedback-item/work.md

Opportunity, fixed. The recorded test run missed suites covering the changed code. Results record the whole web-spa-integration-tests project at 802/802 before the merge, and the suites touched by the merge and by the M9 fix were rerun afterwards.

### M6 — Severity: nit — Status: fixed

- Location: source/container-apps/web/projects/web-spa/features/feedback/pages/FeedbackListPage.razor:538

Opportunity, fixed. The spinner moved the submit button while sending. It now renders before the button in the right-aligned row, so the button keeps its place. Unchanged since round 3.

### M7 — Severity: bug — Status: fixed

- Location: source/container-apps/web/projects/web-spa/features/application/command-palette/command-palette-runner.cs:57

Violation, fixed. The currentPath parameter was unused in apps generated without Postgres, which is a build error there. An #else branch discards it. The recorded SmokeNoPostgres run after the merge and the M9 fix passes.

### M8 — Severity: suggestion — Status: fixed

- Location: source/container-apps/web/projects/web-spa/features/feedback/feedback-state.open-feedback.cs:86

Opportunity, fixed. A failed open of another filing was silent. The person now gets the shell notification and the agent gets a generic failure result, while the addressed item stays unchanged. Unchanged since round 3.

### M9 — Severity: bug — Status: fixed

- Location: tests/container-apps/web/web-spa-integration-tests/features/base/save-outcome-tests.cs:87

Violation, fixed. The SPA test project could not compile in an app generated without Postgres, because save-outcome-tests.cs used feedback types that such an app does not have. Commit 2cac04fd4 puts the six feedback tests, the feedback branch in Render and the feedback response cases inside #if postgres, and leaves the other 19 tests in every variant. The remaining feedback text outside the guards is the draft key string and the AcceptReply flag, and neither needs a feedback type. The blank lines sit inside the guards, so stripping them does not trigger IDE2000. Results record template-smoke --variant SmokeNoPostgres passing after the fix, with 19 save tests and 7 ask-rejection tests in the generated app.

## Reviewer notes

Reviewed the changes since round 3, 27f9c42fc..754f8adf3. The only code change is commit 2cac04fd4 in save-outcome-tests.cs and ask-rejection-tests.cs; the rest is kanban files. Checked every feedback reference in both files against the postgres guards, counted 6 guarded and 19 unguarded save tests, and confirmed that no assertion or test was weakened. The recorded build, both test suites, SmokeNoPostgres and the audit all ran after the fix and cover it. M9 is fixed. No product code changed since round 3, so M1 to M8 stand as fixed. The five required screenshots read correctly as product pages: the filer page is titled with the filing, the admin page shows the same filing with its review controls, the review search holds the full word in a focused box, the list page keeps the next draft above the receipt, and the palette shows List my feedback. The goal restatement matches the task. No new findings.
