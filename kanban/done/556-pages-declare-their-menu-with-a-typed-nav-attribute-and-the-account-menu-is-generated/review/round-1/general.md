# Round 1 — general
**Date:** 2026-12-02
**Scope reviewed:** `git diff master...HEAD` on `task/556-pages-declare-their-menu-with-a-typed-nav` (head `c73e2c03a`): attributes, `PageSourceGenerator` (collector, nav collector, emitter, model, descriptors), web-spa pages, `NavMenu.razor`, `Profile.razor`, `NavigationDestinations`, `AgentSiteMap`, `nav-group.cs`, `tw-blazor-layout`, source-generator tests, SPA integration tests, Playwright tests, version pins, and the 22 evidence screenshots named in the review prompt (plus `home-360-drawer.png` and `counter-360-account-menu.png`).

## Summary

The change does what the task asks. `[Nav(NavGroup.X, Order = n)]`, `[NavGroupIn]` and `NavPlacement` live in `TimeWarp.Architecture.Attributes` and bind semantically. The generator emits `PageNavPlacement`, `PageNavGroup`, `NavGroups` and `ForPlacement`, and reports TWE016–TWE020. `NavMenu` reads Sidebar and SidebarBottom. `Profile.razor` reads Account through a State action. All 19 pages moved, and the in-group order matches the old global `NavOrder` sequence. The version and pins are bumped together. Risk is low.

The problems: one Playwright assertion was deleted with no reason given (the menu closing on an outside click). The generator hard-codes the `NavPlacement` values. Design-region rationale unrelated to this task was deleted. Coverage for a constant `Description` was lost. The matrix template smoke is not recorded even though the change adds `#if postgres` regions.

No misread: the `## Goal (implementer restatement)` matches the task's Requirements. Its additions (TWE020 for malformed arguments, `Title` on `[NavGroupIn]`) are allowed by the task's "names may change" clause and are explained in `## Results`.

## Issues

### Issue 1 — Severity: bug
- File: tests/container-apps/web/web-spa-playwright-tests/narrow-shell-playwright-tests.cs:298
- Description: Weakened check. On master the 1280px block ended with `await page.Locator("h1").ClickAsync(); await Assertions.Expect(desktopMenuList).ToBeHiddenAsync();`, which proves the account menu closes on an outside click. The diff deletes both lines and puts a "click Agent links navigates" assertion in their place. The new assertion is useful but does not cover outside-click dismissal. Neither the PR nor `## Results` says why the old check was removed.
- Suggestion: Keep the new navigation assertion and restore the outside-click check. One way: after the `home-1280-account-menu.png` screenshot, click `h1` and expect `desktopMenuList` hidden, then reopen the menu for the navigation click. If the check is no longer valid, say why in `## Results`.
- Status: open

### Issue 2 — Severity: suggestion
- File: source/analyzers/timewarp-architecture-analyzers/generators/page-nav-collector.cs:119
- Description: The generator hard-codes the `NavPlacement` enum, which lives in `timewarp-architecture-attributes/nav-placement.cs`. The collector accepts only `placementValue is < 0 or > 2`. `PageEmitter.PlacementLiteral` (page-emitter.cs:263) maps 0/1/2 to member names and silently falls back to `Sidebar` for any other value. The two must stay in step with the attributes enum, and nothing checks that (AGENTS.md: "When two things must agree, generate one from the other or add a build check"). Task 557, in the same work-set, adds `Footer`. If the generator is not updated too, a `[NavGroupIn(NavPlacement.Footer)]` group gets TWE020 with the wrong text ("missing [NavGroupIn(NavPlacement.…)]").
- Suggestion: Resolve the placement from the `[NavGroupIn]` TypedConstant's enum type. Validate it against that type's declared members, carry the member name in `PageNavModel`, and emit `global::…NavPlacement.<Member>`, or emit a cast `(global::…NavPlacement)n`. Either way nothing is hard-coded. Give an out-of-range placement its own TWE020 text, separate from "missing [NavGroupIn]".
- Status: open

### Issue 3 — Severity: suggestion
- File: source/analyzers/timewarp-architecture-analyzers/generators/page-source-generator.cs:45
- Description: The Design region rewrite deleted rationale that has nothing to do with `[Nav]` and is not recorded anywhere else in the repo (checked with `rg` over `source/analyzers` and `skills`). Deleted: why stacked `[Page]` was rejected (each copy could carry its own Policy/Navigable). The TWE010 shape rules (case-insensitive, token-name-free; catch-all, optional and parameterized-constraint tokens compare as literal text; distinct hand-written `[Route]` aliases stay legal). Why an alias-only token still gets a `[Parameter]` property (Blazor cannot bind a route value that has no matching property). Why a held Diagnostic/Location broke incremental caching ("every edit re-ran every step", "pages.Collect() would keep all of them alive"). Only the NavGroup/NavOrder/NavPlacement paragraph had to change for this task.
- Suggestion: Restore the deleted multi-route, TWE010 and incremental-caching sentences word for word. Change only the menu-metadata paragraph that task 556 replaces.
- Status: open

### Issue 4 — Severity: suggestion
- File: tests/analyzers/timewarp-architecture-sourcegenerator-tests/page-source-generator-registry-tests.cs:76
- Description: `Should_Read_NavGroup_And_Description_From_Constants` was deleted along with the old `NavGroup` properties. That test was also the only coverage for a `Description` taken from a `const string` field. `Description` behavior is unchanged by this task, and no remaining source-generator test uses a non-literal `Description` (`rg 'Description = [A-Za-z]'` finds none). The const-`Order` case on `[Nav]` (`Order = Orders.Roles`) is not tested either.
- Suggestion: Add a registry test that reads `Description` from a const field and `[Nav(..., Order = SomeConst)]` from a const field, and asserts both in the emitted registry text.
- Status: open

### Issue 5 — Severity: suggestion
- File: kanban/in-progress/556-pages-declare-their-menu-with-a-typed-nav-attribute-and-the-account-menu-is-generated/task.md (`### Gates`)
- Description: The gate record runs `./bin/dev template-smoke` (default variant) only. The diff adds new `#if postgres` / `#else` / `#endif` regions in `tests/container-apps/web/web-spa-integration-tests/features/application/navigation-destinations-test-fixture.cs` (`AccountRoutes`) and `tests/container-apps/web/web-spa-playwright-tests/narrow-shell-playwright-tests.cs` (phone and desktop menu label lists). AGENTS.md says to add `--matrix` for `#if flag` changes. The postgres-off branches (`["Profile", "Settings", "Agent links", …]`) are never compiled or run by the recorded gates.
- Suggestion: Run `./bin/dev template-smoke --matrix` (or at least the postgres-off variant) and record the result under `### Gates`. If it was skipped on purpose, say why.
- Status: open

### Issue 6 — Severity: nit
- File: tests/container-apps/web/web-spa-playwright-tests/narrow-shell-playwright-tests.cs:17
- Description: The Purpose and Design regions still describe only task 552. Line 17 says the test "verifies Profile, Settings, Switch theme (and toggling dark mode), and Sign out". The test now also checks the generated Account entries and their exact order (Agent links, Feedback under `#if postgres`), that the four pages are absent from the drawer and the 1280px sidebar, the desktop menu label list, and the Agent links navigation click.
- Suggestion: Update the Design region to name the task 556 assertions.
- Status: open

### Issue 7 — Severity: nit
- File: kanban/in-progress/556-pages-declare-their-menu-with-a-typed-nav-attribute-and-the-account-menu-is-generated/evidence/readme.md:1
- Description: Read as product pages, several screenshots show states the manifest does not mention. `weather-forecasts-page.png` shows an "Unhandled Error" banner. `superhero-page.png` shows a gRPC 405 banner (the in-process host runs no api or grpc server). `principals-page.png`, `roles-list-page.png`, `counter-page.png`, `services-page.png`, `test-page.png`, `design-system-page.png`, `claims-page.png`, `feedback-list-page.png` and `passkeys-page.png` were captured before the profile loaded (blank avatar, user card "Account"). `nav-menu.png` is scrolled, so Home and three of the four Developer items are out of view, yet the manifest calls it the expanded sidebar. None of this is caused by the diff, but someone reading the evidence cannot tell that.
- Suggestion: Add one line to `evidence/readme.md` saying the in-process host has no api or grpc backends (expected error banners on Weather and Superheros), and that some captures were taken before the profile loaded. Optionally recapture `nav-menu.png` with the sidebar scrolled to the top, or at a taller viewport.
- Status: open
