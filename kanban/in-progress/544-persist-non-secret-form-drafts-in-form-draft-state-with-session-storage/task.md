# Persist non-secret form drafts in FormDraftState with SessionStorage

## Goal (implementer restatement)

Contract states stay the server snapshot. `FormDraftState` keeps the non-secret working copy, the baseline that copy came from, and the principal id. Session storage reloads that text in this tab only. The pipeline the attribute needs is wired: `PersistentStatePostProcessor` after the other behaviors, `StateJsonContext` on the state JSON options, the Plus persistence attribute so it does not collide with Blazor's, and both a `[JsonConstructor]` and a DI constructor.

Sign-out and a principal change clear those drafts by dispatching an action. `Initialize()` on the live object never reaches the post-processor, so sign-out waits for the clear before the browser POST. Editors pause writes, and the leave question flushes that pause first. A draft is copied back only when the principal and the baseline still match, and the form stays dirty. A moved baseline drops the draft. API-key forms are not stored. Contract states still hold no unsaved edits; this dedicated state may.

A restore re-renders, because `OnAfterRenderAsync` does not render again by itself. An empty principal does not own a draft. A record id keeps one draft apart from another record of the same form. The sign-out test reads storage at the browser POST.

An after-render pass that is still awaiting does not drop a later pass. That later pass runs when the await returns, so a dirty flip or a note that landed during the restore read, the dirty dispatch, or a drop of a clean snapshot still lands. The leave prompt reads that dirty bit. The session principal id is `IdentitySessionAuthenticationStateProvider.PrincipalIdClaimType`.

Acceptance: those behaviors are in the code and in Jaribu, including a page restore that checks the rendered control and the dirty bit, and an overlapping after-render that checks the final dirty bit and the stored draft. `./bin/dev build`, the touched test files, and `ganda repo audit` pass. The smoke is a reload on this branch that shows a restored profile name and a restored role permission.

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
- Round 2: M6 and M7 are implemented on this pass. M6 defers an overlapping after-render instead of dropping it. M7 uses `IdentitySessionAuthenticationStateProvider.PrincipalIdClaimType`. See review/round-2/merged.md.
- Round 3: Done
- Round 4: Done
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
- Implement oracle: implemented by implementer-cursor (cursor, vendor xai, model grok-4.7-high), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-11-30T08:36:09Z
- Review oracle round 2: general reviewer (Claude Opus 5.5), effort 3 by diff, review session id not exposed. Scope was the delta since round 1. M1–M5 were re-verified as fixed. New: M6 (bug) and M7 (nit), both open. A fix pass is needed and there is no disposition yet. See review/round-2/merged.md.
- Fix pass: an after-render that arrives while restore, the dirty dispatch, or a clean drop is still awaiting is run again when that await returns. `DraftRenderPass` is what `FormPrefillScope`, the role page, the principal page, and the feedback page call. `PrincipalIdOf` reads `IdentitySessionAuthenticationStateProvider.PrincipalIdClaimType`. The overlap test holds the session-storage write for the clean drop, edits during that hold, and checks the dirty bit and the stored draft.
- Review oracle round 3: general reviewer (Claude Opus 5.5), effort 2 by diff (513 lines), review session id not exposed. Scope was the delta since round 2 (`cbc9eb4a4..5b6c416e9`). M6 and M7 were re-verified as fixed. New: M8 (nit, wontfix), a Design sentence in `draft-render-pass.cs` that names an impossible case. Disposition: accepted-exceptions, 0 open. See review/round-3/merged.md and review/disposition.md.
- Implement oracle: no further product change. `FormDraftState`, the persistence pipeline, restore and overlap behavior, the Jaribu coverage, and the accepted review (0 open; M8 wontfix) are already on this branch. Recorded gates stand. — 2026-11-30T09:32:45Z
- Implement oracle: implemented by implementer-cursor (cursor, vendor xai, model grok-4.7-high), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-11-30T09:33:35Z
- Review oracle round 4: general reviewer (Claude Opus 5.5), effort 3 by diff (2711 lines), turn cap 200, review session id not exposed. There was no product change since round 3, so this round re-read the full product diff. No new findings. M1–M7 stay fixed and M8 stays wontfix. Disposition: accepted-exceptions, 0 open. No build, test, audit, or hook was run. See review/round-4/merged.md and review/disposition.md.
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session ad7f9e13-d335-49cc-9c42-172709fb2e0c, max-turns 200, artifacts general.md, merged.md, disposition.md — 2026-11-30T09:36:26Z

## Results

No product change: the session-storage draft state, overlapping after-render, tests, evidence, and accepted review (0 open; M8 wontfix) are already on this branch.

Added `FormDraftState` with `[PersistentState(PersistentStateMethod.SessionStorage)]`, wove `PersistentStatePostProcessor` into `mediator-behaviors.cs`, and pointed `TimeWarpStateOptions.JsonSerializerOptions.TypeInfoResolver` at `StateJsonContext`. Wired debounced non-secret draft persistence, pre-prompt flush, principal- and baseline-checked restore, and overlapping after-render handling (`DraftRenderPass`) across `FormPrefillScope`, `RoleDetailPage`, `PrincipalDetailPage`, and `FeedbackListPage`; sign-out awaits `ClearDrafts` before `SignOutJsModule.SignOutAsync`, secret API-key forms are excluded, and `skills/tw-blazor/SKILL.md` notes the non-contract draft state rule.

### How to validate

Smoke: Sign in on this branch, change the profile display name, reload the tab, and do the same for an Administrator permission (`developer.access`), a principal role, and a feedback title.
Expect: Each field shows the unsaved value after reload. The server profile is unchanged. A new tab does not restore the draft. Sign-out clears it. API-key fields are not in the stored JSON. An edit that lands while a clean snapshot is still being dropped stays dirty and is the draft that gets stored.

- `./bin/dev build` — passed, 0 warnings, 0 errors (87s).
- `./bin/dev test tests/container-apps/web/web-spa-integration-tests/features/application/form-draft-state-tests.cs` — passed, 12/12. Not a standalone Jaribu runfile (no `#if !JARIBU_MULTI`); CI runs it.
- `./bin/dev test tests/container-apps/web/web-spa-integration-tests/features/application/form-prefill-scope-dirty-tests.cs` — passed, 5/5. Not a standalone runfile; CI runs it. Includes the overlapping after-render.
- `./bin/dev test tests/container-apps/web/web-spa-integration-tests/features/admin/roles/role-detail-dirty-tests.cs` — passed, 2/2. Not a standalone runfile; CI runs it.
- `./bin/dev test tests/container-apps/web/web-spa-integration-tests/features/admin/principals/principal-detail-dirty-tests.cs` — passed, 2/2. Not a standalone runfile; CI runs it.
- `./bin/dev test tests/container-apps/web/web-spa-integration-tests/features/feedback/feedback-list-dirty-tests.cs` — passed, 3/3. Not a standalone runfile; CI runs it.
- `./bin/dev test tests/container-apps/web/web-spa-integration-tests/features/application/ask-reference-tests.cs` — passed, 9/9. Not a standalone runfile; CI runs it. Covers `PrincipalIdOf`.
- `ganda repo audit` — passed, 43 passed, 0 failed, 1 warning (`vscode-window-icon`, pre-existing). Exit 0.

Evidence, each line in [evidence/readme.md](evidence/readme.md). Recaptured on this branch at https://localhost:25795 for principal `01a22b57-4683-7458-a788-8cde3e40a4cc`: [form-prefill-scope.png](evidence/form-prefill-scope.png) is `/Profile`, display name Member. [role-edit-form.png](evidence/role-edit-form.png) is `/Admin/Roles/834b9073-d5ff-40b3-938a-968c23fa76cc`, role name Administrator and its description. [role-detail-page.png](evidence/role-detail-page.png) is that role with `developer.access` still checked after reload. [principal-detail-page.png](evidence/principal-detail-page.png) is `/Admin/Principals/01a22b57-4683-7458-a788-8cde3e40a4cc` with the Developer role still checked after reload. [feedback-list-page.png](evidence/feedback-list-page.png) is `/Feedback` with the title restored to Draft filing. [profile.png](evidence/profile.png) and [authentication-state-listener.png](evidence/authentication-state-listener.png) are the earlier shots on this branch; those files were not edited this pass.

### Review

- Round 1 findings M1–M5 are fixed on this pass. Paths: [review/review-framework.md](review/review-framework.md), [review/round-1/general.md](review/round-1/general.md), [review/round-1/merged.md](review/round-1/merged.md).
- Round 2 findings M6 and M7 are implemented on this pass. An overlapping after-render is run again instead of dropped, and the principal id claim is the provider constant. Paths: [review/round-2/general.md](review/round-2/general.md), [review/round-2/merged.md](review/round-2/merged.md).
- Round 3 re-verified M6 and M7 as fixed and raised M8 (nit), which is wontfix. Paths: [review/round-3/general.md](review/round-3/general.md), [review/round-3/merged.md](review/round-3/merged.md).
- Round 4 re-read the full product diff at effort 3 and raised no new finding. Paths: [review/round-4/general.md](review/round-4/general.md), [review/round-4/merged.md](review/round-4/merged.md).
- **Review disposition: accepted-exceptions.** 4 rounds, general reviewer only (Claude Opus 5.5, effort 3, 3, 2, then 3 by diff). Final counts: bug 2 fixed; suggestion 3 fixed; nit 2 fixed, 1 wontfix; 0 open. M8 is wontfix because the comment gives the wrong reason for a harmless `finally` render and behavior is correct. Reword it on the next edit to `draft-render-pass.cs`. See [review/disposition.md](review/disposition.md).
