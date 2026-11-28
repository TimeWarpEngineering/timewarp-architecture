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
- Boy-scout: `package-pin-currency` failed because `TimeWarp.Contracts` 2.0.0-beta.34 was behind 2.0.0-beta.35. The contracts compare `v2.0.0-beta.34...v2.0.0-beta.35` does not change the packed library. Bumped the pin in `Directory.Packages.props`. `vscode-window-icon` stays a warning.

## Notes

- Preferred in-app confirm copy: "You have unsaved changes. Leave without saving?"
- `beforeunload` is a fallback for tab close, reload, and external navigation (browser-controlled generic text)
- Prefer auto-save or drafts so the prompt is rarely needed
- Filed 2026-11-29 as not launched. The task-work walk started the research the same day.

## Results

Findings: `report/analysis.md`.

One circuit-scoped listener should call `RegisterLocationChangingHandler` and ask through `IConfirmationService` ("You have unsaved changes. Leave without saving?"). One `NavigationLock` on `Routes` sets `ConfirmExternalNavigation` from the same dirty flag, which is the browser `beforeunload` prompt. Dirty is the working-copy JSON versus the last loaded or saved snapshot (`FormPrefillScope` already computes that). `EditContext.IsModified()` stays true after an undo and misses the permission and role editors. Do not auto-save these forms to the server. Local drafts of non-secret copies are a later task; the leave prompt stays.

Follow-ups are specified in the report and are not filed:

1. Shell guard and `FormPrefillScope` reporting.
2. Role, principal, feedback, and API-key editors report dirty.
3. Local drafts for non-secret copies.

Boy-scout pin: `TimeWarp.Contracts` 2.0.0-beta.34 → 2.0.0-beta.35 in `Directory.Packages.props`.

### How to validate

- **Smoke:** read `report/analysis.md`.
  **Expect:** executive summary, scope, methodology, findings F1–F6 (editor table, navigation hook, `EditContext` versus the snapshot, confirm versus `beforeunload`, auto-save and drafts), recommendations, and three unfiled follow-ups. No new guard, registry, or draft code under `source/` or `tests/`.
- **Smoke:** `grep TimeWarp.Contracts Directory.Packages.props`.
  **Expect:** version `2.0.0-beta.35`.

### Gates

- `./bin/dev build`: passed after the pin bump (0 warnings, 0 errors). The build before the bump also passed, on beta.34.
- Test files: none added or edited. The pin is a version attribute; no test type covers it.
- `ganda repo audit`: passed after the pin bump (`43 passed, 0 failed, 1 warning`). The warning is `vscode-window-icon`. The first audit failed on `package-pin-currency` (`TimeWarp.Contracts` 2.0.0-beta.34 behind 2.0.0-beta.35); that is the bump above.
