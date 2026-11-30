# Round 2 — general
**Date:** 2026-11-30
**Scope reviewed:** delta since round 1, `94b770496..cbc9eb4a4` (fix commit `1223d6cce`, evidence commit `cbc9eb4a4`): `FormPrefillScope.razor`, `RoleEditForm.razor`, `RoleDetailPage.razor`, `PrincipalDetailPage.razor`, `FeedbackListPage.razor`, `AuthenticationStateListener.razor`, `ask-reference-state.session-changed.cs`, `form-draft-session.cs`, `form-draft-state.save-draft.cs`, the four page/test suites, the new `form-draft-state-test-doubles.cs`, evidence, and the task.md `## Results` record.

## Summary

The fix pass closes round 1. The three task-543 editors and `FeedbackListPage` now call `StateHasChanged` after a restore, and new page tests assert the rendered checkbox or title and the dirty bit (M1). An empty principal no longer stores a draft, in either `NoteAsync` or the `SaveDraft` handler (M2). `FormPrefillScope` takes a `RecordKey`, and `RoleEditForm` passes the role id (M3). The evidence was retaken on this branch and shows restored drafts (M4). The sign-out test reads storage at the JS POST (M5). Two root causes the smoke found are also fixed: `PrincipalIdOf` now reads `timewarp:principal_id`, and the interactive listener loads session storage itself before it adopts the principal.

The fix added one new hazard. The guard that keeps a second render from noting the server copy while restore is reading returns early for the whole pass. That pass includes the dirty report and the note. A render that lands while an earlier pass is still awaiting is dropped, and nothing renders again afterward. Also one small nit.

## Issues

### Issue 1 — Severity: bug
- File: source/container-apps/web/projects/web-spa/features/application/components/FormPrefillScope.razor:132 (also RoleDetailPage.razor:141, PrincipalDetailPage.razor:86, FeedbackListPage.razor:59)
- Description: `RestoringDraft` / `TrackingDrafts` is held for the whole pass: restore, `ReportDirtyFlipAsync` / `ReportMembershipDirtyAsync` / `FormDirtyFlip.ReportAsync`, and the note. The Design text says the guard is only for "a render while restore is still reading session storage", but it is also held after the first restore. A render that starts while an earlier pass is awaiting returns at once and is not run again. Passes do await real work after restore: a dirty flip dispatches `SetFormDirty`, and a note that goes back to clean with a stored draft dispatches `DropDraft`. That second action goes through `PersistentStatePostProcessor` to session storage, which is a JS interop round trip. The dirty dispatch renders nothing, so no later render catches up. Scenario: a stored profile draft exists. The user deletes back to the server text, and that pass flips clean and awaits `DropDraft`. The user types one character before the write returns. That render's pass is skipped, so the form shows an edit while `UnsavedChangesState` says clean, and nothing is noted. `NavigationListener` reads only `AnyDirty`, so leaving shows no prompt and the edit is lost. The same applies to checkbox clicks on the role and principal pages. The window is short, but this is a correctness hole in the task-542 leave guarantee, and this pass added it. Before this pass every render ran its own pass.
- Suggestion: Do not drop the pass; defer it. Set a `RerunRequested` flag when a render arrives during a pass, and loop (`do { … } while (consume RerunRequested)`) inside the try, or call `StateHasChanged()` in the `finally` when a rerun was requested. Another option is to hold the guard only across the restore read and let the dirty report and note run every time. Add a test that starts a second `OnAfterRenderAsync` while the first one's note or dispatch is held, and asserts the final dirty bit and the stored draft. Update the Design text to match.
- Status: open

### Issue 2 — Severity: nit
- File: source/container-apps/web/projects/web-spa/features/application/ask-reference-state/ask-reference-state.session-changed.cs:40
- Description: `PrincipalIdOf` hard-codes `"timewarp:principal_id"`. `IdentitySessionAuthenticationStateProvider.PrincipalIdClaimType` (services/identity-session-authentication-state-provider.cs:45) in the same project already names it. Draft ownership now depends on these two strings matching.
- Suggestion: Use `IdentitySessionAuthenticationStateProvider.PrincipalIdClaimType`.
- Status: open

## Re-verified round-1 findings

- M1 fixed: `StateHasChanged` after a restore on RoleDetailPage, PrincipalDetailPage, and FeedbackListPage. The epoch or flag is recorded after the read returns. `RestoredPermissionDraft_Should_RenderCheckedAndStayDirty`, `RestoredRoleDraft_Should_RenderCheckedAndStayDirty`, and the feedback restore test check the markup before and after `AfterRender` and the dirty bit.
- M2 fixed: `NoteAsync` returns for an empty principal, and the `SaveDraft` handler ignores an empty `action.PrincipalId`. `EmptyPrincipal_Should_NotStoreADraft` covers both. The Design text matches.
- M3 fixed: `FormPrefillScope.RecordKey` gives each record its own key, `RoleEditForm` passes `Role.RoleId`, and `RecordKey_Should_KeepTheOtherRecordsDraft` covers it. The Design region records that the dirty bit stays per submit type.
- M4 fixed: reload shots on this branch show the restored display name, `developer.access`, the Developer role, and the feedback title. Results records the smoke.
- M5 fixed: `PostWatchingJsRuntime` captures storage at the `SignOut` export call.

## Notes

- I checked whether a page restore can run before `AuthenticationStateListener` loads session storage. `Store.WaitForInitializationAsync` awaits the `StateInitializedNotification` publish, and TimeWarp.State.Plus `StateInitializedNotificationHandler` sends `LoadPersistentStateRequest` from it. `RestoreAsync` therefore waits for the store's own load, so this is not a finding. I checked with `ilspycmd` on `TimeWarp.State` 12.0.0-beta.20 (`Store`) and `timewarp-state-plus.dll` (`StateInitializedNotificationHandler`), read-only.
- No build, test, audit, or hook was run.
