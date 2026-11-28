# RFC: unsaved-changes guard and form drafts with TimeWarp.State

## Description

Multi-reviewer RFC (`tw-rfc-ballot`, `rfc/rfc.md`) superseding the architectural recommendations in task 539 (`kanban/done/539-research-unsaved-changes-warning-dirty-form-handling-on-navigation/report/analysis.md`).

Task 539 inventoried the current page-local forms and `.NET 11` `NavigationManager.RegisterLocationChangingHandler` / `NavigationLock` APIs accurately, but its recommended design bypassed `TimeWarp.State` and `TimeWarp.State.Plus`:

1. **Side-channel service + raw C# event instead of `TimeWarp.State`:** 539 proposed a non-State mutable scoped service `IUnsavedChanges` (`Report(string key, bool dirty)`, `AnyDirty`, `event Action? Changed`) and an `UnsavedNavigationListener` that explicitly avoids dispatching store actions. Even `NotificationState.NavigationListener` (`source/container-apps/web/projects/web-spa/features/notification/notification-state/notification-state.navigation-listener.cs`) — the pattern 539 cited — dispatches a `TimeWarp.State` action (`ClearOnNavigation`) so state transitions stay in the store, drive `TimeWarpStateComponent` subscriptions, and appear in DevTools.
2. **Missed `RouteState.GoBack` bug and `TimeWarp.State.Plus` routing ownership:** In `timewarp-architecture`, TWA0050 (`RouteLink.razor`) requires in-app navigation to go through `RouteState.ChangeRoute` / `RouteState.GoBack`. 539 read `route-state.change-route.cs` but missed `route-state.go-back.cs` (`TimeWarp.State.Plus`): `RouteState.GoBack` pops `RouteStack` **before** calling `NavigationManager.NavigateTo(target.Url)`. If a `RegisterLocationChangingHandler` prevents navigation ("Stay"), `RouteStack` / `TwBreadcrumb` is left silently corrupted (missing the route the user stayed on). 539 also never evaluated whether dirty-route guarding belongs in `TimeWarp.State.Plus` (`RouteState`) itself so `ChangeRoute`, `GoBack`, and `RegisterLocationChangingHandler` (for browser Back/Forward and `NavLink`) share one state model.
3. **Ignored `TimeWarp.State` for drafts and `TimeWarp.State.Plus` Persistence:** 539 assumed form working copies must remain page-local and vanish on unmount, then proposed hand-rolling a bespoke `localStorage` `[SideEffectService]`. Yet `FeedbackState.DraftAttachments` and `FormSuggestionState` already live in `TimeWarp.State` (surviving in-app navigation automatically), and `web-spa` already registers `AddTimeWarpStatePersistence()` (`source/container-apps/web/projects/web-spa/program.cs`, line 242) with `TimeWarp.State.Plus`'s `[PersistentState]` / `IPersistenceService` (`LocalStorage` / `SessionStorage`).

This RFC settles how unsaved-changes tracking, navigation guarding, `RouteState`, and form drafts should fit cleanly into `TimeWarp.State` and `TimeWarp.State.Plus` before any implementation tasks are filed.

## Requirements

Author `rfc/rfc.md` under this task folder following `tw-rfc-ballot`, separate objective bugs from open architectural decisions, collect multi-reviewer ballots, and tally/record the resolutions:

1. **Objective bugs to record (fix regardless of vote):**
   - `RouteState.GoBack` (`TimeWarp.State.Plus`, `route-state.go-back.cs`) mutating `RouteStack` before `NavigationManager.NavigateTo` commits — if location-changing prevents navigation, `RouteStack` is corrupted.
   - `RoleForm` save-then-navigate (`CreateRole.Command` get-only baseline never reset before `ChangeRoute`) would falsely prompt after a successful create if dirty checks are active.
   - Second navigation click while `IConfirmationService` dialog is open: cancelled `LocationChangingContext.CancellationToken` must dismiss/avoid stacking a second dialog.

2. **Decisions needing RFC ballots (with options, trade-offs, evidence from both `timewarp-architecture` and `timewarp-state`, and author lean):**
   - **Decision 1 — Dirty / unsaved-changes state representation:** `TimeWarp.State` store state (driving `<NavigationLock ConfirmExternalNavigation=... />` via `TimeWarpStateComponent`, visible in DevTools) vs a non-State scoped service. Address TWA0026 (`[SideEffectService]`), `FormPrefillScope` snapshot reporting vs action dispatch overhead on keystrokes (e.g., dispatch only when dirty boolean flips).
   - **Decision 2 — `RouteState` (`TimeWarp.State.Plus`) vs `timewarp-architecture` ownership:** Should navigation-guard / dirty-route registration and `GoBack` safety live in `TimeWarp.State.Plus` (`RouteState` + a thin `NavigationLock`/listener bridge) so every TimeWarp app inherits it, or stay app-local in `timewarp-architecture` with only the `GoBack` fix in `TimeWarp.State.Plus`? Cover how `RouteState.ChangeRoute`, `RouteState.GoBack`, `NavLink` (TWA0050 exemption), and browser Back/Forward interact with `RegisterLocationChangingHandler`.
   - **Decision 3 — Where non-secret form drafts live & how they persist:** Keep working copies page-local (relying on leave prompt + reload persistence) vs move non-secret form drafts into `TimeWarp.State` (surviving in-app navigation automatically, like `FeedbackState.DraftAttachments` and `FormSuggestionState`), and evaluate `TimeWarp.State.Plus` `[PersistentState]` / `IPersistenceService` (already registered in `program.cs`) vs a custom `[SideEffectService]` for reload persistence (including principal-scoping, sign-out clearing, stale-snapshot invalidation, and excluding secret API-key fields).
   - **Decision 4 — Confirm UX & action flow during `RegisterLocationChangingHandler`:** How the location-changing handler integrates with `TimeWarp.State` and `IConfirmationService` (store action vs direct service call inside the async `RegisterLocationChangingHandler` callback, re-entrancy / store lock behavior, `[CommandPaletteOptOut]`, cancellation on rapid second click, and clean-before-navigate for `RoleForm`).

3. **Concrete follow-up breakdown (proposed in RFC, not filed until approved):**
   - Split cleanly by repository (`timewarp-state` vs `timewarp-architecture`) with clear dependencies and proof gates.

## Out of scope

- Implementing product code in `timewarp-architecture` or `timewarp-state`
- Filing follow-up implementation tasks until Steven approves the RFC tally

## Checklist

- [x] Evidence matrix verified against `timewarp-architecture` and `timewarp-state` (`RouteState`, `Persistence`, `NotificationState.NavigationListener`, `FormPrefillScope`, `IConfirmationService`)
- [x] Objective bugs separated from Decisions 1–4 in `rfc/rfc.md`
- [x] Independent reviewer ballots collected in `rfc/rfc.md`
- [x] Tally table completed with clear recommendations and repo split (`timewarp-state` vs `timewarp-architecture`)
- [x] Summary and next-step task list recorded in `## Results`

## Notes

- Prior art (superseded in recommendations, still useful for editor inventory F1 and `.NET 11` `NavigationLock` / `beforeunload` mechanics): `kanban/done/539-research-unsaved-changes-warning-dirty-form-handling-on-navigation/report/analysis.md`.
- Key `timewarp-state` files (installed version `12.0.0-beta.20` in `Directory.Packages.props`):
  - `source/timewarp-state-plus/features/routing/route-state/route-state.cs`
  - `source/timewarp-state-plus/features/routing/route-state/route-state.change-route.cs`
  - `source/timewarp-state-plus/features/routing/route-state/route-state.go-back.cs`
  - `source/timewarp-state-plus/features/routing/route-state/route-state.push-route-info.cs`
  - `source/timewarp-state-plus/features/persistence/services/persistence-service.cs`
- Key `timewarp-architecture` files:
  - `source/container-apps/web/projects/web-spa/components/Routes.razor`
  - `source/container-apps/web/projects/web-spa/components/RouteLink.razor`
  - `source/container-apps/web/projects/web-spa/features/notification/notification-state/notification-state.navigation-listener.cs`
  - `source/container-apps/web/projects/web-spa/features/application/components/FormPrefillScope.razor`
  - `source/container-apps/web/projects/web-spa/program.cs` (line 242 `AddTimeWarpStatePersistence()`)

## Goal (implementer restatement)

This task decides, it does not implement. I write `rfc/rfc.md` that separates three bugs (fix them no matter how the votes go) from four independent design choices. The bugs are: `RouteState.GoBack` pops the stack before navigation commits, `RoleForm` would still look dirty after a successful create, and a second click while the leave dialog is open must not stack another dialog. The choices are: where the dirty bit lives, whether the guard belongs in `TimeWarp.State.Plus` or in this app, where non-secret drafts live and how they survive a reload, and how the location-changing handler asks the person to stay or leave. Three reviewers vote from the code. I tally, record the repo split, and list the follow-up tasks without filing them. Product code in either repo stays untouched until Steven approves the tally.

## Session

- Filed 2026-11-29 after Steven flagged that task 539 bypassed `TimeWarp.State`, `RouteState`, and `TimeWarp.State.Plus` persistence.
- RFC oracle: Grok, session `01a22434-5000-75e3-bc8a-4465b836e6c9` (2026-11-29).
- Reviewers (same day, independent): A `01a2243b-ee38-75d0-80de-05fa247c007c`, adversarial B `01a2243b-ee38-75d0-80de-060d55056b9e`, C `01a2243b-ee38-75d0-80de-061c0c56d142`. Ballots in `rfc/rfc.md`.

## Results

Three reviewers voted on `rfc/rfc.md`. Decisions 1 and 2 were unanimous. Decisions 3 and 4 dissented, and the tally records the resolution.

- **Dirty bit (1A).** A small `UnsavedChangesState` in this app. Editors dispatch only when a form's dirty bit flips.
- **Ownership (2B).** `timewarp-state` fixes `RouteState.GoBack` so the stack changes only after the URL commits, by truncating to that URL the way `PushRouteInfo` already does. The guard stays in this app. Plus does not take a dialog or a form-key policy.
- **Drafts (SessionStorage).** A dedicated draft state, not a contract state, reloaded through `[PersistentState(SessionStorage)]` once `PersistentStatePostProcessor` is woven. Not a new storage service. Not local storage: the storage key has no principal, and a missed clear would outlive the tab. A new tab does not restore the draft. Sign-out clears it with an action awaited before the sign-out POST. An in-place `Initialize()` does not write storage.
- **The question (4C).** The shell renders the leave question from a store flag, so a second click can remove it. FluentUI 5.1.0's message box returns no dialog instance (`DialogInstance` is constructed internally), so `IConfirmationService` cannot close the box.

Objective bugs, fixed no matter how the vote had gone: `GoBack` pops before `NavigateTo` returns; `RoleForm` must replace its command and clear the dirty bit before `ChangeRoute`; the second click must not stack a dialog.

**Files.** `rfc/rfc.md`, `rfc/reviewer-a-ballot.md`, `rfc/reviewer-b-adversarial-ballot.md`, `rfc/reviewer-c-ballot.md`, and this task file. No product code.

**Approved by Steven 2026-11-29.** Follow-up tasks filed:

1. `timewarp-state` **169**: B1, truncate-after-commit, with a Plus test whose navigation manager honors `PreventNavigation`.
2. `timewarp-architecture` **542**: the guard (1A, 4C, one `NavigationLock` without `OnBeforeInternalNavigation`, `FormPrefillScope` flip reporting, `RoleForm` clear, cancelled-token dismissal). Jaribu on a `LocationChangingContext`, plus one browser pass that the box paints and sign-out is not two prompts.
3. `timewarp-architecture` **543**: the editors `FormPrefillScope` does not cover. API keys report dirty and are never stored. Depends on **542**.
4. `timewarp-architecture` **544**: `FormDraftState` as resolved above, plus a one-line `tw-blazor` note in the repo that owns that skill (contract states still hold no unsaved edits; a draft state may). Depends on **542**.

No build, test, or `ganda repo audit`. This task does not change product code.

### How to validate

**Smoke**

```bash
sed -n '1,6p' kanban/to-do/541-rfc-unsaved-changes-guard-and-form-drafts-with-time-warp-state/rfc/rfc.md
rg -n "^## Tally|^### Decision" kanban/to-do/541-rfc-unsaved-changes-guard-and-form-drafts-with-time-warp-state/rfc/rfc.md
```

**Expect.** The status line says RESOLVED 2026-11-29. The tally has four rows: 1A, 2B, SessionStorage, 4C. The fold-in section says the four tasks are not filed.

**Not in scope.** No product change in `timewarp-architecture` or `timewarp-state`. No running app. No new kanban ids.

### Evidence boundaries

- **Proved:** none.
- **Trusted assumptions:** ILSpy 10.1.1 decompiles of .NET 11 `RemoteNavigationManager`, `WebAssemblyNavigationManager` (package 11.0.0), and FluentUI 5.1.0 `DialogService` match those assemblies. `timewarp-state` tag `v12.0.0-beta.20` is commit `0fdffd93`.
- **Empirical checks:** the files named in the evidence matrix were opened. `git diff v12.0.0-beta.20 3fad85e4 -- route-state.go-back.cs` is empty. `profile-state.sign-out.cs` calls `Initialize()` then `SignOutJsModule`. `mediator-behaviors.cs` does not weave `PersistentStatePostProcessor`.
- **Out of scope:** product behavior under a real click. That waits on the tasks above.
