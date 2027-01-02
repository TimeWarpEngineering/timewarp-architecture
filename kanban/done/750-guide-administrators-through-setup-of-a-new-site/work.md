## Session

- Implementation: task 750 (2027-01-02)
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2027-01-02T13:56:48Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session a7394fd3-0877-448d-a15b-359d03923c65, max-turns 120, artifacts verdict.json — 2027-01-02T14:00:41Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2027-01-02T14:21:47Z

## Goal (implementer restatement)

An administrator spinning up a new site needs to know what to do next, why each decision matters and how to verify it. Replace the flat list at /Admin/Setup with a guided, resumable walkthrough. This request supersedes the checklist-only direction in 615. Preserve the working checks and admin editors from 554, 615, 635 and 667.
- Make Setup easy to find after the first administrator signs in and on later visits. Show the site name, progress, current step, remaining required actions and a clear primary action. Reopening a configured instance should show its actual state. Keep task 746's login and account naming work separate.
- Walk through administrator readiness, site identity and branding, access and registration (passkeys and Microsoft 365), email delivery, the AI assistant, organizations and directory sync where available, then a review with Finish. Explain each choice in plain language. Adapt to the features actually present in the generated app. Provide concrete guidance for deployment-owned settings.
- Extend the server's setup catalog so a feature can contribute a stable step, applicability, current state, required decisions and links. Reuse existing settings, checks and permissions. Include a basic email step linking authorized users to /Admin/Mail. Task 751 owns provider configuration, test outcomes and the connection to Mail Explorer. This walkthrough must function before 751 or 752 lands.
- Provide Back, Next, Skip for optional decisions, and Test where supported. Preserve progress across reloads, signing back in and visits to existing editors. Return to the right step, recompute readiness after changes and reopen affected items on drift. Keep completed steps reviewable. Handle unsaved edits and failed saves.
- Preserve existing acknowledgements only while their condition holds. Name the actual consequence of each control, including disabling AI. Never silently change a setting on navigation or mark a required failure complete. Retain settings.write and each destination's server-side authorization.
- Verify fresh and existing sites, optional features absent, skip/resume, stale settings, required failures, non-admin denial and successful completion. Exercise the browser flow on desktop and phone, keyboard navigation and focus. Supply the required UI evidence and generated-app smoke results in work.md.
Implement once in TimeWarp Architecture. Include TimeWarp Factory (timewarp-factory), CrunchIt and TimeWarp Financial in upgrade checks and handoff. Verify the generated app keeps its own branding, navigation, existing decisions and local features. Record any sync steps for existing instances. Leave downstream repositories and deployments untouched.

## Upgrade checks and handoff

TimeWarp Factory (timewarp-factory), CrunchIt and TimeWarp Financial should each take the Settings contract, handler, setup catalog, SPA state and both page changes together in their next template sync. Keep the instance's own BrandOptions, route registry, permission policies, custom setup entries and local editors. Reconcile the Settings entry with any customized post-sign-in page. Check that the existing Admin menu still has Setup first, a member cannot open it, and the header matches the deployed product. Check local steps and Mail against the installed routes, then check Directory sync with and without an offered, configured home organization.

No database migration or provider change is required. Retain the site-settings row including AuthenticationSetupIntendedItemIds. Compare the open decisions before and after sync, verify the bookmark survives reload for the same account and browser, and test a changed setting after Finish. A new device starts at administrator access and reads the shared decisions again. The no-Postgres template keeps its existing in-memory settings lifetime. No downstream checkout or deployment was changed.

## Results

Administrators can start or resume site setup from Settings and the Admin menu. The server describes the steps from live site settings and sign-in wiring. Setup links to the existing editors, explains deployment choices, and names the effect of turning off Ask. The walkthrough remembers the current step, skips and finished review per account in this browser. Finish checks the server again and stays unavailable while any required decision or validation is open. Existing acknowledgements remain tied to their conditions. Setup checks contributed steps against each destination’s navigation policy and uses the site’s brand for progress. The confirmation mentions Ask only when the choice turns it off.

### How to validate

**Smoke** — On an empty development site, register the first passkey, open Setup from Settings, press Enter on Next, skip branding, reload and visit Authentication. Return to Setup, review the remaining choices and try Finish. Resolve the required items, finish and reload. Turn Ask back on without a target, then revisit Setup. Repeat with a member.

**Expect** — The site name follows the deployed brand. The active step receives focus after navigation. Returning restores the editor's step and displays saved values. Skipped options appear in review without a settings write. Finish requires a fresh read with no outstanding actions. The missing chat target reopens AI. Members see no entry and the protected page returns 403.

- `./bin/dev build` passed with 0 warnings and 0 errors after correcting the CSS token and analyzer findings.
- `./bin/dev test source/container-apps/web/features/settings/assistant-setup-row-tests.cs` passed after the standalone style fix. Includes unwired and wired catalogs, disabled AI and the explicit turn-off label.
- `./bin/dev test tests/container-apps/web/web-spa-integration-tests/features/admin/setup-page-render-tests.cs` passed, including the registered local step and missing or unauthorized destinations.
- `./bin/dev test source/container-apps/web/features/settings/mark-authentication-setup-intended/mark-authentication-setup-intended-tests.cs` passed for fresh settings, acknowledgements, stale conditions and refusal of required rows.
- `./bin/dev test tests/container-apps/web/web-server-integration-tests/features/settings/authentication-setup-checklist-endpoint-tests.cs` passed, including member write denial.
- `./bin/dev test tests/container-apps/web/web-spa-integration-tests/features/admin/authentication-page-draft-tests.cs` passed for unsaved edits, version changes and saves.
- `./bin/dev test source/container-apps/web/features/settings/passkey-host-setup-row-tests.cs` passed for a required host failure that cannot be dismissed.
- The test lines identify files from grouped dev test invocations. The SPA and HTTP integration files run through their projects and have no standalone JARIBU_MULTI guard.
- `./bin/dev check-version` passed for 2.0.0-beta.56 against beta.55.
- Playwright CLI against the repository AppHost via `Postgres__UseDataVolume=false aspire run --isolated --non-interactive --apphost source/container-apps/aspire/projects/aspire-app-host/aspire-app-host.csproj` passed. Used isolated ports because the regular dev run ports were occupied. Chromium at 1440 and 390 pixels showed all seven applicable steps. Enter focused the next heading, Back and Skip worked, and review retained skipped Mail across sign-out and passkey sign-in. Reload and an Authentication round trip restored Access. Three open choices blocked Finish. Resolving them and disabling Ask allowed Finish, which survived reload. Re-enabling Ask reopened AI. A simulated HTTP 409 showed the failure and kept Finish disabled. A second passkey account lacked the entry and received HTTP 403.
- [Settings entry](evidence/settings-page.png), [desktop Setup](evidence/setup-page.png), [phone resume](evidence/setup-phone.png), [finished review](evidence/setup-finished.png), [AI reopened](evidence/setup-drift.png) and [evidence index](evidence/readme.md).
- `./bin/dev template-smoke` passed on rerun, including the SmokeDefault generated CLI build, SmokeNoPostgres build and 20-file configuration-only rebrand. The first run exited 143 during the generated CLI check. Inspected Contoso.Shop (Northwind Traders) and SmokeDefault output for the BrandOptions binding, first Admin placement, Settings entry, registered editors and existing acknowledgement lookup.
- `ganda repo audit --fix` passed with 48 checks passed, 0 failed and 6 warnings. The package currency check could not resolve the latest TimeWarp.Mail release.

#### Round 1 fixes

- `./bin/dev build` passed with 0 warnings and 0 errors after aligning test identifiers with TWA0023.
- `./bin/dev test tests/container-apps/web/web-spa-integration-tests/features/admin/setup-page-render-tests.cs` passed all 11 tests through the integration project (no standalone guard). Adjusted the outcome assertion to check for the exact message among shell notifications. Covers the Roles policy, heading style, Back, Next, Skip, cross-scope resume, open decisions, changed versions, Finish, drift, failed reads, Retry and a passkey choice with Ask already off.

- Playwright CLI on the isolated Aspire AppHost above refreshed all five linked screenshots after credentials and navigation settled. Enter on Next focused SetupStep. Skip and reload at 390 pixels restored Access at 3 of 7. The finished review retained Directory sync at 7 of 7 after reload. Enabling Ask without a target reopened AI at 5 of 7 with “1 required action remaining”. In dark mode the computed progress accent matched the primary role (#55409c).
- During verification, a reload initially dropped Directory sync until Recheck. The server computes its applicability from Microsoft availability and directory configuration. Setup now uses that result immediately and applies every registered page policy through NavigationDestinations without waiting for the browser’s separate sign-in method list. The policy test covers this case alongside denied Mail and Roles and an absent editor.
- `ganda repo audit --fix` passed with 48 checks passed, 0 failed and 6 warnings, including the unresolved TimeWarp.Mail latest release.

#### Review disposition

- Disposition: clean after 2 rounds (effort 2, roster: general). M1–M8 are fixed: 1 bug, 4 suggestions and 3 nits. Nothing is open or wontfix, and round 2 raised no new findings.
- Records: `review/review-framework.md`, `review/round-1/merged.md` and `review/round-2/merged.md`.

## Revision notes

- Round 1 addressed M1–M8. The changes cover page policies, heading hierarchy, alignment, progress color, navigation and Finish tests, step documentation, the Ask outcome and refreshed evidence.

## Review

- Round 1: Blocked — open M1, M2, M3, M4, M5, M6, M7, M8
- Round 2: Done
