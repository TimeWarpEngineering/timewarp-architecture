# Add UnsavedChangesState and shell leave-guard for dirty forms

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

- [ ] Add `UnsavedChangesState` (plus `SetFormDirty`, leave-prompt open/answer/cancel actions with `[CommandPaletteOptOut]`, not `ApiHandler`s) in `web-spa`, registered and visible in `TimeWarp.State` / DevTools.
- [ ] Add a `TimeWarpStateComponent` on `Routes.razor` rendering `<NavigationLock ConfirmExternalNavigation="@UnsavedChangesState.AnyDirty" />` (no `OnBeforeInternalNavigation`).
- [ ] Add the circuit-scoped `RegisterLocationChangingHandler` listener injected on `Routes.razor` (and disposed on scope disposal) and the shell-rendered store-flag leave dialog (`"You have unsaved changes. Leave without saving?"`, `Leave` / `Stay`, Escape stays, Enter does not confirm).
- [ ] Handle cancellation and failures cleanly: already-cancelled token opens nothing and calls `PreventNavigation()`; token cancelled mid-prompt clears the store flag so the dialog unmounts and calls `PreventNavigation()`; late answers are ignored; exceptions inside the listener call `PreventNavigation()`.
- [ ] Wire `FormPrefillScope` to dispatch `SetFormDirty` on boolean flips only (never from `BuildRenderTree`, without subscribing `FormPrefillScope` to `UnsavedChangesState`), clearing its key on dispose.
- [ ] Fix `RoleForm` (`B2`): replace `Command` and await clearing its dirty bit before `ChangeRoute` on a successful create; keep dirty on a failed create.
- [ ] Add Jaribu tests calling the location-changing handler directly with a `LocationChangingContext` (do not rely on `TestNavigationManager.NavigateToCore`, which skips `NotifyLocationChangingAsync`):
  - Clean registry allows navigation without prompting.
  - Dirty + Stay prevents navigation.
  - Dirty + Leave allows navigation.
  - Cancelled token clears the store flag (unmounts dialog), prevents navigation, and requires no click.
  - Exception in prompt path calls `PreventNavigation()`.
  - `FormPrefillScope` render test: reports dirty on edit, reports clean on model replacement / undo back to baseline, clears on dispose.
  - `RoleForm` successful save-then-navigate: handler sees a clean registry and allows without prompting.
- [ ] Run one Playwright/browser verification pass proving: (a) the leave dialog actually paints on in-app navigation from a dirty form, Stay keeps the page and Leave navigates with one dialog, and (b) sign-out from a dirty form does not produce two stacked prompts (`.NET 11` `NavigateTo(..., forceLoad: true)` also triggers `NotifyLocationChangingAsync`, whereas `SignOutJsModule` form POST triggers `beforeunload`).
- [ ] Run `./bin/dev build` and affected test suites (0 warnings, 0 errors).

## Out of scope

- Editors not wrapped in `FormPrefillScope` (covered in task **543**).
- `FormDraftState` / `SessionStorage` persistence (covered in task **544**).
- `RouteState.GoBack` fix in `TimeWarp.State.Plus` (covered in `timewarp-state` task **169**).
- Changing `TestNavigationManager`.

## Checklist

- [ ] `UnsavedChangesState` + flip-only `SetFormDirty` + store-flag leave prompt (`4C`) implemented
- [ ] Single `<NavigationLock ConfirmExternalNavigation=... />` and `@inject` location-changing listener mounted on `Routes.razor`
- [ ] `FormPrefillScope` flip reporting and dispose clear wired
- [ ] `RoleForm` save-then-navigate (`B2`) fixed
- [ ] Jaribu tests (including `LocationChangingContext` + `FormPrefillScope` + `RoleForm`) passing
- [ ] Browser verification pass confirms dialog renders and sign-out is not two prompts
- [ ] `./bin/dev build` and tests passing with 0 warnings

## Notes

- Authoritative RFC: `kanban/done/541-rfc-unsaved-changes-guard-and-form-drafts-with-time-warp-state/rfc/rfc.md` (approved by Steven 2026-11-29).
- Sibling tasks: `timewarp-state` **169** (`GoBack` fix, independent), `timewarp-architecture` **543** (other editors, depends on 542), `timewarp-architecture` **544** (`FormDraftState`, depends on 542).

## Session

- Filed from approved RFC task 541 (2026-11-29).
