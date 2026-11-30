# Round 2 — merged findings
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
- Description: An `IAsyncDisposable` page skipped `TimeWarpStateComponent.Dispose`, so store subscriptions and the component token source were never released.
- Source: general (round 1)
- Disposition notes: `BaseComponent.DisposeAsync` calls `Dispose` once. Each editor and `FormPrefillScope` awaits `base.DisposeAsync()` in `finally`, after it clears its dirty keys. The renderer-disposal tests assert the token source was cancelled. Verified on bb72ec804.

### M2 — Severity: bug — Status: fixed
- File: source/container-apps/web/projects/web-spa/features/feedback/pages/FeedbackListPage.razor:354
- Description: A non-complaint submit kept `Draft.Kind`, so the form stayed dirty after the filing landed.
- Source: general (round 1)
- Disposition notes: A successful submit resets kind to Complaint. `NonComplaintSubmit_Should_LeaveTheFilingClean` covers a bug report. Verified on bb72ec804.

### M3 — Severity: nit — Status: fixed
- File: source/container-apps/web/projects/web-spa/features/admin/roles/pages/RoleDetailPage.razor:140 (also PrincipalDetailPage.razor:89)
- Description: A duplicated hand-written set-equality helper.
- Source: general (round 1)
- Disposition notes: Both helpers were removed. The pages use `HashSet.SetEquals`. Verified on bb72ec804.

### M4 — Severity: nit — Status: fixed
- File: kanban/in-progress/543-report-dirty-state-from-role-principal-feedback-and-api-key-editors/evidence/readme.md:1
- Description: No screenshot showed the dirty state or the leave dialog.
- Source: general (round 1)
- Disposition notes: `evidence/profile-leave-dialog.png` was added, and the readme says which state each shot shows. Verified on bb72ec804 and d566ece53.

## New findings

None on the fix delta.

## Duplicates / conflicts

- None; one reviewer.

## Evidence

Each screenshot was opened and judged as a product page. Neither commit in this delta changes markup, so the layout notes below are about existing pages and are not findings against this task.

- `evidence/ai-page.png`: the title "AI" fits the Assistant, xAI API key, and Ask API key sections. The site key shows "Managed by the host", so the field this task wires is not on screen (the readme says so). The "Save assistant name" button sits on the divider just above the xAI API key heading (existing layout, noted in round 1).
- `evidence/principal-detail-page.png`: the title "Principal" and the Home / Principals / Principal breadcrumb match. The Status, Profile, Roles (checkboxes and Save), and Approved agent scopes cards fit. The role checkboxes are the editor this task wires.
- `evidence/role-detail-page.png`: the title "Administrator" matches the role, and the description copy explains why the core admin permissions are locked. The checkboxes on screen are the locked core, as the readme says. The card repeats the name under a "Role" subheading (existing).
- `evidence/form-prefill-scope.png`: the title "Profile" and breadcrumb match. The form `FormPrefillScope` wraps shows Display name Member and an empty Email (optional). The card heading and section heading both read "Profile" (existing layout).
- `evidence/feedback-list-page.png`: the title "Feedback", the "File feedback" card, Kind Complaint, an empty Title and Details, and Attachments match the empty draft this task compares against. The submit button is cut off at the viewport edge (screenshot framing).
- `evidence/profile-page.png`: a scrolled view of `/Profile`. The xAI API key section sits below the profile card with "Paste a key" and "Save key". The copy is clear ("The value is never shown again after you save it").
- `evidence/profile-leave-dialog.png` (not in the prompt list; viewed because it closes M4): the `/Profile` page dimmed behind an "Unsaved changes" dialog, "You have unsaved changes. Leave without saving?", with Leave and Stay. The title and copy match the action.

## Gate record

`## Results` records `./bin/dev build` (0 warnings, 0 errors), the five targeted dirty-test files passing, and `ganda repo audit` passing. That covers this delta. The reviewer ran no gates and no targeted command.
