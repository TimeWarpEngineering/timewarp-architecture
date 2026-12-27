# Review round 4 — merged

Written by the host from review/round-4/verdict.json.

- Scope reviewed: 97f73a0781013f69a764b83f8ad6d531911f5d85..8aa1bbc13f2213bf9b21f9d0e250ffb384835282
- Round: 4
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 1 | 3 | 0 |
| suggestion | 0 | 1 | 0 |
| nit | 0 | 2 | 0 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/admin/principals/pages/PrincipalDetailPage.razor:46

Violation, fixed in 12761aadc. While a second principal loaded on the reused detail page, the first principal's role and scope drafts were noted under the second one's draft key. OnParametersSetAsync now resets both BaselineReady flags and clears all four sets before it awaits OpenPrincipal, and TrackDraftsAsync drops a stale restore result. SwitchingPrincipal_Should_KeepTheSurvivorsStoredRoleDraft covers it.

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
- Location: source/container-apps/web/projects/web-spa/features/admin/principals/pages/PrincipalDetailPage.razor:243

Violation, fixed in e13ed717f. A save still in flight when the page moved to another principal reopened the saved one under the new address. OnSave and OnSaveAgentScopes now return before OpenPrincipal when the page is disposed or principalId is not RequestedPrincipalId. Two delayed-save tests check that the survivor stays open.

### M6 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/admin/principals/pages/PrincipalDetailPage.razor:322

Violation, fixed in 2b5653edd. The previous principal's editors stayed usable with every box unticked while the next principal's load waited for a pending save. RequestedDetail now returns the loaded detail only when its id equals RequestedPrincipalId, and the Status details and the editor block both use it. SwitchDuringSave renders the page while each save is delayed, with the manage permission granted and the old detail still in state, and asserts there is no status, checkbox or Save button. The case where the ids match but the ticks are not loaded yet is M7.

### M7 — Severity: bug — Status: open

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/admin/principals/pages/PrincipalDetailPage.razor:322

Violation. The editors can still show the requested principal with every box unticked and a live Save button, because RequestedDetail checks the id and not whether the drafts were copied from it. Trigger (produced by a slow request): on account A click Save under Roles, follow 'Merged into' to B, then go Back to A before the save returns. OnParametersSetAsync has cleared RoleDraft and ScopeDraft and set RequestedPrincipalId back to A. CurrentPrincipalDetailDto is still A, because both OpenPrincipal calls wait for the per-state lock the save holds. RequestedDetail is therefore A, and 'Principal agent scopes' shows no ticks with its button enabled. 'Save agent scopes' then sends A with an empty list. During a scope save it is the Roles section that is live, and Save sends an empty role list, which the server accepts apart from the last-administrator check. Clearing the drafts in this task opened this path. A second path existed before this task and needs no pending save: open A, go back to the list, open A again. The new page instance starts with empty drafts, and OpenPrincipal's GetRequest keeps CurrentPrincipalDetailDto when the id is the same, so both editors are live and unticked until the reload answers. Impact: silent loss of the account's roles or direct agent-scope grants. Found by reading the code; not reproduced. The round 3 suggestion was this id check, and it was not sufficient. Fix: keep RequestedDetail for the read-only parts, and render the Roles section only when RoleBaselineReady and the 'Principal agent scopes' section only when ScopeBaselineReady. Both flags stay true through a save on the same route, so normal saving does not change. Recurrence: in SwitchDuringSave, navigate back to SamplePrincipalId while the save is still delayed and assert that no checkbox and no Save button is in the markup. Add a case that opens a second page instance for the principal already in state with the GetPrincipal response delayed, and assert the same.

## Evidence

- principals-page.png
- ai-page.png
- feedback-admin-item-page.png
- principal-detail-page.png
- principal-detail-page-dark.png

## Reviewer summary

Round 4 review of task 693 at 8aa1bbc13, covering the fix commit 2b5653edd. M6 is fixed as reported, and M1 to M5 stay fixed. One bug, M7, is open: the M6 fix leaves part of the same data-loss window.

M6: the status and both editors now show only when the loaded principal is the one in the address. While a save on account A is pending and the page has moved to B, nothing of A is shown. The two delayed-save tests now check the pending markup with the manage permission granted.

M7 (bug): the new condition compares ids, but the ticks can be empty even when the ids match. If the administrator follows "Merged into" and goes Back to A while A's save is still pending, A is shown again with every box unticked, and one Save button is live. Clicking it sends an empty role or scope list for A.

The same gap has a more ordinary path that this task did not add. Open A, go back to the list, and open A again. Until the reload answers, A's old details show with empty boxes and both Save buttons live.

My round 3 suggestion was this id check, and it was not enough. The fix is to show each editor only once its own ticks have been copied, using the two "baseline ready" flags the page already has. I found M7 by reading the code and did not reproduce it.

I opened the four required light screenshots and the refreshed dark principal detail one. Titles, placement and copy fit the content on each page.

I ran no build, test or audit. The implementer's record for this fix pass says the build had 0 warnings and 0 errors, all 5 principal detail tests passed, and the audit passed 50 checks with 0 failures. Template-smoke is recorded only for the first pass, so CI is the check on the later commits. The goal restatement matches the task, so there is no misread to record. I changed no files.

## Reviewer detail

fix pass needed for open findings M7
