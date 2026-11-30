# Round 4 — general
**Date:** 2026-11-30
**Scope reviewed:** the full product diff of the branch against its merge base with `master` (`source/`, `skills/`, `tests/`), re-read at effort 3 (2711 lines by diff, most of them kitchen files and images). The delta since round 3 (`5b6c416e9..df5cf4cfd`) holds kitchen files only, with no product change.

## Summary

The branch adds `FormDraftState` (session storage), `FormDraftSession` (pause, flush, discard, restore), `FormDraftJson`, and `DraftRenderPass`. It wires `PersistentStatePostProcessor` at order 540 and `StateJsonContext` on the state JSON options. Sign-out discards the pending pause and awaits `ClearDrafts` before the browser POST. `AuthenticationStateListener` reads session storage on the interactive circuit and adopts the principal. `FormPrefillScope`, the role page, the principal page, and the feedback page restore and note drafts. Nothing changed in product code since round 3. A fresh pass over the whole product diff found no new defect.

## Re-verified prior findings

- M1–M7: still fixed. The code that round 3 verified is unchanged.
- M8 (nit, wontfix): still present at `draft-render-pass.cs:13-15`, as accepted. It is a comment only.

## Checks made on this pass

- Secrets: neither API-key form is wrapped in `FormPrefillScope` (`AiPage.razor:379` and the profile key form use a bare `EditForm`). The submit types that are scoped are assistant name, BYOK mode, role create and update, site settings, and profile. `UpdateSiteSettings.Command` carries booleans, enums, tenant ids, and a version. It has no secret field. `IsSecretForm` in `NoteAsync`, `RestoreAsync`, and the save handler is a second guard.
- Feedback draft: `SubmitFeedback.Command` holds attachment ids and no file bytes, so the stored JSON stays small.
- Sign-out order: `profile-state.sign-out.cs` calls `DiscardAsync`, then awaits `ClearDrafts`, before the `try` that runs `SignOutJsModule`. `[AllowActionSend]` states why.
- Stale writes: `PublishAsync` skips an entry whose principal is not the adopted one, and the save handler rejects an empty principal or a principal that is not the adopted one. A generation bump from `DiscardAsync` stops a batch that was already queued.
- Restore order on reload: `RestoreAsync` awaits `WaitForInitializationAsync<FormDraftState>()`, which in a scope with storage includes the store's load (`form-draft-state-tests.cs` reloads through a second scope). The evidence and the Results smoke show the feedback title, profile name, role permission, and principal role restored after reload.

## Issues

None new.
