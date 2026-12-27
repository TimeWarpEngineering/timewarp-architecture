# Review round 5 — merged

Written by the host from review/round-5/verdict.json.

- Scope reviewed: 8aa1bbc13f2213bf9b21f9d0e250ffb384835282..2be7f21573e49d1e6f8fd7030266d3fca07a518e
- Round: 5
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 4 | 0 |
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

Violation, fixed in 2b5653edd. The previous principal's editors stayed usable with every box unticked while the next principal's load waited for a pending save. RequestedDetail now returns the loaded detail only when its id equals RequestedPrincipalId, and the Status details and the editor block both use it. SwitchDuringSave asserts that no status, checkbox or Save button shows while the save is delayed.

### M7 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/admin/principals/pages/PrincipalDetailPage.razor:346

Violation, fixed in 31a7eae73. The editors could show the requested principal with every box unticked and a live Save button, because only the id was checked and not whether the drafts had been copied. This happened after going Back to the same principal during a pending save, and after reopening a cached principal from the list. The Roles section now renders only when RoleBaselineReady and the 'Principal agent scopes' section only when ScopeBaselineReady. Each flag is set in the same method that fills its draft, and both are cleared on every route change. They stay true through a save on the same route, so normal saving is unchanged. ReturningDuringRoleSave, ReturningDuringScopeSave and ReopeningCachedPrincipal assert that no checkbox or Save button is in the markup while the server is delayed.

## Evidence

- principals-page.png
- ai-page.png
- feedback-admin-item-page.png
- principal-detail-page.png
- principal-detail-page-dark.png

## Reviewer summary

Round 5 review of task 693 at 2be7f2157, covering the M7 fix in 31a7eae73. M7 is fixed, M1 to M6 stay fixed, and I found nothing new. The review is clean.

What changed: the Roles and "Principal agent scopes" sections on the principal detail page now appear only after their own ticks have been copied from the loaded account. Before, going Back during a pending save, or reopening the same account from the list, could show every box unticked with a live Save button. Clicking it would have wiped the account's roles or scopes.

I traced both of those cases, plus an ordinary save on the same page and overlapping loads, and found no way left to save an empty list by accident. Three new tests cover the two Back cases and the reopen case. Each delays the server and checks that no checkbox or Save button shows.

I opened the four required light screenshots and the dark principal detail one. Titles, placement and copy fit each page. The screenshots stop at the Roles heading, so the Save buttons themselves are confirmed by the implementer's browser check and the tests, not by an image.

I ran no build, test or audit. The implementer's record for this fix pass says the build had 0 warnings and 0 errors, all 8 principal detail tests passed, and the audit passed 49 checks with 0 failures.

One thing to watch: template-smoke is recorded only for the first pass, so CI is the check on the later commits. The branch was also 16 commits behind master in the local, unfetched view.

The goal restatement matches the task, so there is no misread to record. I added a "Review disposition" section to the Results in work.md and left it unstaged for the host.
