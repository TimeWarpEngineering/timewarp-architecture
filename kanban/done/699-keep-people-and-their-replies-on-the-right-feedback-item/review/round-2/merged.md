# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: af565172e96cf0cc3ef0a8d78ccc0707fab3dcc3..9f1cdbc645ea058e7ab1acd34bec416beb9a013e
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 1 | 2 | 0 |
| suggestion | 1 | 2 | 0 |
| nit | 0 | 2 | 0 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/feedback/feedback-state.open-feedback.cs:68

Violation, fixed. An agent reading another filing blanked the filing page the person was on. HandleSuccess and HandleError now compare the requested id with the id in the live address, and leave the item, thread, status and LoadError alone when they differ. FeedbackItemPage also keeps its section mounted while an item is showing, so the reply box survives. Opening_Another_Filing_Leaves_The_Addressed_Thread_Intact covers a successful open and a 500. The failure branch now reports nothing; that is M8.

### M2 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/feedback/pages/FeedbackListPage.razor:382

Violation, fixed. Text typed while a report was sending was erased when it landed. SubmitAsync now snapshots the four fields, resets only those still equal to the snapshot, and removes previews only for attachment ids on the receipt. Title and Details bind on input, so a focused edit is counted. Covered by Edits_During_Submit_Should_Remain_In_The_Next_Draft and the browser test Receipt_Should_Keep_Edits_In_The_Focused_Field.

### M3 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/application/command-palette/command-palette-runner.cs:51

Opportunity, fixed. 'List my feedback' did nothing when the person was already on /Feedback. The runner now navigates only from other pages and runs the command on /Feedback. The palette test expects one request in that case. The parameter added for this causes M7.

### M4 — Severity: nit — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/admin/roles/role-state/role-state.open-new-role.cs:11

Opportunity, fixed. The role navigation Design region no longer cites OpenFeedback, and the palette runner's Design region explains why List my feedback opens its page first.

### M5 — Severity: suggestion — Status: fixed

- Axis: general
- Location: kanban/in-progress/699-keep-people-and-their-replies-on-the-right-feedback-item/work.md

Opportunity, fixed. The recorded test run missed suites covering the changed code. Results now record the whole web-spa-integration-tests project at 802/802, run again after the last product change.

### M6 — Severity: nit — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/feedback/pages/FeedbackListPage.razor:531

Opportunity, fixed. The spinner moved the submit button while sending. It now renders before the button in the right-aligned row. feedback-list-page-sending.png and feedback-list-page.png show the button in the same place.

### M7 — Severity: bug — Status: open

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/application/command-palette/command-palette-runner.cs:26

Violation. An app generated without Postgres should no longer build. RunAsync gained a `currentPath` parameter that is read only inside `#if postgres`. Trigger (produced): `--postgres false`, which the nightly template-smoke matrix builds as SmokeNoPostgres (template-smoke-matrix.cs:55). With the flag off the parameter is unused, .editorconfig:367 sets RCS1163 to warning, and Directory.Build.props:66 treats warnings as errors. Impact: every Postgres-off app fails to compile, and PR CI does not show it because it builds only the default variant. Targeted command, run to check this one suspicion: `dotnet build` of a scratch project outside the worktree with a cut-down copy of this method, Roslynator.Analyzers 5.1.0 and the same rule severity. Flag off gave 'error RCS1163: Unused parameter currentPath'; with postgres defined it built clean. Fix: make the parameter used in every variant, for example by adding `_ = currentPath;` in an `#else` branch of the existing `#if postgres`, or move the /Feedback check out of the runner so the parameter is not needed. Then run `dev template-smoke --matrix`, which AGENTS.md asks for on `#if flag` changes, and record the result under How to validate. Recurrence: the matrix already catches this; recording it before the PR is the missing step.

### M8 — Severity: suggestion — Status: open

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/feedback/feedback-state.open-feedback.cs:86

Opportunity. A failed open of another filing is now silent. Trigger (produced): the person is on /Feedback/A and the agent opens id B, which is missing or returns an error. HandleError returns before base.HandleError, so no ProblemDetailsNotification is published. AgentCallOutcome stays empty, so CatalogAgentFunction and WebMcpDispatcher both report Completed: true with a null result and no error. Impact: neither the person nor the agent learns that the read failed. Before this fix pass the problem notification was still published. Fix: when ViewingAnotherFiling() is true, skip only the state changes and still call base.HandleError. Recurrence: extend the failing case of Opening_Another_Filing_Leaves_The_Addressed_Thread_Intact to expect an error message in NotificationState while the item, thread and LoadError stay unchanged.

## Evidence

- feedback-admin-item-page.png
- feedback-admin-list-page.png
- command-palette.png
- feedback-item-page.png
- feedback-list-page.png
- feedback-list-page-sending.png
- feedback-item-page-reply.png

## Reviewer summary

Round 2 review of the fix delta (67e48035c) at 9f1cdbc64. All six round 1 findings are fixed, but the fixes introduce two new findings, so this needs another fix pass.

- M7 (bug): the palette runner's new `currentPath` parameter is read only inside `#if postgres`. An app generated with Postgres off has an unused parameter, and RCS1163 is a build error in this repo. PR CI builds only the default variant, so the failure would first show in the nightly matrix.
- M8 (suggestion): when an agent opens a different filing and it fails, the handler now returns without publishing anything. The person sees no notification, and the agent is told the call completed with an empty result.

I ran one targeted command, to check M7. It was a `dotnet build` of a scratch project in /tmp (since deleted) holding a cut-down copy of the runner method, with Roslynator.Analyzers 5.1.0, RCS1163 as a warning and warnings as errors. With the flag off it failed with "error RCS1163: Unused parameter 'currentPath'". With `postgres` defined it built clean. I did not build the real app with Postgres off. M8 comes from reading the code.

I did not run the repo build, tests or audit. The recorded results cover the default variant: build clean, SPA integration project 802/802, feedback Playwright files 9/9 and 4/4. The admin Playwright file needed a retry after a Chromium network error. The record has no Postgres-off template smoke, which M7 asks for.

I opened the five required screenshots plus the sending and reply ones. Titles, content and placement are right, and nothing in them needs a finding. The goal restatement matches the task, so there is no misread to record. I wrote no kitchen files.

## Reviewer detail

fix pass needed for open findings M7, M8
