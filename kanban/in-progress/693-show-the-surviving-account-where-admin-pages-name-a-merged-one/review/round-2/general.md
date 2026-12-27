# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 974c31ffe9c6daed6803bf28f27fbecba620ca99..3648e6e9b0d43a407e5127d84bdc88cbf6740ee1
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/container-apps/web/projects/web-spa/features/admin/principals/pages/PrincipalDetailPage.razor:46

Violation, fixed in 12761aadc. While a second principal loaded on the reused detail page, the first principal's role and scope drafts were noted under the second one's draft key. OnParametersSetAsync now sets both BaselineReady flags to false and clears all four sets before it awaits OpenPrincipal. TrackDraftsAsync drops a restore result when the epoch or ready flag changed during the await. SwitchingPrincipal_Should_KeepTheSurvivorsStoredRoleDraft delays the load, flushes drafts, and checks that the survivor's stored role draft is kept and restored and that no scope draft is stored under its key.

### M2 — Severity: suggestion — Status: fixed

- Location: source/container-apps/web/features/feedback/feedback-owner-names-application.cs:1

Opportunity, fixed in 12761aadc. FeedbackOwnerNames.FindAsync had no production caller. It is deleted, along with the test helper only it needed. The agent-token test now goes through the admin get handler and checks that the profile directory is not asked for the agent and is asked once for the human session. The Purpose and Design regions now describe thread author resolution.

### M3 — Severity: nit — Status: fixed

- Location: source/container-apps/web/projects/web-spa/features/admin/feedback/pages/FeedbackAdminItemPage.razor:161

Opportunity, fixed in 12761aadc. The merged-author line pushed the entry's timestamp onto its own line. The line now follows the timestamp. Both feedback screenshots show the label and time together, with the author line below.

### M4 — Severity: nit — Status: fixed

- Location: source/container-apps/web/projects/web-spa/components/composites/DataGridFrame.razor.css:17

Opportunity, fixed in 12761aadc. Multi-line grid rows had no vertical padding. A shared rule adds 4px block padding to td[multiline=true] only, so other grids do not change. Both principals screenshots show the padding on every row.

### M5 — Severity: bug — Status: open

- Location: source/container-apps/web/projects/web-spa/features/admin/principals/pages/PrincipalDetailPage.razor:228

Violation. OnSave and OnSaveAgentScopes still assume the page stays on one principal. After the save returns, each calls PrincipalState.OpenPrincipal(principalId) for the principal it saved, even if the page has moved to another one. This task's 'Merged into' link made that move possible on the reused component. Trigger (produced): on account A click Save, then follow 'Merged into' to B, or press Back from B to A, before the save request returns. ApiHandler runs requests on this state one at a time, so B's load waits for the save, and the save's follow-up load of A is queued after it. A's load clears CurrentPrincipalDetailDto and stores A. CopyRoleDraft then returns early because A is not the routed PrincipalId. Impact: the address says B, the page shows A, and the ticks are B's. The next Save sends current.PrincipalId (A) with B's RoleDraft, so A gets B's roles; the scope save has the same path. The server does not refuse this: SetPrincipalRoles has no merge check. In the Back direction the surviving, live account gets the retired account's roles. Clicking 'Merged into' does not recover, because it points at the address already open. Found by reading the code; not reproduced. Fix: in both save handlers, after the success check and before OpenPrincipal, return when principalId != RequestedPrincipalId. Recurrence: add a case to principal-detail-dirty-tests.cs that delays a role save, navigates to the survivor, releases the save, and asserts that CurrentPrincipalDetailDto is the survivor. Repeat it for the scope save.

## Reviewer notes

Reviewed the fix commit 12761aadc against M1 to M4, and the code it reaches: the principal detail page, the OpenPrincipal and SetPrincipalRoles actions, the shared ApiHandler request lock, FormDraftSession, DraftRenderPass, the server's SetPrincipalRoles handler, FeedbackOwnerNames and its tests, the feedback entry markup, and the grid frame CSS. All four earlier findings are fixed. Clearing the drafts before the load is safe because OpenPrincipal clears the current principal when the id changes, so the old form does not stay on screen with empty ticks. The stale-restore checks compare the epoch captured before the await. The new test covers a delayed switch with a stored survivor draft. One path of the same kind remains: a save still in flight when the page moves to another principal reopens the old one (M5, bug, open).

Opened the four required light screenshots, plus the dark principals and feedback ones. On each page the title matches the content, the merged account sits next to the recorded id, and the copy is clear. The goal restatement matches the task. The recorded results cover the fix pass with a build, the two affected test files and an audit. No gates were run for this review.
