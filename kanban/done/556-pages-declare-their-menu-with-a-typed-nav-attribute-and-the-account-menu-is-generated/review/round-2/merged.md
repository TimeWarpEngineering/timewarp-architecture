# Round 2 — merged findings
**Date:** 2026-12-02
**Sources:** general (review oracle round 2, Claude Opus 5.5, effort 2)
**Scope:** fix delta `c617e71e5` on top of round 1 (`c73e2c03a`); the round 1 IDs are carried forward.

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 1 | 0 |
| suggestion | 0 | 4 | 0 |
| nit | 0 | 2 | 1 |

## Issues

### M1 — Severity: bug — Status: fixed
- File: tests/container-apps/web/web-spa-playwright-tests/narrow-shell-playwright-tests.cs:318
- Description: The 1280px outside-click dismissal assertion had been deleted.
- Source: general (round 1)
- Disposition notes: Restored. The test clicks `h1`, expects the menu hidden, then reopens it and clicks Agent links. The recorded Playwright run passed 2/2.

### M2 — Severity: suggestion — Status: fixed
- File: source/analyzers/timewarp-architecture-analyzers/generators/page-nav-collector.cs:127
- Description: `NavPlacement` values were hard-coded (a 0..2 range check and the `PlacementLiteral` switch).
- Source: general (round 1)
- Disposition notes: The member name now comes from the enum symbol (`PageNavModel.PlacementMemberName`), and the emitter writes `NavPlacement.<Member>`. An undefined value gets a distinct TWE020 message, and a new nav test covers it. No reference to `PlacementLiteral` or `int Placement` remains.

### M3 — Severity: suggestion — Status: fixed
- File: source/analyzers/timewarp-architecture-analyzers/generators/page-source-generator.cs:45
- Description: The Design region rationale had been deleted.
- Source: general (round 1)
- Disposition notes: Restored: why stacked `[Page]` was rejected, alias-only `[Parameter]` properties, TWE010 normalization, AgentActions resolution, and the held-Diagnostic caching note.

### M4 — Severity: suggestion — Status: fixed
- File: tests/analyzers/timewarp-architecture-sourcegenerator-tests/page-source-generator-registry-tests.cs:90
- Description: No test covered a const `Description` or a const `[Nav]` `Order`.
- Source: general (round 1)
- Disposition notes: Added `Should_Read_Description_And_Nav_Order_From_Constants`. The registry run recorded 15/15.

### M5 — Severity: suggestion — Status: fixed
- File: task.md `### Gates`
- Description: The `#if postgres` changes had no `template-smoke --matrix` run recorded.
- Source: general (round 1)
- Disposition notes: The matrix was run and is recorded. `SmokeNoPostgres` found that `feedback-list-dirty-tests.cs` was missing from the `!postgres` exclude list. That gap was already on master; the exclude was added in `template.json` and the variant was re-run green.

### M6 — Severity: nit — Status: fixed
- File: tests/container-apps/web/web-spa-playwright-tests/narrow-shell-playwright-tests.cs:1
- Description: The Purpose and Design regions described only task 552.
- Source: general (round 1)
- Disposition notes: Both regions now cover the task 556 assertions.

### M7 — Severity: nit — Status: fixed
- File: evidence/readme.md:5
- Description: The evidence manifest had no disclosure of the missing backends, the captures taken before loads finished, or the `nav-menu.png` scroll.
- Source: general (round 1)
- Disposition notes: A "Capture disclosures" block was added that covers all three.

### M8 — Severity: nit — Status: wontfix
- File: evidence/readme.md:7
- Description: The disclosure names five captures taken before loads finished. Six more show the profile not yet loaded (`services-page.png`, `test-page.png`, `design-system-page.png`, `claims-page.png`, `feedback-list-page.png`, `passkeys-page.png`). `settings-page.png` and `profile-page.png` show the profile loaded, with only their page cards still loading.
- Suggestion: Drop the list, or list every affected file.
- Source: general (round 2)
- Disposition notes: wontfix, decided by the review oracle (round 2). `evidence/readme.md` is a kitchen artifact and does not ship in the template. Its substantive claim holds for all 22 captures: menu placement and the active nav state had rendered before the async loads finished, and those are what this task changes. A fix pass for an incomplete filename list costs more than it is worth.

## Duplicates / conflicts

- None. M8 is new on the round 2 delta and refines M7. M7 stays fixed because the disclosure it asked for now exists.

## Misread check

`## Goal (implementer restatement)` did not change in the fix pass, and it still matches the task's Requirements and Checklist. The fix pass stayed within the round 1 findings; the `template.json` exclude comes from the M5 gate run. No misread, so no `## Learnings` entry.

## Evidence

The PNGs have not changed since `32279a244`; the fix pass only edited `evidence/readme.md`. I opened every screenshot again and judged each as a product page (title against content, placement, copy):

| File | Page | Observation |
|------|------|-------------|
| evidence/nav-menu.png | `/` sidebar, scrolled | Admin (Roles, Principals, Feedback review, Authentication, AI), Demos (Counter, Weather, Superhero, Chat, Passkeys), and Developer are expanded. No Profile, Settings, Agent links, or Feedback in the sidebar ✓. The scroll is now disclosed (M7). |
| evidence/time-warp-page.png | `/` shell | Flat Home first, then Admin, Demos, Developer, and External collapsed ✓. The title "TimeWarp.Architecture" fits the welcome content. |
| evidence/ai-page.png | `/Admin/AI` | Title "AI" matches the Assistant and xAI key sections. Breadcrumb Home / AI. AI is active, 5th in Admin ✓. |
| evidence/feedback-admin-list-page.png | `/Admin/Feedback` | Title "Feedback review" matches the sidebar label and the filter/table content. Item 3 in Admin ✓. |
| evidence/principals-page.png | `/Admin/Principals` | Title matches. Principals is active ✓. The table is loading and the profile is not loaded ("Account"), as disclosed. |
| evidence/roles-list-page.png | `/Admin/Roles` | Title matches the roles table. Roles is first in Admin ✓. The profile is not loaded, as disclosed. |
| evidence/authentication-page.png | `/Admin/Authentication` | Title matches the Microsoft 365 sign-in policy content. Item 4 in Admin ✓. |
| evidence/agent-links-page.png | `/AgentLinks` | Title "Agent links" matches the linking content. No sidebar item is active, and Agent links is absent from the sidebar ✓. |
| evidence/home-page.png | `/` | Home is active as a flat entry ✓. The card links to Settings and Admin, which is unchanged from master. |
| evidence/settings-page.png | `/Settings` | Title matches. Absent from the sidebar ✓. The Passkeys card is loading; the profile itself is loaded ("Member"), see M8. |
| evidence/chat-page.png | `/Chat` | Title matches the alias/message form. Item 4 in Demos ✓. |
| evidence/counter-page.png | `/Counter` | Title matches. Item 1 in Demos ✓. The profile is not loaded, as disclosed. |
| evidence/services-page.png | `/Services` | Item 3 in Developer ✓. The heading "Middleware Services" against the label and breadcrumb "Services" was already so on master. The profile is not loaded but is not in the disclosure list (M8). |
| evidence/test-page.png | `/Debugger/Test` | Title "Test" matches the scratch-page content. Item 2 in Developer ✓. The profile is not loaded (M8). |
| evidence/design-system-page.png | `/DesignSystem` | Title matches the brand tokens content. Item 1 in Developer ✓. The profile is not loaded (M8). |
| evidence/claims-page.png | `/Developer/Claims` | Title matches the claims table. Item 4 in Developer ✓. The profile is not loaded (M8). |
| evidence/feedback-list-page.png | `/Feedback` | Title "Feedback" matches the filing form. Absent from the sidebar ✓. The profile is not loaded (M8). |
| evidence/passkeys-page.png | `/Passkeys` | Title matches the ceremony demo. Item 5 in Demos ✓. Passkeys is a Demos sidebar page, distinct from the Account-placement Settings page. The profile is not loaded (M8). |
| evidence/profile.png | `/` with the account menu open at 1280px | Profile, Settings, Agent links, Feedback, each with its page icon, then Sign out ✓. No Switch theme at desktop width (task 552 placement) ✓. |
| evidence/profile-page.png | `/Profile` | Title matches. Absent from the sidebar ✓. The profile card is loading; the header shows Member loaded. |
| evidence/superhero-page.png | `/Superheros` | Item 3 in Demos ✓. The gRPC 405 banner comes from having no grpc backend, as disclosed. The label "Superhero" against the heading "Superheros" was already so on master. |
| evidence/weather-forecasts-page.png | `/WeatherForecasts` | Item 2 in Demos ✓. The "Unhandled Error" banner comes from having no api backend, as disclosed. The label "Weather" against "Weather Forecasts" was already so on master. |

Net: the screenshots support the change. Sidebar groups keep their order and no longer list the four Account pages. The account menu lists Profile, Settings, Agent links, and Feedback in declared order with icons, above Sign out.
