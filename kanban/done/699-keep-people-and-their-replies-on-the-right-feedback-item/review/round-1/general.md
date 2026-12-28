# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 3333122ab4415fceeb9aa35c36fdfcce8cf21ec3..af565172e96cf0cc3ef0a8d78ccc0707fab3dcc3
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: open

- Location: source/container-apps/web/projects/web-spa/features/feedback/feedback-state.open-feedback.cs:62

Violation. An agent reading another filing blanks the filing page the person is on. Trigger (produced): the person is on /Feedback/A, where FeedbackItemPage.razor.cs:16 offers Feedback.OpenFeedback as an on-page tool and CatalogAgentApproval lists it as read-only, so it runs with no approval. The agent opens B. HandleSuccess sets the shared CurrentResponse to B. The address stays A, so CurrentItem is null, LoadError is null, and the section renders empty with no error and no reply box. RequestedId already equals A, so OnParametersSetAsync never reloads it. If the agent's open of B fails, HandleError clears A and shows 'This feedback item is not available.' under A's address, although A is fine. Before this change the page navigated to B, so the blank page is new. Impact: the person loses the item they chose and cannot reach a half-written reply without leaving the page, which discards it. Fix: do not let an open for a different filing replace or clear the page's item. For example, when the current address is another filing's permalink, only set AgentCallOutcome and leave CurrentResponse, CurrentActivity, CurrentFeedbackStatus, LastReplySucceeded and LoadError alone, for both success and failure. Alternatively, store the loaded item and its error keyed by id. Recurrence: state or page tests that open A at /Feedback/A, then dispatch OpenFeedback(B) without navigating, once succeeding and once failing, and expect A, its thread and its reply box to remain with no LoadError.

### M2 — Severity: bug — Status: open

- Location: source/container-apps/web/projects/web-spa/features/feedback/pages/FeedbackListPage.razor:392

Violation. Text typed while a report is sending is erased when it lands. Trigger (produced): press File feedback, then start typing the next title or details, or change the kind, while the request is in flight. The form used to be replaced by a spinner, so this could not happen. It now stays mounted and editable, but SubmitAsync still sets Title and Body to null, EmailCopy to false and FeedbackKind to Complaint unconditionally on success. Impact: the person loses what they typed, which is the defect class this task exists to remove. Fix: snapshot the submitted Kind, Title, Body and EmailCopy before the await, and on success reset only the fields that still equal the snapshot. Clear only the previews of the attachments that were sent. Do not disable the details box; the task 663 challenge report asks for it to stay enabled. Recurrence: a FeedbackListPage test that holds the submit response, edits the draft, releases the response, and expects the edit to remain. The existing PageSession harness in feedback-list-dirty-tests.cs looks suited to this.

### M3 — Severity: suggestion — Status: open

- Location: source/container-apps/web/projects/web-spa/features/application/command-palette/command-palette-runner.cs:48

Opportunity. The 'List my feedback' palette command does nothing when the person is already on /Feedback. Trigger (produced): on /Feedback, press Ctrl-K and run the command, for example to see a status that changed. The runner now only calls ChangeRoute('/Feedback') and returns. The page is already mounted and lists only in OnInitializedAsync, so no request is sent. Before this change the command re-fetched the list. Impact: the command gives no result and the statuses stay stale. Fix: navigate when the address is not /Feedback, and run actionRosterEntry.Execute when it already is. Navigating to /Feedback from other pages stays as the task requires. Recurrence: extend Palette_List_Command_Opens_The_Feedback_Page with a case that starts on /Feedback and expects one ListMyFeedback request.

### M4 — Severity: nit — Status: open

- Location: source/container-apps/web/projects/web-spa/features/admin/roles/role-state/role-state.open-new-role.cs:11

Opportunity. Two Design regions no longer match the code. (1) role-state.open-new-role.cs:11 justifies navigating from a handler 'as OpenFeedback and RedirectToLogin do', but this change removed navigation from OpenFeedback. (2) command-palette-runner.cs Design says commands go through ActionRosterEntry.Execute, but Feedback.ListMyFeedback is now a hard-coded exception that navigates instead, with no reason given. Impact: Design regions are intent evidence in this repo, so the next reader would copy a pattern that was deliberately deleted, or remove the exception. Fix: drop OpenFeedback from the first sentence, and add a line to the runner's Design saying why this one command routes to its page: a late answer must not move the person. Recurrence: none needed beyond this edit.

### M5 — Severity: suggestion — Status: open

- Location: kanban/in-progress/699-keep-people-and-their-replies-on-the-right-feedback-item/work.md

Opportunity. The recorded test run does not cover all the code that changed, although the checklist ticks 'the affected suites pass'. Results name three test files: feedback-admin-state-tests, feedback-attachment-playwright-tests and feedback-attachment-admin-playwright-tests. The change also edits CommandPaletteRunner (covered by command-palette-tests.cs and command-palette-navigation-tests.cs), FeedbackListPage submit markup (feedback-list-dirty-tests.cs), the OpenFeedback and ListMyFeedback handlers that agent tests dispatch (catalog-agent-relay-tests.cs and catalog-agent-feedback-page-context-tests.cs), and the shared ApiHandler base class behind the SPA's API actions. Impact: a regression in those suites would first show in CI. Fix: after the other fixes, run the web-spa-integration-tests project and record its counts under How to validate.

### M6 — Severity: nit — Status: open

- Location: source/container-apps/web/projects/web-spa/features/feedback/pages/FeedbackListPage.razor:513

Opportunity. The new spinner moves the submit button while the report sends. FormActions is a right-aligned flex row (justify-content: flex-end) and the spinner is rendered after the button, so the button jumps left when sending starts and back when it ends. Trigger (produced): every submit. Impact: a visible layout shift on the primary action. Fix: render the spinner before the File feedback button, so the button keeps its place at the right edge and the spinner still sits beside it.

## Reviewer notes

Reviewed the full source and test diff against the task, the implementer's restatement and the three task 663 challenge reports. Traced both item pages, the list page, ApiHandler, the palette runner, the agent dispatch path, and the reply and submit handlers.

Requirements met: every failed open, including a thrown request, now reaches HandleError, which clears the item and sets LoadError, so the state rollback cannot restore the old item. Both pages compare the loaded id with the route id before rendering or replying. Both NavigateTo calls are deleted. The report form and the filter bar no longer swap out during their actions, and Section itself is unchanged. The opt-in HandleRequestExceptions flag is limited to the two item loaders. The new tests cover 500 and thrown failures for both roles, late answers, the second paste and search focus. The edited feedback test files are excluded from non-Postgres variants in template.json, and the palette edit is inside an #if postgres region. The goal restatement matches the task, so there is no misread.

Problems: removing the navigation left OpenFeedback writing shared page state on behalf of an agent, so the new id guard turns the person's page blank (M1). Keeping the form mounted exposed the unconditional draft reset (M2). Smaller points are the palette command with no effect on its own page (M3), Design drift (M4), a recorded test run narrower than the change (M5) and the spinner placement (M6).

Screenshots as product pages: the filer item page uses the filing's title as its heading, and its receipt matches the recorded route. The admin item page shows the same filing with its review controls. The review list shows 'Search' in a focused box with the matching row. The list page shows a cleared form with the receipt under it, and the paste capture shows the attachment and its link in the next draft. Both error pages show a clear unavailable message with no old item, thread or reply controls. Titles, placement and copy fit the content. No screenshot shows the sending state, which is where M6 appears.
