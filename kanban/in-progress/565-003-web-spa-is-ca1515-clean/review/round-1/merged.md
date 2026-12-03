# Round 1 — merged findings
**Date:** 2026-12-03
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 1 | 0 | 0 |
| suggestion | 1 | 0 | 0 |
| nit | 1 | 0 | 0 |

## Issues

### M1 — Severity: bug — Status: open
- File: source/container-apps/web/projects/web-spa/features/base/base-handler.cs:19; source/analyzers/timewarp-architecture-analyzers/generators/state-access-source-generator.cs:85; source/container-apps/web/projects/web-spa/features/design-system/design-system-part-lookup.cs:43; and the other widened files listed in general.md, Issue 1
- Description: The change makes about 25 internal types public, along with members on public states and components (`XaiApiKeyState.Apply`, `NotificationState.AddMessage`, `FilterBar.OnSearch*`, `LoginPage.GetSafeReturnUrl`, and others). The stated reason is that tests name them. Those tests are already `InternalsVisibleTo` friends of web-spa (`web-spa.csproj:120-124`), and master built with these types internal. The change then adds CA1515 opt-outs for them and a CA1055 `[SuppressMessage]` on `DesignSystemPartLookup.Url`. It also switches the shared StateAccess generator and its test to a public `BaseHandler`. This widens the public surface, which runs against the task's goal. The task's rule keeps an already-public type public. It does not make an internal type public. `## Results` does not mention the widening.
- Suggestion:
  - Revert each internal-to-public flip, including the members.
  - Remove the matching `.editorconfig` sections and the CA1055 suppression.
  - Revert the generator emit, its test, and the `base-handler.cs` Design note.
  - Rebaseline `.timewarp/suppression-baseline.json`.
  - Correct the bucket table and `## Results`.
- Source: general
- Disposition notes:

### M2 — Severity: suggestion — Status: open
- File: .editorconfig:734 (90 sections), .editorconfig:598-610
- Description: Most opt-out comments give an either/or reason ("web-server or a web-spa test project names a type here, or a public member exposes it", "public StateJsonContext or a public component exposes it") or a bare code ("required public (0122: …)"). None of these names a specific consumer or mechanism, which the task's rules require. Sections are mostly one per file, where the rules ask for one opt-out per group.
- Suggestion: After M1, name the consumer or the exposing member on each remaining section, or on each group of sections. Merge sections that share a mechanism. Spell out CS0122.
- Source: general
- Disposition notes:

### M3 — Severity: nit — Status: open
- File: .editorconfig:660-715
- Description: Runs of up to 12 blank lines are left among the StateJsonContext sections.
- Suggestion: Collapse each run to one blank line.
- Source: general
- Disposition notes:

## Duplicates / conflicts

- None. Single reviewer.

## Observations (not findings)

- The 194 test-constructed action and action-set types stay public under the task's own rule. The friend assemblies would allow them to be internal. Whether to do that is Steven's call on the spec, not a defect in this change.
- The generator change does not break generated apps that use the published Generators package. `2.0.0-beta.36` is unreleased (the latest remote tag is `v2.0.0-beta.34`), so the template and the package ship together. M1 reverts the generator change in any case.

## Evidence

Each screenshot was opened and judged as a product page.

- `evidence/login-page.png` — `/Login`, anonymous. The brand logo sits above a centered card titled "Sign in". The card has a primary "Sign in with a passkey" button and the line "Don't have an account? Create account". The title matches the content, placement is centered and uncluttered, and the copy is plain. The only diff change on this page is `GetSafeReturnUrl` going from internal to public (part of M1). The page renders normally.
- `evidence/filter-bar.png` — `/Admin/Feedback`, administrator. The page title is "Feedback review", with the subtitle "Review filings. Filter by title, status, kind, and severity." and the breadcrumb Home / Feedback review. The Filter card has "Search titles…", Status "Open (default)", Kind "All kinds", Severity "All severities", and "Show closed". The Feedback table shows the empty state "No feedback matches this filter / Try another status, kind, or severity." The title and subtitle match the content, the filter sits above the results, and the empty-state copy tells the user what to do next. The nav highlights Feedback review under Admin. The only diff change here is `FilterBar.OnSearchChanged` and `OnSearchKeyDown` going from internal to public (part of M1). The page renders normally.

Neither page shows a product defect.
