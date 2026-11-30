# Round 1 — merged findings
**Date:** 2026-11-29
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 2 | 0 | 0 |
| suggestion | 1 | 0 | 0 |
| nit | 1 | 0 | 0 |

## Issues

### M1 — Severity: bug — Status: open
- File: source/container-apps/web/projects/web-spa/features/application/components/UnsavedChangesLeaveDialog.razor:102
- Description: Leave is not the primary button. The raw `<fluent-button>` elements use the v2 appearance names `accent` and `neutral`. FluentUI Blazor v5 (web components v3) knows `primary`, `outline`, `subtle`, and `transparent`, and `CounterPage.razor:40` uses `appearance="primary"`. In `evidence/unsaved-changes-leave-dialog.png`, Leave and Stay are identical default buttons. The Design region repeats the wrong names.
- Suggestion: Use `appearance="primary"` for Leave (or `FluentButton` with `ButtonAppearance.Primary`) and the default or `outline` for Stay. Fix the Design region and re-shoot the dialog.
- Source: general
- Disposition notes:

### M2 — Severity: bug — Status: open
- File: source/container-apps/web/projects/web-spa/features/application/components/UnsavedChangesLeaveDialog.razor:105
- Description: `@onkeydown:preventDefault="true"` on both buttons cancels every keydown. Tab cannot move focus between Leave and Stay. Escape is likely blocked too: browsers drop a dialog close request when the Escape keydown is cancelled, and focus starts on Leave. That breaks "Escape stays". Space on the auto-focused Leave leaves at once. No recorded validation covers Enter, Escape, or Tab. (Code-reading finding. No command was run, because a browser check needs a live AppHost.)
- Suggestion: Remove the blanket `preventDefault`. Focus Stay first, or cancel only `Enter` with a scoped key handler. Let Escape reach the dialog. Record an Enter / Escape / Tab browser check in `### How to validate`.
- Source: general
- Disposition notes:

### M3 — Severity: suggestion — Status: open
- File: source/container-apps/web/projects/web-spa/features/profiles/profile-state/profile-state.sign-out.cs:84
- Description: With a dirty form, sign-out resets the profile and auth chrome, and then the new `ConfirmExternalNavigation` lock raises the browser's beforeunload prompt. If the person cancels, the form POST never happens. They stay authenticated but see signed-out chrome (`evidence/profile-sign-out.png`: blank avatar, no Admin, "Account", still on `/Profile`) until a reload.
- Suggestion: Clear the dirty bits during sign-out, the same way it already clears agent drafts, and let the lock re-render before the JS step. Or ask the in-app leave question before resetting state. If this is accepted, write down the trade-off.
- Source: general
- Disposition notes:

### M4 — Severity: nit — Status: open
- File: source/container-apps/web/projects/web-spa/features/application/unsaved-changes-state/unsaved-changes-state.navigation-listener.cs:51
- Description: `FailNextPrompt` / `NextFault` is test-only state in the shipped listener, reached by reflection. It proves the catch block, not a real fault in the prompt path.
- Suggestion: Fault a real collaborator in the test host (a throwing handler or behavior for `OpenLeavePrompt`) and remove the seam. If it stays, say in the Design region why.
- Source: general
- Disposition notes:

## Duplicates / conflicts

- None. Single reviewer.

## Plan alignment

- `## Goal (implementer restatement)` matches the task description and requirements. No misread.
- Every requirement has code and a recorded result, except the dialog's keyboard rules (Enter does not confirm, Escape stays). Those have neither a test nor a browser record (M2).

## Evidence

Viewed as product pages:

- `evidence/routes.png`: the signed-in Home shell. The title "TimeWarp.Architecture" matches the content, and the nav, breadcrumb, and cards are placed correctly. Routes.razor's new lock and dialog mount nothing visible while the form is clean, which is correct.
- `evidence/role-form.png`: New Role, breadcrumb Home / Roles / New Role, "Create a custom role.", Name and Description, Save on the right. Title and content match. It shows the clean form only. The B2 save-then-navigate path is not in the shot (Jaribu covers it).
- `evidence/form-prefill-scope.png`: the Profile form the scope wraps, clean ("Member"). The page repeats "Profile" three times (page title, card heading, section heading). That predates this task and is not a finding here.
- `evidence/unsaved-changes-leave-dialog.png`: one modal, title "Unsaved changes", the message "You have unsaved changes. Leave without saving?", and Leave / Stay, over a dirty `/Profile` ("Ada Lovelace"). The copy and the single dialog match the spec. Leave and Stay look the same, so there is no primary action (M1).
- `evidence/unsaved-changes-navigation-lock.png`: dirty Profile ("Ada Lovelace") with no dialog, still on `/Profile`. Consistent with Stay keeping the page and the typed value.

Also opened for M3: `evidence/profile-sign-out.png`, which shows signed-out chrome over a dirty `/Profile` during sign-out.
