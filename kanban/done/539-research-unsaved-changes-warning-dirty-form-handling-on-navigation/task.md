# Research: unsaved-changes warning / dirty form handling on navigation

## Description

Research only. Stop forms from silently losing data when the user edits and then navigates away.

Track dirty state per form (edited vs. pristine, and reset after a save). When the form is dirty, show a clear confirmation on in-app navigation: "You have unsaved changes. Leave without saving?" Use the browser's `beforeunload` as a fallback for tab close, reload, and external navigation. Prefer auto-save or drafts where possible, so the prompt is rarely needed. Avoid silent data loss.

Filed 2026-11-29 at Steven's request (via Amina). Not launched.

## Requirements

1. **Hook Blazor in-app navigation.** Document how to hook `NavigationManager.RegisterLocationChangingHandler` and `NavigationLock` with `ConfirmExternalNavigation`.
2. **Dirty state and form components.** Document how dirty state integrates with `EditContext` and our form components.
3. **Confirm UX vs `beforeunload`.** Compare the FluentUI confirm-dialog pattern with native `beforeunload` limits (browser-controlled generic text).
4. **Auto-save or drafts.** Cover where auto-save or drafts fit (local storage versus server drafts), so the prompt is rarely needed.
5. **Reusable design plus follow-ups.** Propose a reusable component or service, plus follow-up implementation tasks (proposed, not filed).
6. **Report, do not implement.** The deliverable is a findings report in the task folder plus the proposed follow-up tasks. Do not implement the warning, dirty tracking, auto-save, or drafts in this task.

## Out of scope

- Implementation of the unsaved-changes warning, dirty tracking, auto-save, or drafts
- Filing the follow-up implementation tasks (propose them only)

## Goal (implementer restatement)

A person can edit a form and leave the page, and the edits disappear with no question. Find where those edits live, how in-app and external navigation actually move, and how a single reusable guard should ask before the move. Write that down. Do not build the guard.

Acceptance:

- `report/analysis.md` (`tw-analysis-report`) says how to hook `RegisterLocationChangingHandler` and one `NavigationLock` with `ConfirmExternalNavigation`.
- It says how dirty relates to `EditContext` and to the forms we already have, including `FormPrefillScope`'s snapshot.
- It compares the FluentUI confirm we already use with the browser `beforeunload` prompt, including the copy we can and cannot choose.
- It says where a local draft fits, where a server draft fits, and why these forms should not auto-save to the server.
- It proposes the guard and the follow-up tasks. Those tasks are specified, not filed.
- Follow-up 1 says a save that then navigates reports clean before the move. The only such editor today is new-role create: its command is never replaced, so the empty-command baseline stays, and the leave question would fire for a create that already succeeded.
- The scope cites TimeWarp.State.Plus 12.0.0-beta.20, the pin this branch uses. The `ChangeRoute` text that was read is unchanged from 12.0.0-beta.19.
- No warning, dirty tracking, auto-save, or draft code in this task.

## Checklist

- [x] Document how to hook Blazor in-app navigation (`NavigationManager.RegisterLocationChangingHandler` / `NavigationLock` with `ConfirmExternalNavigation`)
- [x] Document how dirty state integrates with `EditContext` and our form components
- [x] Compare the FluentUI confirm-dialog pattern vs native `beforeunload` limits
- [x] Recommend where auto-save or drafts fit (local storage vs server drafts)
- [x] Propose a reusable component or service plus follow-up implementation tasks (proposed, not filed)
- [x] Write the findings report in the task folder — no implementation

## Session

- Created: 2624530 (2026-11-29)
- 2026-11-29 implementer: read the SPA navigation path, the edit forms, `IConfirmationService`, and the .NET 11 `NavigationLock` / `beforeunload` surface. Wrote `report/analysis.md`.
- Boy-scout: `package-pin-currency` failed because `TimeWarp.Contracts` 2.0.0-beta.34 was behind 2.0.0-beta.35 (packed library unchanged). Bumped that pin. The attest on that commit failed for `TimeWarp.Build.Tasks` 2.0.1-beta.1 behind 2.0.1-beta.2 (packed tasks unchanged). Bumped that pin. The next attest failed because `TimeWarp.State` 12.0.0-beta.20 had published; the seven State pins moved together. beta.20 adds Purpose comments in the JS modules and does not change behavior. `vscode-window-icon` stays a warning.
- Implement oracle: implemented by implementer-cursor (cursor, vendor xai, model grok-4.7-high), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-11-28T21:23:43Z
- Review oracle round 1 (claude, claude-opus-5-5, effort 2, roster general, turn cap 120): 1 bug (M1) + 1 nit (M2) open; fix pass needed. Artifacts: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md` — 2026-11-29
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 148fdb45-7cc1-42b9-b84a-5ab15c867020, max-turns 120, artifacts general.md, merged.md — 2026-11-28T21:26:02Z
- 2026-11-29 implement-fix-2: M1 — Follow-up 1 requirement 7 says a save that then navigates reports clean before the listener runs, and names a Jaribu case. F1's New role row says the empty-command baseline is never reset. Only `RoleForm` sequences `ChangeRoute` after a save. F4 no longer says every successful save assigns a new command. M2 — scope cites State.Plus 12.0.0-beta.20. `route-state.change-route.cs` at the read commit `1200f765` is unchanged from 12.0.0-beta.19 (`git diff v12.0.0-beta.19 v12.0.0-beta.20` on that file is empty; beta.20's other delta is Purpose comments in the JS modules).
- Review oracle round 2 (claude, claude-opus-5-5, effort 1, roster general, turn cap 80): M1 and M2 re-checked as fixed. No new findings. Disposition `clean`. Artifacts: `review/round-2/general.md`, `review/round-2/merged.md`, `review/disposition.md` — 2026-11-29

## Review

- Round 1: open M1 (bug) and M2 (nit). Fix pass wrote the corrections into `report/analysis.md`.
- Round 2: Done
## Notes

- Preferred in-app confirm copy: "You have unsaved changes. Leave without saving?"
- `beforeunload` is a fallback for tab close, reload, and external navigation (browser-controlled generic text)
- Prefer auto-save or drafts so the prompt is rarely needed
- Filed 2026-11-29 as not launched. The task-work walk started the research the same day.

## Results

> [!WARNING]
> **Recommendations superseded by task 541 (`RFC: unsaved-changes guard and form drafts with TimeWarp.State`).**
> Do not file or implement the three follow-ups below as written. The form inventory (F1) and `.NET 11` `NavigationLock` / `beforeunload` notes remain useful reference, but this report bypassed `TimeWarp.State` (proposing a non-State `IUnsavedChanges` service + raw `Changed` event instead of store state), missed the `RouteState.GoBack` stack-pop-before-confirm bug and `TimeWarp.State.Plus` routing ownership, and ignored `TimeWarp.State` for drafts plus the already-registered `TimeWarp.State.Plus` persistence (`AddTimeWarpStatePersistence()`). See task **541** for the `TimeWarp.State`-aligned RFC.

Findings: `report/analysis.md`.

One circuit-scoped listener should call `RegisterLocationChangingHandler` and ask through `IConfirmationService` ("You have unsaved changes. Leave without saving?"). One `NavigationLock` on `Routes` sets `ConfirmExternalNavigation` from the same dirty flag, which is the browser `beforeunload` prompt. Dirty is the working-copy JSON versus the last loaded or saved snapshot (`FormPrefillScope` already computes that). `EditContext.IsModified()` stays true after an undo and misses the permission and role editors. Do not auto-save these forms to the server. Local drafts of non-secret copies are a later task; the leave prompt stays.

`RoleForm` is the exception to "reset after a save." `CreateRole.Command` is get-only, so a successful create still looks dirty, and `HandleValidSubmit` then dispatches `ChangeRoute`. Follow-up 1 requirement 7 makes that path report clean before the listener runs, and adds a Jaribu case for save-then-navigate. No other editor navigates from its save handler. Scope cites TimeWarp.State.Plus 12.0.0-beta.20; `ChangeRoute` was read at `1200f765` and is unchanged from beta.19.

Follow-ups are specified in the report and are not filed:

1. Shell guard and `FormPrefillScope` reporting.
2. Role, principal, feedback, and API-key editors report dirty.
3. Local drafts for non-secret copies.

Boy-scout pins in `Directory.Packages.props`: `TimeWarp.Contracts` 2.0.0-beta.34 → 2.0.0-beta.35, `TimeWarp.Build.Tasks` 2.0.1-beta.1 → 2.0.1-beta.2, and the seven `TimeWarp.State*` pins 12.0.0-beta.19 → 12.0.0-beta.20. Contracts and Build.Tasks did not change packed bits. State beta.20 adds Purpose comments in its JS modules.

### Review

- Round 1 (effort 2, general): bug 1, nit 1. Fix pass addressed both in `report/analysis.md`. M1: Follow-up 1 requirement 7 (clean before save-then-navigate, Jaribu case) and the F1 New role row (baseline never reset). M2: scope cites 12.0.0-beta.20 and records that `ChangeRoute` at `1200f765` is unchanged from beta.19.
- Round 2 (effort 1, general): both re-checked as fixed against the fix delta `be91a56e0`. No new findings.
- Final counts: bug 0 open / 1 fixed / 0 wontfix; suggestion 0 / 0 / 0; nit 0 open / 1 fixed / 0 wontfix.
- Disposition: **clean** (2 rounds, 0 open, no wontfix, no escalations).
- Paths: `review/review-framework.md`, `review/round-2/merged.md`, `review/disposition.md`.

### How to validate

- **Smoke:** read `report/analysis.md`.
  **Expect:** executive summary, scope, methodology, findings F1–F6 (editor table, navigation hook, `EditContext` versus the snapshot, confirm versus `beforeunload`, auto-save and drafts), recommendations, and three unfiled follow-ups. The New role row says the empty-command baseline is never reset. Follow-up 1 requirement 7 requires a clean report before a save that navigates, and a Jaribu case where that navigation allows without a confirm. Scope names TimeWarp.State.Plus 12.0.0-beta.20 and commit `1200f765`. No new guard, registry, or draft code under `source/` or `tests/`.
- **Smoke:** `grep -E 'PackageVersion Include="TimeWarp.(Contracts|Build.Tasks|State)"' Directory.Packages.props`.
  **Expect:** Contracts `2.0.0-beta.35`, Build.Tasks `2.0.1-beta.2`, and `TimeWarp.State` `12.0.0-beta.20`.

### Gates

- `./bin/dev build`: passed after the Contracts pin, again after the Build.Tasks pin, and again after the State pins (0 warnings, 0 errors).
- Test files: none added or edited. The pins are version attributes; no test type covers them.
- `ganda repo audit`: passed after the Contracts pin and again after the Build.Tasks pin (`43 passed, 0 failed, 1 warning`, warning `vscode-window-icon`). Each of those commits' attest then failed `package-pin-currency` on the next pin that had just published (Build.Tasks, then the seven State packages). Re-ran `ganda repo audit` after the State pins: passed (`43 passed, 0 failed, 1 warning`, same `vscode-window-icon` warning).

Fix pass (report and kitchen only; no file under `source/` or `tests/`):

- `./bin/dev build`: passed (0 warnings, 0 errors; "Build completed successfully", 110.0s).
- Test files: none added or edited. No production type changed, so no covering test file was run.
- `ganda repo audit`: passed. Reused the recorded pass for tree `42f780521fde` and re-ran the checks that read `kanban/` (`5 passed, 0 failed, 1 skipped`, skip `glossary-stale`). Exit 0.
