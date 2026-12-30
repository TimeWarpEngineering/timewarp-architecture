# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 13ee04370b887e75287450ba012341107438be4f..14f6e40c324a814c35811ff17f764f4e594d8372
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 5 | 0 |
| suggestion | 0 | 3 | 0 |
| nit | 0 | 1 | 0 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: tests/container-apps/web/web-server-integration-tests/features/identity/protected-page-deep-link-settings-tests.cs:140

Violation. The Settings test still expected the removed text "Organization (", and the recorded gates did not cover it. Fixed: the test now asserts "Domain unknown" and finds both generated tenant ids inside a small element. Results give the reason for the changed expectation and record the affected server identity tests and SPA credential tests as passed.

### M2 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/admin/site-settings/pages/AuthenticationPage.razor:275

Violation. Looking up an ID that was already listed asked for its domain. Fixed: ApplyLookup finds the home or listed entry first and asks for a domain only when neither the lookup nor that entry has one. The known-id and home-id test cases cover it.

### M3 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-server/provisioning-status.cs:31

Violation. Current settings could name the provisioning home as the sign-in home. Fixed: SignInHomeEntraAcceptedTenant comes from the wired sign-in options and is null when sign-in is not wired. The sign-in address and accepted list use it, and the provisioning home is used only for the Home organization row. A Render test covers both the unwired state and conflicting homes.

### M4 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/admin/site-settings/pages/AuthenticationPage.razor.css:72

Violation. The shared label broke the organization row layout. Fixed: the flex rule now reaches the child component through ::deep, and the dead small rule is deleted. The retaken screenshot shows "Home organization" and "Remove" in an aligned right-hand column.

### M5 — Severity: bug — Status: fixed

- Axis: general
- Location: tools/dev-cli/services/entra-setup-app-step.cs:14

Violation. The setup dry run reported the wrong account type for an existing registration. Fixed: ReportAudienceAsync reads the real account type through the read-only call whenever the app exists, and prints the new-registration target only for the pending placeholder id. The update stays skipped in a dry run. A dev CLI test and a recorded stubbed dry run cover it.

### M6 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/admin/site-settings/pages/AuthenticationPage.razor:408

Opportunity. The registration confirmation was far from the organization list. Fixed: the block now follows the list, the unconfirmed warning shows there, and a confirmed registration shows one short sentence with the link and checkbox. A page test checks that the warning comes after the list.

### M7 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/container-apps/web/features/identity/entra-ticket-http-server.cs:136

Opportunity. Filling in a label could delay or break a completed sign-in. Fixed: EntraTicketProcessor.FillDomainAsync gives lookup and storage a one-second cancellation budget, logs failures and continues unless the caller cancelled. The Design region records this. All four callers use it, and none writes to the database afterwards, so a failed save cannot be replayed into session issuance. A test with a failing settings store confirms that the session cookie is still issued.

### M8 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/container-apps/web/features/settings/update-site-settings/update-site-settings-contracts.cs:47

Opportunity. The new contract members were undocumented. Fixed: ConfirmWorkAccountClient, RegistrationClient, RegistrationConfirmed and EntraAcceptedTenant have descriptions, the UpdateSiteSettings Design region explains the null, empty and client-id meanings and the conflict, and the TenantLabel description matches the real fallback.

### M9 — Severity: nit — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/admin/directory-sync/pages/DirectorySyncPage.razor:42

Opportunity. The Directory sync organization label had no spacing or caption. Fixed: it is now the first item inside the stack, with a "Home organization" caption. The retaken screenshot shows even spacing.

## Evidence

- admin-authentication.png
- admin-directory-sync.png
- admin-microsoft-365.png
- settings.png
- admin-authentication-390.png

## Reviewer summary

Round 2 is clean: all nine round-1 findings are fixed and I found nothing new.

I reviewed the fix delta (b9b2785f5) at branch tip 14f6e40c3 against the round-1 findings, the task and its restatement. The restatement still matches the task, so there is no misread to record.

- **Suspected gap in M7:** I checked whether a failed label save could leave a pending change in the shared database context and then break session issuance. It cannot on the current paths. All four callers do only a cookie sign-in, a redirect or a response after the label step, with no further database write.
- **Gates:** I ran no build, tests or audit. The recorded results now cover the affected server, page and dev CLI tests: 33 selections passed, the build had 0 warnings and 0 errors, and the audit had 0 failures.
- **Screenshots:** I opened the four required screenshots and the 390px Authentication one. The pages read correctly.
- **Kitchen:** I added the review disposition to Results in work.md and left it unstaged.

**Still to do:** Steven's manual test with two real accounts. The nullable column migration must be applied before the new server is deployed. The branch was 3 commits behind master when checked, without a fetch.
