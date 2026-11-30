# Round 2 — merged findings
**Date:** 2026-11-30
**Sources:** general
**Scope:** delta since round 1 (`94b770496..cbc9eb4a4`)

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 1 | 1 | 0 |
| suggestion | 0 | 3 | 0 |
| nit | 1 | 1 | 0 |

## Issues

### M1 — Severity: bug — Status: fixed
- File: RoleDetailPage.razor, PrincipalDetailPage.razor, FeedbackListPage.razor
- Description: A restore did not re-render, so the controls showed the server set.
- Disposition notes: Fixed in `1223d6cce`. `StateHasChanged` after a restore. Page tests assert the rendered control and the dirty bit.

### M2 — Severity: suggestion — Status: fixed
- File: form-draft-session.cs, form-draft-state.save-draft.cs
- Description: An empty principal after sign-out could still store a draft.
- Disposition notes: Fixed in `1223d6cce`. Both paths ignore an empty principal. `EmptyPrincipal_Should_NotStoreADraft`.

### M3 — Severity: suggestion — Status: fixed
- File: FormPrefillScope.razor, RoleEditForm.razor
- Description: Drafts were keyed by submit type only.
- Disposition notes: Fixed in `1223d6cce`. `RecordKey`, which the role edit form sets to the role id. `RecordKey_Should_KeepTheOtherRecordsDraft`.

### M4 — Severity: suggestion — Status: fixed
- File: evidence/readme.md
- Description: The evidence came from master and showed no restore.
- Disposition notes: Fixed in `1223d6cce` and `cbc9eb4a4`. The reload shots on this branch show restored values, and Results records the smoke.

### M5 — Severity: nit — Status: fixed
- File: form-draft-state-tests.cs
- Description: The sign-out test did not check storage at the POST.
- Disposition notes: Fixed in `1223d6cce`. `PostWatchingJsRuntime` captures storage at the `SignOut` export call.

### M6 — Severity: bug — Status: open
- File: source/container-apps/web/projects/web-spa/features/application/components/FormPrefillScope.razor:132 (also RoleDetailPage.razor:141, PrincipalDetailPage.razor:86, FeedbackListPage.razor:59)
- Description: The new `RestoringDraft` / `TrackingDrafts` guard covers the whole after-render pass: restore, dirty report, and note. It is not limited to the restore read. A render that arrives while an earlier pass is awaiting returns early and is never run again. Such an await can be the `SetFormDirty` dispatch, or the `DropDraft` session-storage write when a form goes back to clean. The dirty dispatch renders nothing, so no later render catches up. The result is a form that shows an edit while `UnsavedChangesState` says clean, with nothing noted. `NavigationListener` reads only `AnyDirty`, so the leave prompt does not appear and the edit is lost. The window is short, and this fix pass introduced it.
- Suggestion: Defer the pass instead of dropping it: a rerun flag plus a loop, or `StateHasChanged()` in `finally` when a rerun was requested. Another option is to guard only the restore read. Add a test that runs a second after-render pass while the first is held, and asserts the final dirty bit and the stored draft. Update the Design text to match.
- Source: general
- Disposition notes:

### M7 — Severity: nit — Status: open
- File: source/container-apps/web/projects/web-spa/features/application/ask-reference-state/ask-reference-state.session-changed.cs:40
- Description: `"timewarp:principal_id"` is a literal. `IdentitySessionAuthenticationStateProvider.PrincipalIdClaimType` in the same project already names it.
- Suggestion: Use the constant.
- Source: general
- Disposition notes:

## Duplicates / conflicts

- None. One reviewer.

## Goal check

- The restatement now includes the round-1 fix pass. It matches the task and the round-1 findings, so there is no misread.
- Recorded gates in Results: `dev build` 0/0; form-draft-state 12/12, form-prefill-scope-dirty 4/4, role-detail-dirty 2/2, principal-detail-dirty 2/2, feedback-list-dirty 3/3, ask-reference 9/9; `ganda repo audit` exit 0; browser smoke on this branch. These cover the delta. No test covers M6's overlapping pass.
- Targeted command: read-only `ilspycmd` on `TimeWarp.State` and `timewarp-state-plus` 12.0.0-beta.20. It checked whether a page restore can run before the listener's session-storage load. It cannot: `WaitForInitializationAsync` awaits the persistence load, so no finding. No build, test, audit, or hook was run.

## Evidence

I opened each file listed below and judged it as a product page.

- `evidence/principal-detail-page.png`: `/Admin/Principals/{id}`. The title "Principal" matches the Status, Profile, Roles, and Approved agent scopes cards. Breadcrumb and "Back to principals" are placed correctly. The Roles card shows Member, Administrator, and Developer checked with Save below them, the restored Developer draft. The copy is fine.
- `evidence/role-edit-form.png`: `/Admin/Roles/{id}`. The H1 "Administrator" matches the role. The intro copy explains protected-core grants. The Role section ("Name and description for this role.") has Name and Description fields with Cancel and Save, and the protected `admin.*` tree starts below it. The card heading repeats "Administrator" under the H1, which predates this change.
- `evidence/role-detail-page.png`: the same route scrolled to the permission tree. The H1 is off screen, so I judged the title from `role-edit-form.png` (same route). `developer.*` shows indeterminate with `developer.access` checked, the restored draft, and protected `admin.*` is greyed. The role form's Save sits directly above the permission tree. That placement predates this change, but it can read as if that Save also saves permissions. This is not a finding for this task.
- `evidence/form-prefill-scope.png`: `/Profile`. The title "Profile" matches the form, display name Member, empty email. "Profile" appears three times (H1, card, section), which predates this change. This is the clean profile form.
- `evidence/feedback-list-page.png`: `/Feedback`. The title "Feedback" matches the "File feedback" card, with the Kind, Title, Details, and Attachments fields. The Title shows "Draft filing", the restored draft. The copy is clear.
- `evidence/authentication-state-listener.png`: `/`. The title "TimeWarp.Architecture" matches the home shell: Welcome, Built with, and Signed in as Member with Settings and Admin links. The listener renders nothing, as its Design region says.
- Also viewed `evidence/profile.png`: `/Profile` with the display name restored to "Draft Ada". The header still shows the server name, Member, which is correct for an unsaved draft.

The shots come from this branch, and the reload shots show the feature. I found no layout or copy defect that this change introduced.
