## Session
- 2026-12-25 fix pass 4. Reconfirmed the goal and each item below against task.md. Investigating the served-route inventory failure in run 51734102089.
- 2026-12-25 fix pass 3. Reconfirmed the goal and checklist below. M8 and M9 cover Setup spacing and guide visibility.
- 2026-12-25 fix pass. Confirmed the goal and each item below against task.md. Addressing M1 through M7.

Task 667 implementer, 2026-12-24
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Blocked — 2026-12-24T00:26:07Z
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Blocked — 2026-12-25T04:26:45Z

- 2026-12-25 resume. Preserved the implementation and screenshots. No live access, tenant changes or runtime changes.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Blocked — 2026-12-25T05:07:57Z

- 2026-12-25. Verified the revised final checklist item against the live verification follow-up and AADSTS50020 notes. No further live access or configuration changes.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-25T05:15:39Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 1779955c-89e0-4025-8038-ac69fc4d8508, max-turns 120, artifacts verdict.json — 2026-12-25T05:18:42Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-25T05:33:21Z
- Implement oracle: implement-fix-3 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-25T05:42:34Z
- Implement oracle: implement-fix-4 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-25T06:10:30Z

## Goal (implementer restatement)

Give an Architecture administrator one browser flow to set up Microsoft 365 sign-in or upgrade an existing single-tenant registration to serve another organization. The same server-owned status and actions must be accessible during setup and later from Authentication. Configuration, Entra registration audience and SiteSettings acceptance must stay understandable and consistent.
- 666
- Link the Setup checklist to a guided flow and make that flow available from Admin Authentication. Reuse task 666 status, discovery, plan and apply actions in both entry points. Support first-time creation and existing registration upgrade without assuming Microsoft 365 sign-in is already available. Preserve ordinary CLI and existing single-tenant administration.
- Show the selected registration, verified or unknown audience, home tenant, active authority and configuration source, effective Restricted tenants, and drift or overrides. Explain the original AADSTS50020 case: Entra can reject sign-in before the local list is consulted. Let the administrator preview and explicitly approve exact changes, keeping the home tenant and the selected additional tenants without silently broadening acceptance.
- Surface missing provisioning client, tenant consent, administrator approval and failed readback as distinct, actionable states. Provide the external tenant-admin approval path and safe resume or recovery. Never request routine Graph write access for normal sign-in. Keep local passkey administrator access and redact credentials.
- Verify fresh creation and upgrade from both browser entry points with deterministic fixtures on a generated app. Cover failed and partial upgrade, denied permissions, configuration drift, and retry. The first live creation will be verified on the next actual generated app under task 669.
- Document the authorized in-place browser upgrade of the development app, the guide’s verified AzureADMultipleOrgs audience, and the operator’s report of successful native Crunchit sign-in after activation. Include the explanation of AADSTS50020 and sanitized evidence in work.md. Task 677 covers the remaining live checks.
SetupPage.razor currently links checklist items to their controls. AuthenticationPage.razor owns policy editing. Keep setup status shared with ongoing administration and use the existing SiteSettings policy for tenant acceptance.

## Approved scope on resume

The 2026-12-25 [resume note](task.md#resume-note) supersedes the original live requirement, the earlier blocker and the instruction to keep live verification open on 667.

- [x] Record the authorized browser upgrade in place and the guide’s verified AzureADMultipleOrgs audience.
- [x] Record the operator’s report of native Crunchit sign-in after activation.
- [x] Document why AADSTS50020 can occur before Restricted policy evaluation.

[Task 677](https://github.com/TimeWarpEngineering/timewarp-architecture/blob/master/kanban/to-do/677-verify-remaining-live-entra-checks-on-the-upgraded-development-app/task.md) owns runtime configuration restoration, registration identity, redirects and credentials, home plus Crunchit Restricted membership, native TimeWarp sign-in, third-tenant rejection, issuer validation, passkey recovery and tenant add/remove without restart. These are follow-up checks, not live passes here. Task 669 owns first live creation.

## Review

- Round 1: Blocked — open M1, M2, M3, M4, M5, M6, M7
- Round 2: Blocked — open M8, M9
- Round 3: Done
- Round 4: Done
## Notes

- M1 and M3. Preview and apply check the same password reconciliation evidence. The callback retains guide context during code exchange so consent failures and other authorization errors return distinct instructions without raw errors.
- M2 and M5. Setup always exposes the guide. Only Authentication reminds the administrator to save. Replaced the earlier captures with screenshots from the Playwright fixture after the checklist and enabled Save control loaded.
- M4, M6 and M7. Updated the deployment reference, added policy version, Any mode, callback, cancellation and recovery coverage, and replaced provider type names with readable labels.

The guide uses the existing SettingsWrite and local session checks, antiforgery token, delegated challenges, one-use grants and Graph reconciliation. Both pages submit a GET to the same server document. Save the desired Restricted tenants in Authentication before discovery. The guide checks the saved policy version again at approval and apply. It never writes SiteSettings or changes normal sign-in scopes.

The original AADSTS50020 failure occurs when a partner account reaches a single-tenant authority or registration. Entra rejects it before the application can evaluate the partner in Restricted. The synthetic directory test reproduces that sequence and checks issuer and acceptance behavior after activation.

At the first attempt, no explicit authorization for the in-place development registration change, approved provisioning client or interactive test accounts were supplied. No live registration, credentials, consent or policy were changed. The later authorized upgrade and reported Crunchit sign-in are recorded below.

## Results

Setup and Authentication now open the same Microsoft 365 guide. It shows the current wiring, source, registration audience and saved tenant policy, then asks the administrator to approve a specific creation or upgrade. It explains consent, access failures and recovery after partial changes. Existing CLI and single-tenant settings remain available. The administrator upgraded the existing registration in place and verified AzureADMultipleOrgs in the guide. The operator reported successful native Crunchit sign-in. Merging the guide does not restore runtime settings. Task 677 owns restoration and remaining live verification, and 669 owns first live creation.

Review disposition: clean after 4 rounds (effort 2, roster general). Nine findings, all fixed: 3 bugs (M1 to M3), 3 suggestions (M4 to M6) and 3 nits (M7 to M9). None open and none wontfix. Round 4 reviewed the fix for the served-route failure in CI run 51734102089 and raised nothing new. Trail: `review/review-framework.md` and `review/round-1/` through `review/round-4/`.

### How to validate

Fix pass 4. Smoke the served-route inventory against the web server. Expect GET and POST for `/admin/entra-provisioning` in `x-timewarp-excluded-routes`. Both entries now use the endpoint constant. CI run 51734102089 reported both methods missing.

- `./bin/dev build` passed with zero warnings and errors.
- `./bin/dev test tests/container-apps/web/web-server-integration-tests/open-api-served-route-coverage-tests.cs` passed. This is a project test without a standalone JARIBU_MULTI guard. The CLI selected `OpenApiDiscoveryCoverage_.WebServer_Given_`.
- `ganda repo audit --fix` passed all 46 checks with zero warnings.

Smoke with a local passkey administrator. Open the guide from [Setup](evidence/admin-setup.png) and [Authentication](evidence/admin-authentication.png). Expect [deployment guidance](evidence/admin-entra-provisioning.png) without a provisioning client. With a separate client, save Restricted tenants, discover, preview and explicitly approve the plan. Expect the same registration and redirects on upgrade, a verified organizational audience and restart instructions. Retry after an interrupted write and expect no duplicate application or password.

Fix pass 3 (M8 and M9). Expect a gap below the guide when the checklist loads. The guide is available before loading and stays visible after the last row clears. The Design region now describes both states.

- `./bin/dev build` passed with zero warnings and errors.
- `./bin/dev test tests/container-apps/web/web-spa-integration-tests/features/admin/setup-page-render-tests.cs tests/container-apps/web/web-spa-playwright-tests/authentication-page-playwright-tests.cs` passed both selections.
  - `setup-page-render-tests.cs` passed with guide assertions for an empty list and after dismissal. This project test file has no standalone JARIBU_MULTI guard.
  - `authentication-page-playwright-tests.cs` passed. The running app's Playwright fixture captured [Setup](evidence/admin-setup.png) with a visible gap above three rows.
- `ganda repo audit --fix` passed 46 checks with zero failures and warnings.

Earlier validation follows. The generated-app runs were from the initial implementation and were not repeated for this spacing fix.
- `./bin/dev test tests/container-apps/web/web-server-integration-tests/features/identity/entra-provisioning-tests.cs tests/container-apps/web/web-spa-playwright-tests/authentication-page-playwright-tests.cs` passed both selections together.
  - `entra-provisioning-tests.cs` passed after fixing the lost guide context on missing scope. Includes failed exchange, consent denial, stale policy, Any mode, cancellation and recovery through Restart required.
  - `authentication-page-playwright-tests.cs` passed and captured the [three screenshots](evidence/readme.md) from the running test app with a virtual passkey. The earlier standalone Aspire launch had a port conflict.
  - `directory-handler.cs` is the simulated Graph fixture exercised by the integration class. It has no standalone JARIBU_MULTI guard. CI runs the project.
- `./bin/dev lint-skills` passed all 17 skills and both evaluation files.
- `./bin/dev template-smoke` passed for SmokeDefault. The generated app needs its own CLI for its renamed solution. After self-install, its combined dev test run exited before test discovery with PAL_SEHException and a controller handshake failure. Ran both generated test assemblies sequentially with the same class filters.
- SmokeDefault `dotnet bin/Release/net11.0/web-server-integration-tests.dll --filter-class EntraProvisioning_Given_` passed 8/8. These tests exercise the shared browser form protocol against simulated OIDC and Graph including both creation and upgrade.
- SmokeDefault `dotnet bin/Release/net11.0/web-spa-playwright-tests.dll --filter-class AuthenticationPage_Given_Wasm` passed 1/1. Chromium covered navigation from each entry point and the missing-client state. The challenge and write tests use TestServer rather than an interactive Microsoft login.

## Previous blocker (superseded by the resume note)

2026-12-25: Restore the upgraded task's development Web.Server configuration and provide authorized interactive access to verify TimeWarp sign-in, third-tenant rejection, issuer validation, passkey recovery, registration preservation and Restricted tenant changes without restart.

## Live verification follow-up

- 2026-12-25. The authorized administrator used the browser guide to discover, preview, and apply the in-place upgrade. The guide showed the existing client, verified AzureADMultipleOrgs, and requested a restart. Discovery originally blocked because provisioning used localhost while the target's configured public origin was the dedicated HTTPS origin. Aligning the dedicated provisioning registration callbacks and runtime provisioning origin with the canonical public HTTPS origin cleared the conflict.
- Restarted the task's Web.Server with its protected managed state and existing Aspire service and database references. A read-only anonymous sign-in challenge returned the organizations authority, existing client, and canonical sign-in callback. The served WebAssembly asset matched the task build. The operator reported a successful native Crunchit sign-in after activation.
- The earlier instruction to leave the live checklist open is superseded. The recorded evidence does not cover every live acceptance criterion, including separate post-upgrade home sign-in, denied third tenant, live tenant add/remove, and post-upgrade passkey recovery.
- The local development run later returned to master. Its provisioning guide currently returns 404 and the anonymous challenge now redirects to a tenant-specific authority with the canonical callback. The managed journal and encrypted provisioning credential persist locally. The temporary credential expires 2026-12-31 at 15:48:25 UTC. The task's transient launch must be repeated for another upgraded browser test. Coordinate durable, Web.Server-scoped setup and activation with 673 and shared public origin resolution with 675.

## Scope correction

On 2026-12-25 the final checklist item was narrowed to the evidence Steven accepted. The remaining live checks are open in task 677. This resolves the earlier checklist blocker.
