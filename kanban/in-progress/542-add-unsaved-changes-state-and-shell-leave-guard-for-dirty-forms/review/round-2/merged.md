# Round 2 — merged findings
**Date:** 2026-11-30
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 2 | 0 |
| suggestion | 0 | 1 | 0 |
| nit | 0 | 1 | 0 |

## Issues

### M1 — Severity: bug — Status: fixed
- File: source/container-apps/web/projects/web-spa/features/application/components/UnsavedChangesLeaveDialog.razor:117
- Description: Leave was not the primary button (v2 `accent` / `neutral` appearance names).
- Source: general (round 1)
- Disposition notes: fixed in fa0210f7d. Leave is `FluentButton` with `ButtonAppearance.Primary`, and Stay is `Outline`. Design region updated. Re-shot in `evidence/unsaved-changes-leave-dialog.png`.

### M2 — Severity: bug — Status: fixed
- File: source/container-apps/web/projects/web-spa/features/application/components/UnsavedChangesLeaveDialog.razor:25
- Description: A blanket keydown `preventDefault` blocked Tab and Escape, and focus started on Leave.
- Source: general (round 1)
- Disposition notes: fixed in fa0210f7d. The inline keydown handler cancels only Enter. Stay is autofocused and focused again after `ShowAsync`. The browser keyboard check (Enter, Tab and Shift+Tab, Escape, Space) is recorded in `### How to validate`.

### M3 — Severity: suggestion — Status: fixed
- File: source/container-apps/web/projects/web-spa/features/profiles/profile-state/profile-state.sign-out.cs:87
- Description: Cancelling `beforeunload` during sign-out left signed-out chrome on an authenticated page.
- Source: general (round 1)
- Disposition notes: fixed in fa0210f7d. Sign-out clears the dirty bits, re-renders the shell lock, and waits on `NavigationPromptGate` until the lock has turned off `beforeunload`. Only then does it reset the chrome and POST. Trade-off accepted and recorded: unsaved edits are discarded without asking, like agent drafts. Covered by `profile-sign-out-dirty-tests.cs` (2 tests) and `evidence/profile-sign-out.png`.

### M4 — Severity: nit — Status: fixed
- File: source/container-apps/web/projects/web-spa/features/application/unsaved-changes-state/unsaved-changes-state.navigation-listener.cs:70
- Description: Test-only `FailNextPrompt` / `NextFault` seam in the shipped listener.
- Source: general (round 1)
- Disposition notes: fixed in fa0210f7d. Seam removed. A rolled-back `OpenLeavePrompt` is treated as a failed open and prevents navigation. The test host registers a throwing `OpenLeavePrompt` handler subclass, and the handler is unsealed with a Design note saying why.

No new findings in round 2.

## Duplicates / conflicts

- None. Single reviewer.

## Plan alignment

- `## Goal (implementer restatement)` matches the task. Its "Review fix" paragraph adds that sign-out discards unsaved edits without asking. The requirement was "no two stacked prompts on sign-out", and zero prompts meets it. This is the trade-off round 1 M3 offered, and it is written down, so it is not a misread.
- Recorded gates: `./bin/dev build` (0 warnings, 0 errors), the two affected test files (6 and 2 tests passed), and `ganda repo audit` (44 passed), all after the fix. No gate was re-run by this review, and no targeted command was needed.

## Evidence

Each screenshot was viewed as a product page:

- `evidence/routes.png`: signed-in Home, titled "TimeWarp.Architecture". The welcome, "Built with", and "Signed in" cards match the title, and the nav, breadcrumb, and footer are placed correctly. The clean-state shell lock and dialog paint nothing, which is correct.
- `evidence/role-form.png`: "New Role", breadcrumb Home / Roles / New Role, "Create a custom role.", a Role card with Name and Description, and Save at the bottom right. Title and content match. The shot is the clean form; Jaribu covers the B2 save-then-navigate path.
- `evidence/form-prefill-scope.png`: the Profile form the scope wraps, clean (Display name "Member"). Title and content match. "Profile" appears three times (page title, card heading, section heading). That was already there before this task and is not a finding.
- `evidence/unsaved-changes-leave-dialog.png`: one modal over a dirty `/Profile` ("Ada Lovelace"). Title "Unsaved changes", the message "You have unsaved changes. Leave without saving?", Leave filled primary, and Stay outline. The copy matches the spec, there is one dialog, and the primary action is clear. Programmatic focus on Stay shows no visible ring in a static capture; the recorded keyboard check covers it.
- `evidence/unsaved-changes-navigation-lock.png`: dirty Profile ("Ada Lovelace") still on `/Profile` with no dialog. This matches Stay keeping the page and the typed value.

Also opened: `evidence/profile-sign-out.png`, the clean "Sign in" page at `/Login` after sign-out from a dirty profile. There is no beforeunload and no leave dialog, and no signed-out chrome is left over an authenticated page.
