# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 974c31ffe9c6daed6803bf28f27fbecba620ca99..3648e6e9b0d43a407e5127d84bdc88cbf6740ee1
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 1 | 1 | 0 |
| suggestion | 0 | 1 | 0 |
| nit | 0 | 2 | 0 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/admin/principals/pages/PrincipalDetailPage.razor:46

Violation, fixed in 12761aadc. While a second principal loaded on the reused detail page, the first principal's role and scope drafts were noted under the second one's draft key. OnParametersSetAsync now sets both BaselineReady flags to false and clears all four sets before it awaits OpenPrincipal. TrackDraftsAsync drops a restore result when the epoch or ready flag changed during the await. SwitchingPrincipal_Should_KeepTheSurvivorsStoredRoleDraft delays the load, flushes drafts, and checks that the survivor's stored role draft is kept and restored and that no scope draft is stored under its key.

### M2 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/container-apps/web/features/feedback/feedback-owner-names-application.cs:1

Opportunity, fixed in 12761aadc. FeedbackOwnerNames.FindAsync had no production caller. It is deleted, along with the test helper only it needed. The agent-token test now goes through the admin get handler and checks that the profile directory is not asked for the agent and is asked once for the human session. The Purpose and Design regions now describe thread author resolution.

### M3 — Severity: nit — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/admin/feedback/pages/FeedbackAdminItemPage.razor:161

Opportunity, fixed in 12761aadc. The merged-author line pushed the entry's timestamp onto its own line. The line now follows the timestamp. Both feedback screenshots show the label and time together, with the author line below.

### M4 — Severity: nit — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/components/composites/DataGridFrame.razor.css:17

Opportunity, fixed in 12761aadc. Multi-line grid rows had no vertical padding. A shared rule adds 4px block padding to td[multiline=true] only, so other grids do not change. Both principals screenshots show the padding on every row.

### M5 — Severity: bug — Status: open

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/admin/principals/pages/PrincipalDetailPage.razor:228

Violation. OnSave and OnSaveAgentScopes still assume the page stays on one principal. After the save returns, each calls PrincipalState.OpenPrincipal(principalId) for the principal it saved, even if the page has moved to another one. This task's 'Merged into' link made that move possible on the reused component. Trigger (produced): on account A click Save, then follow 'Merged into' to B, or press Back from B to A, before the save request returns. ApiHandler runs requests on this state one at a time, so B's load waits for the save, and the save's follow-up load of A is queued after it. A's load clears CurrentPrincipalDetailDto and stores A. CopyRoleDraft then returns early because A is not the routed PrincipalId. Impact: the address says B, the page shows A, and the ticks are B's. The next Save sends current.PrincipalId (A) with B's RoleDraft, so A gets B's roles; the scope save has the same path. The server does not refuse this: SetPrincipalRoles has no merge check. In the Back direction the surviving, live account gets the retired account's roles. Clicking 'Merged into' does not recover, because it points at the address already open. Found by reading the code; not reproduced. Fix: in both save handlers, after the success check and before OpenPrincipal, return when principalId != RequestedPrincipalId. Recurrence: add a case to principal-detail-dirty-tests.cs that delays a role save, navigates to the survivor, releases the save, and asserts that CurrentPrincipalDetailDto is the survivor. Repeat it for the scope save.

## Evidence

- principals-page.png
- ai-page.png
- feedback-admin-item-page.png
- principal-detail-page.png
- principals-page-dark.png
- feedback-admin-item-page-dark.png

## Reviewer summary

Round 2 review of task 693 at 3648e6e9b, covering the fix commit 12761aadc. M1, M2, M3 and M4 are fixed. One new bug is open.

M5 (bug): saving on the principal detail page still assumes the page stays on the same principal. If an administrator clicks Save and then follows "Merged into", or presses Back between the two accounts, before the save returns, the save's follow-up reloads the previous account. The page then shows that account under the other account's address, with the other account's role and scope ticks. A second Save writes those ticks to the wrong account. The fix is a one-line guard in each of the two save handlers, plus a test.

I found M5 by reading the page, the state actions and the server handler. I did not reproduce it in a browser or with a test. It was reachable in round 1 too; I missed it then.

The screenshots show the timestamp back beside its label on the feedback entry, and padding on every row of the principals list. Titles, placement and copy fit the content on all four pages. The clipped bootstrap configuration key in the principals intro text was there before this task, and the implementer recorded it.

I ran no build, test or audit. The implementer's record for the fix pass says: build with 0 warnings and 0 errors, 3 principal detail tests and 18 feedback tests passed, audit 50 checks with 0 failures. Template-smoke is recorded only for the first pass, not again after the fixes. The goal restatement matches the task, so there is no misread to record. I changed no files.

## Reviewer detail

fix pass needed for open findings M5
