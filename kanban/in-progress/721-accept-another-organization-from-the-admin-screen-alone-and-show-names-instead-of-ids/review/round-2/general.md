# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 13ee04370b887e75287450ba012341107438be4f..14f6e40c324a814c35811ff17f764f4e594d8372
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: tests/container-apps/web/web-server-integration-tests/features/identity/protected-page-deep-link-settings-tests.cs:140

Violation. The Settings test still expected the removed text "Organization (", and the recorded gates did not cover it. Fixed: the test now asserts "Domain unknown" and finds both generated tenant ids inside a small element. Results give the reason for the changed expectation and record the affected server identity tests and SPA credential tests as passed.

### M2 — Severity: bug — Status: fixed

- Location: source/container-apps/web/projects/web-spa/features/admin/site-settings/pages/AuthenticationPage.razor:275

Violation. Looking up an ID that was already listed asked for its domain. Fixed: ApplyLookup finds the home or listed entry first and asks for a domain only when neither the lookup nor that entry has one. The known-id and home-id test cases cover it.

### M3 — Severity: bug — Status: fixed

- Location: source/container-apps/web/projects/web-server/provisioning-status.cs:31

Violation. Current settings could name the provisioning home as the sign-in home. Fixed: SignInHomeEntraAcceptedTenant comes from the wired sign-in options and is null when sign-in is not wired. The sign-in address and accepted list use it, and the provisioning home is used only for the Home organization row. A Render test covers both the unwired state and conflicting homes.

### M4 — Severity: bug — Status: fixed

- Location: source/container-apps/web/projects/web-spa/features/admin/site-settings/pages/AuthenticationPage.razor.css:72

Violation. The shared label broke the organization row layout. Fixed: the flex rule now reaches the child component through ::deep, and the dead small rule is deleted. The retaken screenshot shows "Home organization" and "Remove" in an aligned right-hand column.

### M5 — Severity: bug — Status: fixed

- Location: tools/dev-cli/services/entra-setup-app-step.cs:14

Violation. The setup dry run reported the wrong account type for an existing registration. Fixed: ReportAudienceAsync reads the real account type through the read-only call whenever the app exists, and prints the new-registration target only for the pending placeholder id. The update stays skipped in a dry run. A dev CLI test and a recorded stubbed dry run cover it.

### M6 — Severity: suggestion — Status: fixed

- Location: source/container-apps/web/projects/web-spa/features/admin/site-settings/pages/AuthenticationPage.razor:408

Opportunity. The registration confirmation was far from the organization list. Fixed: the block now follows the list, the unconfirmed warning shows there, and a confirmed registration shows one short sentence with the link and checkbox. A page test checks that the warning comes after the list.

### M7 — Severity: suggestion — Status: fixed

- Location: source/container-apps/web/features/identity/entra-ticket-http-server.cs:136

Opportunity. Filling in a label could delay or break a completed sign-in. Fixed: EntraTicketProcessor.FillDomainAsync gives lookup and storage a one-second cancellation budget, logs failures and continues unless the caller cancelled. The Design region records this. All four callers use it, and none writes to the database afterwards, so a failed save cannot be replayed into session issuance. A test with a failing settings store confirms that the session cookie is still issued.

### M8 — Severity: suggestion — Status: fixed

- Location: source/container-apps/web/features/settings/update-site-settings/update-site-settings-contracts.cs:47

Opportunity. The new contract members were undocumented. Fixed: ConfirmWorkAccountClient, RegistrationClient, RegistrationConfirmed and EntraAcceptedTenant have descriptions, the UpdateSiteSettings Design region explains the null, empty and client-id meanings and the conflict, and the TenantLabel description matches the real fallback.

### M9 — Severity: nit — Status: fixed

- Location: source/container-apps/web/projects/web-spa/features/admin/directory-sync/pages/DirectorySyncPage.razor:42

Opportunity. The Directory sync organization label had no spacing or caption. Fixed: it is now the first item inside the stack, with a "Home organization" caption. The retaken screenshot shows even spacing.

## Reviewer notes

I reviewed the 20 product, test and tool files changed since round 1, and the code they reach: the four callers of the label step, the EF settings store and its save helper, the cookie session service, the organization label component, and the setup and status commands. Each round-1 finding is resolved in the code and has a matching test, recorded run or retaken screenshot.

The riskiest part was the best-effort label step, because EfSiteSettingsStore can leave a modified entity tracked when a save fails with something other than a concurrency conflict. No caller saves through that context afterwards, so the session is still issued.

The changed test expectation in M1 is a deliberate output change with its reason recorded, not a weakened check. No suppression or loosened assertion was added.

On the pages, titles match their content, the confirmation sits below the organization list, labels put the name and domain before the small id, and the sign-in address is in plain words. The Settings screenshot was not retaken, but the delta does not change that page or the shared label. The recorded gates cover the change. I found no new defects.
