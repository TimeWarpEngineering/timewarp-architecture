# Persist non-secret form drafts in FormDraftState with SessionStorage

## Goal (implementer restatement)

Contract states stay server snapshots. `FormDraftState` holds the non-secret working copy, the server baseline that copy was taken from, and the principal id. Session persistence reloads that text in this tab and does not carry it into a new tab. The pipeline the attribute needs is in place: `PersistentStatePostProcessor` after the existing behaviors, `StateJsonContext` on the state JSON options, the persistence attribute aliased so it does not collide with Blazor's, and both a `[JsonConstructor]` and a DI constructor.

Sign-out and a principal change clear that state by dispatching its own action. `Initialize()` on the live object does not reach the post-processor, so the old JSON would load into the next circuit. Sign-out awaits the clear before the browser POST. Editors pause writes instead of saving on each keystroke, and the leave question flushes that pause first. A draft is copied back only when the principal and the server baseline still match, and the form stays dirty. A moved baseline drops the draft. API-key forms are not stored. Contract states still hold no unsaved edits; this dedicated state may.

Fix pass from review round 1. A restore on the role, principal, and feedback editors has to re-render: `OnAfterRenderAsync` does not render again by itself, so the screen was keeping the server values while Save would send the restored ones. An empty principal is not a draft owner, so a form that still renders after sign-out's clear does not write session storage. `FormPrefillScope` keeps one session draft per submit type, and a record id (the role edit form passes the role id) keeps a separate draft per record. The sign-out test reads storage at the moment of the browser POST.

Acceptance: those behaviors are in the code and in Jaribu, including a page restore that checks the rendered control and the dirty bit. `./bin/dev build`, the touched test files, and `ganda repo audit` pass. The smoke is a reload on this branch that shows a restored profile name and a restored role permission.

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

## Review

- Round 1: fixed on this pass — M1 through M5. See review/round-1/merged.md.

## Notes

- Authoritative RFC: `kanban/done/541-rfc-unsaved-changes-guard-and-form-drafts-with-time-warp-state/rfc/rfc.md` (approved by Steven 2026-11-29).
- Note: if task **543** has already merged before 544 runs, include 543's non-secret editors (`RoleDetailPage`, `PrincipalDetailPage`, `FeedbackListPage`) cleanly; if 544 runs first, wire `FormPrefillScope` forms cleanly so 543/follow-up can plug in.

## Session

- Filed from approved RFC task 541 (2026-11-29).
- Task 543 is already on this branch. Role detail, principal detail, and feedback filing save non-secret drafts through the same session. The attribute is `TimeWarp.Features.Persistence.PersistentStateAttribute` (Plus aliases that type). Sign-out awaits `ClearDrafts` before the browser POST; `AllowActionSend` is on that handler because a post-pipeline notification would run after the POST drops the circuit. The only `tw-blazor` skill in this worktree is `skills/tw-blazor/SKILL.md`.
- Implement oracle: implemented by implementer-cursor (cursor, vendor xai, model grok-4.7-high), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-11-30T06:16:33Z
- Evidence send-back: captured the role detail, principal detail, and home shell on the master AppHost already bound to https://localhost:63610. A new passkey (display name Member) was granted Administrator only for those shots; that role row was deleted afterward. The account remains, with no stored role. This pass did not edit production code.
- Implement oracle: implemented by implementer-cursor (cursor, vendor xai, model grok-4.7-high), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-11-30T06:28:37Z
- Review oracle round 1: general reviewer (Claude Opus 5.5), effort 3 by diff, review session id not exposed. Findings: 1 bug (M1), 3 suggestions (M2–M4), 1 nit (M5), all open. A fix pass is needed; no disposition yet. See review/round-1/merged.md.
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session e2117620-b34f-43ba-bfb1-beb6c4ae288d, max-turns 200, artifacts general.md, merged.md — 2026-11-30T06:32:57Z
- Fix pass: a reload was dropping the draft. The interactive circuit's `PrincipalIdOf` ignored `timewarp:principal_id`, so the stored id was `name:` and the next read treated it as a principal change. A second render while restore was still reading session storage then noted the server copy and `DropDraft` cleared storage. `PrincipalIdOf` now reads that claim. `FormPrefillScope`, the role page, the principal page, and the feedback page skip that note until restore returns. Browser smoke on this branch (https://localhost:23940) restored the profile name, `developer.access`, the Developer role, and the feedback title after reload.
- Evidence send-back: the gate still wanted `authentication-state-listener.png`, `form-prefill-scope.png`, and `role-edit-form.png`. Captured those on this branch (isolated AppHost, http://localhost:63642) for a new passkey, display name Member, principal `01a22b95-ea39-7662-8ac0-a64201c708ab`. Administrator was granted only for the role-edit shot and that row was deleted afterward. This pass did not edit production code.

## Results

### How to validate

Smoke: Sign in on this branch, change the profile display name, reload the tab, and do the same for an Administrator permission (`developer.access`), a principal role, and a feedback title.
Expect: Each field shows the unsaved value after reload. The server profile is unchanged. A new tab does not restore the draft. Sign-out clears it. API-key fields are not in the stored JSON.

- `./bin/dev build` — passed, 0 warnings, 0 errors (62s).
- `./bin/dev test tests/container-apps/web/web-spa-integration-tests/features/application/form-draft-state-tests.cs` — passed, 12/12. Not a standalone Jaribu runfile (no `#if !JARIBU_MULTI`); CI runs it.
- `./bin/dev test tests/container-apps/web/web-spa-integration-tests/features/application/form-prefill-scope-dirty-tests.cs` — passed, 4/4. Not a standalone runfile; CI runs it.
- `./bin/dev test tests/container-apps/web/web-spa-integration-tests/features/admin/roles/role-detail-dirty-tests.cs` — passed, 2/2. Not a standalone runfile; CI runs it.
- `./bin/dev test tests/container-apps/web/web-spa-integration-tests/features/admin/principals/principal-detail-dirty-tests.cs` — passed, 2/2. Not a standalone runfile; CI runs it.
- `./bin/dev test tests/container-apps/web/web-spa-integration-tests/features/feedback/feedback-list-dirty-tests.cs` — passed, 3/3. Not a standalone runfile; CI runs it.
- `./bin/dev test tests/container-apps/web/web-spa-integration-tests/features/application/ask-reference-tests.cs` — passed, 9/9. Not a standalone runfile; CI runs it. Covers `PrincipalIdOf`.
- `ganda repo audit` — passed, 43 passed, 0 failed, 1 warning (`vscode-window-icon`, pre-existing). Exit 0.

Evidence, each line in [evidence/readme.md](evidence/readme.md). Reload shots on this branch at https://localhost:23940: [profile.png](evidence/profile.png) is `/Profile` with the display name restored to Draft Ada. [role-detail-page.png](evidence/role-detail-page.png) is `/Admin/Roles/834b9073-d5ff-40b3-938a-968c23fa76cc` with `developer.access` still checked. [principal-detail-page.png](evidence/principal-detail-page.png) is `/Admin/Principals/01a22b57-4683-7458-a788-8cde3e40a4cc` with the Developer role still checked. [feedback-list-page.png](evidence/feedback-list-page.png) is `/Feedback` with the title restored to Draft filing. Component shots on this branch at http://localhost:63642 for principal `01a22b95-ea39-7662-8ac0-a64201c708ab`: [authentication-state-listener.png](evidence/authentication-state-listener.png) is `/`, the signed-in home shell. [form-prefill-scope.png](evidence/form-prefill-scope.png) is `/Profile`, display name Member. [role-edit-form.png](evidence/role-edit-form.png) is `/Admin/Roles/834b9073-d5ff-40b3-938a-968c23fa76cc`, role name Administrator and its description. This evidence pass did not edit production code, so the gate lines above stand.

### Review

- Round 1 findings M1–M5 are fixed on this pass. Paths: [review/review-framework.md](review/review-framework.md), [review/round-1/general.md](review/round-1/general.md), [review/round-1/merged.md](review/round-1/merged.md).
