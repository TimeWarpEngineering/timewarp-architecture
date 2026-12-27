# Review round 3 — general

Written by the host from review/round-3/verdict.json.

- Scope reviewed: 3648e6e9b0d43a407e5127d84bdc88cbf6740ee1..97f73a0781013f69a764b83f8ad6d531911f5d85
- Round: 3
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/container-apps/web/projects/web-spa/features/admin/principals/pages/PrincipalDetailPage.razor:46

Violation, fixed in 12761aadc. While a second principal loaded on the reused detail page, the first principal's role and scope drafts were noted under the second one's draft key. OnParametersSetAsync now resets both BaselineReady flags and clears all four sets before it awaits OpenPrincipal, and TrackDraftsAsync drops a stale restore result. SwitchingPrincipal_Should_KeepTheSurvivorsStoredRoleDraft covers it. The stored-draft defect stays fixed; clearing the sets has a side effect, recorded as M6.

### M2 — Severity: suggestion — Status: fixed

- Location: source/container-apps/web/features/feedback/feedback-owner-names-application.cs:1

Opportunity, fixed in 12761aadc. FeedbackOwnerNames.FindAsync had no production caller. It is deleted, along with the test helper only it needed, and the agent-token test goes through the admin get handler.

### M3 — Severity: nit — Status: fixed

- Location: source/container-apps/web/projects/web-spa/features/admin/feedback/pages/FeedbackAdminItemPage.razor:161

Opportunity, fixed in 12761aadc. The merged-author line pushed the entry's timestamp onto its own line. The line now follows the timestamp, and the feedback screenshot shows the label and time together with the author line below.

### M4 — Severity: nit — Status: fixed

- Location: source/container-apps/web/projects/web-spa/components/composites/DataGridFrame.razor.css:17

Opportunity, fixed in 12761aadc. Multi-line grid rows had no vertical padding. A shared rule adds 4px block padding to td[multiline=true] only. The principals screenshot shows the padding on every row.

### M5 — Severity: bug — Status: fixed

- Location: source/container-apps/web/projects/web-spa/features/admin/principals/pages/PrincipalDetailPage.razor:240

Violation, fixed in e13ed717f. A save still in flight when the page moved to another principal reopened the saved one under the new address. OnSave and OnSaveAgentScopes now return before OpenPrincipal when the page is disposed or principalId is not RequestedPrincipalId. SwitchingDuringRoleSave_Should_KeepTheSurvivorOpen and SwitchingDuringScopeSave_Should_KeepTheSurvivorOpen delay each save, navigate, release it, and check that CurrentPrincipalDetailDto is the survivor.

### M6 — Severity: bug — Status: open

- Location: source/container-apps/web/projects/web-spa/features/admin/principals/pages/PrincipalDetailPage.razor:319

Violation. The previous principal's editors stay usable, with every box unticked, while the next principal's load waits for a pending save. OnParametersSetAsync clears RoleDraft and ScopeDraft at once (added for M1), but CurrentPrincipalDetailDto is cleared only in OpenPrincipal's GetRequest, which runs after ApiHandler gets the per-state lock. A pending save holds that lock. The Design region of principal-state.open-principal.cs says the previous principal's role editor never shows under the new id while it loads. Trigger (produced by a slow request): on account A click Save under Roles, then follow 'Merged into' to B before the save returns. The address says B and the page still holds A. The Roles section shows a spinner, but 'Principal agent scopes' has no LoadingActionType and its button is disabled only during a scope save. Clicking 'Save agent scopes' then sends A with an empty scope list. The other way round, during a scope save the Roles section is enabled and Save sends A with an empty role list, which the server accepts apart from the last-administrator check. Impact: a silent loss of the previous account's roles or agent scopes. With browser Back from the survivor, that is the live account. Any other request on PrincipalState that holds the lock, such as the list fetch, opens the same window; that path existed before this task. Found by reading the code; not reproduced. Fix: show the block only for the requested principal, for example '@if (PrincipalState.CurrentPrincipalDetailDto is { } current && current.PrincipalId == RequestedPrincipalId)', and apply the same condition to the Status details. Recurrence: extend SwitchDuringSave in principal-detail-dirty-tests.cs to render the markup while the save is still delayed, with the manage permission granted, and assert that no role or scope checkbox and no Save button is present.

## Reviewer notes

Reviewed the delta since round 2, 3648e6e9b..97f73a078. The product change is the guard in the two save handlers of PrincipalDetailPage.razor, plus two new tests. Also read the code it reaches: the OpenPrincipal, SetPrincipalRoles and SetPrincipalAgentScopes actions, the shared ApiHandler lock, the Section loading state, and the server's SetPrincipalRoles handler.

M5 is fixed. The guard compares the saved id with the requested id after the save returns, so the follow-up load no longer replaces the survivor. A round trip back to the same account still reloads it. If the page moves during the follow-up load itself, the new account's load is queued after it and wins, and CopyRoleDraft ignores the older account. By reading, the new tests would fail without the guard, because the saved account's reload would be queued last.

One path remains open as M6: during the wait for the lock, the page still renders the previous account's editors with the drafts already cleared. This corrects the round 2 conclusion that clearing the drafts was safe.

Opened the four required screenshots and the dark principal detail one. On each page the title matches the content, the surviving account sits next to the recorded id, and the copy is clear. The detail page shows a different survivor id from the list page because it was captured from a fresh database, which the implementer recorded. The clipped bootstrap configuration key in the principals intro text is recorded as existing before this task.

The goal restatement matches the task. The recorded results cover this fix pass with a build, the affected test file and an audit. No gates were run for this review.
