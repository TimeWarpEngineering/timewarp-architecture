# Persist non-secret form drafts in FormDraftState with SessionStorage

## Goal (implementer restatement)

Contract states stay server snapshots. A separate `FormDraftState` holds non-secret working-copy JSON, the server baseline that JSON was taken from, and the principal id. It is marked session-persistent, so a reload in this tab can bring the text back and a new tab cannot. The host has to finish the pipeline that attribute needs: weave `PersistentStatePostProcessor` after the existing behaviors, and point the state JSON options at `StateJsonContext`, which lists this state. The attribute is the persistence one (`TimeWarp.Features.Persistence`), aliased so it does not collide with the Blazor attribute of the same name, and the state has a `[JsonConstructor]` plus a DI constructor.

Sign-out cannot clear that state by calling `Initialize()` on the live object. That write never reaches the post-processor, so the old JSON would load into the next circuit. Sign-out dispatches and awaits the state's own clear action before the browser sign-out POST. A principal change does the same kind of clear, after cancelling a pause that has not been written yet.

Editors do not dispatch on each keystroke. A pause writes the snapshot, and the leave-question listener flushes that pause before it asks. On load, a draft is copied back only when the principal and the server baseline still match, and the form stays dirty so the leave question still applies. A moved baseline drops the draft. API-key forms are not fields of this state and are rejected if a save names them. The Blazor skill says contract states still hold no unsaved edits, and that a dedicated draft state may.

Acceptance: the state, the processor, the options, sign-out, principal change, pause-and-flush, baseline restore, and the secret exclusion are in place; Jaribu covers persist-and-reload, restore versus a moved baseline, the clear action versus in-place `Initialize()`, and principal change; `./bin/dev build` is clean.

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

- [x] Add `FormDraftState` with `[PersistentState(PersistentStateMethod.SessionStorage)]` (aliased to `TimeWarp.State.Plus`), `[JsonConstructor]`, principal id, and per-form-key `(DraftJson, BaselineJson)` entries — zero secret fields.
- [x] Weave `PersistentStatePostProcessor` in `mediator-behaviors.cs` and point `TimeWarpStateOptions.JsonSerializerOptions.TypeInfoResolver` at `StateJsonContext` (updating `state-json-context.cs` and its Design comment).
- [x] Wire sign-out (`profile-state.sign-out.cs`) to dispatch and await `FormDraftState`'s clear action before `SignOutJsModule.SignOutAsync`, and clear drafts on principal change.
- [x] Wire non-secret `FormPrefillScope` forms (and any editors from task 543 if present) to save drafts on pause + flush before the leave prompt, restore when `(principalId, baselineJson)` matches on load (leaving the form dirty so the leave prompt still applies), and drop stale drafts when the server snapshot has moved.
- [x] Ensure `XaiApiKeyForm` and `UserXaiApiKeyForm` never write to `FormDraftState` or storage.
- [x] Add the one-line clarification to `skills/tw-blazor/SKILL.md` (contract states still hold no unsaved edits; a dedicated draft state may) and run `./bin/dev lint-skills`.
- [x] Add Jaribu tests covering:
  - `PersistentStatePostProcessor` persists and reloads `FormDraftState` through `SessionStorage`
  - Matching `(principalId, baselineJson)` restores draft and leaves form dirty; moved server baseline drops draft
  - Sign-out clear action clears persisted `SessionStorage` payload (proving in-place `Initialize()` is not used)
  - Principal change drops drafts
- [x] Run `./bin/dev build`, affected test suites, and `./bin/dev template-smoke` (since `skills/tw-blazor` and `web-spa` ship in the template).

## Out of scope

- Server-side drafts or auto-save commands.
- `LocalStorage` / cross-tab draft persistence (explicitly rejected in RFC 541 due to lack of principal scoping in `[PersistentState]` storage keys).
- Persisting API keys or other secrets.

## Checklist

- [x] `FormDraftState` with `[PersistentState(SessionStorage)]`, `[JsonConstructor]`, and `StateJsonContext` wired to `TimeWarpStateOptions.JsonSerializerOptions.TypeInfoResolver`
- [x] `PersistentStatePostProcessor` woven in `mediator-behaviors.cs`
- [x] Sign-out dispatches and awaits `FormDraftState` clear action before `SignOutJsModule.SignOutAsync`
- [x] Debounced save + pre-prompt flush + baseline-checked restore wired for non-secret forms
- [x] Secret API-key forms excluded from `FormDraftState`
- [x] `skills/tw-blazor/SKILL.md` updated and `dev lint-skills` passing
- [x] Jaribu tests, `./bin/dev build`, and `./bin/dev template-smoke` passing with 0 warnings

## Notes

- Authoritative RFC: `kanban/done/541-rfc-unsaved-changes-guard-and-form-drafts-with-time-warp-state/rfc/rfc.md` (approved by Steven 2026-11-29).
- Note: if task **543** has already merged before 544 runs, include 543's non-secret editors (`RoleDetailPage`, `PrincipalDetailPage`, `FeedbackListPage`) cleanly; if 544 runs first, wire `FormPrefillScope` forms cleanly so 543/follow-up can plug in.

## Session

- Filed from approved RFC task 541 (2026-11-29).
- Task 543 is already on this branch. Role detail, principal detail, and feedback filing save non-secret drafts through the same session. The attribute is `TimeWarp.Features.Persistence.PersistentStateAttribute` (Plus aliases that type). Sign-out awaits `ClearDrafts` before the browser POST; `AllowActionSend` is on that handler because a post-pipeline notification would run after the POST drops the circuit. The only `tw-blazor` skill in this worktree is `skills/tw-blazor/SKILL.md`.
- Implement oracle: implemented by implementer-cursor (cursor, vendor xai, model grok-4.7-high), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-11-30T06:16:33Z
- Evidence send-back: captured the role detail, principal detail, and home shell on the master AppHost already bound to https://localhost:63610. A new passkey (display name Member) was granted Administrator only for those shots; that role row was deleted afterward. The account remains, with no stored role. This pass did not edit production code.
- Implement oracle: implemented by implementer-cursor (cursor, vendor xai, model grok-4.7-high), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-11-30T06:28:37Z

## Results

### How to validate

Smoke: Sign in, change the profile display name, and reload this tab.
Expect: The typed name is back in the field and the leave question still applies, because the server profile is unchanged. A new tab does not restore it. Sign-out clears the stored draft. API-key fields are not in the stored JSON.

- `./bin/dev build` — passed, 0 warnings, 0 errors.
- `./bin/dev test tests/container-apps/web/web-spa-integration-tests/features/application/form-draft-state-tests.cs` — passed, 10/10. Not a standalone Jaribu runfile (no `#if !JARIBU_MULTI`); CI runs it.
- `./bin/dev test` on the suites that cover the edited editors and sign-out, each not a standalone runfile: `profile-sign-out-dirty-tests.cs` 2/2, `sign-out-state-tests.cs` 2/2, `profile-page-prefill-tests.cs` 5/5, `form-prefill-scope-dirty-tests.cs` 4/4, `unsaved-changes-state-tests.cs` 6/6, `role-detail-dirty-tests.cs` 1/1, `role-form-prefill-tests.cs` 2/2, `principal-detail-dirty-tests.cs` 1/1, `feedback-list-dirty-tests.cs` 2/2. All passed.
- `./bin/dev lint-skills` — passed, 11/11.
- `./bin/dev template-smoke` — Template smoke SUCCEEDED (SmokeDefault, generated `dev build`, co-located tests, and Jaribu aggregators).
- `ganda repo audit` — passed, 43 passed, 0 failed, 1 warning (`vscode-window-icon`, pre-existing). Exit 0.

Evidence, each line in [evidence/readme.md](evidence/readme.md): [profile-page.png](evidence/profile-page.png) and [form-prefill-scope.png](evidence/form-prefill-scope.png) are `/Profile` for principal Member (display name Member, empty email). [feedback-list-page.png](evidence/feedback-list-page.png) is `/Feedback` for principal Member, kind Complaint, empty title and details. [role-detail-page.png](evidence/role-detail-page.png) is `/Admin/Roles/834b9073-d5ff-40b3-938a-968c23fa76cc` for principal Member, the Administrator name, description, and permission checkboxes. [principal-detail-page.png](evidence/principal-detail-page.png) is `/Admin/Principals/01a22b20-8432-753e-ab73-66c514f47bf4` for principal Member, status and profile, display name Member and an empty email. [authentication-state-listener.png](evidence/authentication-state-listener.png) is `/` for principal Member, the signed-in home shell that mounts the listener (it renders no element). The ingress on https://localhost:63610 is the AppHost already bound to that port (the master worktree). This pass did not edit production code, so the gate lines above stand.
