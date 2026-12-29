## Session
2026-12-29 · task 674 implementation
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-29T15:54:33Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 2758d678-1285-48bc-bc80-789ebb7a29e4, max-turns 120, artifacts verdict.json — 2026-12-29T15:58:52Z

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

## Review

- Round 1: Blocked — open M1, M2, M3, M4, M5, M6, M7

## Notes

The unique database index on credential type and handle includes revoked credentials. No migration or backfill is needed. Microsoft account selection still uses select_account. The authorization code redirect uses a top-level GET so the local SameSite=Lax identity cookie reaches the callback. Link verifies the session against challenge state and keeps the original cookie. Normal sign-in stamps the exact credential via EntraSignInStamp and CredentialUsageRecorder.

A foreign active account now requires an explicit POST. The existing single-use parked claims store binds the decision to caller and owner, and bootstrap endpoints refuse merge tickets. The merge path checks policy and ownership again and uses AccountMerger for the actual transfer. Like bootstrap, confirmation expires after ten minutes and needs the same process to serve both requests.

The first targeted run exposed two failures. The fake challenge begins with 401, so the merge prompt now explicitly returns 200. The quarantine test now reloads the stored principal version before updating it.

## Results

Settings supports multiple Microsoft 365 accounts from one or more accepted organizations. Each row identifies its account and organization and can be unlinked separately. Each active credential signs in to the same local principal with its profile and roles. Linking an account that belongs to another principal now asks for explicit confirmation before transferring active credentials and retiring that principal.

### How to validate

Smoke with two accepted organizations on the development app.

1. Sign in to the account to keep. Open **Settings** and note the short account fingerprint, profile and accessible pages.
2. Under **Microsoft 365**, click **Link Microsoft 365** and select the first organization’s account if it is not already listed.
3. Click **Link Microsoft 365** again. Select the second organization’s account in the Microsoft picker.
4. If that account already belongs to another principal, check the username and organization on **Merge accounts?**. Click **Cancel** and verify nothing changed. Repeat step 3 and click **Merge into my current account** only if you control both accounts and want their active sign-in methods and roles combined.
5. Expect both rows on **Settings**, each with its own organization, fingerprint, last use and **Unlink**. Sign out, click **Continue with Microsoft 365**, and choose each account in turn, signing out between attempts. Expect the same account fingerprint, local profile and access after each sign-in. Check that only the selected row’s last use advances.
6. With disposable accounts only, click **Unlink** on one row and confirm the named account. Expect the other sign-in to work, the revoked handle to refuse sign-in and reattachment, and the last active credential to have Unlink disabled.

[Settings screenshot](evidence/settings-page.png) and [evidence notes](evidence/readme.md). The default Aspire port was occupied. Ran the repository AppHost via `aspire run --isolated` with randomized ports and an ephemeral Postgres database. Playwright CLI registered a virtual passkey. Two synthetic Microsoft 365 credentials were seeded in this database for the screenshot. Playwright confirmed Unlink named the selected account and organization, and the other account and Link remained available. PostgreSQL showed only the selected row revoked and rejected a duplicate insert for that handle. The real Microsoft picker remains a manual check.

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
