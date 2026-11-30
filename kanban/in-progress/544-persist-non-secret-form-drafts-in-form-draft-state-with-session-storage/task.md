# Persist non-secret form drafts in FormDraftState with SessionStorage

## Description

Implements task 4 of approved RFC task 541 (`kanban/done/541-rfc-unsaved-changes-guard-and-form-drafts-with-time-warp-state/rfc/rfc.md`, Decision **3 — SessionStorage**).

Add a dedicated, non-contract `FormDraftState` in `web-spa` that keeps non-secret form working copies across in-app navigation and browser reload via `TimeWarp.State.Plus`'s `[PersistentState(PersistentStateMethod.SessionStorage)]`:

- **Dedicated non-contract state:** Contract states (`ProfileState`, `RoleState`, etc.) remain server snapshots with no unsaved edits. `FormDraftState` stores non-secret draft JSON keyed by form key alongside the server baseline JSON the draft was taken from and the principal id.
- **Why `SessionStorage` (not `LocalStorage`):** `TimeWarp.State.Plus` `[PersistentState]` keys storage by type `FullName` with no principal column. `SessionStorage` survives same-tab reload and navigation while bounding exposure to the tab (a new visit in a new tab does not restore the draft; that is accepted).
- **Wire the persistence pipeline completely (critical RFC catches):**
  1. `program.cs` already calls `AddTimeWarpStatePersistence()` (which loads via `StateInitializedNotificationHandler`), **but** `PersistentStatePostProcessor` is not yet woven in `mediator-behaviors.cs` (which currently stops at `TrackEventBehavior`, order 530). Weave `PersistentStatePostProcessor` so actions on `[PersistentState]` states actually persist.
  2. `TimeWarpStateOptions.JsonSerializerOptions.TypeInfoResolver` is currently unset (`StateJsonContext` is only wired to telemetry options in `program.cs`). Point `TimeWarpStateOptions.JsonSerializerOptions.TypeInfoResolver` at a context including `FormDraftState` (update the comment in `state-json-context.cs` too), add `[JsonConstructor]`, and alias `TimeWarp.State.Plus.PersistentStateAttribute` so it does not collide with .NET's `PersistentStateAttribute`.
- **Sign-out & principal scoping (critical RFC catch):**
  - `ProfileState.SignOut` (`profile-state.sign-out.cs`) currently calls `Store.GetState<FormSuggestionState>().Initialize()` in place, which **does not run `PersistentStatePostProcessor`** and would leave stale JSON in `sessionStorage` across a same-tab sign-out POST.
  - Clearing `FormDraftState` on sign-out **must** dispatch and await a clear action nested on `FormDraftState` **before** `SignOutJsModule.SignOutAsync` so `PersistentStatePostProcessor` overwrites/clears `sessionStorage`.
  - Principal change (`SessionChanged`) also dispatches a clear action dropping the previous principal's drafts.
- **Restore & baseline safety:**
  - On load, if the page's loaded server snapshot still matches the baseline stored with the draft (and the principal id matches), restore the draft onto the working copy and mark the form dirty (`UnsavedChangesState`). If the server snapshot moved, drop the stale draft.
  - A local draft does **not** make the form pristine — the leave prompt still applies because the server record is unchanged.
- **Write rate & flush:**
  - Debounce / pause-dispatch non-secret draft JSON (do not serialize the whole state to `sessionStorage` on every keystroke), and flush the pending snapshot in the location-changing handler before showing the leave question. (A browser refresh can still lose the debounce tail because `beforeunload` cannot await the post-processor.)
- **Secrets excluded:** `XaiApiKeyForm` and `UserXaiApiKeyForm` are never properties of `FormDraftState` and are never written to state or browser storage.
- **Skill update:** Add a one-line note to `skills/tw-blazor/SKILL.md` (and check whether the cross-repo skill needs the same note) clarifying that contract states still hold no unsaved edits, while a dedicated non-contract draft state may.

## Depends on

- 542

## Requirements

- [ ] Add `FormDraftState` with `[PersistentState(PersistentStateMethod.SessionStorage)]` (aliased to `TimeWarp.State.Plus`), `[JsonConstructor]`, principal id, and per-form-key `(DraftJson, BaselineJson)` entries — zero secret fields.
- [ ] Weave `PersistentStatePostProcessor` in `mediator-behaviors.cs` and point `TimeWarpStateOptions.JsonSerializerOptions.TypeInfoResolver` at `StateJsonContext` (updating `state-json-context.cs` and its Design comment).
- [ ] Wire sign-out (`profile-state.sign-out.cs`) to dispatch and await `FormDraftState`'s clear action before `SignOutJsModule.SignOutAsync`, and clear drafts on principal change.
- [ ] Wire non-secret `FormPrefillScope` forms (and any editors from task 543 if present) to save drafts on pause + flush before the leave prompt, restore when `(principalId, baselineJson)` matches on load (leaving the form dirty so the leave prompt still applies), and drop stale drafts when the server snapshot has moved.
- [ ] Ensure `XaiApiKeyForm` and `UserXaiApiKeyForm` never write to `FormDraftState` or storage.
- [ ] Add the one-line clarification to `skills/tw-blazor/SKILL.md` (contract states still hold no unsaved edits; a dedicated draft state may) and run `./bin/dev lint-skills`.
- [ ] Add Jaribu tests covering:
  - `PersistentStatePostProcessor` persists and reloads `FormDraftState` through `SessionStorage`
  - Matching `(principalId, baselineJson)` restores draft and leaves form dirty; moved server baseline drops draft
  - Sign-out clear action clears persisted `SessionStorage` payload (proving in-place `Initialize()` is not used)
  - Principal change drops drafts
- [ ] Run `./bin/dev build`, affected test suites, and `./bin/dev template-smoke` (since `skills/tw-blazor` and `web-spa` ship in the template).

## Out of scope

- Server-side drafts or auto-save commands.
- `LocalStorage` / cross-tab draft persistence (explicitly rejected in RFC 541 due to lack of principal scoping in `[PersistentState]` storage keys).
- Persisting API keys or other secrets.

## Checklist

- [ ] `FormDraftState` with `[PersistentState(SessionStorage)]`, `[JsonConstructor]`, and `StateJsonContext` wired to `TimeWarpStateOptions.JsonSerializerOptions.TypeInfoResolver`
- [ ] `PersistentStatePostProcessor` woven in `mediator-behaviors.cs`
- [ ] Sign-out dispatches and awaits `FormDraftState` clear action before `SignOutJsModule.SignOutAsync`
- [ ] Debounced save + pre-prompt flush + baseline-checked restore wired for non-secret forms
- [ ] Secret API-key forms excluded from `FormDraftState`
- [ ] `skills/tw-blazor/SKILL.md` updated and `dev lint-skills` passing
- [ ] Jaribu tests, `./bin/dev build`, and `./bin/dev template-smoke` passing with 0 warnings

## Notes

- Authoritative RFC: `kanban/done/541-rfc-unsaved-changes-guard-and-form-drafts-with-time-warp-state/rfc/rfc.md` (approved by Steven 2026-11-29).
- Note: if task **543** has already merged before 544 runs, include 543's non-secret editors (`RoleDetailPage`, `PrincipalDetailPage`, `FeedbackListPage`) cleanly; if 544 runs first, wire `FormPrefillScope` forms cleanly so 543/follow-up can plug in.

## Session

- Filed from approved RFC task 541 (2026-11-29).
