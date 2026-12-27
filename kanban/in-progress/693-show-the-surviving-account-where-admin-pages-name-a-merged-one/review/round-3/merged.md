# Review round 3 — merged

Written by the host from review/round-3/verdict.json.

- Scope reviewed: 3648e6e9b0d43a407e5127d84bdc88cbf6740ee1..97f73a0781013f69a764b83f8ad6d531911f5d85
- Round: 3
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 1 | 2 | 0 |
| suggestion | 0 | 1 | 0 |
| nit | 0 | 2 | 0 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/admin/principals/pages/PrincipalDetailPage.razor:46

Violation, fixed in 12761aadc. While a second principal loaded on the reused detail page, the first principal's role and scope drafts were noted under the second one's draft key. OnParametersSetAsync now resets both BaselineReady flags and clears all four sets before it awaits OpenPrincipal, and TrackDraftsAsync drops a stale restore result. SwitchingPrincipal_Should_KeepTheSurvivorsStoredRoleDraft covers it. The stored-draft defect stays fixed; clearing the sets has a side effect, recorded as M6.

### M2 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/container-apps/web/features/feedback/feedback-owner-names-application.cs:1

Opportunity, fixed in 12761aadc. FeedbackOwnerNames.FindAsync had no production caller. It is deleted, along with the test helper only it needed, and the agent-token test goes through the admin get handler.

### M3 — Severity: nit — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/admin/feedback/pages/FeedbackAdminItemPage.razor:161

Opportunity, fixed in 12761aadc. The merged-author line pushed the entry's timestamp onto its own line. The line now follows the timestamp, and the feedback screenshot shows the label and time together with the author line below.

### M4 — Severity: nit — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/components/composites/DataGridFrame.razor.css:17

Opportunity, fixed in 12761aadc. Multi-line grid rows had no vertical padding. A shared rule adds 4px block padding to td[multiline=true] only. The principals screenshot shows the padding on every row.

### M5 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/admin/principals/pages/PrincipalDetailPage.razor:240

Violation, fixed in e13ed717f. A save still in flight when the page moved to another principal reopened the saved one under the new address. OnSave and OnSaveAgentScopes now return before OpenPrincipal when the page is disposed or principalId is not RequestedPrincipalId. SwitchingDuringRoleSave_Should_KeepTheSurvivorOpen and SwitchingDuringScopeSave_Should_KeepTheSurvivorOpen delay each save, navigate, release it, and check that CurrentPrincipalDetailDto is the survivor.

### M6 — Severity: bug — Status: open

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/admin/principals/pages/PrincipalDetailPage.razor:319

Violation. The previous principal's editors stay usable, with every box unticked, while the next principal's load waits for a pending save. OnParametersSetAsync clears RoleDraft and ScopeDraft at once (added for M1), but CurrentPrincipalDetailDto is cleared only in OpenPrincipal's GetRequest, which runs after ApiHandler gets the per-state lock. A pending save holds that lock. The Design region of principal-state.open-principal.cs says the previous principal's role editor never shows under the new id while it loads. Trigger (produced by a slow request): on account A click Save under Roles, then follow 'Merged into' to B before the save returns. The address says B and the page still holds A. The Roles section shows a spinner, but 'Principal agent scopes' has no LoadingActionType and its button is disabled only during a scope save. Clicking 'Save agent scopes' then sends A with an empty scope list. The other way round, during a scope save the Roles section is enabled and Save sends A with an empty role list, which the server accepts apart from the last-administrator check. Impact: a silent loss of the previous account's roles or agent scopes. With browser Back from the survivor, that is the live account. Any other request on PrincipalState that holds the lock, such as the list fetch, opens the same window; that path existed before this task. Found by reading the code; not reproduced. Fix: show the block only for the requested principal, for example '@if (PrincipalState.CurrentPrincipalDetailDto is { } current && current.PrincipalId == RequestedPrincipalId)', and apply the same condition to the Status details. Recurrence: extend SwitchDuringSave in principal-detail-dirty-tests.cs to render the markup while the save is still delayed, with the manage permission granted, and assert that no role or scope checkbox and no Save button is present.

## Evidence

- principals-page.png
- ai-page.png
- feedback-admin-item-page.png
- principal-detail-page.png
- principal-detail-page-dark.png

## Reviewer summary

Round 3 review of task 693 at 97f73a078, covering the fix commit e13ed717f. M5 is fixed, and M1 to M4 stay fixed. One new bug, M6, is open.

M5: both save handlers now stop before reopening the saved principal when the page has moved to another one or has been disposed. Two new tests delay a role save and a scope save, navigate to the survivor, release the save, and check that the survivor is the loaded principal.

M6 (bug): while a save is still in flight, a followed "Merged into" link changes the address but the next account's load waits in the queue. Until it starts, the page still holds the previous account, and the fix for M1 has already emptied the ticks. One of the two editors stays usable in that window. Its Save button would send an empty role or scope list for the previous account. The window lasts only as long as the pending request, and it takes a further Save click to do damage, but the result is a silent loss of grants. The fix is one condition on the block that shows the editors, plus a test. In round 2 I said that clearing the drafts was safe because the load clears the old account first. That is wrong when the load has to wait. I found M6 by reading the code and did not reproduce it.

I opened the four required light screenshots and the dark principal detail one. Titles, placement and copy fit the content on each page.

I ran no build, test or audit. The implementer's record for this fix pass says the build had 0 warnings and 0 errors, all 5 principal detail tests passed, and the audit passed 50 checks with 0 failures. Template-smoke is recorded only for the first pass. The goal restatement matches the task, so there is no misread to record. I changed no files.

## Reviewer detail

fix pass needed for open findings M6
