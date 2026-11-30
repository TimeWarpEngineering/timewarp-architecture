# Round 3 — merged findings
**Date:** 2026-11-30
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 2 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 2 | 0 |

## Issues

### M1 — Severity: bug — Status: fixed
- File: source/container-apps/web/projects/web-spa/features/base/base-component.cs:36
- Description: An `IAsyncDisposable` page skipped `TimeWarpStateComponent.Dispose`.
- Source: general (round 1)
- Disposition notes: Fixed in bb72ec804. Checked again on the full diff. The `Dispose` overrides in other `BaseComponent` subclasses are virtual overrides, so the new hook still reaches them.

### M2 — Severity: bug — Status: fixed
- File: source/container-apps/web/projects/web-spa/features/feedback/pages/FeedbackListPage.razor:354
- Description: A non-complaint submit left the filing dirty.
- Source: general (round 1)
- Disposition notes: Fixed in bb72ec804. No change after that.

### M3 — Severity: nit — Status: fixed
- File: source/container-apps/web/projects/web-spa/features/admin/roles/pages/RoleDetailPage.razor:140 (also PrincipalDetailPage.razor:89)
- Description: A duplicated set-equality helper.
- Source: general (round 1)
- Disposition notes: Fixed in bb72ec804 (`HashSet.SetEquals`).

### M4 — Severity: nit — Status: fixed
- File: kanban/in-progress/543-report-dirty-state-from-role-principal-feedback-and-api-key-editors/evidence/readme.md:1
- Description: No screenshot of the dirty state or the leave dialog.
- Source: general (round 1)
- Disposition notes: Fixed in bb72ec804 and d566ece53 (`evidence/profile-leave-dialog.png`).

## New findings

None. The branch was reviewed in full at effort 3. See `general.md` for what was checked.

## Duplicates / conflicts

- None; one reviewer.

## Evidence

Each screenshot was opened and judged as a product page. This task does not change markup, so the layout notes below are about existing pages and are not findings.

- `evidence/ai-page.png`: the title "AI" and the Home / AI breadcrumb fit the Assistant, xAI API key, and Ask API key sections. The site key reads "Managed by the host" with the copy "XAI:ApiKey is set in configuration. This page cannot show or change it.", so the field this task wires is not on screen (the readme says so). "Save assistant name" sits on the divider just above the xAI API key heading (existing layout).
- `evidence/principal-detail-page.png`: the title "Principal" and the Home / Principals / Principal breadcrumb match. The Status, Profile, Roles (Member, Operator, Administrator, Developer checkboxes and Save), and Approved agent scopes cards fit the page. The Roles checkboxes are the editor this task wires. The scope list is cut off at the bottom edge (screenshot framing).
- `evidence/role-detail-page.png`: the title "Administrator" matches the role and the Home / Roles / Administrator breadcrumb. The intro explains why the core admin permissions are locked (protected-core, 409). The permission checkboxes on screen are those locked `admin.*` entries, greyed out. The card shows "Administrator" and then a "Role" subheading above the name field (existing).
- `evidence/form-prefill-scope.png`: the title "Profile" and the breadcrumb match. The form `FormPrefillScope` wraps shows Display name Member, an empty Email (optional), and the Preferences section. The card heading and the section heading both read "Profile" (existing).
- `evidence/feedback-list-page.png`: the title "Feedback", the "File feedback" card, Kind Complaint, an empty Title and Details, and the Attachments buttons match the empty draft this task compares against. The submit button is cut off at the bottom edge (screenshot framing).
- `evidence/profile-page.png`: `/Profile` scrolled down to Preferences and the xAI API key section, which sits below the profile card. It shows "No key stored.", an empty "Paste a key" field, and "Save key". The copy is clear ("The value is never shown again after you save it").

## Gate record

`## Results` records `./bin/dev build` (0 warnings, 0 errors), the five targeted dirty-test files passing, and `ganda repo audit` passing. There was no product change after those runs. The reviewer ran no gate and no targeted command.
