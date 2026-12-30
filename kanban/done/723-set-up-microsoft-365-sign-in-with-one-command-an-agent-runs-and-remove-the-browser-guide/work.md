## Session

Implementation under ganda task work 723. Resumed 2026-12-30 for host-specific instructions, sync, credential reuse and evidence coverage.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-30T15:16:34Z
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-30T15:17:30Z
- Evidence gate: parked at the evidence gate: 7 of 7 changed UI files are not covered yet: missing source/container-apps/web/projects/web-spa/features/admin/site-settings/pages/AuthenticationPage.razor (evidence/authentication-page.png), missing source/container-apps/web/projects/web-spa/features/admin/site-settings/pages/MicrosoftSetupPage.razor (evidence/microsoft-setup-page.png), missing source/container-apps/web/projects/web-spa/features/admin/site-settings/pages/SetupPage.razor (evidence/setup-page.png), missing source/container-apps/web/projects/web-spa/features/application/pages/SettingsPage.razor (evidence/settings-page.png), missing tests/container-apps/web/web-spa-integration-tests/features/application/page-registry-tests.cs (evidence/page-registry-tests.png)
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-30T15:48:48Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 79654253-071d-4aab-9357-9c73a5e01971, max-turns 200, artifacts verdict.json — 2026-12-30T15:53:49Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-30T16:21:05Z
- Implement oracle: implement-fix-3 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-30T16:30:02Z
- Implement oracle: implement-fix-4 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-30T16:42:51Z

## Goal (implementer restatement)

Set up Microsoft 365 sign-in with one command an agent runs, and remove the browser guide

### Description

Setting up Microsoft 365 sign-in for a deployed app should be: an administrator copies one text
from `/admin/microsoft-365`, gives it to their agent, reads the planned changes and says yes.

Today the page explains the work instead of doing it. The browser guide from 666 and 667 can only
start after somebody has made and configured a second registration by hand. The command
(`dev entra setup`) handles local development only: it always adds localhost callbacks, writes the
settings to the Web.Server user secrets, and never touches the AppHost parameters a deploy reads.

On 2026-12-30 the sign-in of a deployed app was set up with a few `az` calls and one deploy:

1. Create a registration for that site, with `{origin}/signin-oidc` as its only callback.
2. Create its service principal.
3. Add a client secret and pipe it into the AppHost user secrets. Nothing prints it.
4. Store the client id, tenant id and public origin as AppHost parameters.
5. `dev deploy`.

Steven, about the page: "We want this to be all agent instructions... Can we make this easier
somehow in the timewarp-architecture template?" He approved this replacement and the removal of
the browser guide.

### Propagation

required

### Requirements

### One command for a deployed site

- `dev entra setup` gets a deployed mode, for example `--target aca-neon --public-origin https://…`. Pick the option names that fit `dev deploy`. Local setup stays the default and keeps working.
- It works on its own registration, named for the app and separate from the development one, with only that site's callback. It never adds localhost callbacks to it and never changes the Web.Server user secrets.
- It finds or creates the registration and its service principal, adds a secret only when one is needed, and stores `entra-client-id`, `entra-tenant-id`, `entra-public-origin` and `entra-client-secret` where `dev deploy` reads them.
- The secret is never printed, logged, or put on a command line. Pass it through standard input, also to `dotnet user-secrets`. Name the credential and print its end date.
- New registrations accept the home organization only or any organization, as the operator chooses. The plan says which. An existing registration's audience changes only with approval.
- Running it again changes nothing. With a new `--public-origin` it adds the new callback, keeps the old one, and updates the stored origin, so a move to another address is the same command.
- Optional: add the directory sync permission (`User.Read.All`, application). Consent is a grant over the whole organization, so a person gives it: print the exact consent link and stop there.

### Safe for an agent to run

- Without `--yes` it reads, prints the complete plan (tenant, registration, callback, audience, permission, credential, stored settings) and changes nothing. With `--yes` it applies that plan. It never waits for typed input when its input is not a terminal.
- It refuses, with the command that fixes it, when `az` is missing or signed in to another tenant, when the account may not create registrations, and when several registrations match.
- Interrupted halfway, a second run continues. It never leaves a second registration or a pile of unused credentials.
- A check command, for example `dev entra status --target aca-neon`, compares the registration, the stored settings and the running site, and names each difference. It needs no write permission.

### The page

- `/admin/microsoft-365` shows the current settings, as now, in one card: sign-in address, home organization, accepted organizations, and whether sign-in works or what is missing.
- A second card has one button, **Copy instructions for your agent**, and shows the text it copies. Reuse the copy action of the Agent links page.
- The server writes the text for this instance: its public origin, whether it is a first setup, a change of address or a repair, the exact commands in order, which command shows the plan, that the agent shows the plan and waits for a yes before `--yes`, the deploy, and the check at the end. It holds no secret. It says what only a person can do: `az login`, and the consent link.
- The origin comes from trusted configuration, never from the request's host header. When it is not configured, the text tells the agent to ask for it.
- After setup, tell the administrator what comes next: link their own Microsoft account in Settings, and that new people still cannot create an account unless they allow it.
- When another organization is accepted but the confirmation on Authentication is still off, say so here, on the Setup checklist and on the link screen, with a link to that checkbox. Today a person gets a bare Microsoft error (AADSTS50020).

### Remove

- The browser guide and what only it uses: the discover, plan, apply and cancel steps, the provisioning client and its settings, the journal and the managed configuration that overrides deployment settings, their endpoints, contracts, tests and guides. `/admin/entra-provisioning` may go too.
- Before removing the override, check that no running app depends on it. An app started with a leftover journal ignores it, starts normally and logs one line saying the file can be deleted. Never delete it for the operator. `EntraProvisioning:*` settings that remain get the same line.
- Move 669, 673 and 677 to done with a short note that this task removed the guide they served, or to wherever this board keeps tasks that are no longer needed. Reduce 675 to what is still true after this change, or close it the same way.
- `skills/tw-deploy/references/entra-provisioning.md` becomes the short reference for the command. Remove `documentation/developer/guides/entra-provisioning.md` if nothing in it is left.

### Checklist

- Deployed mode, plan without `--yes`, apply, rerun, change of address, and check command
- Tests for each refusal, for an interrupted run, and that no output or argument holds the secret
- The page with status and copied instructions; the text tested for first setup, change of address and repair
- Missing confirmation shown on the three pages
- Browser guide removed, with its settings, endpoints, tests and documents
- A leftover journal does not stop or change an app
- Follow-up tasks 669, 673, 675 and 677 settled
- Screenshots of the page: not configured, working, and something missing, light and dark

### Out of scope

- Live changes to any Microsoft tenant. Use the existing deterministic Graph and `az` fixtures.
- Release-workflow deploys. Their repository variables stay documented in `release-deploy.md`.
- Cutting a release.

### Resume requirements

Keep the command and removal.

1. The copied instructions must fit the running app. `GetSiteSettings.Handler` hard-codes `--target aca-neon` in every text.
   - An app that runs in Development gets the local commands: `dev entra setup` without `--target` (with its configured public origin and tenant), its dry run first, then a restart and `dev entra status`. An app served locally behind its own HTTPS name is the first place this page is used.
   - A deployed app gets the target it was deployed with. Let the AppHost pass its publish target to web-server and read it from configuration. When it is not known, the text tells the agent to ask.
   - `--target aca` works like `aca-neon`: both have the same `web-server` container app. Other targets are refused with a message that says so, and the page then says what to do instead of showing a command that is refused.
   - Move the text out of the settings handler into a type of its own, with tests for: local, deployed first setup, change of address, repair, origin unknown.

2. Directory sync. In the first live use, **Read people** failed with "Graph permission is missing" and nothing said how to add it.
   - The text says: ask me whether I want directory sync, and if yes add `--sync` to both setup commands.
   - Where Directory sync shows that error, link to the page with the instructions.
   - The printed consent link goes to `/adminconsent` without a redirect, which returns the administrator to the app's `/signin-oidc` and an error page. Print the registration's API permissions page in the Entra admin center instead, and the `az ad app permission admin-consent --id <client id>` command as the other way. A person does either one; the agent does not run it. Give the page's own consent link the same check.

3. A site that was set up by hand has a stored client id and secret but no `EntraSetup:*` values. The first run on it must reuse that registration and leave a working site. Name in the plan every other credential on the registration, with its end date, so a person can remove an old one. Never delete a credential this command did not make. Add a test.

4. The page. `Copy instructions for your agent` is stretched over the whole card; give it its natural width like the other buttons. Show the copied text in one code block that keeps its line breaks and scrolls or wraps on a narrow screen, not as spaced paragraphs, so that the commands are recognizable. Copied and shown text stay identical.

5. Evidence gate: all 7 changed UI files are uncovered, because no line in `evidence/readme.md` has a `covers` clause. Add them, for example `covers MicrosoftSetupPage` on an `/admin/microsoft-365` line, `covers AuthenticationPage`, `covers SetupPage`, `covers SettingsPage`, `covers page-registry-tests`. A clause may name only UI files this branch changed; one other name voids the clause. Take the page screenshots again after items 1 to 4, light and dark, plus one at 390 pixels wide, and check them yourself.

### Review round 2 goal (M10)

Require Policy(siteSettings, authenticationWiring).Offered in NeedsConfirmation in place of Microsoft365Wired.
Add a checklist test with entraSignInEnabled: false and acceptance Any that asserts microsoft-365-configured-not-offered is present and confirm-work-accounts is absent.

### Review round 3 goal (M11)

Add Rules.Offered to the work-account confirmation condition on the Authentication page.
Add a case beside Registration_Warning_Should_Follow_The_Organization_List with entraSignInEnabled false and acceptance Any, asserting that the 'Only home accounts can sign in' text is absent.

## Review round 1 fixes

- M1 and M4. Use automatic callbacks on direct localhost, accept Development HTTPS loopback addresses and ask for an audience only on first deployed setup.
- M2 and M3. Send the Graph cast query with count and eventual consistency. Select the status subscription with the deploy resolver.
- M5 and M6. Reject incompatible flags. Append renewals and track the pending credential by client and unique name separately from the committed key. One AppHost store holds one site.
- M7. Return Azure diagnostics except for credential reset. Give setup guidance for empty stores and missing registrations.
- M8 and M9. Carry a Graph permission flag through the directory response and use one confirmation predicate for the two mutually exclusive checklist rows.

## Deployment check before removal

Read-only inventory of the one accessible Azure subscription found one Web.Server deployment. Both active revisions (0% and 100% traffic) expose all four Authentication__Entra settings, no EntraProvisioning keys and no journal volume. No deployed Web.Server container was running locally. Independent installations outside this inventory cannot be inspected here. No tenant changes were made.

## Results

Administrators can copy Microsoft 365 instructions for local development, ACA or ACA with Neon from Admin → Microsoft 365 sign-in. Setup preserves manually configured registrations, lists credential expiry dates and supports renewal without removing the live key. Directory sync points to the instructions when Graph permission is missing and leaves consent to a tenant administrator. The deployed CLI plans by default, applies approved changes to a dedicated registration and AppHost settings, and checks active Azure Container Apps revisions. Address changes retain earlier callbacks. The browser guide and its managed override are gone. Setup, Microsoft 365 and Settings point to the Authentication confirmation when Microsoft 365 sign-in is offered and other organizations are allowed. Authentication hides the work-account confirmation while Microsoft 365 sign-in is off. Tasks 669, 673, 675 and 677 were closed as superseded.

### How to validate

Smoke with the deterministic Azure CLI fixture and AppHost store. Expect no mutations without approval, one registration and one named credential after recovery, no password in output or arguments, and a read-only status check that reports differing revision fields. The optional directory permission requires separate administrator consent. No live tenant writes or releases were performed.

Smoke the app with a local administrator passkey. Expect two cards on /admin/microsoft-365. Copy the displayed prompt and compare it with the code block. Expect a dry run, approval, apply, restart and status in Development. For aca and aca-neon expect the matching deploy command before status. Set Authentication to any organization without confirmation. Expect a warning on the setup checklist, the Microsoft 365 page and the account link screen. Follow the link to the checkbox. The origin comes from SiteMetadata:BaseUrl or Authentication:Entra:PublicOrigin. If neither is configured, expect automatic localhost callbacks in Development and a request for the HTTPS origin on a deployed site. Expect repairs and moves to omit `--audience`. Plan a renewal with `--new-secret` and verify the old key survives the deploy.

- `./bin/dev build` passed with zero errors and zero warnings.
- `./bin/dev test tests/tools/dev-cli-tests/deployed-entra-tests.cs source/container-apps/web/features/settings/assistant-setup-row-tests.cs tests/container-apps/web/web-spa-integration-tests/features/admin/microsoft-administration-render-tests.cs tests/container-apps/web/web-spa-integration-tests/features/application/page-registry-tests.cs tests/container-apps/web/web-spa-playwright-tests/authentication-page-playwright-tests.cs source/container-apps/web/features/settings/mark-authentication-setup-intended/mark-authentication-setup-intended-tests.cs tests/tools/dev-cli-tests/entra-setup-tests.cs` passed across seven files. The process received SIGTERM during the local CLI classes after deployed setup passed. Retried the six unfinished files together. Project files without a standalone guard ran through CLI class filters. Only the two settings runfiles have standalone guards.
  - `tests/tools/dev-cli-tests/deployed-entra-tests.cs` passed.
  - `tests/tools/dev-cli-tests/entra-setup-tests.cs` passed all 12 class selections.
  - `./bin/dev test source/container-apps/web/features/settings/assistant-setup-row-tests.cs` passed after correcting IDE0007 in the new test.
  - `tests/container-apps/web/web-spa-integration-tests/features/admin/microsoft-administration-render-tests.cs` passed.
  - `tests/container-apps/web/web-spa-integration-tests/features/application/page-registry-tests.cs` passed.
  - `tests/container-apps/web/web-spa-playwright-tests/authentication-page-playwright-tests.cs` passed.
  - `source/container-apps/web/features/settings/mark-authentication-setup-intended/mark-authentication-setup-intended-tests.cs` passed.
- `./bin/dev check-version` passed with 2.0.0-beta.52 after beta.51 was already published.
- `./bin/dev lint-skills` passed 17 skills and both eval specifications with the pinned Vally 0.19.0 on PATH.
- `./bin/dev run` could not bind the occupied Aspire dashboard port 22124. Playwright CLI used the Release Web.Server at https://localhost:51723 in Development with local service discovery, a virtual passkey and synthetic configuration. Each startup with obsolete settings and an invalid entra.state logged one warning, left its contents unchanged and used deployment wiring.
- Playwright CLI checked that all 745 characters on the configured Development page matched the clipboard. All 12 screenshots were inspected, including a 390-pixel viewport with 390-pixel document width. Directory preview used a simulated Graph denial. The consent link pointed to the fixture client’s API permissions.
- The installed CLI printed a complete ACA plan with closed stdin against fixture executables and refused compose. Local dry run and apply with `--sync` requested User.Read.All only on apply. The fixture verified stdin delivery and no password in output or arguments. No consent command ran. Deployment status compares the active revision settings and secret reference. It does not read a deployed secret value or attempt a live Microsoft login.
- `./bin/dev template-smoke` passed for SmokeDefault, the generated CLI build, standalone tests and all three generated Jaribu suites.
- `ganda repo audit --fix` passed with 49 checks, zero failures and five notices covering build settings, gitignore scope, the live task 722, workflow settings and written paths.

### Round 1 validation

Smoke the installed CLI with local `--yes`, local `--audience any` and deployed `--redirect-uri`. Expect exit 1 and a correction for each. All three passed with closed stdin. Use the deterministic fixture for Graph and Azure. Expect the cast to request eventual consistency and count, and status to use the deployment subscription. Apply A, renew A, apply B, then return to A. Expect no committed credential to be deleted.

- `./bin/dev build` passed with zero errors and warnings after fixing nullable assertions, the duplicate Forbidden check and array declaration style.
- `./bin/dev test tests/tools/dev-cli-tests/deployed-entra-tests.cs source/container-apps/web/features/settings/assistant-setup-row-tests.cs tests/container-apps/web/web-spa-integration-tests/features/admin/microsoft-administration-render-tests.cs` ran together. Retried the two files below after correcting the fixture's detection of metadata-only writes and the standalone declaration style.
  - `tests/tools/dev-cli-tests/deployed-entra-tests.cs` passed on retry through the project class filter. No standalone guard.
  - `source/container-apps/web/features/settings/assistant-setup-row-tests.cs` passed on retry as a standalone runfile.
  - `tests/container-apps/web/web-spa-integration-tests/features/admin/microsoft-administration-render-tests.cs` passed through the project class filter. No standalone guard.
- `./bin/dev lint-skills` passed with pinned Vally 0.19.0.
- `./bin/dev template-smoke` passed. SmokeDefault and its CLI built, all three standalone examples passed, and the generated suites passed 711 web, 14 API and 19 common tests.
- `ganda repo audit --fix` passed 50 checks with zero failures and four warnings for build settings, gitignore scope, workflow settings and written paths.
- Playwright CLI against the Release Development Web.Server with a virtual passkey and synthetic settings. Refreshed and inspected all twelve screenshots. The permission fixture sets PermissionMissing. The checklist warns about home-only access without claiming all organizations can sign in. The configured clipboard matched 745 displayed characters. At 390 pixels the document width remained 390. No live tenant operations.

### Round 2 validation (M10)

Smoke the checklist with an unconfirmed registration, a home tenant and Any organization selected. Disable Microsoft 365 sign-in. Expect the configured-but-off row and neither the home-only warning nor the any-organization claim. With sign-in enabled, expect the home-only warning until confirmation.

- `./bin/dev build` passed with zero errors and warnings.
- `./bin/dev test source/container-apps/web/features/settings/assistant-setup-row-tests.cs` passed, including the disabled and enabled cases.
- `ganda repo audit --fix` passed 50 checks with zero failures and four warnings for build settings, gitignore scope, workflow settings and written paths.

### Round 3 validation (M11)

Smoke /Admin/Authentication with a wired GUID tenant and an unconfirmed registration. Choose Any organization, clear Offer Microsoft 365 sign-in, then select it again. Expect the confirmation warning to disappear and return with the organization selection intact.

- `./bin/dev build` passed with zero errors and warnings after folding the new case into the existing controls matrix to meet TWA0038.
- `./bin/dev test tests/container-apps/web/web-spa-integration-tests/features/admin/authentication-page-draft-tests.cs` passed via the project class filter. This file has no standalone guard. The matrix checks the home-only warning with sign-in both disabled and enabled.
- Playwright CLI verified the off, on and off transitions and captured the disabled draft. Used the Release Development Web.Server with synthetic Entra settings and a virtual administrator passkey because Aspire port 22124 was occupied.
- `ganda repo audit --fix` passed 50 checks with zero failures and four warnings for build settings, gitignore scope, workflow settings and written paths.

### Browser evidence

- [/admin/microsoft-365 · 390-pixel layout](evidence/admin-microsoft-365-mobile.png)
- [/admin/directory-sync · simulated Graph permission error](evidence/admin-directory-sync.png)
- [/Admin/Authentication · sign-in off with no confirmation warning](evidence/admin-authentication.png)
- [/admin/microsoft-365 · unconfirmed external organizations and agent instructions](evidence/admin-microsoft-365-confirmation.png)
- [/admin/microsoft-365 · configured sign-in and agent instructions · dark](evidence/admin-microsoft-365-dark.png)
- [/admin/microsoft-365 · first setup and agent instructions · dark](evidence/admin-microsoft-365-first-dark.png)
- [/admin/microsoft-365 · first setup and agent instructions](evidence/admin-microsoft-365-first.png)
- [/admin/microsoft-365 · missing client secret with automatic localhost callbacks · dark](evidence/admin-microsoft-365-missing-dark.png)
- [/admin/microsoft-365 · missing client secret with automatic localhost callbacks](evidence/admin-microsoft-365-missing.png)
- [/admin/microsoft-365 · configured sign-in and agent instructions](evidence/admin-microsoft-365.png)
- [/Admin/Setup · non-dismissable confirmation checklist row](evidence/admin-setup.png)
- [/Settings · warning beside Link Microsoft 365](evidence/settings.png)

### Review disposition

Clean after four rounds. Effort 2, one axis (general).

| Severity | Open | Fixed | Wontfix |
|----------|------|-------|---------|
| bug | 0 | 8 | 0 |
| suggestion | 0 | 3 | 0 |
| nit | 0 | 0 | 0 |

M1 to M9 came from round 1, M10 from round 2 and M11 from round 3. Round 4 confirmed the M11 fix and raised nothing new. The framework is `review/review-framework.md` and the last round is `review/round-4/`.

## Review

- Round 1: Blocked — open M1, M2, M3, M4, M5, M6, M7, M8, M9
- Round 2: Blocked — open M10
- Round 3: Blocked — open M11
- Round 4: Done
