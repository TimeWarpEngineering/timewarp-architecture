# Report dirty state from role, principal, feedback, and API-key editors

## Description

Implements task 3 of approved RFC task 541 (`kanban/done/541-rfc-unsaved-changes-guard-and-form-drafts-with-time-warp-state/rfc/rfc.md`).

Task **542** covers the shell leave-guard (`UnsavedChangesState`, `NavigationLock`, store-flag leave dialog) and the six editors wrapped in `FormPrefillScope`. The remaining unsaved editors in `web-spa` are not wrapped in `FormPrefillScope` and still lose edits silently on navigation.

Wire each remaining editor to dispatch `UnsavedChangesState`'s `SetFormDirty(key, dirty)` on boolean flips against the snapshot it already copies on load and after a successful save, and clear its key on dispose:

1. **`RoleDetailPage`:**
   - Role permissions (`PermissionDraft` vs last `Copy*FromSnapshot`) — own key.
   - Role agent scopes (`ScopeDraft` vs last `Copy*FromSnapshot`) — own key.
2. **`PrincipalDetailPage`:**
   - Principal roles (`RoleDraft` vs last `Copy*FromSnapshot`) — own key.
   - Principal agent scopes (`ScopeDraft` vs last `Copy*FromSnapshot`) — own key.
3. **`FeedbackListPage`:**
   - Feedback filing form (`Draft`: kind, title, body, email-copy vs empty draft).
   - `FeedbackState.DraftAttachments` already survives in-app navigation in `TimeWarp.State`; attachment rows alone must not mark this form dirty unless the filing fields differ from the empty draft (confirm exact behavior against `FeedbackListPage.razor`).
4. **Secret API-key forms (`AiPage`'s `XaiApiKeyForm` and `ProfilePage`'s `UserXaiApiKeyForm`):**
   - Report dirty when the password/API-key field is non-empty, and clean when cleared or after a successful save clears it.
   - **Never** write the secret API key value into `UnsavedChangesState`, any other store state, or browser storage — only the boolean dirty bit is reported.

## Depends on

- 542

## Requirements

- [ ] `RoleDetailPage` dispatches `SetFormDirty` on flips for role permissions and role agent scopes (two keys) and clears both keys on dispose.
- [ ] `PrincipalDetailPage` dispatches `SetFormDirty` on flips for principal roles and principal agent scopes (two keys) and clears both keys on dispose.
- [ ] `FeedbackListPage` dispatches `SetFormDirty` on flips for the filing draft (kind, title, body, email-copy) and clears its key on dispose.
- [ ] `XaiApiKeyForm` and `UserXaiApiKeyForm` dispatch `SetFormDirty` when the API-key input is non-empty and report clean when empty or after a successful save, clearing on dispose; the key string itself stays strictly page-local.
- [ ] Dispatch only on boolean transitions (never per keystroke and never from `BuildRenderTree`).
- [ ] Add Jaribu unit/component tests asserting `UnsavedChangesState` dirty-bit transitions after edit, undo back to baseline, successful save, and component dispose for each editor family (without dispatching navigation).
- [ ] Run `./bin/dev build` and affected test suites (0 warnings, 0 errors).

## Out of scope

- Shell leave-guard, `NavigationLock`, and `FormPrefillScope` (task **542**).
- `FormDraftState` / `SessionStorage` draft persistence (task **544**).

## Checklist

- [ ] `RoleDetailPage` permissions + agent scopes report dirty/clean and clear on dispose
- [ ] `PrincipalDetailPage` roles + agent scopes report dirty/clean and clear on dispose
- [ ] `FeedbackListPage` filing draft reports dirty/clean and clears on dispose
- [ ] `XaiApiKeyForm` and `UserXaiApiKeyForm` report dirty/clean without storing secrets
- [ ] Jaribu tests for edit, undo, save, and dispose passing
- [ ] `./bin/dev build` and tests passing with 0 warnings

## Notes

- Authoritative RFC: `kanban/done/541-rfc-unsaved-changes-guard-and-form-drafts-with-time-warp-state/rfc/rfc.md` (approved by Steven 2026-11-29).
- Editor inventory reference: `kanban/done/539-research-unsaved-changes-warning-dirty-form-handling-on-navigation/report/analysis.md` (Section F1).

## Session

- Filed from approved RFC task 541 (2026-11-29).
