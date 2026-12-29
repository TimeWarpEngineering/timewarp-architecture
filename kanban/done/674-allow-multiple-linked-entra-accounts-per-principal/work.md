## Session
- 2026-12-30 resumed PR #928 after task 719 merged.
- Fix pass 4 addresses the stale Entra challenge 401 expectation in CI run 52572788162.
- Fix pass 3 addresses round 2 M8–M12 and repeats the generated app smoke.
- Fix pass 2 addresses round 1 M1–M7, including a reloadable Settings confirmation, browser refusals, proof checks, account labels and evidence.
2026-12-29 · task 674 implementation
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-29T15:54:33Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 2758d678-1285-48bc-bc80-789ebb7a29e4, max-turns 120, artifacts verdict.json — 2026-12-29T15:58:52Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-29T16:19:27Z
- Implement oracle: implement-fix-3 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-29T17:13:36Z
- Implement oracle: implement-fix-4 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-29T17:44:39Z
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-29T18:27:20Z

## Goal (implementer restatement)
Let one person explicitly link more than one Microsoft 365 account to the same Architecture principal, including distinct accounts from one tenant and accounts from different accepted tenants. Each active account can sign in to the same principal with the same application roles and permissions. The Entra account is a sign-in credential. Architecture continues to own authorization and the local profile.
- Replace task 229's one-active-Entra-account restriction in the link and already-have-account paths. Preserve the canonical tenant ID and object ID pair and database uniqueness of each credential handle across principals. Existing credentials remain valid. Concurrent requests and repeated proof of the same already-linked account must leave one credential with the original owner.
- Require an authenticated local session and fresh Entra proof for every new link, with the existing challenge binding, issuer validation, and effective tenant policy. Never match or auto-link by email, name, or domain. An identity owned by a different principal must not be silently reassigned or trigger an unintended merge. Preserve the safeguards of the intentional merge flow and cover both principals' credential sets, including revoked, inactive, merged, or quarantined cases. Protect the caller against confusion about which Entra account they proved.
- List and distinguish each linked Microsoft 365 credential in the existing settings UI, with safe account and tenant labels and independent Link and Remove actions. Keep revocation per credential. Preserve the last-active-credential guard, revoked-handle reservation, and rejection of sign-in or reattachment with a revoked handle. Removing one account must leave other credentials usable.
- Ensure every linked account resolves to the same principal and application roles. Record the specific credential used in the existing sign-in and credential usage audit path without storing tokens. Apply current tenant policy to each new sign-in. Entra roles, groups, organization authorization and profile synchronization are outside this scope.
- Exercise both normal browser linking and sign-in with deterministic OIDC and persistence tests. Cover two identities in one tenant, two allowed tenants, equal object IDs from different tenants, matching email on distinct identities, disallowed tenant, invalid issuer, repeated and concurrent linking, identity already owned by another principal, intended merge safeguards, independent revocation, last credential and revoked-handle refusal. Verify the sign-in credential audit, identical principal permissions and UI labels. Run the applicable build, tests, audit and generated app smoke.
- Update shipped identity and account guidance and any current comments that rely on task 229's single-account rule. Explain that each link grants another sign-in path to the same local roles, profile and principal.
- Steven will test this by hand on the running development app with two real accounts from two different organizations. Both organizations are accepted. One of the two may already have signed in there and own a separate principal. Linking it must then lead to the intentional merge that exists today, with its safeguards, or to a message that says what to do. It must not be a dead end. Cover this case with a test, also when the caller already has another Microsoft 365 account linked.
- In Results, write the steps for that test in the order a person clicks them.
- Settings must make it easy to tell the linked accounts apart: account and organization, not only "Microsoft 365".
- Task 719 is running in another worktree. It rebuilds the Directory sync page and the Microsoft 365 setup guide and touches `NavMenu.razor`, `AuthenticationPage.razor`, `SignInState` and the entra-provisioning endpoints. Stay out of those unless this card needs them.
- Directory sync matches people by the linked tenant and object ID. Check that a principal with two linked accounts, one of them in the home organization, is still matched, updated and locked correctly, and that an account from another organization is never treated as a home directory person.
- Screenshots: save one for each changed page or component under the name the evidence rule gives, one readme line per file, plain names in a `covers` clause without file extensions.

Merge origin/master into the task branch and resolve. One file conflicts, `web-server-open-api-excluded-routes.cs`:
- keep master's version of the list (719 removed the two `DirectoryPage.Route` entries and changed the two provisioning entries to `MicrosoftAdministration.ProtocolPath`);
- add this task's one new line for `ConfirmEntraMergeEndpoint.RoutePath`.

Then check what a clean text merge does not show:
- 719 replaced `DirectoryPage` by the feature slice `features/admin/directory-sync` and changed `directory-sync-tests.cs`. Make sure this task's rule still holds there: a person with two linked accounts is matched by the home organization's account, and an account of another organization is never treated as a home directory person.
- 719 added TWA0059, which rejects HTML written in server code. The build has to pass with it.
- `Directory.Build.props` changed on both sides. Keep one version that is not released yet.

Run the build, the tests this task touches, the directory sync tests and the template smoke again. Change nothing else.

## Review

- Round 1: Blocked — open M1, M2, M3, M4, M5, M6, M7
- Round 2: Blocked — open M8, M9, M10, M11, M12
- Round 3: Done
- Round 4: Done
- Round 5: Done
## Notes

The unique database index on credential type and handle includes revoked credentials. No migration or backfill is needed. Microsoft account selection still uses select_account. The authorization code redirect uses a top-level GET so the local SameSite=Lax identity cookie reaches the callback. Link verifies the session against challenge state and keeps the original cookie. Normal sign-in stamps the exact credential via EntraSignInStamp and CredentialUsageRecorder.

A foreign active account now requires an explicit POST. The existing single-use parked claims store binds the decision to caller and owner, and bootstrap endpoints refuse merge tickets. The merge path checks policy and ownership again and uses AccountMerger for the actual transfer. Like bootstrap, confirmation expires after ten minutes and needs the same process to serve both requests.

The first targeted run exposed two failures. The first implementation returned a 200 merge prompt. The fix pass replaces that prompt with a redirect to Settings. The quarantine test now reloads the stored principal version before updating it.

## Results

Settings supports multiple Microsoft 365 accounts from one or more accepted organizations. Each row identifies its account and organization and can be unlinked separately. Each active credential signs in to the same local principal with its profile and roles. Linking an account that belongs to another principal now asks for explicit confirmation before transferring active credentials and retiring that principal.

The callback now redirects to Settings so refreshing the confirmation leaves the proof intact. The confirmation names the proved account, organization and account to keep. Link refusals show recovery steps. The server rechecks the sign-in switch and tenant policy on completion. Settings and Ask use account hints, and credential search includes organization names.

### How to validate

Smoke with two accepted organizations on the development app.

1. Sign in to the account to keep. Open **Settings** and note the short account fingerprint, profile and accessible pages.
2. Under **Microsoft 365**, click **Link Microsoft 365** and select the first organization’s account if it is not already listed.
3. Click **Link Microsoft 365** again. Select the second organization’s account in the Microsoft picker.
4. If that account already belongs to another principal, check the username, organization and retained fingerprint on **Merge accounts?**. Refresh twice and expect the same confirmation. Click **Cancel** and verify nothing changed. Repeat step 3 and click **Merge into my current account** only if you control both accounts and want their active sign-in methods and roles combined.
5. Expect both rows on **Settings**, each with its own organization, fingerprint, last use and **Unlink**. Sign out, click **Continue with Microsoft 365**, and choose each account in turn, signing out between attempts. Expect the same account fingerprint, local profile and access after each sign-in. Check that only the selected row’s last use advances.
6. With disposable accounts only, click **Unlink** on one row and confirm the named account. Expect the other sign-in to work, the revoked handle to refuse sign-in and reattachment, and the last active credential to have Unlink disabled.

7. Try linking the same account again. Expect Settings to explain that it is already linked. With a disposable locked owner, expect instructions to contact an administrator. After the ten-minute confirmation window, expect a prompt to click **Link Microsoft 365** again.

[Settings screenshot](evidence/settings-page.png), [merge confirmation](evidence/settings-merge.png), [locked account guidance](evidence/settings-locked.png) and [evidence notes](evidence/readme.md). The default Aspire port was occupied. Ran the repository AppHost via `aspire run --isolated` with randomized ports and an ephemeral Postgres database. Playwright CLI registered a virtual passkey. Two synthetic Microsoft 365 credentials were seeded in this database for the screenshot. Playwright confirmed Unlink named the selected account and organization, and the other account and Link remained available. PostgreSQL showed only the selected row revoked and rejected a duplicate insert for that handle. The real Microsoft picker remains a manual check.

For the updated screenshots I ran the isolated Aspire app with WebAssembly and a virtual passkey. I seeded two synthetic credentials and their organization labels in the isolated database. Playwright supplied a synthetic response for the merge preview GET only. Cancel returned to Settings. The real confirmation POST refused the synthetic proof and showed the expiry guidance. The locked screenshot uses the refusal URL. Unlink named the selected username, organization and fingerprint.

#### Gate results

- `./bin/dev build` passed with 0 errors and 0 warnings.
- `./bin/dev test <files below>` ran the project classes in one invocation. These are project files without standalone JARIBU_MULTI guards. The initial run passed 13 classes and failed 2. The focused rerun passed all five classes including the affected fixture users and OpenAPI route coverage. The two changed fixture files, entra-challenge-fixture.cs and credentials-spa-test-application.cs, declare no independent tests.
  - `tests/container-apps/web/web-server-integration-tests/features/identity/credential-availability-tests.cs` passed.
  - `tests/container-apps/web/web-server-integration-tests/features/identity/directory-sync-tests.cs` passed.
  - `tests/container-apps/web/web-server-integration-tests/features/identity/entra-challenge-link-tests.cs` passed in the focused rerun.
  - `tests/container-apps/web/web-server-integration-tests/features/identity/entra-oidc-handler-round-trip-tests.cs` passed.
  - `tests/container-apps/web/web-server-integration-tests/features/identity/entra-ticket-processor-last-used-tests.cs` passed.
  - `tests/container-apps/web/web-server-integration-tests/features/identity/entra-ticket-processor-link-tests.cs` passed in the focused rerun.
  - `tests/container-apps/web/web-server-integration-tests/features/identity/protected-page-deep-link-settings-tests.cs` passed.
  - `tests/container-apps/web/web-spa-integration-tests/features/identity/credential-availability-tests.cs` passed.
  - `tests/container-apps/web/web-server-integration-tests/features/identity/entra-challenge-bootstrap-tests.cs` passed in the focused rerun.
  - `tests/container-apps/web/web-server-integration-tests/features/identity/entra-challenge-rejection-tests.cs` passed in the focused rerun.
  - `tests/container-apps/web/web-server-integration-tests/features/identity/entra-ticket-processor-bootstrap-tests.cs` passed.
  - `tests/container-apps/web/web-infrastructure-tests/account-merge-tests.cs` passed.
  - `tests/libraries/timewarp-identity-tests/entra-account-store-tests.cs` passed.
  - `tests/container-apps/web/web-server-integration-tests/open-api-served-route-coverage-tests.cs` passed in the focused rerun.
- `./bin/dev template-smoke` passed. The default generated app built cleanly, standalone checks passed, and the generated Jaribu suites passed 701 web, 14 API and 19 common tests.
- `./bin/dev check-version` passed for 2.0.0-beta.51 after the first check found beta.50 already published. Updated only the shared version property after the smoke run. No release was cut.
- `ganda repo audit --fix` passed 50 checks with 0 failures after shortening the shipped authentication guide to the 500-line cap. Four warnings remain for build-settings, gitignore-scope, workflow-settings and written-paths.

### Review

- Round 1 (2026-12-29, effort 2, roster general) reviewed b36cdd5d8. Two bugs, four suggestions and one nit are open. No disposition yet. A fix pass is needed.
- Findings are in review/round-1/, framework in review/review-framework.md.
- The goal restatement matches the task. No misread.
- Round 2 (2026-12-29, effort 3, roster general) reviewed a9de977e6. M1–M7 are fixed. Three suggestions (M8, M9, M11) and two nits (M10, M12) are open. No disposition yet. A fix pass is needed.
- Round 3 (2026-12-30, effort 2, roster general) reviewed be9b55ed4. M1–M12 are fixed. One new nit (M13, a stale 401 in the Design region of challenge-entra-contracts.cs) is wontfix.
- Round 4 (2026-12-30, effort 1, roster general) reviewed c08d0ad5a, the CI fix in fix pass 4. The removed 401 allowlist matched the old challenge behavior, and the remaining checks are stricter. No new findings.
- Round 5 (2026-12-30, effort 1, roster general) reviewed ed7218bb3, the merge of master after task 719. The route list, the version and home-only directory matching are correct. One new nit (M14) is wontfix: the record says 16 test selections but lists 15, and the route coverage test for the resolved file is not among them. CI runs that test.
- Final counts: 0 open, 12 fixed (2 bugs, 7 suggestions, 3 nits), 2 wontfix nits (M13, M14). Disposition: accepted-exceptions, see [review/disposition.md](review/disposition.md). The last merged findings are in review/round-5/.

#### Fix pass 2

- M1–M3. Settings renders the reloadable merge confirmation and recovery instructions. See the three screenshots above.
- M4. Added caller, expiry, policy, ownership, bootstrap misuse, label and reload checks. The disabled-policy test caught a real gap in the ticket check, now fixed. The bootstrap attachment fixture now explicitly enables its synthetic home tenant.
- M5–M7. Ask displays the account hint or a fingerprint and searches organizations. Settings shows readable organizations and names the account in Unlink. Inactive callers receive an account-specific refusal.
- `./bin/dev build` passed with 0 warnings and 0 errors after correcting analyzer and navigation diagnostics.
- `./bin/dev test <project files below>` passed seven classes initially. Two policy cases failed and Settings could not bind port 23255. `TIMEWARP_TEST_PORT_BASE=31000 ./bin/dev test <three affected files and policy runfile>` passed all four selections. Project files lack standalone JARIBU_MULTI guards and ran through the CLI class selector. The shared entra-challenge-fixture.cs has no independent tests.
  - `tests/container-apps/web/web-server-integration-tests/features/identity/add-existing-passkey-tests.cs` passed in the focused run.
  - `tests/container-apps/web/web-server-integration-tests/features/identity/entra-challenge-link-tests.cs` passed in the focused run.
  - `tests/container-apps/web/web-server-integration-tests/features/identity/entra-oidc-handler-round-trip-tests.cs` passed.
  - `tests/container-apps/web/web-server-integration-tests/features/identity/entra-ticket-processor-link-tests.cs` passed.
  - `tests/container-apps/web/web-server-integration-tests/features/identity/protected-page-deep-link-settings-tests.cs` passed in the focused run.
  - `tests/container-apps/web/web-spa-integration-tests/features/identity/credential-list-render-tests.cs` passed.
  - `tests/container-apps/web/web-spa-integration-tests/features/identity/credential-row-presenter-tests.cs` passed.
  - `tests/container-apps/web/web-server-integration-tests/features/identity/entra-challenge-bootstrap-tests.cs` passed.
  - `tests/container-apps/web/web-server-integration-tests/features/identity/entra-challenge-rejection-tests.cs` passed.
  - `tests/container-apps/web/web-server-integration-tests/open-api-served-route-coverage-tests.cs` passed.
  - `source/container-apps/web/features/identity/entra-sign-in-policy-tests.cs` passed in the focused run.
- `ganda repo audit --fix` passed with 49 checks passed, 0 failed and 5 warnings reported. Task 719 remains in its own active walk.

#### Fix pass 3

- M8. Identity factories use general problem types. The browser link handler explicitly maps each known type to a Settings reason and uses a generic refusal for unknown problems.
- M9. Updated both shipped guides and all three Design regions. Turning off Microsoft 365 also stops pending sign-ins and merge confirmations. Existing credentials and sessions stay.
- M10. Settings disables Merge on submit. Expired and spent confirmations direct people to check the account list before linking again.
- M11. A link challenge without a session redirects to Settings with sign-in guidance. OpenAPI now documents the redirect.
- `./bin/dev build` passed with 0 warnings and 0 errors after fixing TWA0023 in the policy test.
- `TIMEWARP_TEST_PORT_BASE=33500 ./bin/dev test <five files below>` passed all 46 tests in one invocation on the final markup. The four integration files lack standalone JARIBU_MULTI guards and ran through the CLI project selector.
  - `source/container-apps/web/features/identity/entra-sign-in-policy-tests.cs` passed 16 tests.
  - `tests/container-apps/web/web-server-integration-tests/features/identity/entra-challenge-link-tests.cs` passed 9 tests.
  - `tests/container-apps/web/web-server-integration-tests/features/identity/passkey-authentication-tests.cs` passed 7 tests.
  - `tests/container-apps/web/web-server-integration-tests/open-api-anonymous-intent-tests.cs` passed 6 tests.
  - `tests/container-apps/web/web-server-integration-tests/features/identity/protected-page-deep-link-settings-tests.cs` passed 8 tests.
- Browser smoke with `aspire run --isolated` and Playwright CLI found that Blazor's submit handler canceled the native POST. Switched to a native submit handler and repeated the build, tests and browser check. A virtual passkey authenticated the caller and Playwright supplied the preview GET. Clicking Merge disabled the button and sent one real POST. The server rejected the synthetic proof and returned [neutral guidance](evidence/settings-unavailable.png). Expect the same guidance after revisiting a spent confirmation.
- M12. `DOTNET_PROCESSOR_COUNT=8 ./bin/dev template-smoke` passed on the final changes. SmokeDefault and the generated CLI built successfully. Standalone roles, weather and hello passed 6/6, 5/5 and 4/4. Generated web, API and shared test projects passed 701/701, 14/14 and 19/19.
- `ganda repo audit --fix` passed 50 checks with 0 failures and 4 warnings (build settings, gitignore scope, workflow settings and written paths). After smoke the first audit flagged auth.md at 501 lines. Shortened the new paragraph to meet the 500-line cap and reran the audit.

#### Fix pass 4

- [CI run 52572788162](https://github.com/TimeWarpEngineering/timewarp-architecture/actions/runs/52572788162/job/162677497863) failed one of 810 web-server tests. The operation security test still required a 401 on the anonymous Entra challenge after the Settings redirect change. Removed its exception from the credential requirement for all operations documenting 401.
- Smoke with `./bin/dev build` (passed with 0 warnings and 0 errors), then `TIMEWARP_TEST_PORT_BASE=33500 ./bin/dev test tests/container-apps/web/web-server-integration-tests/open-api-{operation-security,anonymous-intent}-tests.cs`. Both files lack standalone JARIBU_MULTI guards and ran through the CLI project selector.
  - `open-api-operation-security-tests.cs` passed 7/7. Expect empty challenge security and a credential on every operation documenting 401.
  - `open-api-anonymous-intent-tests.cs` passed 6/6. Expect a 302 describing Settings, a 403 for disabled sign-in and no 401.
- `ganda repo audit --fix` passed 50 checks with 0 failures and 4 warnings covering build settings, gitignore scope, workflow settings and written paths.

#### 2026-12-30 integration with task 719

Smoke by linking an account from each accepted organization as above, then preview and apply a home directory update followed by a departure. Expect only the home tenant and object ID pair to match, update and lock the principal. A foreign credential with the same object ID as a home directory entry leaves that entry new.

- Kept master's OpenAPI exclusions and added the confirmation POST. Preserved the directory endpoint tests and the home-handle regression. The Settings UI and its evidence are unchanged by this resolution.
- `./bin/dev build` passed with 0 warnings and 0 errors including TWA0059 after compacting the merged 503-line directory test file to satisfy TWA0038.
- `TIMEWARP_TEST_PORT_BASE=33500 ./bin/dev test <files below>` passed all 16 selections in one invocation. The CLI ran files without a standalone guard through their project class filters. The two supporting fixtures declare no tests.
- `source/container-apps/web/features/identity/entra-sign-in-policy-tests.cs` passed (standalone).
- `tests/container-apps/web/web-server-integration-tests/features/identity/add-existing-passkey-tests.cs` passed (project).
- `tests/container-apps/web/web-server-integration-tests/features/identity/credential-availability-tests.cs` passed (project).
- `tests/container-apps/web/web-server-integration-tests/features/identity/directory-sync-tests.cs` passed (project).
- `tests/container-apps/web/web-server-integration-tests/features/identity/entra-challenge-link-tests.cs` passed (project).
- `tests/container-apps/web/web-server-integration-tests/features/identity/entra-oidc-handler-round-trip-tests.cs` passed (project).
- `tests/container-apps/web/web-server-integration-tests/features/identity/entra-ticket-processor-last-used-tests.cs` passed (project).
- `tests/container-apps/web/web-server-integration-tests/features/identity/entra-ticket-processor-link-tests.cs` passed (project).
- `tests/container-apps/web/web-server-integration-tests/features/identity/passkey-authentication-tests.cs` passed (project).
- `tests/container-apps/web/web-server-integration-tests/features/identity/protected-page-deep-link-settings-tests.cs` passed (project).
- `tests/container-apps/web/web-server-integration-tests/open-api-anonymous-intent-tests.cs` passed (project).
- `tests/container-apps/web/web-server-integration-tests/open-api-operation-security-tests.cs` passed (project).
- `tests/container-apps/web/web-spa-integration-tests/features/identity/credential-availability-tests.cs` passed (project).
- `tests/container-apps/web/web-spa-integration-tests/features/identity/credential-list-render-tests.cs` passed (project).
- `tests/container-apps/web/web-spa-integration-tests/features/identity/credential-row-presenter-tests.cs` passed (project).
- `./bin/dev check-version` passed. Source 2.0.0-beta.51 is one increment ahead of NuGet 2.0.0-beta.50.
- `DOTNET_PROCESSOR_COUNT=8 ./bin/dev template-smoke` passed the default app build, generated CLI, standalone tests and Jaribu suites.
- `ganda repo audit --fix` passed with 50 checks, 0 failures and 4 warnings (build-settings, gitignore-scope, workflow-settings, written-paths). No fixes were written.
