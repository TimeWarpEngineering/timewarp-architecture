## Session

- Implementation under ganda task work 721, 2026-12-30.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-30T08:13:33Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 10fd2f02-6299-405c-b212-8bd7c6d86477, max-turns 200, artifacts verdict.json — 2026-12-30T08:17:49Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-30T08:34:38Z

## Goal (implementer restatement)

Accept another organization from the admin screen alone, and show names instead of ids

### The accepted organizations decide the sign-in address

- With only the home organization accepted, people go to the home organization's address, as today.
- With another organization accepted, or "Any organization" chosen, people go to Microsoft's address for all work accounts. The administrator sets nothing else and nobody restarts the app.
- The change works on the next sign-in or link after Save, on every running instance. Removing the last other organization goes back to the home address in the same way.
- The whole exchange uses the same address: the redirect, the metadata and signing keys, and the code redemption. A code from another organization cannot be redeemed at the home address. A sign-in that is under way while the setting changes finishes or fails with a clear message.
- The home organization stays the GUID in `Authentication:Entra:TenantId`. Existing deployments that set `organizations` or `common` with `RegistrationHomeTenantId` keep working unchanged. New ones no longer need that pair; remove it from the guidance as a normal step.
- The wider address never widens who gets in. The accepted list, the issuer check, the tenant check and the bootstrap rules stay as they are and are checked on every sign-in and link.
- Do not change what the provisioning journal takes its baseline from.

### The registration at Microsoft

- `dev entra setup` creates single-organization registrations (`AzureADMyOrg`). The wider address does not work with one, also not for the home organization's own people (AADSTS50194). Adding a partner must not lock out everyone who signs in today.
- Find the simplest safe answer and record it in the Design region. A likely one: new registrations accept accounts of any organization, since the app's own list decides, and for an existing single-organization registration the admin page says what to change at Microsoft, with a direct link to that registration, before the wider address is used. The app has to know, or be told by the administrator, that this is done; it must not guess. Do not ask for a broad directory permission only for this.
- `dev entra status` and `dev entra setup` say which kind the registration is and offer to change an existing one, after showing the change. Never change a registration without that approval.

### Names and domains instead of bare ids

- Wherever the app shows an organization, show its name and domain first and the id small beside it: the list and the preview on `/Admin/Authentication`, "Home organization" and "Accepted organizations" on `/admin/microsoft-365` (bare ids today), Directory sync, linked accounts in Settings, and the merge confirmation. Use one shared label.
- Adding by domain already gives name or domain. Adding by id shows "Domain unknown" unless the registration has the Graph permission `CrossTenantInformation.ReadBasic.All`. Then:  - look it up through Graph when the permission is there, as today;  - when it is not, say so plainly in the preview and ask for the domain, check with the existing lookup that this domain belongs to that id, and save both;  - fill in a missing domain later from a successful sign-in of that organization, only after the existing lookup confirms that the domain belongs to that id.
- Entries saved before this change with an id only get their name and domain the same way, without removing and adding them again.
- Offer the Graph permission in `dev entra setup` as an option, with what it is for.
- A name or domain is only a label. Acceptance, linking and matching use the id.

### When it still fails

- On `/Admin/Authentication` and `/admin/microsoft-365`, show the address in use in plain words: "Only <home organization>" or "Any work account; this app accepts only the organizations listed".
- Correct the texts on `/admin/microsoft-365` that tell people to edit configuration.

### Out of scope

- Personal Microsoft accounts.
- The separate provisioning client (tasks 669, 673) and the shared public origin (task 675).
- Changing a real registration or using real accounts. Steven tests that by hand afterwards.

### Checklist

- The address follows the accepted organizations without configuration or restart
- The whole exchange uses one address; tested with a home and a second organization, adding, removing, "Any organization", and a change during a sign-in
- An organization that is not accepted is still refused after the wider address is in use
- A single-organization registration cannot lock out the home organization
- Legacy `organizations` and `common` settings still work
- `dev entra setup` and `dev entra status` show and handle the kind of registration
- Names and domains shown everywhere listed, with one shared label
- Adding by id without the Graph permission ends with a confirmed domain
- Old entries with only an id get their label
- `skills/tw-deploy`, `auth.md`, `overview.md` and Design regions agree with the change
- Screenshots of the changed pages, light, dark and 390 pixels wide
- `work.md` Results: the steps for Steven's test with two real accounts, in click order, and what an existing development registration needs before it

### Notes

- Start at `entra-authentication-registration-server.cs`, `EntraAuthenticationOptions`, `SiteSettingsEntraSignInPolicy`, `resolve-entra-tenant-handler-application.cs`, `entra-organization-application.cs`, `provisioning-status.cs`, `AuthenticationPage.razor`, `MicrosoftSetupPage.razor` and `tools/dev-cli/services/entra`.
- This repository is public. Use synthetic ids and example domains only.
- Page sections follow the card rule in the `tw-blazor` skill (task 720).
- Evidence: a `covers` clause may name only UI files this task changed. One other name voids it.

### Review round 1 fixes

- M1 Check the Settings fallback label and small tenant ID, including credential and merge coverage.
- M2 Recognize listed IDs with saved domains before asking for a domain.
- M3 Keep the provisioning home separate from the sign-in home.
- M4 Restore the organization row alignment across the shared label boundary.
- M5 Read the existing registration audience during a dry run.
- M6 Place confirmation beside the list and shorten confirmed guidance.
- M7 Bound label discovery and preserve session issuance on storage failure.
- M8 Document confirmation and organization fields.
- M9 Space Directory sync home details inside the card.

## Implementation notes

The administrator confirms the account type for the current public application ID. An existing row starts unconfirmed. A replacement registration needs its own confirmation. This avoids a directory-wide read grant. Apply the nullable column migration before deploying the new server. An incorrect confirmation can still cause Microsoft to reject the exchange, so keep a passkey administrator available to clear it.

The two OIDC handlers have independent metadata, signing keys and token endpoints. Protected state selects the handler on the shared callback. The current site policy still decides admission. The provisioning journal continues to compare the configured authority.

## Results

Administrators can accept a partner on Authentication and use the new address on the next Microsoft sign-in or link across instances. A confirmation tied to the registration protects existing single-directory installations. Setup and status show the supported account types and request approval before changing them. Organization labels show names, domains and smaller IDs. The ID preview asks for a domain only when neither the list nor Graph supplies one. Sign-ins can fill older entries after discovery verifies the domain. A label lookup or storage failure leaves the session intact. Microsoft setup distinguishes the provisioning home from the organization used for sign-in.

### How to validate

**Smoke with two real accounts, for Steven**

1. Apply the database migration and keep a local administrator passkey session open. Run `dev entra status` against the existing development registration. Verify the application ID. For AzureADMyOrg, review the displayed change to AzureADMultipleOrgs and type `yes`, or use the registration link on Authentication and save **Accounts in any organizational directory** in Microsoft. Confirm the change at Microsoft before checking the box. Leave TenantId at its home GUID. No Graph permission is required for domain entry.
2. In a private browser, click **Continue with Microsoft 365** and select the home account. Expect the home address. In the administrator session, open **Admin → Authentication**, enable Microsoft 365 and select **Specific organizations**.
3. Enter the partner ID and click **Look up**. If prompted, enter the partner domain and click **Verify domain**. Expect a different domain to be refused. Check the matching preview, click **Add organization**, verify the registration confirmation and click **Save authentication settings**.
4. Open **Admin → Microsoft 365 sign-in**. Expect the work-account address and the home and partner labels. Return to the home account, open **Settings**, click **Link Microsoft 365**, and choose the partner account. Expect the partner credential or a merge preview if already owned. Review both identities before deciding whether to merge.
5. In a fresh private window sign in with the linked partner account. Expect the same local account. Start another partner sign-in and pause at the picker. In the administrator window remove the partner and save. Complete the paused sign-in. Expect a refusal under the current list. Start a fresh home sign-in and expect the home address again.
6. Choose **Any organization**, save and start another sign-in. Expect the work-account address. Restore the intended restricted list and save. Repeat on another replica if available. Changes apply to new exchanges without restarting.

**Browser evidence**

Ran `./bin/dev run` with a synthetic home and registration and used Playwright CLI with a virtual administrator passkey. The app applied the migration. The ID and domain lookup, credential and pending merge responses were synthetic browser fixtures. Adding and confirming the partner used the real settings write. The saved address persisted on reload and after restarting the local host. The four routes fit at 1280 and 390 pixels without horizontal overflow. No real registration or account was used.

- `/Admin/Authentication` [light](evidence/admin-authentication.png), [dark](evidence/admin-authentication-dark.png), [light 390px](evidence/admin-authentication-390.png), [dark 390px](evidence/admin-authentication-390-dark.png)
- `/admin/microsoft-365` [light](evidence/admin-microsoft-365.png), [dark](evidence/admin-microsoft-365-dark.png), [light 390px](evidence/admin-microsoft-365-390.png), [dark 390px](evidence/admin-microsoft-365-390-dark.png)
- `/admin/directory-sync` [light](evidence/admin-directory-sync.png), [dark](evidence/admin-directory-sync-dark.png), [light 390px](evidence/admin-directory-sync-390.png), [dark 390px](evidence/admin-directory-sync-390-dark.png)
- `/Settings?link=merge` [light](evidence/settings.png), [dark](evidence/settings-dark.png), [light 390px](evidence/settings-390.png), [dark 390px](evidence/settings-390-dark.png)
- [Evidence index](evidence/readme.md)

**Gate record**

- `./bin/dev build` passed with 0 errors and 0 warnings.
- `./bin/dev test` with the five files below in one invocation passed 15 selections. The two standalone runfiles have the JARIBU_MULTI guard. The other three files ran through their project filters.
- `source/container-apps/web/features/identity/entra-sign-in-policy-tests.cs` passed 17 policy and configuration tests.
- `source/container-apps/web/features/settings/resolve-entra-tenant/resolve-entra-tenant-tests.cs` passed 8 lookup and sign-in enrichment tests.
- `tests/container-apps/web/web-server-integration-tests/features/identity/entra-oidc-handler-round-trip-tests.cs` passed 2 real handler tests with synthetic metadata, distinct signing keys, token endpoints and a policy change during the exchange.
- `tests/container-apps/web/web-spa-integration-tests/features/admin/authentication-page-draft-tests.cs` passed 19 editor tests including matching and mismatched domains.
- `tests/tools/dev-cli-tests/entra-tenant-tests.cs` passed all 11 selections including default-deny approval.
- `./bin/dev entra status` with local stub executables for Azure and user secrets reported AzureADMyOrg, issued no update for redirected input or no, and issued one AzureADMultipleOrgs update for yes.
- `ganda repo audit --fix` passed 50 checks with 0 failures after consolidating duplicate guidance in auth.md. Four warnings remain for build-settings, gitignore-scope, workflow-settings and written-paths.

**Review round 1 validation**

The earlier Settings assertion expected an obsolete combined label. An unlisted organization now displays “Domain unknown” with its ID in a separate small element. The server test checks both generated IDs. The server challenge tests cover link, merge preview, merge confirmation and bootstrap. The SPA tests cover the credential presenter, list, availability, and Settings page. The provisioning test checks an unwired installation and conflicting home IDs. Contract descriptions explain the confirmation states and display fields.

- `./bin/dev build` passed with 0 warnings and 0 errors after correcting analyzer diagnostics.
- `./bin/dev entra setup --dry-run --name Example` with local Azure and user-secrets stubs read AzureADMyOrg from the existing app, proposed AzureADMultipleOrgs and issued no Azure mutation.
- `./bin/dev run` with ephemeral Postgres and Playwright CLI refreshed the 12 admin screenshots linked above. Smoke by adding a partner, confirming the registration, saving, and looking up both listed IDs with no Graph domain. Expect instructions after the list before confirmation, a short confirmation after Save and “already listed” for both IDs. Observed all three. Row actions shared the same right edge at 1280px. All three pages fit at 1280px and 390px in light and dark.
- `./bin/dev test` with the following 22 files in one invocation passed all 33 selections. The three settings runfiles have the JARIBU_MULTI guard. The other files are project tests without that guard, selected by class. The shared fixtures in `entra-challenge-fixture.cs` and `protected-page-deep-link-fixture.cs` ran through their consuming server tests.
- `source/container-apps/web/features/settings/resolve-entra-tenant/resolve-entra-tenant-tests.cs` passed.
- `source/container-apps/web/features/settings/get-site-settings/get-site-settings-tests.cs` passed.
- `source/container-apps/web/features/settings/update-site-settings/update-site-settings-tests.cs` passed.
- `tests/container-apps/web/web-server-integration-tests/features/identity/protected-page-deep-link-settings-tests.cs` passed.
- `tests/container-apps/web/web-server-integration-tests/features/identity/credential-list-tests.cs` passed.
- `tests/container-apps/web/web-server-integration-tests/features/identity/credential-availability-tests.cs` passed.
- `tests/container-apps/web/web-server-integration-tests/features/identity/entra-challenge-bootstrap-tests.cs` passed.
- `tests/container-apps/web/web-server-integration-tests/features/identity/entra-challenge-link-tests.cs` passed.
- `tests/container-apps/web/web-server-integration-tests/features/identity/entra-challenge-rejection-tests.cs` passed.
- `tests/container-apps/web/web-server-integration-tests/features/identity/entra-provisioning-tests.cs` passed.
- `tests/container-apps/web/web-server-integration-tests/features/identity/directory-sync-tests.cs` passed.
- `tests/container-apps/web/web-server-integration-tests/features/identity/entra-ticket-processor-bootstrap-tests.cs` passed.
- `tests/container-apps/web/web-server-integration-tests/features/identity/entra-ticket-processor-link-tests.cs` passed.
- `tests/container-apps/web/web-server-integration-tests/features/identity/entra-ticket-processor-last-used-tests.cs` passed.
- `tests/container-apps/web/web-server-integration-tests/features/identity/add-existing-passkey-tests.cs` passed.
- `tests/container-apps/web/web-spa-integration-tests/features/admin/authentication-page-draft-tests.cs` passed.
- `tests/container-apps/web/web-spa-integration-tests/features/identity/credential-list-render-tests.cs` passed.
- `tests/container-apps/web/web-spa-integration-tests/features/identity/credential-row-presenter-tests.cs` passed.
- `tests/container-apps/web/web-spa-integration-tests/features/identity/credential-availability-tests.cs` passed.
- `tests/container-apps/web/web-spa-integration-tests/features/application/settings-page-microsoft-365-tests.cs` passed.
- `tests/container-apps/web/web-spa-integration-tests/features/application/settings-page-passkey-buttons-render-tests.cs` passed.
- `tests/tools/dev-cli-tests/entra-tenant-tests.cs` passed.

- `ganda repo audit --fix` passed 50 checks with 0 failures. The four existing warnings are build-settings, gitignore-scope, workflow-settings and written-paths.

### Review disposition

Clean after 2 rounds with one general reviewer (effort 3, then 2). Final counts: 5 bugs, 3 suggestions and 1 nit fixed; 0 open, 0 wontfix. Round 2 found nothing new. Records: `review/review-framework.md`, `review/round-1/merged.md`, `review/round-2/merged.md`.

## Review

- Round 1: Blocked — open M1, M2, M3, M4, M5, M6, M7, M8, M9
- Round 2: Done
