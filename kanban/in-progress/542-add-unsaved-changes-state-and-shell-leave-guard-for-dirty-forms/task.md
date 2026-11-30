# Add UnsavedChangesState and shell leave-guard for dirty forms

## Goal (implementer restatement)

A person who has edited a prefill-scoped form, and not saved, gets one chance to stay or leave before an in-app navigation, and the browser's own prompt before a real unload. The dirty bits live in one circuit-scoped `UnsavedChangesState` (form key to dirty, `AnyDirty` derived). Each form reports only when its own bit flips, from the after-render path, and never by subscribing to that state. The shell owns one `NavigationLock` for external navigations and one location-changing listener for in-app navigations. The listener opens a store flag; the shell paints the FluentUI question from that flag and takes it down when the flag clears, including when a second navigation cancels the first. Stay keeps the page. Leave continues. A prompt that throws or is cancelled does not navigate. `RoleForm`, after a successful create, swaps in a fresh command and waits until its dirty bit is clear before it changes route; a failed create stays on the dirty form.

Acceptance: the store and the three shell pieces exist; `FormPrefillScope` reports flips and clears its key on dispose; `RoleForm` save-then-navigate sees a clean registry; Jaribu covers clean, Stay, Leave, cancel, a thrown prompt, the scope's dirty lifecycle, and the role save; a browser pass shows one leave dialog for in-app navigation and no stacked prompts on sign-out; `./bin/dev build` is clean.

The CI failure on the in-proc sign-out host is the remaining work. That host sends `SignOutActionSet` without registering `NavigationPromptGate`, which the handler now requires. Activation throws inside the pipeline, `StateTransactionBehavior` restores the pre-action `ProfileState`, and the seeded profile is still there. The host registers the gate so the clear commits. Both sign-out classes pass.

Review fix: Leave renders as the primary button and Stay as outline, with Stay focused first. Enter does not activate either button, Tab moves between them, and Escape stays. Sign-out clears the dirty bits and waits until the shell lock has dropped the browser prompt before the form POST, so cancelling that prompt cannot leave signed-out chrome on an authenticated page. The trade-off is that sign-out discards unsaved edits without asking, the same way it already discards agent drafts. The thrown-prompt test faults the real `OpenLeavePrompt` handler, not a flag on the listener.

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

## Review

- Round 1: findings M1–M4 addressed in the fix pass. Host runs round 2.
- Round 2: Done
- Round 3: Done
- Round 4: Done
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
- Review oracle round 1 (2026-11-29): reviewer general (claude, model claude-opus-5-5), effort 3, roster general, turn cap 200. 4 open findings (2 bug, 1 suggestion, 1 nit). Fix pass needed. No disposition yet.
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 92d952fc-1324-40b2-9ada-658f636853aa, max-turns 200, artifacts general.md, merged.md — 2026-11-29T00:05:18Z
- Fix pass for round 1: Leave is FluentButton primary, Stay is outline and focused first. Enter is preventDefault only, so Tab moves between the buttons and Escape closes the dialog as Stay. Sign-out discards unsaved edits without asking (same trade-off as dropping agent drafts) and waits until the shell lock has dropped beforeunload before the form POST. The listener treats a rolled-back OpenLeavePrompt as a failed open and calls PreventNavigation. The Jaribu host replaces that handler with a throwing subclass.
- Implement oracle: implemented by implementer-cursor (cursor, vendor xai, model grok-4.7-high), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-11-29T19:53:16Z
- Review oracle round 2 (2026-11-30): reviewer general (claude, model claude-opus-5-5), effort 3, roster general, turn cap 200. All four round 1 findings fixed, no new findings, disposition clean. No gates re-run, no targeted command used. Six evidence shots viewed.
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 45df8a61-4721-4c57-987a-bd773a014ef6, max-turns 200, artifacts general.md, merged.md, disposition.md — 2026-11-29T19:56:29Z
- Implement oracle: no remaining product work. The store, shell lock, listener, dialog, FormPrefillScope reporting, RoleForm save-then-navigate, Jaribu coverage, and browser evidence are already on this branch, and round 2 disposition is clean. implementer-cursor (cursor, vendor xai, model grok-4.7-high), session not reported, max-turns uncapped (no --max-turns flag; bound 500) — 2026-11-29T20:05:00Z
- Implement oracle: implemented by implementer-cursor (cursor, vendor xai, model grok-4.7-high), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-11-29T20:01:18Z
- Review oracle round 3 (2026-11-30): reviewer general (claude, model claude-opus-5-5), effort 3, roster general, turn cap 200. Kitchen-only delta since round 2. Product diff read again with no new defect. M5 (nit, dropped pre-fix test record) fixed in the kitchen. Disposition clean after 3 rounds. No gates re-run, no targeted command. Five evidence shots viewed.
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 0efa96ec-3c98-483b-ab59-37bf8847db84, max-turns 200, artifacts general.md, merged.md, disposition.md — 2026-11-29T20:04:25Z
- CI fix: the in-proc sign-out host now registers `NavigationPromptGate`, so the handler activates and the profile clear commits. Both sign-out classes passed.
- CI red on PR #726 (run 46304754519, job `ci (integration)` 141477843234; `ci (fast)`, `ci (publish)`, and `template-smoke` all passed): `web-spa-integration-tests` failed 1 test: `SignOutState_.SignOut_Should_.ClearFourStates_And_SubmitBrowserSignOut` (`tests/container-apps/web/web-spa-integration-tests/features/profiles/sign-out-state-tests.cs:52` -> `AssertCleared:126`) with `ShouldAssertException: store.GetState<ProfileState>().Profile should be null but was TimeWarp.Architecture.Features.Profiles.GetProfile+Response`. Fix `profile-state.sign-out.cs` (likely the M3 awaited clear of `UnsavedChangesState` / lock before resetting `ProfileState` under `StateTransactionBehavior`), verify BOTH `sign-out-state-tests.cs` and `profile-sign-out-dirty-tests.cs` pass via `./bin/dev test --project web-spa-integration-tests --filter-class SignOut`, and keep all existing `## Results` evidence links intact.
- Implement oracle: implemented by implementer-cursor (cursor, vendor xai, model grok-4.7-high), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-11-30T01:46:02Z
- Review oracle round 4 (2026-11-30): reviewer general (claude, model claude-opus-5-5), effort 3, roster general, turn cap 200. Reviewed the CI fix c6ab396a1 and audit d8d66ac60. No new findings, and M1–M5 stay fixed. Disposition clean after 4 rounds. No gates re-run, no targeted command. Five evidence shots viewed.
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session c9765cb6-d097-4a0f-8023-fa7b04824077, max-turns 200, artifacts general.md, merged.md, disposition.md — 2026-11-30T01:48:11Z

## Results

CI fix: `SignOutSpa` did not register `NavigationPromptGate`. Sign-out's handler now takes that gate, so activation threw inside the pipeline. `StateTransactionBehavior` restored the pre-action `ProfileState`, and both `SignOut_Should_` facts still saw the seeded profile. The in-proc host registers the gate, the same registration `StaticRenderHost` already has. The handler body is unchanged: the await is not what dropped the clear.

### Review

- Round 1 (effort 3, roster: general). M1–M4 addressed in this fix pass. Leave renders primary, Stay renders outline and takes focus, Enter does not activate either button, Tab moves between them, Escape stays. Sign-out clears dirty bits and waits for the lock to drop beforeunload before the browser POST, and discards the edits without asking. The listener no longer has a test-only fault field; a rolled-back open prevents navigation. Host runs round 2.
- Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`.
- Round 2 (effort 3, roster: general): M1–M4 re-checked against fa0210f7d, the recorded gates, and the re-shot evidence. All fixed, no new findings.
- Paths: `review/round-2/general.md`, `review/round-2/merged.md`.
- Round 3 (effort 3, roster: general, turn cap 200): the delta since round 2 was kitchen-only. A second read of the product diff found no new defect. M5 (nit): the fix pass had dropped the pre-fix scope and role test runs from `### How to validate`. This review fixed it in the kitchen by restoring those runs, labelled with c0a96882a. No gate re-run, no targeted command. Five evidence shots viewed.
- Paths: `review/round-3/general.md`, `review/round-3/merged.md`.
- Round 4 (effort 3, roster: general, turn cap 200): reviewed the CI fix c6ab396a1, which registers `NavigationPromptGate` on the in-proc `SignOutSpa` host the same way `program.cs` and `StaticRenderHost` do. No assertion changed and the handler is unchanged, so the check is not weakened. Both test files that send sign-out now resolve the gate. Also reviewed audit d8d66ac60, the `Directory.Packages.props` pin refresh, which matches master. On this branch alone the platform pins (2.0.0-beta.34) are ahead of `<Version>` 2.0.0-beta.33, and the master merge makes them agree. No new findings. M1–M5 stay fixed. No gate re-run and no targeted command. Five evidence shots viewed.
- Final counts: bug 0 open / 2 fixed / 0 wontfix; suggestion 0 / 1 / 0; nit 0 / 2 / 0.
- Disposition: **clean** (4 rounds). Accepted design trade-off, not a wontfix: sign-out discards unsaved edits without asking, the same way it drops agent drafts.
- Paths: `review/round-4/general.md`, `review/round-4/merged.md` (last merged), `review/disposition.md`.

### How to validate

Smoke: sign in, edit Profile display name, click Home. Expect one dialog, "You have unsaved changes. Leave without saving?", Leave filled primary and Stay outline. Stay is focused. Enter does not leave, including after Shift+Tab onto Leave. Tab moves between Stay and Leave. Escape stays on /Profile with the typed name. Space on the focused Stay stays. Sign out from a dirty profile. Expect no browser beforeunload and no Fluent leave dialog; the session ends on /Login. Unsaved edits are discarded.

- `./bin/dev build` — passed, 0 warnings, 0 errors (59.8s, after the failed-open listener check).
- `./bin/dev test tests/container-apps/web/web-spa-integration-tests/features/application/unsaved-changes-state-tests.cs` — passed, 6 tests. Not a standalone Jaribu runfile (no `#if !JARIBU_MULTI`); CI runs it.
- `./bin/dev test tests/container-apps/web/web-spa-integration-tests/features/profiles/profile-sign-out-dirty-tests.cs` — passed, 2 tests. Not a standalone Jaribu runfile (no `#if !JARIBU_MULTI`); CI runs it.
- `ganda repo audit` — passed, 44 passed, 0 failed, 0 warnings.

Recorded before the round 1 fix pass, on c0a96882a. The fix commit fa0210f7d changed none of these test files and none of the product files they cover. Its only test-host change adds a `NavigationPromptGate` registration. CI runs the full suite before merge. (Restored by review round 3, M5. These are not new runs.)

- `./bin/dev test tests/container-apps/web/web-spa-integration-tests/features/application/form-prefill-scope-dirty-tests.cs` — passed, 3 tests.
- `./bin/dev test tests/container-apps/web/web-spa-integration-tests/features/admin/roles/role-form-save-navigation-tests.cs` — passed, 2 tests.
- `./bin/dev test tests/container-apps/web/web-spa-integration-tests/features/admin/roles/role-form-prefill-tests.cs` — passed, 2 tests.
- `./bin/dev test tests/container-apps/web/web-spa-integration-tests/serialization/state-json-context-tests.cs` — passed, 1 test.

CI fix pass (PR #726, run 46304754519). Both sign-out classes. Neither file is a standalone Jaribu runfile (no `#if !JARIBU_MULTI`); CI runs them.

- `./bin/dev build` — passed, 0 warnings, 0 errors (113.4s).
- `./bin/dev test tests/container-apps/web/web-spa-integration-tests/features/profiles/sign-out-state-tests.cs --no-build` — passed, 2 tests.
- `./bin/dev test tests/container-apps/web/web-spa-integration-tests/features/profiles/profile-sign-out-dirty-tests.cs --no-build` — passed, 2 tests.
- `ganda repo audit` — passed, 44 passed, 0 failed, 0 warnings.

Evidence: [unsaved-changes-leave-dialog.png](evidence/unsaved-changes-leave-dialog.png) is the dialog on `/Profile` with Leave primary and Stay outline. [profile-sign-out.png](evidence/profile-sign-out.png) is `/Login` after sign-out from that dirty profile, with no beforeunload. Additional component screenshots reviewed in Round 2: [routes.png](evidence/routes.png), [role-form.png](evidence/role-form.png), [form-prefill-scope.png](evidence/form-prefill-scope.png), and [unsaved-changes-navigation-lock.png](evidence/unsaved-changes-navigation-lock.png). Lines are in [evidence/readme.md](evidence/readme.md). Keyboard check on that dialog: focus started on Stay; Enter left the dialog up; Shift+Tab moved to Leave and Tab back to Stay; Enter on Leave left the dialog up; Escape closed it and kept Ada Lovelace on `/Profile`; Space on Stay closed it and kept the name.

## Parked

2026-11-29 at merge: PR #726 CI is red; refusing merge. check 'ci (integration)' (run 46304754519) concluded failure.

No failing command output.
