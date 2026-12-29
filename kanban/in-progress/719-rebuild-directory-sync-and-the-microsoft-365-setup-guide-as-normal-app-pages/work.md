## Session

Task 719 implementation, 2026-12-29.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-29T14:52:40Z
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-29T14:53:21Z
- Evidence gate: parked at the evidence gate: 5 of 10 changed UI files are not covered yet: missing source/container-apps/web/projects/web-spa/components/NavMenu.razor (evidence/nav-menu.png), missing source/container-apps/web/projects/web-spa/features/admin/site-settings/pages/DirectorySyncPage.razor (evidence/directory-sync-page.png), missing /admin/entra-provisioning?guide=plan (evidence/admin-entra-provisioning-guide-plan.png)

## Goal (implementer restatement)

### Rebuild Directory sync and the Microsoft 365 setup guide as normal app pages

### Description

Two administrator pages are written as HTML strings in web-server instead of as pages of the
app. They show no banner, no menu, no breadcrumb and no account menu, and they carry their own
colors, buttons and spacing. Steven opened Directory sync on 2026-12-29 and saw a bare page.

| Page | Where the HTML is written |
|---|---|
| `/admin/directory-sync` (task 676) | `web-server/directory-sync/directory-page.cs` |
| `/admin/entra-provisioning?guide=…` (Microsoft 365 setup guide) | `web-server/entra-provisioning-guide.cs` |

These are the only two whole HTML pages that server code writes. Rebuild both in web-spa, the
way every other administrator page is built, and make the build refuse a third one.

What the pages do does not change. Their looks and their structure do.

### Propagation

required

### Requirements

#### Both pages

- They use the app shell (`TimeWarpPage`), the breadcrumb, the design system parts and tokens, and the theme the person chose. No page-local colors or button styles.
- They follow the conventions of the pages beside them: contracts, state actions, generated page registry and navigation, typed permissions, loading and error states. Compare with Principals and Authentication.
- Moving to and from them inside the app does not reload the app.
- Light, dark and a 390 pixel wide screen.

#### Directory sync

- The rules of task 676 stay: by hand only, nothing runs automatically, preview first, only ticked rows are applied, the preview key binds the choices to the administrator and tenant, a stale or expired preview is refused, two runs at once are refused, and the messages for missing consent, an expired secret and an incomplete read.
- It stays closed to agent tokens: a browser session with `settings.write` only, checked on the server for reading, preview and apply.
- The menu entry comes from the page registry like the others, and still appears only when directory sync is configured and Microsoft 365 sign-in is offered. Remove the special case in `NavMenu.razor`.
- The preview has to stay readable with a few hundred people: groups with counts, and the locks easy to find.
- Run history names the administrator who ran it, not only an account id.

#### Microsoft 365 setup guide

- The sign-in at Microsoft leaves the app and comes back through a form post. That part stays on the server with its present protections: the one-use handle, the fresh permission check, the saved policy version and the antiforgery check. After it, the person lands on the app page at the right step.
- No token and no secret reaches the browser.
- The JSON protocol without `guide` keeps working for its present callers.

#### So that it does not happen again

- A build error for a whole HTML page in server code: an HTML content type passed to a result or response, or a document string. The message says to make a page in web-spa. After this card there is no exception left, so add no exception list.

### Checklist

- Directory sync page in web-spa with its contracts, handlers and state
- Setup guide in web-spa; the server keeps only the sign-in round trip
- Delete `directory-page.cs`'s HTML, `entra-provisioning-guide.cs` and what only they used
- Remove the special menu entry in `NavMenu.razor`
- The analyzer, with tests, and its diagnostic in `AnalyzerReleases.Unshipped.md`
- Move the tests that read the HTML string to the contracts and the rendered pages; lose none of the cases
- Browser test: open each page from the menu and from Authentication, and assert that the banner and the menu are there
- Update `skills/tw-deploy/references/entra-provisioning.md`
- Screenshots of the whole browser window, light, dark and narrow, next to one of Principals for comparison


## Results

Directory sync and Microsoft 365 setup now use the app shell, registry, settings permission and browser state actions. Sync keeps manual preview and apply, groups locks first and shows administrator names in history. The guide keeps delegated grants on the server and returns to the matching app step after authorization. Existing callers can still use the JSON protocol without `guide`. TWA0059 rejects whole HTML documents and HTML responses in server code.

### How to validate

- Smoke with a local administrator passkey and synthetic Microsoft 365 wiring. Open Directory sync and Microsoft 365 sign-in from Authentication and the Admin menu. Expect the same document, banner, breadcrumb and menu. Compare each with Principals at desktop width, in dark mode and at 390 px.
- Smoke with the synthetic 321-person preview. Expect one expanded lock ahead of 48 new, 12 changed and 260 skipped. Untick the lock and apply. Playwright intercepted the POST and verified the preview revision, 60 selected keys and no lock key. No live tenant or Graph writes were used.
- Smoke the guide with the simulated Microsoft callback. Expect a fresh settings check, one-use handle, antiforgery validation and refusal after a policy change. Check disabled setup and both read and write returns.
- `./bin/dev build` passed with zero errors and warnings.
- `./bin/dev test` ran the changed files together and reran affected files after fixes. All are project tests without a standalone JARIBU_MULTI guard.
- `./bin/dev test tests/analyzers/timewarp-architecture-analyzers-tests/server-html-analyzer-tests.cs` passed.
- `./bin/dev test tests/container-apps/web/web-server-integration-tests/features/identity/directory-sync-tests.cs` passed.
- `./bin/dev test tests/container-apps/web/web-server-integration-tests/features/identity/entra-provisioning-tests.cs` passed.
- `./bin/dev test tests/container-apps/web/web-spa-integration-tests/features/admin/authentication-page-draft-tests.cs` passed.
- `./bin/dev test tests/container-apps/web/web-spa-integration-tests/features/application/page-registry-tests.cs` passed.
- `./bin/dev test tests/container-apps/web/web-spa-playwright-tests/authentication-page-playwright-tests.cs` passed.
- `./bin/dev check-version` passed.
- `./bin/dev template-smoke` passed the default generated app build and 701 web, 14 API and 19 common tests.
- `./bin/dev lint-skills` passed all 17 skills and both eval files using Vally 0.19.0 from the installed Node 26.15.0 bin directory.
- `ganda repo audit --fix` passed 50 checks with zero failures and four warnings (build-settings, gitignore-scope, workflow-settings and written-paths).
- `./bin/dev run` could not bind Aspire dashboard port 22124. Playwright CLI used the Release web-server DLL in Development at https://localhost:51719 with local service discovery, synthetic Entra settings and a virtual passkey. A transient WebAssembly download failure on the test host cleared on retry with TIMEWARP_TEST_PORT_BASE=37400.

### Browser evidence

- `/admin/directory-sync` [light](evidence/admin-directory-sync.png), [dark](evidence/admin-directory-sync-dark.png), [390 px](evidence/admin-directory-sync-narrow.png)
- `/admin/entra-provisioning?guide=start` [light](evidence/admin-entra-provisioning.png), [dark](evidence/admin-entra-provisioning-dark.png), [390 px](evidence/admin-entra-provisioning-narrow.png)
- `/Admin/Authentication` [light](evidence/admin-authentication.png), [dark](evidence/admin-authentication-dark.png), [390 px](evidence/admin-authentication-narrow.png)
- `/Admin/Principals` [light](evidence/admin-principals.png), [dark](evidence/admin-principals-dark.png), [390 px](evidence/admin-principals-narrow.png)
- `/admin/microsoft-365` [light](evidence/admin-microsoft-365.png)
- `/admin/directory-sync` [light](evidence/directory-preview.png)

## Blocked

2026-12-29: parked at the evidence gate: 5 of 10 changed UI files are not covered yet: missing source/container-apps/web/projects/web-spa/components/NavMenu.razor (evidence/nav-menu.png), missing source/container-apps/web/projects/web-spa/features/admin/site-settings/pages/DirectorySyncPage.razor (evidence/directory-sync-page.png), missing /admin/entra-provisioning?guide=plan (evidence/admin-entra-provisioning-guide-plan.png)
