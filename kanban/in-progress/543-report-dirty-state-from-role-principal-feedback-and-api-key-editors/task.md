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

## Goal (implementer restatement)

The shell already records a dirty bit and asks before leaving. These editors never set that bit, so a navigation still throws away the edit.

Each editor compares its working copy with the baseline it already keeps and dispatches `SetFormDirty` only when that boolean changes. A keystroke that stays on the same side of the line does not dispatch, and nothing dispatches while the render tree is being built. Leaving the page clears the key.

Role detail has two baselines: the permission set last copied from the role, and the agent-scope set last copied from the role. Principal detail has the same split for assigned roles and principal agent scopes. A successful save recopies that one set, so the next comparison is clean. Putting the checkboxes back to the copied set is clean without a save.

The feedback filing form is dirty when kind, title, body, or the email-copy flag differs from the empty draft (complaint, no title, no body, no email copy). Attachment rows live in the store and survive an in-app route change; they do not count. A paste or upload that writes a markdown link into the body dirties the form because the body changed, not because a row exists.

The two API-key fields are dirty while the password field has text, and clean when it is cleared or a successful save clears it. The key string stays on the page. The store receives only the boolean.

## Depends on

- 542

## Requirements

- [x] `RoleDetailPage` dispatches `SetFormDirty` on flips for role permissions and role agent scopes (two keys) and clears both keys on dispose.
- [x] `PrincipalDetailPage` dispatches `SetFormDirty` on flips for principal roles and principal agent scopes (two keys) and clears both keys on dispose.
- [x] `FeedbackListPage` dispatches `SetFormDirty` on flips for the filing draft (kind, title, body, email-copy) and clears its key on dispose.
- [x] `XaiApiKeyForm` and `UserXaiApiKeyForm` dispatch `SetFormDirty` when the API-key input is non-empty and report clean when empty or after a successful save, clearing on dispose; the key string itself stays strictly page-local.
- [x] Dispatch only on boolean transitions (never per keystroke and never from `BuildRenderTree`).
- [x] Add Jaribu unit/component tests asserting `UnsavedChangesState` dirty-bit transitions after edit, undo back to baseline, successful save, and component dispose for each editor family (without dispatching navigation).
- [x] Run `./bin/dev build` and affected test suites (0 warnings, 0 errors).

## Out of scope

- Shell leave-guard, `NavigationLock`, and `FormPrefillScope` (task **542**).
- `FormDraftState` / `SessionStorage` draft persistence (task **544**).

## Checklist

- [x] `RoleDetailPage` permissions + agent scopes report dirty/clean and clear on dispose
- [x] `PrincipalDetailPage` roles + agent scopes report dirty/clean and clear on dispose
- [x] `FeedbackListPage` filing draft reports dirty/clean and clears on dispose
- [x] `XaiApiKeyForm` and `UserXaiApiKeyForm` report dirty/clean without storing secrets
- [x] Jaribu tests for edit, undo, save, and dispose passing
- [x] `./bin/dev build` and tests passing with 0 warnings

## Notes

- Authoritative RFC: `kanban/done/541-rfc-unsaved-changes-guard-and-form-drafts-with-time-warp-state/rfc/rfc.md` (approved by Steven 2026-11-29).
- Editor inventory reference: `kanban/done/539-research-unsaved-changes-warning-dirty-form-handling-on-navigation/report/analysis.md` (Section F1).

## Session

- Filed from approved RFC task 541 (2026-11-29).
- The dirty-bit tests read `IStore.GetState` at each assertion. TimeWarp.State hands back a clone, so a state object captured when the page opened never sees a later flip.
- Browser shots used the already-running master `dev run` on the fixed ingress ports. This task does not change the editors' markup. A passkey account (principal `01a22a4f-6f01-75e1-9752-d6e5a7b55f13`, display name Member) was created on that local database so the pages would render. An Administrator role row added for those shots was removed afterward.
- Evidence filenames follow the page type (`feedback-list-page.png`, `profile-page.png`, `ai-page.png`, `role-detail-page.png`, `principal-detail-page.png`). A second passkey account (principal `01a22a5a-c88e-7ab9-ad3c-8534f6ddbabd`, display name Member) signed in through playwright-cli for that reshoot. Its temporary Administrator role row was removed afterward.
- Implement oracle: implemented by implementer-cursor (cursor, vendor xai, model grok-4.7-high), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-11-30T02:43:27Z
- Implement oracle: implemented by implementer-cursor (cursor, vendor xai, model grok-4.7-high), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-11-30T02:56:33Z

## Results

Each remaining editor dispatches `SetFormDirty` from `OnAfterRenderAsync` through `FormDirtyFlip`, and clears its key on dispose. Role and principal each keep two keys. Feedback compares the filing draft with the empty complaint draft and ignores attachment rows. The API-key fields report dirty only while the password field is non-empty. The key string stays on the page command.

### How to validate

Smoke: sign in, open `/Feedback`, type a title, and click Home. Expect the leave dialog from task 542. Clear the title so the draft is empty again and click Home. Expect no dialog. On `/Admin/Roles/{id}`, check a permission and leave. Expect the dialog. Put the checkbox back. Expect no dialog. On `/Profile`, paste text into the personal xAI API key field and leave. Expect the dialog. Clear the field. Expect no dialog. The site key on `/Admin/AI` is the same rule when the field is on screen. This deployment shows that section as managed by the host, so the password field is not rendered there.

- `./bin/dev build` — passed, 0 warnings, 0 errors (104.1s).
- `./bin/dev test tests/container-apps/web/web-spa-integration-tests/features/admin/roles/role-detail-dirty-tests.cs` — passed, 1 test. Not a standalone Jaribu runfile (no `#if !JARIBU_MULTI`); CI runs it. Not re-run on the evidence pass; no test file changed.
- `./bin/dev test tests/container-apps/web/web-spa-integration-tests/features/admin/principals/principal-detail-dirty-tests.cs` — passed, 1 test. Not a standalone Jaribu runfile (no `#if !JARIBU_MULTI`); CI runs it. Not re-run on the evidence pass; no test file changed.
- `./bin/dev test tests/container-apps/web/web-spa-integration-tests/features/feedback/feedback-list-dirty-tests.cs` — passed, 1 test. Not a standalone Jaribu runfile (no `#if !JARIBU_MULTI`); CI runs it. Not re-run on the evidence pass; no test file changed.
- `./bin/dev test tests/container-apps/web/web-spa-integration-tests/features/admin/ai/api-key-form-dirty-tests.cs` — passed, 2 tests. Not a standalone Jaribu runfile (no `#if !JARIBU_MULTI`); CI runs it. Not re-run on the evidence pass; no test file changed.
- `ganda repo audit` — passed, 10 passed, 0 failed, 0 warnings. Kanban checks ran against the evidence edit; the rest reused the recorded pass for the unchanged tree.

Evidence: [feedback-list-page.png](evidence/feedback-list-page.png), [profile-page.png](evidence/profile-page.png), [ai-page.png](evidence/ai-page.png), [role-detail-page.png](evidence/role-detail-page.png), [principal-detail-page.png](evidence/principal-detail-page.png). Lines are in [evidence/readme.md](evidence/readme.md).
