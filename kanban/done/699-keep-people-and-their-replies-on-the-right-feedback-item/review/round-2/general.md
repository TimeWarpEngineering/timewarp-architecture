# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: af565172e96cf0cc3ef0a8d78ccc0707fab3dcc3..9f1cdbc645ea058e7ab1acd34bec416beb9a013e
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/container-apps/web/projects/web-spa/features/feedback/feedback-state.open-feedback.cs:68

Violation, fixed. An agent reading another filing blanked the filing page the person was on. HandleSuccess and HandleError now compare the requested id with the id in the live address, and leave the item, thread, status and LoadError alone when they differ. FeedbackItemPage also keeps its section mounted while an item is showing, so the reply box survives. Opening_Another_Filing_Leaves_The_Addressed_Thread_Intact covers a successful open and a 500. The failure branch now reports nothing; that is M8.

### M2 — Severity: bug — Status: fixed

- Location: source/container-apps/web/projects/web-spa/features/feedback/pages/FeedbackListPage.razor:382

Violation, fixed. Text typed while a report was sending was erased when it landed. SubmitAsync now snapshots the four fields, resets only those still equal to the snapshot, and removes previews only for attachment ids on the receipt. Title and Details bind on input, so a focused edit is counted. Covered by Edits_During_Submit_Should_Remain_In_The_Next_Draft and the browser test Receipt_Should_Keep_Edits_In_The_Focused_Field.

### M3 — Severity: suggestion — Status: fixed

- Location: source/container-apps/web/projects/web-spa/features/application/command-palette/command-palette-runner.cs:51

Opportunity, fixed. 'List my feedback' did nothing when the person was already on /Feedback. The runner now navigates only from other pages and runs the command on /Feedback. The palette test expects one request in that case. The parameter added for this causes M7.

### M4 — Severity: nit — Status: fixed

- Location: source/container-apps/web/projects/web-spa/features/admin/roles/role-state/role-state.open-new-role.cs:11

Opportunity, fixed. The role navigation Design region no longer cites OpenFeedback, and the palette runner's Design region explains why List my feedback opens its page first.

### M5 — Severity: suggestion — Status: fixed

- Location: kanban/in-progress/699-keep-people-and-their-replies-on-the-right-feedback-item/work.md

Opportunity, fixed. The recorded test run missed suites covering the changed code. Results now record the whole web-spa-integration-tests project at 802/802, run again after the last product change.

### M6 — Severity: nit — Status: fixed

- Location: source/container-apps/web/projects/web-spa/features/feedback/pages/FeedbackListPage.razor:531

Opportunity, fixed. The spinner moved the submit button while sending. It now renders before the button in the right-aligned row. feedback-list-page-sending.png and feedback-list-page.png show the button in the same place.

### M7 — Severity: bug — Status: open

- Location: source/container-apps/web/projects/web-spa/features/application/command-palette/command-palette-runner.cs:26

Violation. An app generated without Postgres should no longer build. RunAsync gained a `currentPath` parameter that is read only inside `#if postgres`. Trigger (produced): `--postgres false`, which the nightly template-smoke matrix builds as SmokeNoPostgres (template-smoke-matrix.cs:55). With the flag off the parameter is unused, .editorconfig:367 sets RCS1163 to warning, and Directory.Build.props:66 treats warnings as errors. Impact: every Postgres-off app fails to compile, and PR CI does not show it because it builds only the default variant. Targeted command, run to check this one suspicion: `dotnet build` of a scratch project outside the worktree with a cut-down copy of this method, Roslynator.Analyzers 5.1.0 and the same rule severity. Flag off gave 'error RCS1163: Unused parameter currentPath'; with postgres defined it built clean. Fix: make the parameter used in every variant, for example by adding `_ = currentPath;` in an `#else` branch of the existing `#if postgres`, or move the /Feedback check out of the runner so the parameter is not needed. Then run `dev template-smoke --matrix`, which AGENTS.md asks for on `#if flag` changes, and record the result under How to validate. Recurrence: the matrix already catches this; recording it before the PR is the missing step.

### M8 — Severity: suggestion — Status: open

- Location: source/container-apps/web/projects/web-spa/features/feedback/feedback-state.open-feedback.cs:86

Opportunity. A failed open of another filing is now silent. Trigger (produced): the person is on /Feedback/A and the agent opens id B, which is missing or returns an error. HandleError returns before base.HandleError, so no ProblemDetailsNotification is published. AgentCallOutcome stays empty, so CatalogAgentFunction and WebMcpDispatcher both report Completed: true with a null result and no error. Impact: neither the person nor the agent learns that the read failed. Before this fix pass the problem notification was still published. Fix: when ViewingAnotherFiling() is true, skip only the state changes and still call base.HandleError. Recurrence: extend the failing case of Opening_Another_Filing_Leaves_The_Addressed_Thread_Intact to expect an error message in NotificationState while the item, thread and LoadError stay unchanged.

## Reviewer notes

Reviewed the round 1 fix delta (67e48035c) with the code it reaches: the open, submit, upload, reply and list handlers, the ApiHandler base, both feedback pages, the palette runner and its caller, the agent and WebMCP call paths, the template exclusions, and the new tests. M1 to M6 are resolved and M1, M2 and M3 have tests. The address check also ignores a late answer for a filing the person has left. An image pasted during a send waits for the submit request to finish, so it lands in the next draft. The feedback tests stay out of the Postgres-off variant through the existing template exclusions. Two new findings are open. M7: the palette runner's new parameter is unused when Postgres is off, which is a build error; a scratch build of a cut-down copy confirmed the rule fires. M8: a failed agent open of another filing now reports nothing to the person or the agent. On the screenshots, the item page title matches the filing, the admin page shows the same filing with its review controls, the review search keeps its text and focus, the palette lists the command over the Feedback page, and the list page keeps the next draft above the receipt with the button in place. The goal restatement matches the task.
