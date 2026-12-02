# Pages declare their menu with a typed Nav attribute and the account menu is generated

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

- [ ] `[Nav]`, app-owned `NavGroup`, and `NavPlacement` with Account; nav properties gone from `[Page]`
- [ ] Build errors for the four misuse cases, each with a generator test
- [ ] Every page moved to `[Nav]`; sidebar order and groups unchanged apart from the four moved pages
- [ ] Account menu generated from the registry; Profile, Settings, Agent links, Feedback in that order
- [ ] Those four are gone from the sidebar and the drawer and still in Ctrl-K and the agent site map
- [ ] Render or Playwright tests: signed in and signed out account menu, sidebar contents
- [ ] Design regions and `tw-blazor-layout` updated
- [ ] `dev build` 0 warnings 0 errors, `dev template-smoke`, `dev check-version`, `ganda repo audit`
- [ ] Evidence screenshots: sidebar and open account menu at 1280px and at 360px

## Session

- Created: 1b3df116-dfdf-4057-8b87-e407247d6cd9 (2026-12-02)

## Notes

Do not run this worktree's Aspire AppHost. Worktree AppHosts share user secrets, and a worker
run rewrote the local postgres password before. Use the page-test host or a Playwright test
file. If the evidence gate needs a running app, stop and say so in `## Notes`.

## Resume note

2026-12-02

```text
Do not walk 556 alone. Steven asked on 2026-12-02 for 556, 557 and 558 to run as one set. Launch with: ganda task work-set --ids 556,557,558 --into feature/typed-nav-placements --profile implementer-antigravity --model gemini-4-neon-high --review-profile reviewer-claude. No --no-merge: the launch request authorizes the final merge of the master PR. Detach and wait on the pid as the global prefs describe.
```
