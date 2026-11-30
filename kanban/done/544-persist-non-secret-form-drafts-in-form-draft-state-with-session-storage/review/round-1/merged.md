# Round 1 — merged findings
**Date:** 2026-11-30
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 1 | 0 | 0 |
| suggestion | 3 | 0 | 0 |
| nit | 1 | 0 | 0 |

## Issues

### M1 — Severity: bug — Status: open
- File: source/container-apps/web/projects/web-spa/features/admin/roles/pages/RoleDetailPage.razor:170 (also PrincipalDetailPage.razor:63, FeedbackListPage.razor:102)
- Description: The three task-543 editors restore a session draft inside `OnAfterRenderAsync` and never call `StateHasChanged`. Blazor does not re-render after `OnAfterRenderAsync`, and the dirty dispatch goes through `NoSubUnsavedChangesState`, which renders nothing. After a reload, the role and principal checkboxes show the server set while the field already holds the restored set. The form is marked dirty, and Save sends values the user never saw. `FormPrefillScope` calls `StateHasChanged()` after its restore (FormPrefillScope.razor:293); these pages do not. No test covers restore on these pages.
- Suggestion: Re-render when a restore changed the draft, and add a page-level restore test that asserts the rendered state and the dirty bit.
- Source: general
- Disposition notes:

### M2 — Severity: suggestion — Status: open
- File: source/container-apps/web/projects/web-spa/features/application/form-draft-state/form-draft-state.save-draft.cs:956; form-draft-session.cs:479
- Description: `NoteAsync` takes its principal id from `FormDraftState.PrincipalId`. After sign-out's `ClearDrafts` that id is `""`. A form that renders afterward, such as when the sign-out navigation fails, saves under `""`, the `SaveDraft` guard accepts it, and session storage keeps the text in a signed-out tab. The Design comment says the guard prevents this.
- Suggestion: Ignore an empty principal in `SaveDraft` and `NoteAsync`, or read the principal from the authentication state, and make the comment match.
- Source: general
- Disposition notes:

### M3 — Severity: suggestion — Status: open
- File: source/container-apps/web/projects/web-spa/features/application/components/FormPrefillScope.razor:286
- Description: `FormPrefillScope` drafts are keyed by submit type only. On `RoleEditForm` (UpdateRole), opening role B drops role A's draft. The page editors key by record id, so the two paths behave differently.
- Suggestion: Add an optional record-id suffix to the draft key, or record the one-draft-per-form-type behavior in the Design region.
- Source: general
- Disposition notes:

### M4 — Severity: suggestion — Status: open
- File: kanban/in-progress/544-persist-non-secret-form-drafts-in-form-draft-state-with-session-storage/evidence/readme.md:1
- Description: The evidence came from the master worktree's AppHost, not this branch. Every shot is a clean page, so none shows a draft restored after reload. `form-prefill-scope.png` is byte-identical to `profile-page.png`. Nothing records that the `### How to validate` smoke was run.
- Suggestion: Run the branch, run the smoke, capture a restored-after-reload shot (profile, plus role permissions after M1 is fixed), and record the run in Results.
- Source: general
- Disposition notes:

### M5 — Severity: nit — Status: open
- File: tests/container-apps/web/web-spa-integration-tests/features/application/form-draft-state-tests.cs:85
- Description: `SignOut_Should_ClearTheStoredPayloadBeforeTheBrowserPost` checks storage only after sign-out returns, not at the moment of the JS POST.
- Suggestion: Assert storage contents inside the fake `SignOutAsync`, or rename the test.
- Source: general
- Disposition notes:

## Duplicates / conflicts

- None. One reviewer this round.

## Goal check

- The implementer restatement matches the task, so there is no misread. Its attribute alias (`TimeWarp.Features.Persistence.PersistentStateAttribute` rather than the task's `TimeWarp.State.Plus.PersistentStateAttribute`) is explained in the `FormDraftState` Design region (Plus aliases that type).
- Recorded gates in Results: `dev build` clean, form-draft suite 10/10, nine adjacent suites green, `lint-skills` 11/11, `template-smoke` succeeded, `ganda repo audit` exit 0. These cover the code paths except the page-level restore (M1) and the browser smoke (M4).
- No targeted command was run. M1 follows from Blazor lifecycle rules and the contrast with `FormPrefillScope.razor:293`. The only extra command was a read-only `cmp` on two evidence files (M4).

## Evidence

I opened each file listed below and judged it as a product page.

- `evidence/principal-detail-page.png`: `/Admin/Principals/{id}`. The title "Principal" matches the content (Status, Profile, Roles checkboxes with Save, Approved agent scopes). The breadcrumb and "Back to principals" are placed correctly, and the copy is fine. The page is clean with no draft, so it does not show the change.
- `evidence/role-detail-page.png`: `/Admin/Roles/{id}`. The title "Administrator" matches the role. The intro copy explains protected-core permissions. The name and description editor sits above the disabled protected permission tree. The card repeats "Administrator" under the page H1, which predates this change. The page is clean, so it does not show the change.
- `evidence/form-prefill-scope.png`: `/Profile`. The title "Profile" matches the profile form (display name "Member", empty email). "Profile" appears three times (H1, card, section), which predates this change. The file is byte-identical to `profile-page.png` and does not show a restored draft.
- `evidence/feedback-list-page.png`: `/Feedback`. The title "Feedback" matches the "File feedback" card: Kind Complaint, empty Title and Details. The copy is clear. The form is clean, so it does not show a restore.
- `evidence/authentication-state-listener.png`: `/`. The title "TimeWarp.Architecture" matches the home shell, which shows "Signed in" as Member. The listener renders no element, as Results says. The shot cannot show the principal-change clear.

All shots came from the master worktree's AppHost (Results), so they show master's UI, not this branch's build. No layout or copy defect is attributable to this change. The gap is M4: no shot shows the feature.
