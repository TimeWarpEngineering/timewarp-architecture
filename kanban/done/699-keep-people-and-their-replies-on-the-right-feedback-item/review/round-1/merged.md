# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 3333122ab4415fceeb9aa35c36fdfcce8cf21ec3..af565172e96cf0cc3ef0a8d78ccc0707fab3dcc3
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 2 | 0 | 0 |
| suggestion | 2 | 0 | 0 |
| nit | 2 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: open

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/feedback/feedback-state.open-feedback.cs:62

Violation. An agent reading another filing blanks the filing page the person is on. Trigger (produced): the person is on /Feedback/A, where FeedbackItemPage.razor.cs:16 offers Feedback.OpenFeedback as an on-page tool and CatalogAgentApproval lists it as read-only, so it runs with no approval. The agent opens B. HandleSuccess sets the shared CurrentResponse to B. The address stays A, so CurrentItem is null, LoadError is null, and the section renders empty with no error and no reply box. RequestedId already equals A, so OnParametersSetAsync never reloads it. If the agent's open of B fails, HandleError clears A and shows 'This feedback item is not available.' under A's address, although A is fine. Before this change the page navigated to B, so the blank page is new. Impact: the person loses the item they chose and cannot reach a half-written reply without leaving the page, which discards it. Fix: do not let an open for a different filing replace or clear the page's item. For example, when the current address is another filing's permalink, only set AgentCallOutcome and leave CurrentResponse, CurrentActivity, CurrentFeedbackStatus, LastReplySucceeded and LoadError alone, for both success and failure. Alternatively, store the loaded item and its error keyed by id. Recurrence: state or page tests that open A at /Feedback/A, then dispatch OpenFeedback(B) without navigating, once succeeding and once failing, and expect A, its thread and its reply box to remain with no LoadError.

### M2 — Severity: bug — Status: open

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/feedback/pages/FeedbackListPage.razor:392

Violation. Text typed while a report is sending is erased when it lands. Trigger (produced): press File feedback, then start typing the next title or details, or change the kind, while the request is in flight. The form used to be replaced by a spinner, so this could not happen. It now stays mounted and editable, but SubmitAsync still sets Title and Body to null, EmailCopy to false and FeedbackKind to Complaint unconditionally on success. Impact: the person loses what they typed, which is the defect class this task exists to remove. Fix: snapshot the submitted Kind, Title, Body and EmailCopy before the await, and on success reset only the fields that still equal the snapshot. Clear only the previews of the attachments that were sent. Do not disable the details box; the task 663 challenge report asks for it to stay enabled. Recurrence: a FeedbackListPage test that holds the submit response, edits the draft, releases the response, and expects the edit to remain. The existing PageSession harness in feedback-list-dirty-tests.cs looks suited to this.

### M3 — Severity: suggestion — Status: open

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/application/command-palette/command-palette-runner.cs:48

Opportunity. The 'List my feedback' palette command does nothing when the person is already on /Feedback. Trigger (produced): on /Feedback, press Ctrl-K and run the command, for example to see a status that changed. The runner now only calls ChangeRoute('/Feedback') and returns. The page is already mounted and lists only in OnInitializedAsync, so no request is sent. Before this change the command re-fetched the list. Impact: the command gives no result and the statuses stay stale. Fix: navigate when the address is not /Feedback, and run actionRosterEntry.Execute when it already is. Navigating to /Feedback from other pages stays as the task requires. Recurrence: extend Palette_List_Command_Opens_The_Feedback_Page with a case that starts on /Feedback and expects one ListMyFeedback request.

### M4 — Severity: nit — Status: open

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/admin/roles/role-state/role-state.open-new-role.cs:11

Opportunity. Two Design regions no longer match the code. (1) role-state.open-new-role.cs:11 justifies navigating from a handler 'as OpenFeedback and RedirectToLogin do', but this change removed navigation from OpenFeedback. (2) command-palette-runner.cs Design says commands go through ActionRosterEntry.Execute, but Feedback.ListMyFeedback is now a hard-coded exception that navigates instead, with no reason given. Impact: Design regions are intent evidence in this repo, so the next reader would copy a pattern that was deliberately deleted, or remove the exception. Fix: drop OpenFeedback from the first sentence, and add a line to the runner's Design saying why this one command routes to its page: a late answer must not move the person. Recurrence: none needed beyond this edit.

### M5 — Severity: suggestion — Status: open

- Axis: general
- Location: kanban/in-progress/699-keep-people-and-their-replies-on-the-right-feedback-item/work.md

Opportunity. The recorded test run does not cover all the code that changed, although the checklist ticks 'the affected suites pass'. Results name three test files: feedback-admin-state-tests, feedback-attachment-playwright-tests and feedback-attachment-admin-playwright-tests. The change also edits CommandPaletteRunner (covered by command-palette-tests.cs and command-palette-navigation-tests.cs), FeedbackListPage submit markup (feedback-list-dirty-tests.cs), the OpenFeedback and ListMyFeedback handlers that agent tests dispatch (catalog-agent-relay-tests.cs and catalog-agent-feedback-page-context-tests.cs), and the shared ApiHandler base class behind the SPA's API actions. Impact: a regression in those suites would first show in CI. Fix: after the other fixes, run the web-spa-integration-tests project and record its counts under How to validate.

### M6 — Severity: nit — Status: open

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/feedback/pages/FeedbackListPage.razor:513

Opportunity. The new spinner moves the submit button while the report sends. FormActions is a right-aligned flex row (justify-content: flex-end) and the spinner is rendered after the button, so the button jumps left when sending starts and back when it ends. Trigger (produced): every submit. Impact: a visible layout shift on the primary action. Fix: render the spinner before the File feedback button, so the button keeps its place at the right edge and the spinner still sits beside it.

## Evidence

- feedback-admin-item-page.png
- feedback-admin-list-page.png
- feedback-item-page.png
- feedback-list-page.png
- feedback-admin-item-page-error.png
- feedback-item-page-error.png
- feedback-list-page-paste.png

## Reviewer summary

Round 1 review of commit af565172e. All three reported defects are fixed on the paths the task named. A failed open now clears the item and shows an error. Both success-time navigations are gone. The paste listener and the review search box survive their loads.

Six findings are open. Two are bugs the change introduces:
- **M1:** when an agent opens another filing while a person is on a filing page, that page goes blank, or shows "not available", and the reply box disappears.
- **M2:** the report form now stays editable while it sends, but success still clears it, so anything typed during the send is lost.

The other four are smaller:
- **M3:** the palette command no longer refreshes the list when the person is already on /Feedback.
- **M4:** two Design regions are out of date.
- **M5:** the recorded test run leaves out suites that cover the changed palette, form and base handler code.
- **M6:** the new spinner shifts the submit button.

I read the diff, the call sites, the agent dispatch path, the task 663 challenge reports and the recorded results, and opened all seven screenshots. I ran no build, tests or audit, and no targeted command. M1 and M2 come from reading the code, not from running it. The implementer's goal restatement matches the task, so there is no misread to record. I wrote no kitchen files.

## Reviewer detail

fix pass needed for open findings M1, M2, M3, M4, M5, M6
