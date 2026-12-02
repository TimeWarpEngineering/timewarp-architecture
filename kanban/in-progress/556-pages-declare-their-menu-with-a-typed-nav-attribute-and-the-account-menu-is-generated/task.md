# Pages declare their menu with a typed Nav attribute and the account menu is generated

## Goal (implementer restatement)

Decouple navigation destination eligibility (`[Page(Navigable = true)]`) from menu placement (`[Nav(NavGroup.X, Order = n)]`) so one app-owned `NavGroup` enum declares all menu groups, their fixed `NavPlacement` (`Sidebar`, `SidebarBottom`, `Account`), their display headings, and their order, while `PageSourceGenerator` emits a placement-aware `PageRegistry` and enforces build errors for invalid `[Nav]` usage. Migrate every navigable page to `[Nav]`, move Profile, Settings, Agent links, and Feedback (in that order) from the sidebar into the generated `Account` menu in `Profile.razor` while keeping Ctrl-K and agent `navigate`/`site_map` covering all navigable pages, update tests, Design regions, and `tw-blazor-layout`, and capture 1280px and 360px evidence screenshots.

**Acceptance criteria:**
- `NavPlacement` (`Sidebar`, `SidebarBottom`, `Account`), `[NavGroupIn(placement, Title = ...)]`, and `[Nav(group, Order = n)]` live in `TimeWarp.Architecture.Attributes`; `NavGroup`, `NavOrder`, and `NavPlacement` are removed from `[Page]` and `PageNavPlacementReader` is removed.
- App-owned `NavGroup` enum declares `Main` (flat sidebar), `Account` (account menu), `Admin`, `Demos`, `Developer` (sidebar) in declaration order.
- Generator emits `PageRegistry` with declared `NavPlacements` / `NavGroups` / `ForPlacement(...)` and fails the build with diagnostic errors naming the fix for: `[Nav]` on a non-`Navigable` page, `[Nav]` on a parameterized primary route, duplicate `Order` within a group, and duplicate group on one page (plus malformed `[Nav]` arguments); empty groups are legal and render nothing.
- `NavMenu.razor` renders `Sidebar` and `SidebarBottom` groups from the registry (keeping policy filtering, active/child-path matching, rail tooltips, External links, and narrow-screen drawer behavior); `Profile.razor` renders `Account` pages in `Order` via `RouteState.ChangeRoute` using each page's `NavIcon` above hand-written Switch theme / Sign out / Sign-in actions, showing only hand-written entries when signed out.
- Profile, Settings, Agent links, and Feedback appear in that order in the account menu, are absent from the sidebar and drawer, and remain in Ctrl-K and the agent `navigate` / `site_map` tools.
- Source generator tests, SPA integration/render tests, Playwright tests, Design regions, and `skills/tw-blazor-layout/SKILL.md` are updated; version/pins are bumped if `dev check-version` requires it; `dev build`, targeted tests, `dev template-smoke`, `ganda repo audit`, and 1280px/360px evidence screenshots all pass.

## Description

The sidebar is generated and the account menu is hand-written, so the same page shows in both.

- `components/NavMenu.razor` renders the generated `PageRegistry` (`[Page(Navigable = true)]`)
  through `NavigationDestinations`. Profile, Settings, Agent links, and Feedback are top-level
  sidebar items (`NavOrder` 25, 20, 30, 40).
- `features/profiles/components/Profile.razor` hardcodes Profile and Settings as menu items
  beside Switch theme and Sign out.
- `Navigable` means two things: the Ctrl-K palette and the agent may go to this page, and the
  sidebar lists it. A page cannot leave the sidebar without leaving the palette and the agent.
- Menu arrangement is spread over the pages. `NavGroup` is a string literal repeated per page
  (`"Admin"`, `"Demos"`, `"Developer"`). `NavOrder` is one global number per page (110, 120,
  210 ...), and a registry test has to check each group is one contiguous run.

Steven decided the design on 2026-12-02. This task builds it.

Paths are under `source/container-apps/web/projects/web-spa/` unless they start with `source/`
or `tests/`.

## Design

A page says what it belongs to. The arrangement lives in one place.

```csharp
// On the page: identity, plus membership.
[Page("/Admin/Roles", Policy = PermissionIds.AdminRolesRead, Navigable = true,
  Description = "List the roles an administrator can open.")]
[Nav(NavGroup.Admin, Order = 1)]
public partial class RolesListPage;

// One file in the app: the whole arrangement. Declaration order is group order.
public enum NavGroup
{
  [NavGroupIn(NavPlacement.Sidebar)] Main,
  [NavGroupIn(NavPlacement.Account)] Account,
  [NavGroupIn(NavPlacement.Sidebar)] Admin,
  [NavGroupIn(NavPlacement.Sidebar)] Demos,
  [NavGroupIn(NavPlacement.Sidebar)] Developer,
}
```

The snippet shows intent. Attribute and member names may change if the generator needs it; say
what changed and why in `## Results`.

## Requirements

### Declarations

- `NavPlacement` is a fixed enum the template owns. This task needs Sidebar, the existing
  pinned-bottom sidebar placement, and Account. Task 557 adds Footer. No string placement.
- `NavGroup` is an enum in app source, not generated, so a generated app adds its own groups.
  Each member names its placement. Declaration order is the order of groups within a placement.
- `[Nav(group, Order = n)]` goes on the page class. `Order` is the position within that group
  only. A page may carry more than one `[Nav]`, one per group.
- `NavGroup.Main` renders flat at the top of the sidebar with no category header. Home is its
  only member in this template after the move below.
- A group's menu title is declared once, on the enum member, not on each page.
- `Navigable` keeps one meaning: the palette, the agent's navigate and site map, and
  `NavigationDestinations` may go to this page. `[Nav]` alone decides whether a menu lists it.
  A `Navigable` page with no `[Nav]` is legal and is in no menu.
- Remove `NavGroup`, `NavOrder`, and `NavPlacement` from `[Page]`. Do not keep both forms.
- Build errors, each naming the fix: `[Nav]` on a page that is not `Navigable`; `[Nav]` on a
  page whose primary route has a parameter; two pages with the same `Order` in one group; the
  same group twice on one page. A group with no pages renders nothing and is not an error, so a
  flag-excluded page (Weather, Superheros) or a removed slice needs no edit to the enum.
- The generator records what was declared and emits the registry. It holds no rendering rules.
  Each menu component asks the registry for its own placement.

### Menus

- `NavMenu` renders the Sidebar placement (and the pinned-bottom one) from the registry. Its
  behavior is otherwise unchanged: policy filter, active item, category open on a child path,
  rail tooltips, the External links.
- The account menu in `Profile.razor` renders the Account placement from the registry, policy
  filtered, in `Order`, above its hand-written entries. Switch theme, Sign out, and Sign-in stay
  hand-written: they are actions, not pages. An account page's icon is declared with the page
  or its `[Nav]`, not in `Profile.razor`.
- Account-menu entries navigate through a TimeWarp.State action, as `HandleYourProfile` does
  now, unless a real anchor is needed for the same reasons `NavMenu` documents. Say which.
- Move these four pages to `NavGroup.Account`, in this order: Profile, Settings, Agent links,
  Feedback. They leave the sidebar. Signed out, the account menu shows only its hand-written
  entries.
- The narrow-screen drawer from task 552 shows the same sidebar list. The account menu keeps
  the theme toggle placement 552 chose.
- Ctrl-K and the agent's navigate and site map list the same pages as before this task.

### Records

- Update the Design regions that describe this: `NavMenu.razor`, `Profile.razor`,
  `navigation-destinations.cs`, the page generator files under
  `source/analyzers/timewarp-architecture-analyzers/generators/`, and
  `skills/tw-blazor-layout/SKILL.md`.
- Replace the contiguous-run registry test with tests of the new rules. Update
  `tests/analyzers/timewarp-architecture-sourcegenerator-tests/page-source-generator-registry-tests.cs`
  and `tests/container-apps/web/web-spa-integration-tests/features/application/navigation-destinations-tests.cs`.
- The generator ships in a package. Run `dev check-version` and bump the version and pins in
  the same commit if it asks. New diagnostic ids follow the header of the analyzers'
  `AnalyzerReleases.Unshipped.md`.

### Out of scope

- A footer placement (task 557) and a site map page (task 558).
- Folding Agent links into Settings.

## Checklist

- [x] `[Nav]`, app-owned `NavGroup`, and `NavPlacement` with Account; nav properties gone from `[Page]`
- [x] Build errors for the four misuse cases, each with a generator test
- [x] Every page moved to `[Nav]`; sidebar order and groups unchanged apart from the four moved pages
- [x] Account menu generated from the registry; Profile, Settings, Agent links, Feedback in that order
- [x] Those four are gone from the sidebar and the drawer and still in Ctrl-K and the agent site map
- [x] Render or Playwright tests: signed in and signed out account menu, sidebar contents
- [x] Design regions and `tw-blazor-layout` updated
- [x] `dev build` 0 warnings 0 errors, `dev template-smoke`, `dev check-version`, `ganda repo audit`
- [x] Evidence screenshots: sidebar and open account menu at 1280px and at 360px

## Session

- Created: 1b3df116-dfdf-4057-8b87-e407247d6cd9 (2026-12-02)
- Implemented: ee3f8d3b-a0e1-4662-8c2e-c55c1b7d4894 (2026-12-02) — typed `[Nav]` / `[NavGroupIn]` / `NavPlacement` attributes, `PageSourceGenerator` + `TWE016`–`TWE020`, `NavGroup` enum, `NavMenu` + generated `Profile.razor` account menu, version bump to `2.0.0-beta.35`, tests, Design regions, `tw-blazor-layout`, and evidence screenshots; ran `ganda repo audit --fix` (landed task 553 kitchen + `.vscode/settings.json`).
- Implement oracle: implemented by implementer-antigravity (antigravity, vendor google, model gemini-4-neon-high), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-02T04:11:26Z
- Evidence pass: 14b355fa-3c4d-4ef5-af77-fe7d85b8395d (2026-12-02) — captured all 22 per-file Playwright screenshots from the in-process web host + Postgres (no Aspire AppHost), updated `evidence/readme.md` and `## Results`, and verified `ganda repo audit`.
- Implement oracle: implemented by implementer-antigravity (antigravity, vendor google, model gemini-4-neon-high), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-02T04:22:25Z
- Review round 1: review oracle (Claude Code, Claude Opus 5.5), effort 3, roster general, turn cap 200. It found 7 open findings (1 bug, 4 suggestions, 2 nits), recorded in `review/round-1/merged.md`. Fix pass requested for M1–M7. No disposition yet. (2026-12-02)
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session d086330f-3521-407a-8d08-d74188b322c3, max-turns 200, artifacts general.md, merged.md — 2026-12-02T04:27:39Z
- Review round 1 fix pass: a27a6e93-f853-4122-9e58-cb2fd3f37be6 (2026-12-02) — addressed all open findings M1–M7: restored desktop outside-click menu dismissal and updated Design/Purpose regions in `narrow-shell-playwright-tests.cs` (M1, M6); resolved `NavPlacement` member names dynamically from `[NavGroupIn]`'s enum symbol with distinct TWE020 text for undefined enum values (M2); restored deleted rationale in `PageSourceGenerator` Design region (M3); added const `Description` + const `[Nav]` `Order` registry test (M4); ran `template-smoke --matrix`, fixed pre-existing missing `!postgres` exclude for `feedback-list-dirty-tests.cs` in `.template.config/template.json`, and re-verified `SmokeNoPostgres` green (M5); added capture disclosures to `evidence/readme.md` (M7).
- Review round 2: review oracle (Claude Code, Claude Opus 5.5), effort 2, roster general, turn cap 120, session id not exposed to the oracle. It re-verified M1–M7 as fixed against `c617e71e5` and opened all 22 evidence screenshots. It raised one new nit (M8: the evidence disclosure list is incomplete) and marked it wontfix. Disposition: accepted-exceptions, 0 open. (2026-12-02)

## Results

### Summary of changes and design notes

- **Attributes & fixed placement (`TimeWarp.Architecture.Attributes`):**
  - Added public `NavPlacement` (`Sidebar = 0`, `SidebarBottom = 1`, `Account = 2`), `[NavGroupIn(NavPlacement placement, Title = ...)]`, and `[Nav(object group, Order = n)]` (`AllowMultiple = true`).
  - Why `TimeWarp.Architecture.Attributes` instead of generated internal types: every assembly (`web-spa`, integration tests, generated apps) shares one public `NavPlacement` enum with no internal duplicate collisions, and Roslyn binds `[Nav]` and `[NavGroupIn]` semantically (removing the unbound-syntax `PageNavPlacementReader` workaround).
  - Why `Title = ""` on `NavGroup.Main`: `NavGroupInAttribute.Title` defaults to `null` (enum member name) and accepts an explicit empty string `""` for flat groups rendered without a category header, keeping the generator and `NavMenu` free of hardcoded group names.
  - Why `NavAttribute(object group)`: C# attribute constructors cannot take `System.Enum` directly; `object` accepts any app-owned enum value (`NavGroup.Admin`) and `PageNavCollector` validates semantically that the argument is an enum field carrying `[NavGroupIn]`.
  - Removed `NavGroup`, `NavOrder`, and `NavPlacement` from `[Page]` and deleted `page-nav-placement-reader.cs`.
- **Generator (`PageSourceGenerator`, `PageCollector`, `PageNavCollector`, `PageEmitter`, `PageModel`):**
  - Emits `PageNavPlacement`, `PageNavGroup`, `PageRegistryEntry.NavPlacements`, `PageRegistry.NavGroups`, and `PageRegistry.ForPlacement(NavPlacement)`. Empty groups are omitted without error.
  - Added fail-closed Error diagnostics in `AnalyzerReleases.Unshipped.md` / `DiagnosticDescriptors`: `TWE016` (`[Nav]` on non-`Navigable` page), `TWE017` (`[Nav]` on parameterized primary route), `TWE018` (duplicate `Order` in one group), `TWE019` (same group twice on one page), and `TWE020` (malformed `[Nav]` group/Order).
- **Menus & pages (`web-spa`):**
  - Added app-owned `features/application/navigation/nav-group.cs` (`Main`, `Account`, `Admin`, `Demos`, `Developer`).
  - Migrated all 19 navigable pages from `[Page(..., NavGroup/NavOrder)]` to `[Nav(NavGroup.X, Order = n)]`; moved `ProfilePage` (1), `SettingsPage` (2), `AgentLinksPage` (3), and `FeedbackListPage` (4) to `NavGroup.Account`.
  - Updated `NavigationDestinations` with `GroupsForAsync` and `ForPlacementAsync`, `NavMenu.razor` to query `NavPlacement.Sidebar` and `NavPlacement.SidebarBottom`, `Profile.razor` to render `NavPlacement.Account` above hand-written actions (`Switch theme`, `Sign out`, `Sign-in`) using each page's `NavIcon`, and `AgentSiteMap` to read `NavPlacements[0].GroupTitle`.
  - Account-menu navigation decision: `Profile.razor` keeps `FluentMenuItem OnClick` dispatching `RouteState.ChangeRoute(destination.Url)` (a TimeWarp.State action, matching `HandleYourProfile` and TWA0050) rather than real anchors because `FluentMenuItem` is a menu action with no active-item matching.
- **Version & docs:**
  - Bumped `<Version>` and platform package pins from `2.0.0-beta.34` to `2.0.0-beta.35` (`source/Directory.Build.props`, `timewarp-templates/Directory.Build.props`, `Directory.Packages.props`).
  - Updated Design regions in `NavMenu.razor`, `Profile.razor`, `navigation-destinations.cs`, `agent-site-map.cs`, `TimeWarpPage.razor`, `NavMenu.razor.css`, `mixins/page-attribute.md`, all page generator files, and `skills/tw-blazor-layout/SKILL.md`.
- **Review round 1 fix pass (M1–M7):**
  - **M1 / M6:** Restored the 1280px outside-click account menu dismissal check (`h1` click -> menu hidden -> reopen -> click `Agent links`) and updated the Purpose and Design regions in `narrow-shell-playwright-tests.cs` to cover task 556 assertions.
  - **M2:** Replaced the hardcoded `0..2` `NavPlacement` check in `PageNavCollector` and `PlacementLiteral` switch in `PageEmitter` with member lookup against `[NavGroupIn]`'s `NavPlacement` enum symbol (`PageNavModel.PlacementMemberName`), giving undefined `NavPlacement` values a distinct TWE020 message (`undefined NavPlacement value N`) and making future enum members (such as task 557's `Footer`) work without generator changes. Added a generator test in `page-source-generator-nav-tests.cs`.
  - **M3:** Restored the deleted rationale in `PageSourceGenerator`'s Design region (why stacked `[Page]` was rejected, alias-only `[Parameter]` props, TWE010 shape-normalization rules, `AgentActions` semantic resolution / task 537 metadata, and why held `Diagnostic`/`Location` breaks incremental caching).
  - **M4:** Added `Should_Read_Description_And_Nav_Order_From_Constants` in `page-source-generator-registry-tests.cs`.
  - **M5:** Ran `./bin/dev template-smoke --matrix`; 6 of 7 variants (`SmokeDefault`, `SmokeNoApi`, `SmokeNoWeb`, `SmokeNoGrpc`, `SmokeNoYarp`, `SmokeWebOnly`) passed immediately, and `SmokeNoPostgres` uncovered a pre-existing missing `!postgres` exclude in `.template.config/template.json` for `tests/container-apps/web/web-spa-integration-tests/features/feedback/feedback-list-dirty-tests.cs`. Added that exclude and re-verified `./bin/dev template-smoke --variant SmokeNoPostgres` green.
  - **M7:** Added capture disclosures to `evidence/readme.md` (no `api`/`grpc` backends in the in-proc host, async load state on some per-page captures, and `nav-menu.png` scroll position).
- **Review disposition:** `accepted-exceptions`, 2 rounds, roster general (round 1 at effort 3, round 2 at effort 2), final open count 0.
  - Final counts: bug 1 fixed; suggestion 4 fixed; nit 2 fixed and 1 wontfix.
  - Wontfix M8 (nit): the `evidence/readme.md` list of captures taken before async loads finished is incomplete; six more captures show the profile not yet loaded. The manifest is a kitchen artifact and does not ship, and its claim holds for all 22 captures: menu placement and the active nav state had already rendered. Decided by the review oracle, round 2.
  - Artifacts: `review/review-framework.md`, `review/round-1/merged.md`, `review/round-2/merged.md` (final ledger), `review/disposition.md`.

### Evidence

- [evidence/home-1280.png](evidence/home-1280.png) — `/` at 1280×800 (signed-in developer+admin): flat `Home` + `Admin`/`Demos`/`Developer`/`External` in sidebar without the four account pages, and open account menu showing `Profile`, `Settings`, `Agent links`, `Feedback`, `Sign out` with page icons (desktop theme toggle remains in app bar).
- [evidence/home-360-drawer.png](evidence/home-360-drawer.png) — `/` at 360×800 (signed-in developer+admin): narrow-screen navigation drawer showing the same sidebar list without the four account pages.
- [evidence/counter-360-account-menu.png](evidence/counter-360-account-menu.png) — `/Counter` at 360×800 (signed-in developer+admin): open account menu showing `Profile`, `Settings`, `Agent links`, `Feedback`, `Switch theme` (task 552 narrow placement), `Sign out` with zero clipping.
- [evidence/nav-menu.png](evidence/nav-menu.png) — `/` at 1280×800 (`NavMenu.razor`): expanded sidebar categories (`Admin`, `Demos`, `Developer`) without the four account pages.
- [evidence/time-warp-page.png](evidence/time-warp-page.png) — `/` at 1280×800 (`TimeWarpPage.razor`): app shell layout with generated sidebar and app bar.
- [evidence/profile.png](evidence/profile.png) — `/` at 1280×800 (`Profile.razor`): open account menu listing `Profile`, `Settings`, `Agent links`, `Feedback` in `Order` above `Sign out`.
- [evidence/home-page.png](evidence/home-page.png) — `/` (`HomePage.razor.cs`): flat `NavGroup.Main` entry.
- [evidence/ai-page.png](evidence/ai-page.png) — `/Admin/AI` (`AiPage.razor.cs`): `Admin` group expanded with `AI` active.
- [evidence/feedback-admin-list-page.png](evidence/feedback-admin-list-page.png) — `/Admin/Feedback` (`FeedbackAdminListPage.razor.cs`): `Admin` group expanded with `Feedback review` active.
- [evidence/principals-page.png](evidence/principals-page.png) — `/Admin/Principals` (`PrincipalsPage.razor.cs`): `Admin` group expanded with `Principals` active.
- [evidence/roles-list-page.png](evidence/roles-list-page.png) — `/Admin/Roles` (`RolesListPage.razor.cs`): `Admin` group expanded with `Roles` active.
- [evidence/authentication-page.png](evidence/authentication-page.png) — `/Admin/Authentication` (`AuthenticationPage.razor.cs`): `Admin` group expanded with `Authentication` active.
- [evidence/agent-links-page.png](evidence/agent-links-page.png) — `/AgentLinks` (`AgentLinksPage.razor.cs`): `Account` placement page absent from sidebar.
- [evidence/settings-page.png](evidence/settings-page.png) — `/Settings` (`SettingsPage.razor.cs`): `Account` placement page absent from sidebar.
- [evidence/chat-page.png](evidence/chat-page.png) — `/Chat` (`ChatPage.razor.cs`): `Demos` group expanded with `Chat` active.
- [evidence/counter-page.png](evidence/counter-page.png) — `/Counter` (`CounterPage.razor.cs`): `Demos` group expanded with `Counter` active.
- [evidence/services-page.png](evidence/services-page.png) — `/Services` (`ServicesPage.razor.cs`): `Developer` group expanded with `Services` active.
- [evidence/test-page.png](evidence/test-page.png) — `/Debugger/Test` (`TestPage.razor.cs`): `Developer` group expanded with `Test` active.
- [evidence/design-system-page.png](evidence/design-system-page.png) — `/DesignSystem` (`DesignSystemPage.razor.cs`): `Developer` group expanded with `Design System` active.
- [evidence/claims-page.png](evidence/claims-page.png) — `/Developer/Claims` (`ClaimsPage.razor.cs`): `Developer` group expanded with `Claims` active.
- [evidence/feedback-list-page.png](evidence/feedback-list-page.png) — `/Feedback` (`FeedbackListPage.razor.cs`): `Account` placement page absent from sidebar.
- [evidence/passkeys-page.png](evidence/passkeys-page.png) — `/Passkeys` (`PasskeysPage.razor.cs`): `Demos` group expanded with `Passkeys` active.
- [evidence/profile-page.png](evidence/profile-page.png) — `/Profile` (`ProfilePage.razor.cs`): `Account` placement page absent from sidebar.
- [evidence/superhero-page.png](evidence/superhero-page.png) — `/Superheros` (`SuperheroPage.razor.cs`): `Demos` group expanded with `Superhero` active.
- [evidence/weather-forecasts-page.png](evidence/weather-forecasts-page.png) — `/WeatherForecasts` (`WeatherForecastsPage.razor.cs`): `Demos` group expanded with `Weather` active.
- [evidence/readme.md](evidence/readme.md) — evidence manifest.

### Gates

- `./bin/dev build` — passed (0 warnings, 0 errors; client-name scan passed).
- `./bin/dev test tests/analyzers/timewarp-architecture-sourcegenerator-tests/page-source-generator-registry-tests.cs` — passed (15/15).
- `./bin/dev test tests/analyzers/timewarp-architecture-sourcegenerator-tests/page-source-generator-nav-tests.cs` — passed (6/6: TWE016, TWE017, TWE018, TWE019, TWE020 missing/non-enum and undefined `NavPlacement`).
- `./bin/dev test tests/analyzers/timewarp-architecture-sourcegenerator-tests/page-source-generator-cache-tests.cs` — passed (1/1).
- `./bin/dev test tests/analyzers/timewarp-architecture-sourcegenerator-tests/page-source-generator-core-tests.cs` — passed (8/8).
- `./bin/dev test tests/analyzers/timewarp-architecture-sourcegenerator-tests/page-source-generator-multi-route-tests.cs` — passed (12/12).
- `./bin/dev test tests/container-apps/web/web-spa-integration-tests/features/application/navigation-destinations-tests.cs` — passed (10/10).
- `./bin/dev test tests/container-apps/web/web-spa-integration-tests/features/application/page-registry-tests.cs` — passed (7/7).
- `./bin/dev test tests/container-apps/web/web-spa-integration-tests/features/application/command-palette-tests.cs` — passed (46/46).
- `./bin/dev test tests/container-apps/web/web-spa-integration-tests/components/narrow-shell-render-tests.cs` — passed (3/3).
- `./bin/dev test tests/container-apps/web/web-spa-playwright-tests/narrow-shell-playwright-tests.cs` — passed (2/2; real Chromium at 360px and 1280px, including restored desktop outside-click menu dismissal and Agent links navigation).
- `./bin/dev lint-skills` — passed (11/11 skills + eval.yaml).
- `./bin/dev check-version` — passed (`2.0.0-beta.35` is 1 prerelease increment ahead of published `2.0.0-beta.34`).
- `./bin/dev template-smoke --matrix` — `SmokeDefault`, `SmokeNoApi`, `SmokeNoWeb`, `SmokeNoGrpc`, `SmokeNoYarp`, and `SmokeWebOnly` passed; `SmokeNoPostgres` flagged pre-existing missing `!postgres` exclude for `feedback-list-dirty-tests.cs` in `.template.config/template.json`, fixed and re-verified with `./bin/dev template-smoke --variant SmokeNoPostgres` (passed: 0 warnings / 0 errors; 410/410 `web-jaribu-tests`, 9/9 `api-jaribu-tests`, 18/18 `timewarp-testing-tests`).
- `ganda repo audit` — passed (44 passed, 0 failed, 0 warnings).

### How to validate

- **Smoke:** Run `./bin/dev build`, then `./bin/dev test tests/analyzers/timewarp-architecture-sourcegenerator-tests/page-source-generator-nav-tests.cs tests/container-apps/web/web-spa-integration-tests/features/application/navigation-destinations-tests.cs tests/container-apps/web/web-spa-playwright-tests/narrow-shell-playwright-tests.cs` (in-proc host, no Aspire AppHost).
- **Expect:** Build passes with 0 warnings / 0 errors; all generator diagnostic tests (`TWE016`–`TWE020`) pass; `NavMenu` renders only `Sidebar` groups (`Home`, `Admin`, `Demos`, `Developer`, `External`) while `Profile` renders `Profile`, `Settings`, `Agent links`, `Feedback` in order above `Switch theme`/`Sign out` when signed in and only `Switch theme`/`Sign-in` when signed out; Ctrl-K and agent `site_map`/`navigate` still list all navigable pages across both placements.

## Review

- Round 1: Blocked — open M1, M2, M3, M4, M5, M6, M7
- Round 2: Done
## Notes

Do not run this worktree's Aspire AppHost. Worktree AppHosts share user secrets, and a worker
run rewrote the local postgres password before. Use the page-test host or a Playwright test
file. If the evidence gate needs a running app, stop and say so in `## Notes`.

## Resume note

2026-12-02

```text
Do not walk 556 alone. Steven asked on 2026-12-02 for 556, 557 and 558 to run as one set. Launch with: ganda task work-set --ids 556,557,558 --into feature/typed-nav-placements --profile implementer-antigravity --model gemini-4-neon-high --review-profile reviewer-claude. No --no-merge: the launch request authorizes the final merge of the master PR. Detach and wait on the pid as the global prefs describe.
```
