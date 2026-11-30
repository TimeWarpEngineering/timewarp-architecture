# Round 4 — merged findings
**Date:** 2026-11-30
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 2 | 0 |
| suggestion | 0 | 1 | 0 |
| nit | 0 | 2 | 0 |

## Issues

### M1 — Severity: bug — Status: fixed
- File: source/container-apps/web/projects/web-spa/features/application/components/UnsavedChangesLeaveDialog.razor:117
- Description: Leave was not the primary button.
- Source: general (round 1)
- Disposition notes: fixed in fa0210f7d. The round 4 delta does not touch this file.

### M2 — Severity: bug — Status: fixed
- File: source/container-apps/web/projects/web-spa/features/application/components/UnsavedChangesLeaveDialog.razor:25
- Description: A blanket keydown `preventDefault` blocked Tab and Escape.
- Source: general (round 1)
- Disposition notes: fixed in fa0210f7d. The round 4 delta does not touch this file.

### M3 — Severity: suggestion — Status: fixed
- File: source/container-apps/web/projects/web-spa/features/profiles/profile-state/profile-state.sign-out.cs:87
- Description: Signed-out chrome was left on an authenticated page after a cancelled `beforeunload`.
- Source: general (round 1)
- Disposition notes: fixed in fa0210f7d. That fix added the `NavigationPromptGate` dependency the in-proc sign-out host was missing, which caused the PR #726 CI failure. c6ab396a1 registers the gate on that host. The handler is unchanged.

### M4 — Severity: nit — Status: fixed
- File: source/container-apps/web/projects/web-spa/features/application/unsaved-changes-state/unsaved-changes-state.navigation-listener.cs:70
- Description: Test-only fault seam in the shipped listener.
- Source: general (round 1)
- Disposition notes: fixed in fa0210f7d. The round 4 delta does not touch this file.

### M5 — Severity: nit — Status: fixed
- File: kanban/in-progress/542-add-unsaved-changes-state-and-shell-leave-guard-for-dirty-forms/task.md
- Description: The fix pass dropped the pre-fix scope and role test runs from `### How to validate`.
- Source: general (round 3)
- Disposition notes: fixed in round 3. The CI fix pass kept those runs in the record.

No new findings in round 4.

## Duplicates / conflicts

- None. Single reviewer.

## Plan alignment

- `## Goal (implementer restatement)` now adds the CI paragraph. It describes the cause correctly: the in-proc host was missing a registration, and the handler body is fine. It matches the task description and requirements. No misread.
- c6ab396a1 registers `NavigationPromptGate` on `SignOutSpa` (`tests/container-apps/web/web-spa-integration-tests/features/profiles/sign-out-state-tests.cs:181`), the same as `program.cs:256` and `static-render-host.cs:65`. No assertion, input, or expected value changed, so the check is not weakened. Only two test files send sign-out, and both now resolve the gate.
- d8d66ac60 is audit output in `Directory.Packages.props`. It matches master's pins. On this branch alone the platform pins (2.0.0-beta.34) are ahead of `<Version>` 2.0.0-beta.33. Master's 25700520f raised `<Version>` to 2.0.0-beta.34, so the merge makes them agree. Noted, not a finding.
- Recorded gates for the CI fix: `./bin/dev build` (0 warnings, 0 errors), `sign-out-state-tests.cs` (2 passed), `profile-sign-out-dirty-tests.cs` (2 passed), `ganda repo audit` (44 passed). This review re-ran no gate and used no targeted command. CI runs before the host merges.

## Evidence

The product UI did not change since round 3. Each screenshot was opened and judged as a product page:

- `evidence/routes.png`: signed-in Home, titled "TimeWarp.Architecture", breadcrumb "Home". The Welcome, "Built with", and "Signed in" cards match the title. The nav, header, and footer are where they belong. The shell lock and dialog on `Routes.razor` paint nothing while the forms are clean, which is correct.
- `evidence/role-form.png`: "New Role", breadcrumb Home / Roles / New Role, the subtitle "Create a custom role.", and a Role card with Name, Description, and Save at the bottom right. The title, copy, and placement match. It shows the clean form. Jaribu covers save-then-navigate.
- `evidence/form-prefill-scope.png`: the clean Profile form the scope wraps (Display name "Member"). The title and content match. "Profile" appearing three times (page title, card heading, section heading) was already there before this task and is not a finding.
- `evidence/unsaved-changes-leave-dialog.png`: one modal over a dirty `/Profile` ("Ada Lovelace"). It has the title "Unsaved changes", the message "You have unsaved changes. Leave without saving?", Leave filled primary, and Stay outline, right-aligned. The copy matches the spec and only one dialog shows. This shot came from a different, non-admin session (different avatar, no Admin nav group). That is a capture difference, not a defect.
- `evidence/unsaved-changes-navigation-lock.png`: dirty Profile ("Ada Lovelace") still on `/Profile` with no dialog, which is the result of Stay. The header still says "Member" because the edit is unsaved, which is correct.
