# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 61426f1ab8bf88e02cc7dd1b9b6d9aab243026b5..c6508f5b60a096063e69b4274bba21e8364f4851
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 3 | 0 | 0 |
| suggestion | 3 | 0 | 0 |
| nit | 3 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: open

- Axis: general
- Location: tests/container-apps/web/web-server-integration-tests/features/identity/passkey-audience-tests.cs:246

Violation. The new refusal breaks an existing integration test, and the recorded results never ran it. Trigger (produced): Save_Should_Refuse_AdministratorsOnly_Until_Microsoft365_Is_Offered sets a client ID and saves AdministratorsOnly with Microsoft 365 on. The test host uses the default authority `organizations`, so there is no home organization, the mode is Restricted and the list is empty. The save now returns 400 and the test expects 200. Confirmed with one targeted command, run to check this suspected failure: `./bin/dev test --project web-server-integration-tests --filter-method Save_Should_Refuse_AdministratorsOnly_Until_Microsoft365_Is_Offered` gave 0 passed, 1 failed (should be OK but was BadRequest). Impact: the suite is red, and `## Results` reads as fully passing because it lists no web-server integration run. Fix: keep the new refusal. In the test, assert 400 for Microsoft 365 on with no accepted organization, then save with an accepted organization or Any and assert 200. Update that file's Design line about Save. Record a run of this test class in `## Results`. Recurrence: the corrected test covers the new refusal over HTTP.

### M2 — Severity: bug — Status: open

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/admin/site-settings/pages/AuthenticationPage.razor:307

Violation. A home organization with no configured domain can never get one from the page. Trigger (produced): the home ID is configured without Authentication:Entra:TenantDomain, as in the user-secrets commands in auth.md. The home row then says `Domain unknown`. Looking up its domain reaches the home check in ApplyLookup, which returns `already listed` and discards the found domain. Before this change the lookup was merged into the command, and HomeTenantEntry showed the stored domain on the home row, so this is a regression. The task says an unknown domain is filled in by looking up the domain. Fix: when the home row has no domain and the lookup found one, say it is already listed and offer Add domain, as the code already does for other rows. Recurrence: add a draft test with a home organization that has no domain, look it up, add it, and assert that the home row shows the domain once.

### M3 — Severity: bug — Status: open

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/settings/site-settings-state/site-settings-state.agent-page-facts.cs:42

Violation. The agent facts omit the new organization name, so an agent save erases it. Trigger (produced): the list holds an organization with a DisplayName and an agent changes any authentication setting. This file's Design region says the agent must echo the policy fields back, but the facts give only tenantId and domain. UpdateSiteSettings replaces the whole list, so every stored name becomes null. A form prefill built from the same facts has the same effect. Fix: add displayName to each entraAcceptedTenants fact. Recurrence: a test that builds the facts, deserializes entraAcceptedTenants back to EntraAcceptedTenant and compares it with the source, so a new field cannot be missed.

### M4 — Severity: suggestion — Status: open

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/admin/site-settings/pages/AuthenticationPage.razor:315

Opportunity. A listed organization that already has a domain can never gain a name. Trigger (produced): every row saved by domain lookup before this change has a domain and no name. Looking it up again finds the name through Graph, but ApplyLookup says `already listed` and drops it. The administrator has to remove the row and add it again. TryNormalize has a related loss: when a domain is added to an ID-only row that has a name and the new result has no name, the stored name is dropped. Fix: when the lookup brings a name or domain the row lacks, offer to add the missing details, and merge field by field so a known name or domain is never replaced by null. Recurrence: unit tests of the merge for a missing name, a missing domain, and a new result without a name.

### M5 — Severity: suggestion — Status: open

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/settings/site-settings-state/site-settings-state.resolve-entra-tenant.cs:66

Opportunity. Messages at the box do not match what the box accepts, and some use the terms this task removes. Trigger (produced): the box is labelled `Domain or organization ID`, but an empty entry says `Enter a domain name.` and a mistyped ID says `'…' is not a domain name.` The query validator has the same two messages. Lookup failures print the server problem at the box, for example `Tenant lookup failed` or `The discovery document for '…' did not contain an Entra tenant issuer.` Fix: say `Enter a domain or organization ID.` and `'…' is not a domain or an organization ID.` in the client and in resolve-entra-tenant-contracts.cs, and reword the problem titles and details in the resolve handler in plain words. Recurrence: extend the lookup tests to assert the empty, malformed ID and failed lookup messages.

### M6 — Severity: suggestion — Status: open

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/admin/site-settings/pages/AuthenticationPage.razor:56

Opportunity. The change leaves dead code. FormatAcceptedTenant is now called only by admin-authentication-page-tests.cs. SiteSettingsState.ConfigurationTenantLabel (site-settings-state.cs:48) has no caller since the registration line was removed, which leaves EntraTenantLabel.FormatTenantLabel used only by that property and its tests. The `Tenant … is already listed under …` message in TryApplyLookedUpTenant cannot be reached from the page, because ApplyLookup handles that case first. Fix: delete FormatAcceptedTenant with its test, delete ConfigurationTenantLabel and FormatTenantLabel with their tests, and keep the already-listed decision in one place. Keep the EntraTenantLabel members that are still used.

### M7 — Severity: nit — Status: open

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/admin/site-settings/pages/AuthenticationPage.razor:366

Opportunity. Layout of the not-set-up and loading states. In evidence/authentication-page-setup.png the setup button touches the sentence `Microsoft 365 sign-in is not set up.`, and the Passkeys heading sits right under the divider, while the other states leave a wide gap. The cause is that this FormSection sits outside the form, so `.twe-form-section:last-of-type` removes its bottom margin, and the nested anchor divs bypass the section body gap. The loading placeholder at line 520 is also titled `Microsoft 365 sign-in policy`, so the heading changes to `Microsoft 365` when settings arrive. Fix: space the sentence and button with an existing token, give this section the same gap as the other states, and use `Microsoft 365` as the placeholder title.

### M8 — Severity: nit — Status: open

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/admin/site-settings/pages/AuthenticationPage.razor:465

Opportunity. `Your organization list is kept for later.` shows whenever the list is hidden, even when no organization is stored. Trigger (produced): a new site with Microsoft 365 configured, sign-in off and an empty list. The page then tells the administrator about a list they never made. Fix: show the line only when Command.EntraAcceptedTenants has entries. Recurrence: assert the line in the all-combinations render test, present only when the list is hidden and has entries.

### M9 — Severity: nit — Status: open

- Axis: general
- Location: source/container-apps/web/projects/web-spa/wwwroot/auth.md:157

Opportunity, documentation and Design drift. (1) auth.md still says `The page disables that choice and says why`. The page now hides Administrators only when Microsoft 365 is off, unless it is the current choice. (2) The Design region of site-settings-state.resolve-entra-tenant.cs still says the page merges the tenant into the command and the new row is the confirmation. A lookup is now a preview until Add. (3) The Design region of resolve-entra-tenant-handler-application.cs does not mention the Graph call: that it uses the sign-in client secret, that it is optional, that any failure falls back to the result without a name, and its deadline. (4) The Design region of entra-tenant-ids.cs and the Description on EntraAcceptedTenant still describe an entry as an ID and a domain, without displayName. Fix: update those four texts.

## Evidence

- authentication-page.png
- authentication-page-setup.png
- authentication-page-off.png
- authentication-page-any.png
- authentication-page-narrow.png
- organization-preview.png
- organization-error.png
- admin-entra-provisioning.png

## Reviewer summary

Round 1 review of task 714 at c6508f5b6. The page matches the task: two sections, only the settings that apply are shown, and one AuthenticationPolicy is read by the page, the save check, the setup checklist and the agent save. The checklist anchors survive in every state. The implementer restatement matches the task, so no misread was recorded.

The walk needs a fix pass for nine open findings: three bugs, three suggestions and three nits.
- M1: the new save refusal breaks an existing web-server integration test that the recorded results never ran. I confirmed this with the one allowed targeted command, which failed 0 passed, 1 failed (expected 200, got 400).
- M2: a home organization with no configured domain can no longer get its domain by lookup. It worked before this change.
- M3: the agent page facts leave out the new organization name, so an agent that echoes them back on save erases the stored names.
- M4 to M9: listed organizations that can never gain a name, box messages that ignore IDs and use configuration terms, dead code, setup-state spacing and loading title, a "list is kept" line shown when there is no list, and stale docs and Design text.

I opened all eight screenshots. I did not run a build, a full test run or an audit. I read M2 and M3 from the code and did not reproduce them. No pull request existed when I checked, so there is no CI result yet. One thing for a human to know, not raised as a finding: the page no longer says that passkey sign-in bypasses Microsoft 365 conditional access; auth.md still does. I wrote no kitchen files; review disposition in Results waits for the round that closes the findings.

## Reviewer detail

fix pass needed for open findings M1, M2, M3, M4, M5, M6, M7, M8, M9
