# Round 3 — merged findings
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
- Disposition notes: fixed in fa0210f7d and re-verified in round 2. No product change since then. The evidence still shows Leave filled primary and Stay outline.

### M2 — Severity: bug — Status: fixed
- File: source/container-apps/web/projects/web-spa/features/application/components/UnsavedChangesLeaveDialog.razor:25
- Description: A blanket keydown `preventDefault` blocked Tab and Escape.
- Source: general (round 1)
- Disposition notes: fixed in fa0210f7d and re-verified in round 2. No product change since then.

### M3 — Severity: suggestion — Status: fixed
- File: source/container-apps/web/projects/web-spa/features/profiles/profile-state/profile-state.sign-out.cs:87
- Description: Signed-out chrome was left on an authenticated page after a cancelled `beforeunload`.
- Source: general (round 1)
- Disposition notes: fixed in fa0210f7d with the trade-off written down (sign-out discards unsaved edits without asking). Re-verified in round 2. No product change since then.

### M4 — Severity: nit — Status: fixed
- File: source/container-apps/web/projects/web-spa/features/application/unsaved-changes-state/unsaved-changes-state.navigation-listener.cs:70
- Description: Test-only fault seam in the shipped listener.
- Source: general (round 1)
- Disposition notes: fixed in fa0210f7d and re-verified in round 2. No product change since then.

### M5 — Severity: nit — Status: fixed
- File: kanban/in-progress/542-add-unsaved-changes-state-and-shell-leave-guard-for-dirty-forms/task.md:105
- Description: The fix pass rewrote `### How to validate` and dropped the passing runs for `form-prefill-scope-dirty-tests.cs` (3), `role-form-save-navigation-tests.cs` (2), `role-form-prefill-tests.cs` (2), and `state-json-context-tests.cs` (1). After that, the live record no longer covered the acceptance items "the scope's dirty lifecycle, and the role save". The fix commit touched neither those tests nor the product code they cover, so the risk is low.
- Suggestion: Put those runs back with the commit they ran on.
- Source: general (round 3)
- Disposition notes: fixed in the kitchen by this review: `### How to validate` lists the four runs again, recorded on c0a96882a before the fix and labelled as not new runs. No product change and no gate re-run. CI runs the full suite before the host merges.

## Duplicates / conflicts

- None. Single reviewer.

## Plan alignment

- `## Goal (implementer restatement)` matches the task description and requirements. No misread.
- Recorded gates after the fix: `./bin/dev build` (0 warnings, 0 errors), `unsaved-changes-state-tests.cs` (6), `profile-sign-out-dirty-tests.cs` (2), and `ganda repo audit` (44 passed). Pre-fix runs for the scope and role suites are now labelled in the record (M5). This review re-ran no gate and needed no targeted command.
- The kitchen-only delta since round 2 (e82186a8d, 216338ffd) is accurate: the extra implement pass changed no product file.

## Evidence

Each screenshot was opened and judged as a product page:

- `evidence/routes.png`: signed-in Home, titled "TimeWarp.Architecture", breadcrumb "Home". The Welcome, "Built with", and "Signed in" cards match the title. The nav, header, and footer are placed correctly. The shell lock and dialog mounted on `Routes.razor` paint nothing while clean, which is correct.
- `evidence/role-form.png`: "New Role", breadcrumb Home / Roles / New Role, the subtitle "Create a custom role.", and a Role card ("Name and description for the new role.") with Name and Description, and Save at the bottom right. Title, copy, and placement match. It shows the clean form. Jaribu covers the save-then-navigate path.
- `evidence/form-prefill-scope.png`: the clean Profile form the scope wraps (Display name "Member"). Title and content match. "Profile" appears three times (page title, card heading, section heading). That was already there before this task and is not a finding here.
- `evidence/unsaved-changes-leave-dialog.png`: one modal over a dirty `/Profile` ("Ada Lovelace"). Title "Unsaved changes", the message "You have unsaved changes. Leave without saving?", Leave filled primary, and Stay outline, right-aligned. The copy matches the spec, there is one dialog, and the primary action is clear. This shot came from a different session than the others: a different header avatar and no Admin nav group, so it is a non-admin account. That is a capture difference, not a product defect.
- `evidence/unsaved-changes-navigation-lock.png`: dirty Profile ("Ada Lovelace") still on `/Profile` with no dialog. It matches Stay keeping the page and the typed value. The header still says "Member" because the edit is unsaved, which is correct.
