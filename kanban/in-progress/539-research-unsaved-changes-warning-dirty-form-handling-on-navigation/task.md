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
- Boy-scout: `package-pin-currency` failed because `TimeWarp.Contracts` 2.0.0-beta.34 was behind 2.0.0-beta.35 (packed library unchanged). Bumped that pin. The attest on that commit failed for `TimeWarp.Build.Tasks` 2.0.1-beta.1 behind 2.0.1-beta.2 (packed tasks unchanged). Bumped that pin. The next attest failed because `TimeWarp.State` 12.0.0-beta.20 had published; the seven State pins moved together. beta.20 adds Purpose comments in the JS modules and does not change behavior. `vscode-window-icon` stays a warning.
- Implement oracle: implemented by implementer-cursor (cursor, vendor xai, model grok-4.7-high), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-11-28T21:23:43Z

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

Boy-scout pins in `Directory.Packages.props`: `TimeWarp.Contracts` 2.0.0-beta.34 → 2.0.0-beta.35, `TimeWarp.Build.Tasks` 2.0.1-beta.1 → 2.0.1-beta.2, and the seven `TimeWarp.State*` pins 12.0.0-beta.19 → 12.0.0-beta.20. Contracts and Build.Tasks did not change packed bits. State beta.20 adds Purpose comments in its JS modules.

### How to validate

- **Smoke:** read `report/analysis.md`.
  **Expect:** executive summary, scope, methodology, findings F1–F6 (editor table, navigation hook, `EditContext` versus the snapshot, confirm versus `beforeunload`, auto-save and drafts), recommendations, and three unfiled follow-ups. No new guard, registry, or draft code under `source/` or `tests/`.
- **Smoke:** `grep -E 'PackageVersion Include="TimeWarp.(Contracts|Build.Tasks|State)"' Directory.Packages.props`.
  **Expect:** Contracts `2.0.0-beta.35`, Build.Tasks `2.0.1-beta.2`, and `TimeWarp.State` `12.0.0-beta.20`.

### Gates

- `./bin/dev build`: passed after the Contracts pin, again after the Build.Tasks pin, and again after the State pins (0 warnings, 0 errors).
- Test files: none added or edited. The pins are version attributes; no test type covers them.
- `ganda repo audit`: passed after the Contracts pin and again after the Build.Tasks pin (`43 passed, 0 failed, 1 warning`, warning `vscode-window-icon`). Each of those commits' attest then failed `package-pin-currency` on the next pin that had just published (Build.Tasks, then the seven State packages). Re-ran `ganda repo audit` after the State pins: passed (`43 passed, 0 failed, 1 warning`, same `vscode-window-icon` warning).
