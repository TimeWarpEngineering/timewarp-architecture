# Review round 3 — general

Written by the host from review/round-3/verdict.json.

- Scope reviewed: 9f1cdbc645ea058e7ab1acd34bec416beb9a013e..27f9c42fc59009271fe509d09f2dfe762582995a
- Round: 3
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/container-apps/web/projects/web-spa/features/feedback/feedback-state.open-feedback.cs:71

Violation, fixed. An agent reading another filing blanked the filing page the person was on. HandleSuccess and HandleError compare the requested id with the id in the live address and leave the page state alone when they differ. The merge kept this. Opening_Another_Filing_Leaves_The_Addressed_Thread_Intact now reads the agent result through CaptureAsync and still covers success and a 500.

### M2 — Severity: bug — Status: fixed

- Location: source/container-apps/web/projects/web-spa/features/feedback/pages/FeedbackListPage.razor:389

Violation, fixed. Text typed while a report was sending was erased when it landed. SubmitAsync resets only the fields that still equal the submitted snapshot and removes previews only for attachments on the receipt. The merge left this unchanged.

### M3 — Severity: suggestion — Status: fixed

- Location: source/container-apps/web/projects/web-spa/features/application/command-palette/command-palette-runner.cs:51

Opportunity, fixed. 'List my feedback' did nothing when the person was already on /Feedback. The runner navigates only from other pages and runs the command on /Feedback. The palette test expects one request in that case.

### M4 — Severity: nit — Status: fixed

- Location: source/container-apps/web/projects/web-spa/features/admin/roles/role-state/role-state.open-new-role.cs:11

Opportunity, fixed. The role navigation Design region no longer cites OpenFeedback, and the palette runner's Design region explains why List my feedback opens its page first.

### M5 — Severity: suggestion — Status: fixed

- Location: kanban/in-progress/699-keep-people-and-their-replies-on-the-right-feedback-item/work.md

Opportunity, fixed. The recorded test run missed suites covering the changed code. Results record the whole web-spa-integration-tests project at 802/802 before the merge, and the suites touched by the conflict resolution were rerun after it.

### M6 — Severity: nit — Status: fixed

- Location: source/container-apps/web/projects/web-spa/features/feedback/pages/FeedbackListPage.razor:538

Opportunity, fixed. The spinner moved the submit button while sending. It now renders before the button in the right-aligned row, so the button keeps its place.

### M7 — Severity: bug — Status: fixed

- Location: source/container-apps/web/projects/web-spa/features/application/command-palette/command-palette-runner.cs:57

Violation, fixed. The currentPath parameter was unused in apps generated without Postgres, which is a build error (RCS1163). An #else branch now discards it. The same pass made the System.Text.Json.Serialization global using unconditional, because Postgres-off contracts need it. The record shows template-smoke --matrix passing all eight variants on that commit. The later merge breaks the Postgres-off variant for a different reason; that is M9.

### M8 — Severity: suggestion — Status: fixed

- Location: source/container-apps/web/projects/web-spa/features/feedback/feedback-state.open-feedback.cs:86

Opportunity, fixed. A failed open of another filing was silent. HandleError now always calls base.HandleError, so the person gets the shell notification, and it gives the agent an OpenFailed result with a generic message. The addressed item, thread, status and LoadError stay unchanged. The failing case of Opening_Another_Filing_Leaves_The_Addressed_Thread_Intact checks the notification and the agent result.

### M9 — Severity: bug — Status: open

- Location: tests/container-apps/web/web-spa-integration-tests/features/base/save-outcome-tests.cs:366

Violation. The SPA test project cannot compile in an app generated without Postgres. Trigger (produced): --postgres false, which the template smoke matrix builds as SmokeNoPostgres and the nightly runs. save-outcome-tests.cs has no #if postgres region and is not in the (!postgres) exclude list in .template.config/template.json, but that list removes the feedback pages, state and contracts it names (FeedbackListPage, FeedbackItemPage, FeedbackAdminItemPage, FeedbackState, SubmitFeedback, ListMyFeedback, GetFeedback, GetFeedbackForAdmin). The project is in the generated solution. The file came from task 700 with the merge, so master already has the break, and this branch adds feedback-only code at lines 366-368 and 410-411. Task 699's Notes say to keep these tests out of variants without feedback. The recorded eight-variant matrix pass is from before the merge. Targeted command, run to check this one suspicion: dotnet new timewarp-architecture --postgres false in a /tmp scratch folder from a copy of the template config, SPA features, feedback slice and SPA tests, with no build. The output kept every feedback reference in this file and contained none of the feedback pages, FeedbackState, SubmitFeedback or GetFeedback. The compile error is inferred from that. Impact: Postgres-off apps fail their solution build and the nightly goes red; PR CI builds only the default variant and does not show it. Fix: wrap the feedback-only tests, the feedback branch in Render and the feedback response cases in #if postgres, as neighbouring test files do, and keep the other save tests in every variant. Excluding the whole file would drop those. Then run ./bin/dev template-smoke --variant SmokeNoPostgres (or --matrix) on the merged code and record the result under How to validate. Recurrence: the matrix already catches this; rerun it after a merge that touches feedback code.

## Reviewer notes

Reviewed the changes since round 2: the M7 and M8 fix commit db05c2016, and the merge ba677adef with master 5d40c8116, including its conflict resolutions in the API handler, both feedback item pages, the open-feedback handler and the tests. The merge keeps both sides' behaviour. Queries alone check the session, replies use the per-dispatch outcome and still refuse an item that is not the one in the address, and thrown opens still become a normal failure. Agent results are captured per call, so a failed read of another filing reaches the agent and the shell without touching the page. M7 and M8 are fixed, and M1 to M6 still hold. One new bug: save-outcome-tests.cs, which came in with the merge and was extended here, uses feedback types that apps generated without Postgres do not have, and the recorded matrix run predates it (M9). The five required screenshots read correctly as product pages. The goal restatement matches the task.
