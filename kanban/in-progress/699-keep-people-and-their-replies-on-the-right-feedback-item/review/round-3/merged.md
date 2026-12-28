# Review round 3 — merged

Written by the host from review/round-3/verdict.json.

- Scope reviewed: 9f1cdbc645ea058e7ab1acd34bec416beb9a013e..27f9c42fc59009271fe509d09f2dfe762582995a
- Round: 3
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 1 | 3 | 0 |
| suggestion | 0 | 3 | 0 |
| nit | 0 | 2 | 0 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/feedback/feedback-state.open-feedback.cs:71

Violation, fixed. An agent reading another filing blanked the filing page the person was on. HandleSuccess and HandleError compare the requested id with the id in the live address and leave the page state alone when they differ. The merge kept this. Opening_Another_Filing_Leaves_The_Addressed_Thread_Intact now reads the agent result through CaptureAsync and still covers success and a 500.

### M2 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/feedback/pages/FeedbackListPage.razor:389

Violation, fixed. Text typed while a report was sending was erased when it landed. SubmitAsync resets only the fields that still equal the submitted snapshot and removes previews only for attachments on the receipt. The merge left this unchanged.

### M3 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/application/command-palette/command-palette-runner.cs:51

Opportunity, fixed. 'List my feedback' did nothing when the person was already on /Feedback. The runner navigates only from other pages and runs the command on /Feedback. The palette test expects one request in that case.

### M4 — Severity: nit — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/admin/roles/role-state/role-state.open-new-role.cs:11

Opportunity, fixed. The role navigation Design region no longer cites OpenFeedback, and the palette runner's Design region explains why List my feedback opens its page first.

### M5 — Severity: suggestion — Status: fixed

- Axis: general
- Location: kanban/in-progress/699-keep-people-and-their-replies-on-the-right-feedback-item/work.md

Opportunity, fixed. The recorded test run missed suites covering the changed code. Results record the whole web-spa-integration-tests project at 802/802 before the merge, and the suites touched by the conflict resolution were rerun after it.

### M6 — Severity: nit — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/feedback/pages/FeedbackListPage.razor:538

Opportunity, fixed. The spinner moved the submit button while sending. It now renders before the button in the right-aligned row, so the button keeps its place.

### M7 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/application/command-palette/command-palette-runner.cs:57

Violation, fixed. The currentPath parameter was unused in apps generated without Postgres, which is a build error (RCS1163). An #else branch now discards it. The same pass made the System.Text.Json.Serialization global using unconditional, because Postgres-off contracts need it. The record shows template-smoke --matrix passing all eight variants on that commit. The later merge breaks the Postgres-off variant for a different reason; that is M9.

### M8 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/feedback/feedback-state.open-feedback.cs:86

Opportunity, fixed. A failed open of another filing was silent. HandleError now always calls base.HandleError, so the person gets the shell notification, and it gives the agent an OpenFailed result with a generic message. The addressed item, thread, status and LoadError stay unchanged. The failing case of Opening_Another_Filing_Leaves_The_Addressed_Thread_Intact checks the notification and the agent result.

### M9 — Severity: bug — Status: open

- Axis: general
- Location: tests/container-apps/web/web-spa-integration-tests/features/base/save-outcome-tests.cs:366

Violation. The SPA test project cannot compile in an app generated without Postgres. Trigger (produced): --postgres false, which the template smoke matrix builds as SmokeNoPostgres and the nightly runs. save-outcome-tests.cs has no #if postgres region and is not in the (!postgres) exclude list in .template.config/template.json, but that list removes the feedback pages, state and contracts it names (FeedbackListPage, FeedbackItemPage, FeedbackAdminItemPage, FeedbackState, SubmitFeedback, ListMyFeedback, GetFeedback, GetFeedbackForAdmin). The project is in the generated solution. The file came from task 700 with the merge, so master already has the break, and this branch adds feedback-only code at lines 366-368 and 410-411. Task 699's Notes say to keep these tests out of variants without feedback. The recorded eight-variant matrix pass is from before the merge. Targeted command, run to check this one suspicion: dotnet new timewarp-architecture --postgres false in a /tmp scratch folder from a copy of the template config, SPA features, feedback slice and SPA tests, with no build. The output kept every feedback reference in this file and contained none of the feedback pages, FeedbackState, SubmitFeedback or GetFeedback. The compile error is inferred from that. Impact: Postgres-off apps fail their solution build and the nightly goes red; PR CI builds only the default variant and does not show it. Fix: wrap the feedback-only tests, the feedback branch in Render and the feedback response cases in #if postgres, as neighbouring test files do, and keep the other save tests in every variant. Excluding the whole file would drop those. Then run ./bin/dev template-smoke --variant SmokeNoPostgres (or --matrix) on the merged code and record the result under How to validate. Recurrence: the matrix already catches this; rerun it after a merge that touches feedback code.

## Evidence

- feedback-admin-item-page.png
- feedback-admin-list-page.png
- command-palette.png
- feedback-item-page.png
- feedback-list-page.png

## Reviewer summary

Round 3 review of the changes since round 2 (db05c2016 and the master merge ba677adef), at 27f9c42fc. M7 and M8 are fixed and M1 to M6 still hold after the merge. One new bug, M9, needs a fix pass.

M9: the merge brought in task 700's save-outcome-tests.cs, and this branch added more feedback-only code to it. Nothing removes or guards that code when an app is generated without Postgres, but the feedback pages, state and contracts are removed. The SPA test project in such an app therefore cannot compile. The problem started on master with task 700, and this branch widens it. The recorded eight-variant template smoke ran before the merge, so it does not cover this. PR CI builds only the default variant, so the failure would first show in the nightly run.

I ran one targeted check for M9: generating a Postgres-off app in a /tmp scratch folder, with no build. It took three tries. The first had a bad flag. The second, from the whole worktree, stopped partway on a kanban file that has nothing to do with this change. The third used a copy of only the template config, the SPA features, the feedback slice and the SPA tests, and it succeeded. The generated test file still had every feedback reference, and none of the types it names were generated. I did not compile it, so the compile failure is inferred from the missing types. The scratch folder is deleted.

I ran no repo build, tests or audit. After the merge, the implementer recorded a clean build, feedback-admin-state 19/19, nested dispatch 1/1, save-outcome 25/25 on a second run after two test fixes, feedback Playwright 9/9, and audit 49 passed with 0 failures. The full SPA project (802/802) and the template matrix were last run before the merge.

I opened all five screenshots. Titles, placement and copy fit each page, and none needs a finding. The goal restatement matches the task, so there is no misread to record. I wrote no kitchen files.

Follow-up outside this task, already on master from task 700: if the first list load on /Feedback fails, running 'List my feedback' from the palette loads the rows, but 'Could not load your feedback. Please try again.' stays above them. Only the page's first load sets that message.

## Reviewer detail

fix pass needed for open findings M9
