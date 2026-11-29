# Add UnsavedChangesState and shell leave-guard for dirty forms

## Goal (implementer restatement)

A person who has edited a prefill-scoped form, and not saved, gets one chance to stay or leave before an in-app navigation, and the browser's own prompt before a real unload. The dirty bits live in one circuit-scoped `UnsavedChangesState` (form key to dirty, `AnyDirty` derived). Each form reports only when its own bit flips, from the after-render path, and never by subscribing to that state. The shell owns one `NavigationLock` for external navigations and one location-changing listener for in-app navigations. The listener opens a store flag; the shell paints the FluentUI question from that flag and takes it down when the flag clears, including when a second navigation cancels the first. Stay keeps the page. Leave continues. A prompt that throws or is cancelled does not navigate. `RoleForm`, after a successful create, swaps in a fresh command and waits until its dirty bit is clear before it changes route; a failed create stays on the dirty form.

Acceptance: the store and the three shell pieces exist; `FormPrefillScope` reports flips and clears its key on dispose; `RoleForm` save-then-navigate sees a clean registry; Jaribu covers clean, Stay, Leave, cancel, a thrown prompt, the scope's dirty lifecycle, and the role save; a browser pass shows one leave dialog for in-app navigation and no stacked prompts on sign-out; `./bin/dev build` is clean.

## Description

Implements the approved RFC task 541 (`kanban/done/541-rfc-unsaved-changes-guard-and-form-drafts-with-time-warp-state/rfc/rfc.md`): Decisions **1A**, **2B**, **4C**, plus objective bugs **B2** and **B3**.

Build the `TimeWarp.State`-native unsaved-changes guard for `web-spa` and wire `FormPrefillScope` (which covers the six prefill-scoped forms: profile, new role, role edit, authentication, assistant name, and ask API-key policy) plus `RoleForm`'s save-then-navigate path:

- **Dirty state (`1A`):** Add a small circuit-scoped `UnsavedChangesState` in `web-spa` holding form key → dirty (`AnyDirty` derived property). Editors dispatch `SetFormDirty(key, dirty)` **only when that key's boolean flips** (never per keystroke, and never from `BuildRenderTree`). `FormPrefillScope` must not subscribe to `UnsavedChangesState`.
- **External navigation (`NavigationLock`):** One thin `TimeWarpStateComponent` mounted on `Routes.razor` subscribes to `UnsavedChangesState` and renders `<NavigationLock ConfirmExternalNavigation="@UnsavedChangesState.AnyDirty" />` (with **no** `OnBeforeInternalNavigation`, so no duplicate parallel handler runs).
- **In-app leave question (`4C` + `B3`):** One circuit-scoped listener constructed by `@inject` on `Routes.razor` (same shape as `NotificationState.NavigationListener`) calls `NavigationManager.RegisterLocationChangingHandler` and disposes the registration. When `AnyDirty` is true:
  - Dispatches a leave-prompt store action (`[CommandPaletteOptOut]`, **not** an `ApiHandler` so it never acquires `ApiHandlerSemaphores`).
  - A shell component subscribed to `UnsavedChangesState` renders the FluentUI leave dialog (`Title: "Unsaved changes"`, message: `"You have unsaved changes. Leave without saving?"`, primary button `"Leave"`, secondary button `"Stay"`, Enter does not confirm, Escape stays) from the store flag.
  - Because FluentUI 5.1.0 `ShowMessageBoxAsync` returns no `IDialogInstance` (`DialogInstance` constructor is `internal`), rendering from a store flag lets a cancelled `LocationChangingContext.CancellationToken` (rapid second click) immediately clear the flag and unmount the dialog — never stacking two dialogs (`B3`).
  - If the handler throws or the token is cancelled, the listener calls `PreventNavigation()` (`.NET 11` `InvokeLocationChangingHandlerAsync` otherwise swallows exceptions and continues navigation).
  - A late button answer after cancellation is ignored.
- **`FormPrefillScope` reporting:** Reports under `FormSuggestionState.KeyFor(typeof(TSubmit))` whenever its existing snapshot comparison (`IsDirty`) flips (from `OnAfterRenderAsync` / input lifecycle, including when no agent draft is waiting). A new model reference or `Ready` turning true resets the baseline clean; applying an agent draft leaves it dirty; `Dispose` clears its key.
- **`RoleForm` save-then-navigate (`B2`):** `RoleForm.Command` is currently get-only and never replaced before `HandleValidSubmit` dispatches `ChangeRoute` to the new role. Fix `RoleForm` to **both** replace `Command` with a fresh instance **and** await clearing its dirty bit in `UnsavedChangesState` before dispatching `ChangeRoute` after a successful create (a failed create does neither and stays dirty).

## Requirements

- [x] Add `UnsavedChangesState` (plus `SetFormDirty`, leave-prompt open/answer/cancel actions with `[CommandPaletteOptOut]`, not `ApiHandler`s) in `web-spa`, registered and visible in `TimeWarp.State` / DevTools.
- [x] Add a `TimeWarpStateComponent` on `Routes.razor` rendering `<NavigationLock ConfirmExternalNavigation="@UnsavedChangesState.AnyDirty" />` (no `OnBeforeInternalNavigation`).
- [x] Add the circuit-scoped `RegisterLocationChangingHandler` listener injected on `Routes.razor` (and disposed on scope disposal) and the shell-rendered store-flag leave dialog (`"You have unsaved changes. Leave without saving?"`, `Leave` / `Stay`, Escape stays, Enter does not confirm).
- [x] Handle cancellation and failures cleanly: already-cancelled token opens nothing and calls `PreventNavigation()`; token cancelled mid-prompt clears the store flag so the dialog unmounts and calls `PreventNavigation()`; late answers are ignored; exceptions inside the listener call `PreventNavigation()`.
- [x] Wire `FormPrefillScope` to dispatch `SetFormDirty` on boolean flips only (never from `BuildRenderTree`, without subscribing `FormPrefillScope` to `UnsavedChangesState`), clearing its key on dispose.
- [x] Fix `RoleForm` (`B2`): replace `Command` and await clearing its dirty bit before `ChangeRoute` on a successful create; keep dirty on a failed create.
- [x] Add Jaribu tests calling the location-changing handler directly with a `LocationChangingContext` (do not rely on `TestNavigationManager.NavigateToCore`, which skips `NotifyLocationChangingAsync`):
  - Clean registry allows navigation without prompting.
  - Dirty + Stay prevents navigation.
  - Dirty + Leave allows navigation.
  - Cancelled token clears the store flag (unmounts dialog), prevents navigation, and requires no click.
  - Exception in prompt path calls `PreventNavigation()`.
  - `FormPrefillScope` render test: reports dirty on edit, reports clean on model replacement / undo back to baseline, clears on dispose.
  - `RoleForm` successful save-then-navigate: handler sees a clean registry and allows without prompting.
- [x] Run one Playwright/browser verification pass proving: (a) the leave dialog actually paints on in-app navigation from a dirty form, Stay keeps the page and Leave navigates with one dialog, and (b) sign-out from a dirty form does not produce two stacked prompts (`.NET 11` `NavigateTo(..., forceLoad: true)` also triggers `NotifyLocationChangingAsync`, whereas `SignOutJsModule` form POST triggers `beforeunload`).
- [x] Run `./bin/dev build` and affected test suites (0 warnings, 0 errors).

## Out of scope

- Editors not wrapped in `FormPrefillScope` (covered in task **543**).
- `FormDraftState` / `SessionStorage` persistence (covered in task **544**).
- `RouteState.GoBack` fix in `TimeWarp.State.Plus` (covered in `timewarp-state` task **169**).
- Changing `TestNavigationManager`.

## Checklist

- [x] `UnsavedChangesState` + flip-only `SetFormDirty` + store-flag leave prompt (`4C`) implemented
- [x] Single `<NavigationLock ConfirmExternalNavigation=... />` and `@inject` location-changing listener mounted on `Routes.razor`
- [x] `FormPrefillScope` flip reporting and dispose clear wired
- [x] `RoleForm` save-then-navigate (`B2`) fixed
- [x] Jaribu tests (including `LocationChangingContext` + `FormPrefillScope` + `RoleForm`) passing
- [x] Browser verification pass confirms dialog renders and sign-out is not two prompts
- [x] `./bin/dev build` and tests passing with 0 warnings

## Notes

- Authoritative RFC: `kanban/done/541-rfc-unsaved-changes-guard-and-form-drafts-with-time-warp-state/rfc/rfc.md` (approved by Steven 2026-11-29).
- Sibling tasks: `timewarp-state` **169** (`GoBack` fix, independent), `timewarp-architecture` **543** (other editors, depends on 542), `timewarp-architecture` **544** (`FormDraftState`, depends on 542).

## Session

- Filed from approved RFC task 541 (2026-11-29).
- Implemented the store, the shell lock and listener, the store-flag dialog, FormPrefillScope flip reporting, and the RoleForm save-then-navigate clear. TestNavigationManager is unchanged; the Jaribu hosts register LockingTestNavigationManager so the listener can register.
- Browser pass used this worktree's web-server (the pinned ingress was already held by another AppHost). Profile is the dirty form: one dialog, Stay keeps Ada Lovelace, Leave opens Home, sign-out shows the browser beforeunload and not a second Fluent dialog.
- Boy-scout: `ganda repo audit --fix` wrote the git-ignored `.vscode/settings.json` so `vscode-window-icon` passes. Nothing tracked changed for that file.
- Implement oracle: implemented by implementer-cursor (cursor, vendor xai, model grok-4.7-high), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-11-28T23:49:54Z
- Evidence gate send-back: captured the five shell and form shots on this worktree's web-server. One leave dialog, still on /Profile, no browser prompt stacked on it.
- Implement oracle: implemented by implementer-cursor (cursor, vendor xai, model grok-4.7-high), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-11-29T00:01:46Z

## Results

### How to validate

Smoke: sign in, edit Profile display name, click Home. Expect one dialog, "You have unsaved changes. Leave without saving?", Stay keeps /Profile and the typed name, Leave opens Home with that one dialog gone. Sign out from a dirty profile. Expect the browser beforeunload and no second Fluent dialog on top of it.

- `./bin/dev build` — passed, 0 warnings, 0 errors (66.8s, after the dialog show fix).
- `./bin/dev test tests/container-apps/web/web-spa-integration-tests/features/application/unsaved-changes-state-tests.cs` — passed, 6 tests. Not a standalone Jaribu runfile (no `#if !JARIBU_MULTI`); CI runs it.
- `./bin/dev test tests/container-apps/web/web-spa-integration-tests/features/application/form-prefill-scope-dirty-tests.cs` — passed, 3 tests. Not a standalone Jaribu runfile; CI runs it.
- `./bin/dev test tests/container-apps/web/web-spa-integration-tests/features/admin/roles/role-form-save-navigation-tests.cs` — passed, 2 tests. Not a standalone Jaribu runfile; CI runs it.
- `./bin/dev test tests/container-apps/web/web-spa-integration-tests/features/admin/roles/role-form-prefill-tests.cs` — passed, 2 tests. Not a standalone Jaribu runfile; CI runs it.
- `./bin/dev test tests/container-apps/web/web-spa-integration-tests/serialization/state-json-context-tests.cs` — passed, 1 test. Not a standalone Jaribu runfile; CI runs it.
- `ganda repo audit` — first run exit 0, 43 passed, 0 failed, 1 warning (`vscode-window-icon`: git-ignored `.vscode/settings.json` missing). `ganda repo audit --fix` wrote that local file. Re-run: 44 passed, 0 failed, 0 warnings. No tracked file changed.

Evidence: [profile.png](evidence/profile.png) shows the one leave dialog on `/Profile`. [home-after-leave.png](evidence/home-after-leave.png) is Home after Leave. [profile-sign-out.png](evidence/profile-sign-out.png) is sign-out from a dirty profile with no stacked Fluent dialog. [routes.png](evidence/routes.png) is the signed-in Home shell. [role-form.png](evidence/role-form.png) is New Role. [form-prefill-scope.png](evidence/form-prefill-scope.png) is the profile form. [unsaved-changes-navigation-lock.png](evidence/unsaved-changes-navigation-lock.png) is the dirty display name. [unsaved-changes-leave-dialog.png](evidence/unsaved-changes-leave-dialog.png) is the one Leave / Stay dialog, still on `/Profile`. Lines are in [evidence/readme.md](evidence/readme.md).
