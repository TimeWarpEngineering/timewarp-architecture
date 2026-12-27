# Review round 5 — general

Written by the host from review/round-5/verdict.json.

- Scope reviewed: 8aa1bbc13f2213bf9b21f9d0e250ffb384835282..2be7f21573e49d1e6f8fd7030266d3fca07a518e
- Round: 5
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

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

Violation, fixed in 2b5653edd. The previous principal's editors stayed usable with every box unticked while the next principal's load waited for a pending save. RequestedDetail now returns the loaded detail only when its id equals RequestedPrincipalId, and the Status details and the editor block both use it. SwitchDuringSave asserts that no status, checkbox or Save button shows while the save is delayed.

### M7 — Severity: bug — Status: fixed

- Location: source/container-apps/web/projects/web-spa/features/admin/principals/pages/PrincipalDetailPage.razor:346

Violation, fixed in 31a7eae73. The editors could show the requested principal with every box unticked and a live Save button, because only the id was checked and not whether the drafts had been copied. This happened after going Back to the same principal during a pending save, and after reopening a cached principal from the list. The Roles section now renders only when RoleBaselineReady and the 'Principal agent scopes' section only when ScopeBaselineReady. Each flag is set in the same method that fills its draft, and both are cleared on every route change. They stay true through a save on the same route, so normal saving is unchanged. ReturningDuringRoleSave, ReturningDuringScopeSave and ReopeningCachedPrincipal assert that no checkbox or Save button is in the markup while the server is delayed.

## Reviewer notes

Reviewed the delta since round 4: 31a7eae73 (PrincipalDetailPage.razor, principal-detail-dirty-tests.cs, two refreshed screenshots, work.md) and the kanban commits around it. I read the whole detail page and the OpenPrincipal action.

M7 is fixed. RoleBaselineReady and ScopeBaselineReady gate their own editor, are set only in CopyRoleDraft and CopyScopeDraft after the draft is filled from RequestedDetail, and are cleared on each route change. Traces: in A to B to A during a pending save, B's continuation finds RequestedDetail null and copies nothing, and the editors return after A reloads. A new page instance over a cached principal starts with both flags false. If that reload fails, the drafts are copied from the cached grants, not left empty. A save on the same route keeps both flags true, so the editors do not flicker.

The tests exercise the failing render. Both Back cases assert that the save is still pending and that the original detail is in state before checking the markup. The reopen case also checks that both Save buttons return after loading. No assertion was weakened: the three inline checks moved to a shared helper with the same content.

The recorded results cover this change with build, the 8 page tests, a browser check and the audit. Template-smoke is recorded only for the first pass. The goal restatement matches the task. The screenshots read correctly as product pages: the retired id stays visible, the surviving account sits next to it, and the unmerged feedback reply has no extra line. No new findings.
