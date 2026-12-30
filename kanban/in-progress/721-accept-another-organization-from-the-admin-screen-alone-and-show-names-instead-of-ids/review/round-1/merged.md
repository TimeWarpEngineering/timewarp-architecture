# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 342c98bfafc1d1ccc6ad755a04ee6d6acf8d1c91..13ee04370b887e75287450ba012341107438be4f
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 5 | 0 | 0 |
| suggestion | 3 | 0 | 0 |
| nit | 1 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: open

- Axis: general
- Location: tests/container-apps/web/web-server-integration-tests/features/identity/protected-page-deep-link-settings-tests.cs:140

Violation. A current test is left broken and the recorded gates did not cover it. Trigger (produced): Settings_Linked_Entra_With_Passkey_Should_Keep_Link_And_Enable_Unlink links accounts with random tenant ids and asserts html contains "Organization (". EntraOrganization.Label now returns "Domain unknown" for an unlisted tenant, and CredentialList renders OrganizationLabel, so no source file emits "Organization (" any more (checked by search, not by running the test). Impact: the web-server integration suite should fail in CI. work.md Results lists only five test files and none covers the Settings page, credentials or merge changes. Fix: assert the new label (the text "Domain unknown" and the tenant id in the small element), state the reason in Results, then run and record the affected web-server identity tests and the web-spa credential tests. Recurrence: record the test projects that reach each changed handler and component, not only the edited test files.

### M2 — Severity: bug — Status: open

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/admin/site-settings/pages/AuthenticationPage.razor:275

Violation. Looking up an ID that is already listed no longer says so. Trigger (produced): without the Graph permission, enter the home organization's ID or an accepted organization's ID whose row already has a domain, then click Look up. ApplyLookup sets AwaitingDomain and returns before it checks for an existing entry, so the page shows "Domain unknown" for an organization whose domain is in the list below and asks for that domain. Before this change it said the organization is already listed. Impact: the preview contradicts the list and gives the administrator needless work. Fix: find the existing entry first. Ask for a domain only when there is no existing entry or its Domain is null. Otherwise show the "already listed" message. Recurrence: extend Explain_Known_Home_And_Unknown_Domains_At_The_Box with ID lookups that return a null domain for the known and home cases.

### M3 — Severity: bug — Status: open

- Axis: general
- Location: source/container-apps/web/projects/web-server/provisioning-status.cs:31

Violation. Current settings can name the wrong home organization. When provisioning is configured (status is not null), `home` is EntraProvisioning:Home, not the home that sign-in uses. The new HomeEntraAcceptedTenant is built from it, and MicrosoftSetupPage uses it for "Sign-in address: Only <home>" and as the first row of Accepted organizations. Triggers (produced): (a) provisioning is configured but sign-in is not wired yet, and the page lists the provisioning home as accepted where it used to say None; (b) the "Verify existing home, origin, client and credential" conflict, where the wired home differs, and the page names the provisioning home and leaves out the home that is really accepted. The old accepted list used EntraAuthenticationOptions.HomeTenantId. Impact: the page misreports who can sign in, in the very state where the administrator is asked to check it. Fix: build the sign-in address and accepted list from entraAuthenticationOptions.HomeTenantId, and use the provisioning home only for the Home organization row. Filter the accepted list by the same sign-in home. Recurrence: a ProvisioningStatus.Render test with EntraProvisioning:Home different from the wired home, and one with sign-in not wired.

### M4 — Severity: bug — Status: open

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/admin/site-settings/pages/AuthenticationPage.razor.css:72

Violation. Moving the label into OrganizationLabel broke the row layout. The page rules `.authentication-tenants__item > span` (flex: 1 1 auto) and `.authentication-tenants__item small` (display: block) are scoped to the page, and the span and small elements now belong to a child component, so neither rule matches. Trigger (produced): any organization row. evidence/admin-authentication.png shows it: "Home organization" and "Remove" sit directly after text of different lengths instead of lining up at the right edge. Impact: the action column is ragged and two CSS rules are dead. Fix: use `.authentication-tenants__item ::deep > span` for the flex rule, delete the dead `small` rule because OrganizationLabel.razor.css owns it, and retake the Authentication screenshots. Recurrence: when markup moves to a child component, move or ::deep the scoped rules that styled it (tw-blazor-css-strategy).

### M5 — Severity: bug — Status: open

- Axis: general
- Location: tools/dev-cli/services/entra-setup-app-step.cs:14

Violation. `dev entra setup --dry-run` reports the wrong account type for an existing registration. Trigger (produced): run the dry run where the registration already exists as AzureADMyOrg. FindOrCreateAppAsync uses the read-only capture, finds the app and sets its real AppId. ReviewAudienceAsync then skips the read because IsDryRun is true and prints "Registration <existing id> new registration target: AzureADMultipleOrgs". Impact: the preview hides the change that is needed and suggests the registration is already multi-organization, which is what the administrator must verify before ticking the confirmation. The task requires setup to say which kind the registration is. Fix: read signInAudience with CaptureAzReadOnlyAsync whenever the app exists, also in a dry run. Print the new-registration target only when setup would create the app (AppId is the <appId> placeholder). Keep the update itself skipped in a dry run. Recurrence: a dev-cli test for a dry run with an existing AzureADMyOrg app.

### M6 — Severity: suggestion — Status: open

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/admin/site-settings/pages/AuthenticationPage.razor:408

Opportunity. The registration confirmation is far from the action that needs it. Trigger (produced): an administrator adds a partner in the Organizations list and clicks Save. The instructions, the checkbox and "Only home accounts can sign in until you confirm and save" appear above "Offer Microsoft 365 sign-in", well above the list and the Save button, and off screen at 390px. Impact: the administrator can save without seeing it, and the partner is still refused by Microsoft, which is the problem this task was filed for ("Nothing on the screen where the organization was added says so"). Also, once it is confirmed and in use, the page still says "Before accepting another organization, open...", which reads as a step not yet done (see evidence/admin-authentication.png). Fix: put the block directly after the organization choice and list, so it appears where the administrator just acted, and show the unconfirmed warning there. When it is already confirmed, replace the instructions with a short statement plus the registration link and the checkbox. Recurrence: a page test that the unconfirmed warning renders after the AcceptedTenants list.

### M7 — Severity: suggestion — Status: open

- Axis: general
- Location: source/container-apps/web/features/identity/entra-ticket-http-server.cs:136

Opportunity. Filling in a label can delay or break a sign-in that already succeeded. FillDomainAsync is awaited after the link, create or merge is committed and before the session is issued or the browser is redirected. Triggers (produced by failure): (a) the discovery request times out, which holds the sign-in for up to the resolver's 10 seconds and is not cached, so every sign-in from that organization repeats it while the entry has no domain; (b) the site-settings read or write throws anything except ConcurrencyConflictException, for example a DbUpdateException, so the user gets an error after an account link or merge was already committed. The same call is in confirm-entra-merge, complete-entra-bootstrap-create and complete-entra-bootstrap-existing. The task says a name or domain is only a label. Fix: make FillDomainAsync best effort in one place. Give the lookup a short time limit, catch and log failures other than the caller's cancellation, and record that in the Design region. Recurrence: a test with a site-settings store whose update throws, asserting that sign-in still issues the session.

### M8 — Severity: suggestion — Status: open

- Axis: general
- Location: source/container-apps/web/features/settings/update-site-settings/update-site-settings-contracts.cs:47

Opportunity. The new contract members are undocumented, and one has hidden meanings. UpdateSiteSettings.Command.ConfirmWorkAccountClient is a string with three meanings: null keeps the confirmation, an empty string clears it, and the current client ID confirms it. Any other value returns a concurrency conflict. Nothing in the contract or its Design region says so, although the operation is also exposed to agents and the CLI and neighbouring fields carry [Description]. RegistrationClient and RegistrationConfirmed (get-site-settings and the update response) and CredentialSummary.EntraAcceptedTenant also have no description. The TenantLabel description still promises a "fallback identifier", but the label is now "Domain unknown" with no id. Impact: an agent or CLI caller cannot tell how to confirm or clear, or that confirming asserts a fact about the Microsoft registration. Fix: add [Description] to these members, record the three meanings and the reason in the UpdateSiteSettings Design region, and correct the TenantLabel description. Recurrence: an analyzer or contract test that requires [Description] on members of [Operation] contracts (proposed, not existing).

### M9 — Severity: nit — Status: open

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/admin/directory-sync/pages/DirectorySyncPage.razor:42

Opportunity. On Directory sync the organization label is placed outside the section's twe-stack, so it sits directly against "Preview changes before applying them" with no gap, while every other line in the card is spaced (evidence/admin-directory-sync.png). Impact: the label reads as part of the next sentence. Fix: move the OrganizationLabel block inside the twe-stack as its first item, ideally with a short "Home organization" caption, and retake the screenshots. Recurrence: none needed beyond the screenshot.

## Evidence

- admin-authentication.png
- admin-directory-sync.png
- admin-microsoft-365.png
- settings.png
- admin-authentication-390.png

## Reviewer summary

I reviewed commit 13ee04370 against the task and its restatement. The restatement matches the task, so there is no misread to record.

The core sign-in change is sound:
- There are two OpenID Connect schemes on one callback, and protected state picks the scheme that finishes the exchange.
- The policy is read fresh on each challenge and checked again when the ticket is processed.
- The confirmation is tied to the client ID, so an unconfirmed single-organization registration stays on the home address.
- Legacy `organizations` and `common` settings, and the provisioning baseline, are unchanged.

Nine findings are open: five bugs, three suggestions and one nit.
- **M1:** an existing Settings integration test still expects "Organization (", which nothing renders any more. The recorded gates never ran that suite.
- **M2:** looking up an organization ID that is already listed now asks for a domain instead of saying it is listed.
- **M3:** `/admin/microsoft-365` can show the provisioning home as the accepted, current home when it is not.
- **M4:** the shared label broke the organization row layout, because the page's scoped CSS no longer reaches it.
- **M5:** `dev entra setup --dry-run` reports the wrong account type for an existing registration.
- **M6 to M9:** where the confirmation sits on the page, label lookup able to delay or fail a sign-in, undocumented contract fields, and spacing on Directory sync.

I ran no build, tests or audit. M1 comes from reading the code: the only remaining "Organization (" in source and tests is the assertion itself. I opened the four required screenshots and the 390px Authentication one. I wrote no kitchen files.

## Reviewer detail

fix pass needed for open findings M1, M2, M3, M4, M5, M6, M7, M8, M9
