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

The shell already records a dirty bit and asks before leaving. These editors compare the working copy they already keep with that baseline and dispatch `SetFormDirty` only when the boolean flips. A keystroke that stays on the same side of the line does not dispatch, and nothing dispatches while the render tree is being built. Leaving the page clears the key.

Role detail keeps two baselines: permissions last copied from the role, and agent scopes last copied from the role. Principal detail keeps the same split for assigned roles and agent scopes. A successful save recopies the set that was saved. Putting the checkboxes back is clean without a save. The two sets are compared with `HashSet.SetEquals`.

The feedback filing form is dirty when kind, title, body, or email-copy differs from the empty draft (complaint, no title, no body, no email copy). Attachment rows live in the store and do not count. A markdown link written into the body counts because the body changed. A successful submit restores that empty draft, including kind, so a bug report or feature request does not stay dirty after it lands.

The two API-key fields are dirty while the password field has text, and clean when it is cleared or a successful save clears it. The key string stays on the page. The store receives only the boolean.

Blazor calls `DisposeAsync` and does not also call `Dispose` when a component implements `IAsyncDisposable`. `BaseComponent.DisposeAsync` calls `TimeWarpStateComponent.Dispose`, which drops store subscriptions and cancels the component token. Each editor's `DisposeAsync` calls that hook on every path, including an early return, after it clears its dirty keys. `FormPrefillScope` does the same. A test disposes the component through the renderer and checks that the token source is released.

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

## Review

- Round 1: fix pass addressed M1, M2, M3, and M4.
- Round 2: Done
- Round 3: Done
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
- Review oracle round 1 (2026-11-30): reviewer general (claude, model claude-opus-5-5), effort 3, turn cap 200, session not reported. 2 bugs and 2 nits open (M1 to M4); fix pass requested. Findings: `review/round-1/merged.md`.
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 315f4cce-ec36-401a-8908-beaa32af8251, max-turns 200, artifacts general.md, merged.md — 2026-11-30T03:00:46Z
- Fix pass (implement-fix-2, 2026-11-30): `BaseComponent.DisposeAsync` calls `Dispose` once, and each editor awaits that hook on every path. A successful feedback submit sets kind back to Complaint. Role and principal compare sets with `SetEquals`. The renderer-disposal tests check the cancelled component token. The leave-dialog shot is `evidence/profile-leave-dialog.png`, taken after typing into the personal xAI key on `/Profile` and following the Home breadcrumb.
- Evidence send-back: captured `evidence/form-prefill-scope.png` on the already-running master `dev run` (https://localhost:63610). A new passkey account signed in through playwright-cli (display name Member) and opened `/Profile`. The shot is the profile form `FormPrefillScope` wraps. This pass did not change product code.
- Implement oracle: implemented by implementer-cursor (cursor, vendor xai, model grok-4.7-high), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-11-30T04:05:13Z
- Review oracle round 2 (2026-11-30): reviewer general (claude, model claude-opus-5-5), effort 2, turn cap 120, session not reported. Scope: bb72ec804 and d566ece53. M1 to M4 fixed, no new findings, disposition clean. No gates or targeted commands were run. Artifacts: `review/round-2/general.md`, `review/round-2/merged.md`, `review/disposition.md`.
- Installed ganda changed during this walk: was 11776 bytes 1455e03cfdd097d81f54df1e665f4cd425b77105801b150a404791723d7d30eb; now 11776 bytes 3a1fa262ec48be685f4cf742b13e3b2b5ecd52286bd27dc6c2a7feac892d61bb
- Resume after the results node refused the kitchen: `## Results` now names `evidence/ai-page.png`, `evidence/principal-detail-page.png`, `evidence/role-detail-page.png`, `evidence/feedback-list-page.png`, and `evidence/profile-page.png`. No product edit on this pass. The build, dirty-test, and audit lines already recorded still stand. Implement oracle: implementer-cursor (cursor, vendor xai, model grok-4.7-high), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-11-30T04:11:41Z
- Implement oracle: implemented by implementer-cursor (cursor, vendor xai, model grok-4.7-high), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-11-30T04:12:18Z
- Review oracle round 3 (2026-11-30): reviewer general (claude, model claude-opus-5-5), effort 3, turn cap 200, session not reported. Scope: the whole branch against its merge base with master. There was no product change after round 2. M1 to M4 stay fixed, no new findings, disposition clean. No gates or targeted commands were run. Artifacts: `review/round-3/general.md`, `review/round-3/merged.md`, `review/disposition.md`.
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 07c9d726-5b47-4f02-a661-0d0e53e87e14, max-turns 200, artifacts general.md, merged.md, disposition.md — 2026-11-30T04:14:59Z

## Results

`BaseComponent` implements `IAsyncDisposable`. Blazor calls `DisposeAsync` and does not also call `Dispose`, so the hook calls `TimeWarpStateComponent.Dispose` once and releases store subscriptions. Role, principal, feedback, both API-key pages, and `FormPrefillScope` await that hook on every path, including an early return, after they clear their dirty keys. A successful feedback submit restores the empty complaint draft, including kind. Role and principal use `HashSet.SetEquals` for the baselines. The leave dialog opens after a typed personal xAI key when the Home breadcrumb navigates in-app.

### How to validate

Smoke: sign in, open `/Profile`, type into the personal xAI API key field, and click the Home breadcrumb. Expect the leave dialog ("Unsaved changes" / "Leave without saving?"). Choose Stay. Expect to remain on `/Profile` with the field still filled. Clear the field and click Home. Expect no dialog. On `/Feedback`, file a bug report with a title and body. Expect the form to return to Complaint with an empty title and body, and a following Home click to leave without the dialog.

- `./bin/dev build` — passed, 0 warnings, 0 errors (60.1s).
- `./bin/dev test tests/container-apps/web/web-spa-integration-tests/features/admin/roles/role-detail-dirty-tests.cs` — passed, 1 test (10.8s). Not a standalone Jaribu runfile (no `#if !JARIBU_MULTI`); CI runs it.
- `./bin/dev test tests/container-apps/web/web-spa-integration-tests/features/admin/principals/principal-detail-dirty-tests.cs` — passed, 1 test (10.2s). Not a standalone Jaribu runfile (no `#if !JARIBU_MULTI`); CI runs it.
- `./bin/dev test tests/container-apps/web/web-spa-integration-tests/features/feedback/feedback-list-dirty-tests.cs` — passed, 2 tests (10.2s). Not a standalone Jaribu runfile (no `#if !JARIBU_MULTI`); CI runs it.
- `./bin/dev test tests/container-apps/web/web-spa-integration-tests/features/admin/ai/api-key-form-dirty-tests.cs` — passed, 2 tests (10.1s). Not a standalone Jaribu runfile (no `#if !JARIBU_MULTI`); CI runs it.
- `./bin/dev test tests/container-apps/web/web-spa-integration-tests/features/application/form-prefill-scope-dirty-tests.cs` — passed, 4 tests (10.2s). Not a standalone Jaribu runfile (no `#if !JARIBU_MULTI`); CI runs it.
- `ganda repo audit` — passed, 44 passed, 0 failed, 0 warnings. Re-ran after the form-prefill-scope shot: passed, 10 passed, 0 failed, 0 warnings (unchanged checks reused).

Evidence, each line in [evidence/readme.md](evidence/readme.md): the five earlier shots are clean pages ([ai-page.png](evidence/ai-page.png), [principal-detail-page.png](evidence/principal-detail-page.png), [role-detail-page.png](evidence/role-detail-page.png), [feedback-list-page.png](evidence/feedback-list-page.png), [profile-page.png](evidence/profile-page.png)). [profile-leave-dialog.png](evidence/profile-leave-dialog.png) is `/Profile` for principal Member after typing into the personal xAI API key, with the leave dialog open. [form-prefill-scope.png](evidence/form-prefill-scope.png) is `/Profile` for principal Member, the profile form `FormPrefillScope` wraps (display name Member, empty email). This evidence pass did not change product code, so the build, test, and audit lines above still stand.

### Review

Disposition is **clean**. There were 3 rounds with one general reviewer (effort 3 in round 1, effort 2 in round 2, effort 3 in round 3). Final counts: 2 bugs fixed, 2 nits fixed, 0 open, 0 wontfix. Round 1 raised M1 (async dispose skipped the store-subscription release), M2 (a non-complaint filing stayed dirty after submit), M3 (duplicate set-equality helper), and M4 (no dirty-state screenshot). Round 2 found all four fixed on bb72ec804 and d566ece53 and raised nothing new. Round 3 reviewed the whole branch and raised nothing new. Paths: [review-framework.md](review/review-framework.md), [round-1/merged.md](review/round-1/merged.md), [round-2/merged.md](review/round-2/merged.md), [round-3/merged.md](review/round-3/merged.md), [disposition.md](review/disposition.md).
