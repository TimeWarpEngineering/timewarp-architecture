# Round 1 — general
**Date:** 2026-11-30
**Scope reviewed:** branch vs master: `form-dirty-flip.cs`, `feedback-filing-dirty.cs`, `unsaved-changes-state.cs` Design, `RoleDetailPage`, `PrincipalDetailPage`, `FeedbackListPage`, `AiPage`, `ProfilePage`, the four `*-dirty-tests.cs` suites, `evidence/`.

## Summary

Each remaining editor now compares its working copy with a baseline and dispatches `SetFormDirty` from `OnAfterRenderAsync` only when the boolean flips, through a shared `FormDirtyFlip` helper. The keys follow the 542 `KeyFor(submit action)` rule, and only the boolean reaches the store. The flip logic, the per-set baselines, and the recopy after a successful save are correct. Two defects: four pages gain `IAsyncDisposable`, which makes Blazor skip TimeWarp.State's `Dispose`; and a successful feedback filing of any kind other than Complaint leaves the form dirty.

## Issues

### Issue 1 — Severity: bug
- File: source/container-apps/web/projects/web-spa/features/admin/roles/pages/RoleDetailPage.razor:5 (also PrincipalDetailPage.razor:5, AiPage.razor:3, ProfilePage.razor:3; pre-existing on FeedbackListPage.razor and FormPrefillScope.razor)
- Description: Each page inherits `BaseComponent` → `TimeWarpStateComponent`, which implements `IDisposable`. Its `Dispose()` removes the component's store subscriptions and cancels and disposes its `CancellationTokenSource`. Blazor's `ComponentState.DisposeAsync` calls `IAsyncDisposable.DisposeAsync` when the component has it and does **not** call `IDisposable.Dispose` as well. The new `DisposeAsync` bodies never call `Dispose()`, so on these four pages the subscription removal and the token cancel no longer run when the page leaves. Before this change these pages had no `IAsyncDisposable` and got `Dispose()`. The tests call `page.DisposeAsync()` by reflection rather than through renderer disposal, so they do not see this.
  - Checked with two targeted decompiles (inspection only, not a gate): `ilspycmd -t Microsoft.AspNetCore.Components.Rendering.ComponentState …/microsoft.aspnetcore.components/11.0.0-rc.3.26522.148/lib/net11.0/Microsoft.AspNetCore.Components.dll` (shows `if (Component is IAsyncDisposable a) return a.DisposeAsync(); (Component as IDisposable)?.Dispose();`) and `ilspycmd -t TimeWarp.State.TimeWarpStateComponent …/timewarp.state.blazor/12.0.0-beta.20/lib/net11.0/TimeWarp.State.Blazor.dll` (shows `public virtual void Dispose()` doing `Subscriptions.Remove(this)` and `CancellationTokenSource.Cancel()/Dispose()`). Reason: confirm whether adding `IAsyncDisposable` drops the base dispose.
- Suggestion: End every new `DisposeAsync` with a call to `Dispose()` (the base virtual), including the early-return path, or move that into one shared place (for example a `BaseComponent` `IAsyncDisposable` with an overridable async hook that always runs `Dispose()`). Apply the same fix to `FeedbackListPage.DisposeAsync` (edited by this diff) and `FormPrefillScope.DisposeAsync` (same gap from 542). Add a test that disposes through the renderer and asserts the dirty key is cleared, so the real disposal path is covered.
- Status: open

### Issue 2 — Severity: bug
- File: source/container-apps/web/projects/web-spa/features/feedback/pages/FeedbackListPage.razor:345
- Description: `FeedbackFilingDirty.IsDirty` treats any kind other than Complaint as dirty. `SubmitAsync` clears title, body, and email copy after a successful filing but keeps `Draft.Kind`. A user who files a Bug report, Feature request, or other non-complaint item successfully is left with a dirty form, so the next navigation shows the 542 leave dialog for a filing that already landed. The test Design region states this ("leaves kind, so a complaint filing is clean again"), and the test at line 89 only submits a Complaint. The task asks for a clean state after a successful save for each editor family.
- Suggestion: On success, reset `Draft.Kind = FeedbackKind.Complaint` so the form matches the empty draft (or, if keeping the kind is intended UX, compare against a post-submit baseline that holds the kept kind). Extend `feedback-list-dirty-tests.cs` to submit a non-complaint filing and assert the key is clean afterward.
- Status: open

### Issue 3 — Severity: nit
- File: source/container-apps/web/projects/web-spa/features/admin/roles/pages/RoleDetailPage.razor:172 (also PrincipalDetailPage.razor:121)
- Description: `SameStrings` is a hand-written set-equality helper copied into both pages. The baselines are `HashSet<string>` with `StringComparer.Ordinal`, so `Baseline.SetEquals(Draft)` gives the same answer. PrincipalDetailPage already uses `SetEquals` for its role set.
- Suggestion: Replace both `SameStrings` copies with `PermissionBaseline.SetEquals(PermissionDraft)` / `ScopeBaseline.SetEquals(ScopeDraft)` and delete the helper.
- Status: open

### Issue 4 — Severity: nit
- File: kanban/in-progress/543-report-dirty-state-from-role-principal-feedback-and-api-key-editors/evidence/readme.md:1
- Description: The five screenshots show each page clean. None shows the change this task makes (a dirty editor and the leave dialog). The role shot is the Administrator role, whose core permissions are locked, and the AI shot shows the host-managed state where the site key field is not rendered. The behavior is covered by the recorded tests, so this is evidence weakness, not missing proof.
- Suggestion: Add one shot of the leave dialog after editing a non-locked role's permission (or the profile key field), and say in the readme which state each shot shows.
- Status: open
