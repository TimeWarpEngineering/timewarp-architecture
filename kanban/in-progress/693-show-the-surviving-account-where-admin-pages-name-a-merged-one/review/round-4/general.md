# Review round 4 — general

Written by the host from review/round-4/verdict.json.

- Scope reviewed: 97f73a0781013f69a764b83f8ad6d531911f5d85..8aa1bbc13f2213bf9b21f9d0e250ffb384835282
- Round: 4
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/container-apps/web/projects/web-spa/features/admin/principals/pages/PrincipalDetailPage.razor:46

Violation, fixed in 12761aadc. While a second principal loaded on the reused detail page, the first principal's role and scope drafts were noted under the second one's draft key. OnParametersSetAsync now resets both BaselineReady flags and clears all four sets before it awaits OpenPrincipal, and TrackDraftsAsync drops a stale restore result. SwitchingPrincipal_Should_KeepTheSurvivorsStoredRoleDraft covers it.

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

- Location: source/container-apps/web/projects/web-spa/features/admin/principals/pages/PrincipalDetailPage.razor:243

Violation, fixed in e13ed717f. A save still in flight when the page moved to another principal reopened the saved one under the new address. OnSave and OnSaveAgentScopes now return before OpenPrincipal when the page is disposed or principalId is not RequestedPrincipalId. Two delayed-save tests check that the survivor stays open.

### M6 — Severity: bug — Status: fixed

- Location: source/container-apps/web/projects/web-spa/features/admin/principals/pages/PrincipalDetailPage.razor:322

Violation, fixed in 2b5653edd. The previous principal's editors stayed usable with every box unticked while the next principal's load waited for a pending save. RequestedDetail now returns the loaded detail only when its id equals RequestedPrincipalId, and the Status details and the editor block both use it. SwitchDuringSave renders the page while each save is delayed, with the manage permission granted and the old detail still in state, and asserts there is no status, checkbox or Save button. The case where the ids match but the ticks are not loaded yet is M7.

### M7 — Severity: bug — Status: open

- Location: source/container-apps/web/projects/web-spa/features/admin/principals/pages/PrincipalDetailPage.razor:322

Violation. The editors can still show the requested principal with every box unticked and a live Save button, because RequestedDetail checks the id and not whether the drafts were copied from it. Trigger (produced by a slow request): on account A click Save under Roles, follow 'Merged into' to B, then go Back to A before the save returns. OnParametersSetAsync has cleared RoleDraft and ScopeDraft and set RequestedPrincipalId back to A. CurrentPrincipalDetailDto is still A, because both OpenPrincipal calls wait for the per-state lock the save holds. RequestedDetail is therefore A, and 'Principal agent scopes' shows no ticks with its button enabled. 'Save agent scopes' then sends A with an empty list. During a scope save it is the Roles section that is live, and Save sends an empty role list, which the server accepts apart from the last-administrator check. Clearing the drafts in this task opened this path. A second path existed before this task and needs no pending save: open A, go back to the list, open A again. The new page instance starts with empty drafts, and OpenPrincipal's GetRequest keeps CurrentPrincipalDetailDto when the id is the same, so both editors are live and unticked until the reload answers. Impact: silent loss of the account's roles or direct agent-scope grants. Found by reading the code; not reproduced. The round 3 suggestion was this id check, and it was not sufficient. Fix: keep RequestedDetail for the read-only parts, and render the Roles section only when RoleBaselineReady and the 'Principal agent scopes' section only when ScopeBaselineReady. Both flags stay true through a save on the same route, so normal saving does not change. Recurrence: in SwitchDuringSave, navigate back to SamplePrincipalId while the save is still delayed and assert that no checkbox and no Save button is in the markup. Add a case that opens a second page instance for the principal already in state with the GetPrincipal response delayed, and assert the same.

## Reviewer notes

Reviewed the delta since round 3: the RequestedDetail property and its four uses in PrincipalDetailPage.razor, the extended SwitchDuringSave test, the changed permission setup in PageSession.Open, the Round 3 fix record in work.md, and the refreshed detail screenshots. Read the code the delta relies on: the PrincipalState open, fetch and save actions, the per-state lock in ApiHandler, the Section loading behaviour, and the server's handling of empty role and scope lists.

M6 is resolved for a move from A to B: the status, profile and both editors disappear as soon as the route changes, and the tests check this while the save is still pending. Granting the manage permission in every page test makes the editor assertions meaningful and weakens nothing. M1 to M5 are unchanged by this delta and stay fixed.

One gap remains, M7. An id match does not mean the drafts are loaded, so returning to A during a pending save, or reopening the principal already in state, shows unticked boxes with a live Save button. Gating each editor on its existing baseline flag closes both paths.

The record covers build, the targeted tests and audit for this pass. Template-smoke is recorded for the first pass only; the later changes touch no template flags, so I leave that to CI. The restated goal matches the task.

Screenshots: the principals list names both retired ids with links to Grace Chen, the AI card shows the recorded setter and the surviving account, the feedback entry shows its author line under the label and time while the filer reply is unannotated, and the detail page shows the 'Merged into' link in the Status card. Title, placement and copy are right on each.
