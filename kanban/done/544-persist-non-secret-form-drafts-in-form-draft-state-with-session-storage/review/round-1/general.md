# Round 1 — general
**Date:** 2026-11-30
**Scope reviewed:** branch `task/544-persist-non-secret-form-drafts-in-form-draft-state` vs `master`: the `form-draft-state/` folder, `FormPrefillScope.razor`, `RoleDetailPage.razor`, `PrincipalDetailPage.razor`, `FeedbackListPage.razor`, `AuthenticationStateListener.razor`, `profile-state.sign-out.cs`, the unsaved-changes navigation listener, `mediator-behaviors.cs`, `program.cs`, `state-json-context.cs`, `skills/tw-blazor/SKILL.md`, `form-draft-state-tests.cs`, `static-render-host.cs`, and the evidence screenshots.

## Summary

The change adds a session-storage `FormDraftState` with save, drop, clear, and principal-change actions. It adds a `FormDraftSession` that waits for a pause before it saves, flushes before the leave question, and restores a draft only when the baseline matches. It wires `PersistentStatePostProcessor` and the `StateJsonContext` resolver, and makes sign-out await `ClearDrafts` before the browser POST. The state, the pipeline, sign-out, and the secret exclusion match the goal and the task. The Jaribu suite covers them through `FormPrefillScope`.

The main defect is in the three editors added in task 543 (role detail, principal detail, feedback filing). They restore the draft inside `OnAfterRenderAsync` and never re-render, so after a reload the screen shows the server values while the form is marked dirty and Save would send the restored values. No test covers restore on those pages. Smaller items: a late pause after sign-out can still write under the empty principal; `FormPrefillScope` drafts are keyed by form type only; the evidence does not show the feature; and one test name claims an ordering it does not check.

No goal misread: the implementer restatement matches the task. The attribute alias differs from the task text, which named `TimeWarp.State.Plus.PersistentStateAttribute`. The restatement uses `TimeWarp.Features.Persistence.PersistentStateAttribute`, and the Design region explains that Plus aliases that type. That is a reasoned correction, not a misread.

## Issues

### Issue 1 — Severity: bug
- File: source/container-apps/web/projects/web-spa/features/admin/roles/pages/RoleDetailPage.razor:170 (also PrincipalDetailPage.razor:63, FeedbackListPage.razor:102)
- Description: `TrackMembershipDraftsAsync` / `TrackDraftsAsync` / `TrackFilingDraftAsync` assign the restored draft (`PermissionDraft`, `ScopeDraft`, `RoleDraft`, or `CopyOnto(Draft, …)`) from inside `OnAfterRenderAsync` and do not call `StateHasChanged`. Blazor does not re-render after `OnAfterRenderAsync`. On a reload, the role and principal pages copy the baseline in `OnParametersSetAsync`, render, and then restore in `OnAfterRenderAsync`. The checkboxes keep showing the server set while the field already holds the restored set. `ReportMembershipDirtyAsync` then marks the form dirty, so the user sees the leave question with no visible change, and Save sends a membership set the user never saw. The dirty dispatch goes through `NoSubUnsavedChangesState`, which has no subscription, so nothing else triggers a render. `FormPrefillScope.RestoreLocalDraftAsync` calls `StateHasChanged()` after `CopyOnto` for this exact reason (FormPrefillScope.razor:293); the three page editors do not. The feedback page only displays the restore when `ListMyFeedback` happens to finish after the first after-render, which is timing, not design. The Jaribu suite exercises restore only through `FormPrefillScope<CreateRole>`, so no test covers these three pages.
- Suggestion: Call `StateHasChanged()` (or `await InvokeAsync(StateHasChanged)`) when a restore changed the draft in all three pages. Add at least one page-level restore test (for example `RoleDetailPage` with a stored permission draft whose baseline matches) that asserts the rendered checkbox state and the dirty bit after the after-render pass.
- Status: open

### Issue 2 — Severity: suggestion
- File: source/container-apps/web/projects/web-spa/features/application/form-draft-state/form-draft-state.save-draft.cs:956 (guard); form-draft-session.cs:479
- Description: `NoteAsync` takes `principalId` from `FormDraftState.PrincipalId`, not from the signed-in user. After sign-out's `ClearDrafts`, `PrincipalId` is `""`. If a form renders after that, for example when the sign-out navigation fails and the page stays (the sign-out Design region names this case), `NoteAsync` queues a `Pending("")`. `PublishAsync` sees `"" == ""`, and `SaveDraft` stores the text under the empty principal, and the post-processor writes it back to session storage. The SaveDraft Design region says a late pause "cannot write the previous person's text after a sign-out", but that guard only compares against the state's own id, which is already `""`. The next sign-in's `SessionChanged` adopts and clears it, and `RestoreAsync` requires a principal match, so a signed-in user does not get the text back. The text does stay in a signed-out tab's storage, which is what the task's "sign-out clears the stored draft" rules out.
- Suggestion: Have `SaveDraft` (and `NoteAsync`) ignore an empty principal id, or take the principal from the authentication state as `RestoreAsync` does. Make the Design comment match.
- Status: open

### Issue 3 — Severity: suggestion
- File: source/container-apps/web/projects/web-spa/features/application/components/FormPrefillScope.razor:286 / :309
- Description: `FormPrefillScope` stores drafts under `Form` = `FormSuggestionState.KeyFor(typeof(TSubmit))`, with no record id. `RoleEditForm` (`UpdateRoleActionSet`) edits many records under one key. Edit role A, leave (the flush stores A's draft), then open role B: `RestoreAsync` sees B's baseline differs and drops A's draft, so coming back to A loses it. The page editors added in this change suffix the record id (`PermissionFormKey + ":" + RoleId`), so the two paths behave differently for the same goal ("keeps working copies across in-app navigation").
- Suggestion: Let `FormPrefillScope` take an optional draft-key suffix (the record id) for update forms, or record in the Design region that single-record forms keep one draft per form type and that opening another record drops it.
- Status: open

### Issue 4 — Severity: suggestion
- File: kanban/in-progress/544-persist-non-secret-form-drafts-in-form-draft-state-with-session-storage/evidence/readme.md:1
- Description: The screenshots do not show this change. Results say they came from "the AppHost already bound to that port (the master worktree)", so they render master's build, not this branch. Every shot is a clean, freshly loaded page; none shows a restored draft after a reload, a dirty leave question, or cleared storage after sign-out. `form-prefill-scope.png` is byte-identical to `profile-page.png` (`cmp` reports no difference). The `### How to validate` smoke (type a display name, reload, expect it restored and dirty) is written down, but nothing records that anyone ran it. A browser run of that smoke on the role detail page would have caught Issue 1.
- Suggestion: Build and run this branch, run the recorded smoke, and capture at least one restored-after-reload shot (profile display name, and a role permission change once Issue 1 is fixed). Record the run in Results.
- Status: open

### Issue 5 — Severity: nit
- File: tests/container-apps/web/web-spa-integration-tests/features/application/form-draft-state-tests.cs:85
- Description: `SignOut_Should_ClearTheStoredPayloadBeforeTheBrowserPost` checks storage only after `SignOut()` returns. It does not show that storage was cleared before `SignOutJsModule.SignOutAsync` ran, which is the ordering the name claims and the reason for `AllowActionSend`.
- Suggestion: Capture `memory.Read(StorageKey)` inside the fake JS sign-out call and assert it holds no draft text there, or rename the test.
- Status: open
