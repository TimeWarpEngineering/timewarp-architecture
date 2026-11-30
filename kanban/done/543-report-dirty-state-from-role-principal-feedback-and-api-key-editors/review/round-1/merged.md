# Round 1 — merged findings
**Date:** 2026-11-30
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 2 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 2 | 0 | 0 |

## Issues

### M1 — Severity: bug — Status: open
- File: source/container-apps/web/projects/web-spa/features/admin/roles/pages/RoleDetailPage.razor:5 (also PrincipalDetailPage.razor:5, AiPage.razor:3, ProfilePage.razor:3; same gap already on FeedbackListPage.razor and FormPrefillScope.razor)
- Description: Adding `@implements IAsyncDisposable` to a `BaseComponent` page makes Blazor call only `DisposeAsync`. `ComponentState.DisposeAsync` returns after `IAsyncDisposable.DisposeAsync` and does not also call `IDisposable.Dispose`. `TimeWarpStateComponent.Dispose()` is where the page's store subscriptions are removed and its `CancellationTokenSource` is cancelled and disposed. The new `DisposeAsync` bodies never call it, so those four pages no longer run that cleanup when they leave. The tests call `DisposeAsync` by reflection, not through renderer disposal, so they miss it. Checked with two targeted `ilspycmd -t` decompiles (`ComponentState` in Microsoft.AspNetCore.Components 11.0.0-rc.3.26522.148, `TimeWarpStateComponent` in TimeWarp.State.Blazor 12.0.0-beta.20), to confirm whether `IAsyncDisposable` drops the base dispose.
- Suggestion: Call `Dispose()` (base virtual) from every `DisposeAsync`, including the early-return path, or add one `BaseComponent` async-dispose hook that always runs `Dispose()`. Fix FeedbackListPage (edited here) and FormPrefillScope (same gap) too. Add a test that disposes through the renderer.
- Source: general
- Disposition notes:

### M2 — Severity: bug — Status: open
- File: source/container-apps/web/projects/web-spa/features/feedback/pages/FeedbackListPage.razor:345
- Description: The empty draft is Complaint, but a successful `SubmitAsync` clears title, body, and email copy and keeps `Draft.Kind`. After filing a Bug report, Feature request, or other non-complaint item, the form stays dirty and the next navigation shows the leave dialog for a filing that already landed. The test only submits a Complaint (`feedback-list-dirty-tests.cs:89`), and its Design region describes the gap.
- Suggestion: Reset `Draft.Kind = FeedbackKind.Complaint` on success (or compare against a post-submit baseline if keeping the kind is intended). Add a test that submits a non-complaint filing and asserts the key is clean afterward.
- Source: general
- Disposition notes:

### M3 — Severity: nit — Status: open
- File: source/container-apps/web/projects/web-spa/features/admin/roles/pages/RoleDetailPage.razor:172 (also PrincipalDetailPage.razor:121)
- Description: `SameStrings` is a hand-written set-equality helper, duplicated in both pages. The baselines are ordinal `HashSet<string>`, so `HashSet.SetEquals` gives the same answer. PrincipalDetailPage already uses `SetEquals` for roles.
- Suggestion: Use `Baseline.SetEquals(Draft)` and delete both helpers.
- Source: general
- Disposition notes:

### M4 — Severity: nit — Status: open
- File: kanban/in-progress/543-report-dirty-state-from-role-principal-feedback-and-api-key-editors/evidence/readme.md:1
- Description: Every screenshot shows a clean page. None shows the dirty state or the leave dialog this task wires up. The role shot is Administrator, whose core permissions are locked, and the AI shot is the host-managed state, where the site key field is not rendered.
- Suggestion: Add one leave-dialog shot after editing a non-locked role permission or the profile key field, and say which state each shot shows.
- Source: general
- Disposition notes:

## Duplicates / conflicts

- None; one reviewer.

## Evidence

Each screenshot was opened and judged as a product page. The diff changes no markup, so the layout notes below are about existing pages and are not findings against this task.

- `evidence/ai-page.png` — Title "AI" fits the content (assistant name, xAI API key, Ask API key). The xAI API key section shows "Managed by the host", so the site key field this task wires is not on screen. Placement: the "Save assistant name" button sits on the divider just above the next section's heading, so it reads as belonging to the xAI API key section (existing layout).
- `evidence/principal-detail-page.png` — Title "Principal" with a Home / Principals / Principal breadcrumb. Status, Profile, Roles (checkboxes + Save), and Approved agent scopes cards match the page. A "Back to principals" link sits under the breadcrumb, though the role page's Design says there is no per-page Back link (existing).
- `evidence/role-detail-page.png` — Title "Administrator" matches the role. The card repeats "Administrator", then a "Role" subheading, so the name shows three times. The permission checkboxes shown are the locked admin core, so nothing on screen can be edited (see M4).
- `evidence/feedback-list-page.png` — Title "Feedback", card "File feedback", section "Feedback". Kind (Complaint), Title, Details, and Attachments match the empty draft this task compares against. The submit button is cut off at the bottom of the viewport.
- `evidence/profile-page.png` — Scrolled view, so the page title is off screen. The profile form is in a card. The xAI API key section sits outside the card, below it, with the "Paste a key" password field and "Save key". The copy is clear ("The value is never shown again after you save it").

## Gate record

The implementer recorded `./bin/dev build` (0 warnings, 0 errors), the four targeted dirty-test files (1, 1, 1, and 2 tests passed), and `ganda repo audit` (10 passed). The reviewer did not re-run them. The record covers the diff. It does not cover M1 (renderer disposal) or M2 (non-complaint submit), because no test exercises those paths.
