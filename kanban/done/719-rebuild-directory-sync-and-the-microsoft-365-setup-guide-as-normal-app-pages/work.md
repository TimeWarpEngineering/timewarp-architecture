## Session

Task 719 implementation, 2026-12-29.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-29T14:52:40Z
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-29T14:53:21Z
- Evidence gate: parked at the evidence gate: 5 of 10 changed UI files are not covered yet: missing source/container-apps/web/projects/web-spa/components/NavMenu.razor (evidence/nav-menu.png), missing source/container-apps/web/projects/web-spa/features/admin/site-settings/pages/DirectorySyncPage.razor (evidence/directory-sync-page.png), missing /admin/entra-provisioning?guide=plan (evidence/admin-entra-provisioning-guide-plan.png)
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-29T16:15:06Z
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-29T16:27:40Z
- Conflict: verify found origin/master (8dca54e66) conflicting in source/Directory.Build.props, source/container-apps/web/projects/web-server/web-server-open-api-excluded-routes.cs; implement merges that commit and resolves (try 1 of 2) — 2026-12-29T16:15:11Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 26fd3b25-396e-4e88-927d-3daeeaa30c99, max-turns 200, artifacts verdict.json — 2026-12-29T16:33:43Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-29T16:57:03Z
- Implement oracle: implement-fix-3 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-29T17:11:21Z
- Implement oracle: implement-fix-4 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-29T17:43:34Z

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


### Send-back 2026-12-29

#### 1. Directory sync is still not built like the pages beside it

The card asks for the conventions of the neighbouring pages (contracts, state actions). The HTML is gone, but the page still talks to a hand-written form endpoint through a JavaScript `fetch`, and one state action carries both features with string arguments: `ReadMicrosoft("", "preview")`, where an empty step means "directory".

- Make Directory sync a feature slice like `features/admin/principals`: one contract each for reading the page, reading people (preview) and applying, with the usual route, permission, validator, handler and typed state actions. Directory sync needs nothing that only a JavaScript call can do.
- Keep it closed to agent tokens and to the agent and command-palette catalogs, checked on the server: browser session with `settings.write` only.
- Writes keep protection against cross-site requests at least as strong as the other administrator writes have.
- Use types instead of strings for the group of a row (Lock, Unlock, New, Changed, Skipped) and for the changes. Do not join changes with line breaks and split them in the page.
- Give Directory sync and the setup guide a state each. An action on one must not clear the other.
- The setup guide may keep a browser request where its one-use cookie or the Microsoft round trip needs it. Give it typed steps, and say in the Design region why it is an exception.

#### 2. The pages are cramped and hard to scan

Compare with Principals and Authentication and use the same design system parts.

- Directory sync: the buttons touch the text above them; a person's email, reason and changes run together with the next group; the groups are bare `<details>` triangles. Give each group a clear heading with its count, and each person a row with the tick, name, email, details and reason visibly together. Three hundred people must be easy to scan.
- Run history shows `2026-12-29T08:20:00.0000000+00:00`. Show dates the way the other administrator pages do.
- Setup guide: it is walls of text with configuration keys. Show the current settings as labelled values (client, authority, home organization, accepted organizations, status), and put the one next step first with its button or instruction. Move the background text below it. Keep every fact.
- The menu highlights "Microsoft 365 sign-in" on `/admin/microsoft-365` but not on `/admin/entra-provisioning?guide=start`, which is the same page. Highlight it at both, or have one address with the other redirecting to it.

#### 3. The evidence gate

It wants every changed UI file covered and named exactly by its rule. It refused these: `NavMenu.razor` (nav-menu.png), `DirectorySyncPage.razor` (directory-sync-page.png) and the route `/admin/entra-provisioning?guide=plan` (admin-entra-provisioning-guide-plan.png), and two more it did not print.

- Save `nav-menu.png`, `directory-sync-page.png` and `microsoft-setup-page.png` under those names, plus a screenshot of the guide's plan step under the name above, with synthetic data.
- One readme line per file. In a `covers` clause, use plain names such as `NavMenu, DirectorySyncPage`, without file extensions and without text after them.
- Do not report Done until every changed .razor, .razor.cs, .razor.css and .ts file is covered by such a name.
- Retake all screenshots after part 2. Include the preview with a few hundred synthetic people, light, dark and 390 px.

#### Review round 2 follow-up

- M11. Apply availability when the site map renders, as NavMenu does, and test a late change to DirectorySyncAvailable.
- M12. Put the plan in its own Proposed changes section after Next step, keep every fact, label the values, show Yes or No, introduce the approval and retake microsoft-setup-page.png.

## Results

Directory sync and Microsoft 365 setup now use the app shell, registry, settings permission and separate state actions. Three generated session-only operations read directory history, preview people and apply selected keys. The two writes validate the browser antiforgery token. The site map updates when the server reports Directory sync availability after sign-in. The guide presents the next step above separate proposed changes and current settings and highlights both menu addresses. Sync keeps manual preview and apply, groups locks first and shows administrator names in history. The guide keeps delegated grants on the server and returns to the matching app step after authorization. Existing callers can still use the JSON protocol without `guide`. TWA0059 rejects whole HTML documents and HTML responses in server code.

### How to validate

- Smoke with a local administrator passkey and synthetic Microsoft 365 wiring. Open Directory sync and Microsoft 365 sign-in from Authentication and the Admin menu. Expect the same document, banner, breadcrumb and menu. Compare each with Principals at desktop width, in dark mode and at 390 px.
- Smoke with the synthetic 321-person preview. Expect one expanded lock ahead of 48 new, 12 changed and 260 skipped. Untick the lock and apply. Playwright intercepted the JSON POST and verified the preview revision, 60 selected keys and no lock key. No live tenant or Graph writes were used. Against the running app, invalid antiforgery tokens returned HTTP 400 on both POSTs. With a valid token an expired key returned “This preview expired. Read people again.”
- Smoke the guide with the simulated Microsoft callback. Expect a fresh settings check, one-use handle, antiforgery validation and refusal after a policy change. Check disabled setup and both read and write returns.
- `./bin/dev build` passed with zero errors and warnings.
- `./bin/dev test` ran the three send-back files together with TIMEWARP_TEST_PORT_BASE=38400 and DOTNET_PROCESSOR_COUNT=6 after the first invocation ended with signal 15 during compilation. All 20 tests passed. The analyzer, provisioning, draft and skill checks below are from the initial implementation. The three send-back project files have no standalone JARIBU_MULTI guard.
- `./bin/dev test tests/analyzers/timewarp-architecture-analyzers-tests/server-html-analyzer-tests.cs` passed.
- `./bin/dev test tests/container-apps/web/web-server-integration-tests/features/identity/directory-sync-tests.cs` passed (12 cases).
- `./bin/dev test tests/container-apps/web/web-server-integration-tests/features/identity/entra-provisioning-tests.cs` passed.
- `./bin/dev test tests/container-apps/web/web-spa-integration-tests/features/admin/authentication-page-draft-tests.cs` passed.
- `./bin/dev test tests/container-apps/web/web-spa-integration-tests/features/application/page-registry-tests.cs` passed (7 cases).
- `./bin/dev test tests/container-apps/web/web-spa-playwright-tests/authentication-page-playwright-tests.cs` passed (1 case).
- `./bin/dev test source/container-apps/web/features/hello/hello/hello-tests.cs` passed after adding the DirectorySync tag description to restore OpenAPI generation.
- `./bin/dev test source/container-apps/web/features/agent-links/agent-link-delegation-tests.cs` passed. All three directory operations must declare settings.write and the browser scheme alone. Other settings operations remain delegable.
- `./bin/dev test tests/container-apps/web/web-server-integration-tests/open-api-root-tags-tests.cs` passed.
- `./bin/dev test tests/container-apps/web/web-server-integration-tests/open-api-operation-names-tests.cs` passed.
- `./bin/dev check-version` passed after advancing the shared source version from beta.49 to beta.51 because beta.50 was published during the walk. The default branch changed the same line to beta.50. No release was cut.
- `./bin/dev template-smoke` passed the default generated app build and 701 web, 14 API and 19 common tests.
- `./bin/dev lint-skills` passed all 17 skills and both eval files using Vally 0.19.0 from the installed Node 26.15.0 bin directory.
- `ganda repo audit --fix` reported 49 passed, zero failures and five warnings (build-settings, gitignore-scope, workflow-settings, written-paths and an informational kanban-landed entry for the live task 674 walk).
- `./bin/dev run` could not bind Aspire dashboard port 22124. Playwright CLI used the Release web-server DLL in Development at https://localhost:51729 with local service discovery, synthetic Entra settings and a virtual passkey. The guide link on Authentication set aria-current to page on the active Microsoft 365 menu item. All 24 PNGs have distinct contents, one evidence index entry and a link below.

#### Verify conflict resolution

Merged origin/master at 8dca54e66 into task 719. Kept the newer task evidence and beta.51. The exclusions now list the WebAuthn origins document alongside the Microsoft 365 GET and POST protocol endpoints. Directory sync uses generated operations.

- `./bin/dev build` passed with zero warnings and zero errors.
- `TIMEWARP_TEST_PORT_BASE=38400 DOTNET_PROCESSOR_COUNT=6 ./bin/dev test <files> --max-parallel 1` passed all seven groups in one call. These five project test files have no standalone JARIBU_MULTI guard.
- `tests/container-apps/web/web-server-integration-tests/open-api-served-route-coverage-tests.cs` passed.
- `tests/container-apps/web/web-server-integration-tests/open-api-discovery-coverage-tests.cs` passed.
- `tests/container-apps/web/web-server-integration-tests/features/identity/passkey-host-selection-tests.cs` passed.
- `tests/tools/dev-cli-tests/platform-pin-rules-tests.cs` passed.
- `tests/tools/dev-cli-tests/release-packages-tests.cs` passed.
- `./bin/dev check-version` passed for beta.51 against published beta.50.
- `ganda repo audit --fix` passed 49 checks with zero failures and five warnings (build-settings, gitignore-scope, workflow-settings, written-paths and the live task 674 kanban-landed notice).

#### Review round 1 fixes

- M1. TWA0059 follows conversions before testing the content type. Both typed and indexed response headers have regression cases.
- M2 and M6. The guide uses a typed next action, an explicit reconciliation flag and one step URL mapping. The render test caught a double-encoded ampersand in the challenge URL. The form now builds its query from the shared guide URL.
- M3 and M8. History batches distinct administrator IDs into one profile read. A failed lookup logs a warning and shows Unknown administrator while preserving the committed result. Removed the unused failure flag and message.
- M4, M5, M9 and M10. Action buttons fit their labels, preview rows align, groups have a stable order after locks and history uses UTC. Authentication places both links inside Microsoft 365.
- M7. Navigation checks the current offer for the menu, site map, palette and agent. The menu applies the shared filter when it renders so changes after sign-in or a settings save take effect.
- `DOTNET_PROCESSOR_COUNT=6 ./bin/dev build` passed with zero warnings and zero errors after correcting analyzer diagnostics and the form URL.
- `TIMEWARP_TEST_PORT_BASE=38400 DOTNET_PROCESSOR_COUNT=6 ./bin/dev test <files> --max-parallel 1` ran the six project test files together. None has a standalone JARIBU_MULTI guard. The navigation fixture and global imports compile with the SPA test project.
- `tests/analyzers/timewarp-architecture-analyzers-tests/server-html-analyzer-tests.cs` passed.
- `tests/container-apps/web/web-server-integration-tests/features/identity/directory-sync-tests.cs` passed, including a profile timeout after apply.
- `tests/container-apps/web/web-server-integration-tests/features/identity/entra-provisioning-tests.cs` passed, including the refused browser challenge redirect.
- `tests/container-apps/web/web-spa-integration-tests/features/admin/microsoft-administration-render-tests.cs` passed on a targeted rerun after fixing the challenge URL. Covers discovery, approval, apply, recovery, mixed preview ordering and UTC history.
- `tests/container-apps/web/web-spa-integration-tests/features/application/navigation-destinations-tests.cs` passed for configured and unconfigured administrators.
- `tests/container-apps/web/web-spa-playwright-tests/authentication-page-playwright-tests.cs` passed.
- Smoke with Playwright CLI against the Development Release web server at https://localhost:51729 using the local virtual administrator passkey. Expect natural button widths, room above preview dividers and UTC history. Retook all 24 linked screenshots, including the 321-person preview in light, dark and 390 px views. Verified 24 distinct PNGs with one index entry and a results link each. The intercepted apply sent 60 selected keys and excluded the unticked lock. Invalid tokens returned 400 and a stale preview returned the recovery notice. No live Graph writes.

- With a synthetic approval and expired response, the browser posted confirm, the approved revision and the antiforgery token to `?guide=start&challenge=true` and followed the simulated redirect to `?guide=expired`. A disabled provisioning client shows its setup instruction there.

- `ganda repo audit --fix` passed 49 checks with zero failures and five warnings (build-settings, gitignore-scope, workflow-settings, written-paths and the live task 674 kanban-landed notice).

#### Review round 2 fixes

- M11. The site map caches policy results and filters each group against current availability at render time, omitting empty groups.
- M12. The approval prompt directs the administrator to Proposed changes, with labelled values including Yes or No for each write. Current settings follow separately.
- `DOTNET_PROCESSOR_COUNT=6 ./bin/dev build` passed with zero warnings and errors after correcting two test identifiers.
- `TIMEWARP_TEST_PORT_BASE=38400 DOTNET_PROCESSOR_COUNT=6 ./bin/dev test <files> --max-parallel 1` ran these project tests together. Neither is a standalone JARIBU_MULTI runfile.
- `tests/container-apps/web/web-spa-integration-tests/features/application/site-map-page-tests.cs` passed, including availability changing after the first render.
- `tests/container-apps/web/web-spa-integration-tests/features/admin/microsoft-administration-render-tests.cs` passed on a targeted rerun after allowing scoped CSS attributes in the label and value assertions.
- Smoke with Playwright CLI and a virtual administrator passkey against the Release web server in Development on https://localhost:51729. Aspire dashboard port 22124 remained occupied. Open /SiteMap directly and refresh with the sign-in methods request delayed three seconds. Expect Directory sync under Admin on both visits. Both passed.
- Smoke with a synthetic confirmation response on the start route. Expect the approval prompt, upgrade details and separate settings. Confirmed both flags and no overflow at 390 px. Used a complete synthetic response after the initial intercepted request stalled. No live Graph calls.
- `ganda repo audit --fix` passed 49 checks with zero failures and five warnings (build-settings, gitignore-scope, kanban-landed for live task 674, workflow-settings and written-paths).

#### CI fix pass 4

[Integration run 52572382621](https://github.com/TimeWarpEngineering/timewarp-architecture/actions/runs/52572382621/job/162676358467) failed three command palette assertions. The fixture has no directory availability handler. The Microsoft 365 sign-in page now wins a name prefix match for administrators. Updated the tests without changing production ranking or permissions.

- Smoke the palette with and without settings write access. Expect Directory sync to stay hidden without configuration. Expect “Microsoft 365” to highlight setup for administrators and account linking for users who can link but cannot manage settings. Expect “link microsoft” to highlight account linking for administrators too.
- `./bin/dev build` passed with zero warnings and errors after correcting TWA0023 in the new assertion.
- `./bin/dev test tests/container-apps/web/web-spa-integration-tests/features/application/command-palette-tests.cs` passed all 51 command palette tests through the project runner. This file has no standalone JARIBU_MULTI guard.
- `ganda repo audit --fix` passed 50 checks with zero failures and four warnings (build-settings, gitignore-scope, workflow-settings and written-paths).

### Review disposition

- Round 1 at 92d3d206d, effort 3, roster `general`. Result: fix pass needed, 10 open findings (3 bugs, 4 suggestions, 3 nits), none fixed or wontfix yet. Findings: `review/round-1/`.
- The restatement matches the task and the 2026-12-29 send-back. No misread.
- One targeted check outside the worktree ran the built `ServerHtmlAnalyzer` on a four-line sample. It reported `Response.ContentType` and `Results.Content`, and missed `Response.Headers.ContentType` and `Response.Headers["Content-Type"]` (M1). No build, test run or audit was run by the reviewer.
- Round 2 at bc3061cd9, effort 2, roster `general`, fix delta only. M1 to M10 are fixed. Result: fix pass needed, 2 open findings (1 bug M11, 1 suggestion M12), none wontfix. The reviewer ran no build, test, audit or targeted command.
- Round 3 at ae2f85bc4, effort 2, roster `general`, fix delta only. M11 and M12 are fixed and there are no new findings. Final counts: 4 bugs, 5 suggestions and 3 nits, all fixed, 0 open, 0 wontfix. Disposition: `clean`. Framework: `review/review-framework.md`. Last merged round: `review/round-3/merged.md`. The reviewer ran no build, test, audit or targeted command.
- Round 4 at 8a04c2b59, effort 1, roster `general`, CI fix delta only (command palette tests). The three updated cases are the three that failed in run 52572382621, and the changed expectations follow from the two new registry pages. No new findings. Final counts unchanged: 12 fixed, 0 open, 0 wontfix. Disposition: `clean`. Last merged round: `review/round-4/merged.md`. CI had not yet run on the fix when this was written. The reviewer ran no build, test, audit or targeted command.

### Browser evidence

- `/SiteMap` [site map after refresh](evidence/site-map-page.png)
- `/admin/directory-sync` [admin-directory-sync](evidence/admin-directory-sync.png) [dark](evidence/admin-directory-sync-dark.png) [390 px](evidence/admin-directory-sync-narrow.png)
- `/admin/directory-sync` [directory-preview](evidence/directory-preview.png) [dark](evidence/directory-preview-dark.png) [390 px](evidence/directory-preview-narrow.png)
- `/Admin/Authentication` [admin-authentication](evidence/admin-authentication.png) [dark](evidence/admin-authentication-dark.png) [390 px](evidence/admin-authentication-narrow.png)
- `/Admin/Principals` [admin-principals](evidence/admin-principals.png) [dark](evidence/admin-principals-dark.png) [390 px](evidence/admin-principals-narrow.png)
- `/admin/entra-provisioning?guide=start` [admin-entra-provisioning](evidence/admin-entra-provisioning.png) [dark](evidence/admin-entra-provisioning-dark.png) [390 px](evidence/admin-entra-provisioning-narrow.png)
- `/admin/microsoft-365` [admin-microsoft-365](evidence/admin-microsoft-365.png)
- `/admin/entra-provisioning?guide=start` [admin-entra-provisioning-guide-start](evidence/admin-entra-provisioning-guide-start.png)
- `/admin/entra-provisioning?guide=plan` [admin-entra-provisioning-guide-plan](evidence/admin-entra-provisioning-guide-plan.png)
- `/Admin/Authentication` [authentication-page](evidence/authentication-page.png)
- `/Admin/Authentication` [entra-provisioning-link](evidence/entra-provisioning-link.png)
- `/admin/directory-sync` [nav-menu](evidence/nav-menu.png)
- `/admin/directory-sync` [directory-sync-page](evidence/directory-sync-page.png)
- `/admin/entra-provisioning?guide=start` [microsoft-setup-page](evidence/microsoft-setup-page.png)
- `/admin/entra-provisioning?guide=start` [microsoft-administration](evidence/microsoft-administration.png)

## Review

- Round 1: Blocked — open M1, M2, M3, M4, M5, M6, M7, M8, M9, M10
- Round 2: Blocked — open M11, M12
- Round 3: Done
- Round 4: Done
