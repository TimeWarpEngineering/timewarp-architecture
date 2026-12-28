# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: c6508f5b60a096063e69b4274bba21e8364f4851..a409844a9c7852405b0e386b8bd861e4b71e8f3f
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 3 | 3 | 0 |
| suggestion | 0 | 3 | 0 |
| nit | 1 | 3 | 0 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: tests/container-apps/web/web-server-integration-tests/features/identity/passkey-audience-tests.cs:246

The new save refusal broke an existing integration test. Fixed: the test now expects 400 when Microsoft 365 is on with no accepted organization, and 200 with Any. It restores the mode afterwards, and the Design line is updated. Results record the file passing 7/7.

### M2 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/admin/site-settings/pages/AuthenticationPage.razor:255

A home organization with no configured domain could not get one from the page. Fixed: a home lookup now says it is already listed and offers Add domain. The stored details appear on the home row, which stays without a Remove button. A draft test covers it and evidence/authentication-page-home.png shows it.

### M3 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/settings/site-settings-state/site-settings-state.agent-page-facts.cs:43

The agent facts omitted the organization name, so an agent save erased it. Fixed: displayName is in each entraAcceptedTenants fact. A round-trip test reads the facts back through EntraTenantIds.FromJson and compares the whole record.

### M4 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/libraries/timewarp-identity/settings/entra-tenant-ids.cs:73

A listed organization could never gain a name, and a merge could drop a known one. Fixed: lookup offers Add name, Add domain or Add name and domain. TryNormalize merges field by field and keeps known values. Tests cover the merge in both orders.

### M5 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/settings/site-settings-state/site-settings-state.resolve-entra-tenant.cs:65

Messages at the box ignored organization IDs and used configuration terms. Fixed: the client and the validator now name both input types, and the lookup problems use plain words. Tests cover the empty, malformed ID and failed lookup messages.

### M6 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/admin/site-settings/pages/AuthenticationPage.razor:55

Dead code was left behind. Fixed: FormatAcceptedTenant, TryApplyLookedUpTenant, ConfigurationTenantLabel and FormatTenantLabel are gone with their tests, and a search finds no remaining reference. The already-listed decision now lives only in ApplyLookup.

### M7 — Severity: nit — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/admin/site-settings/pages/AuthenticationPage.razor:319

The setup state had poor spacing and the loading heading changed. Fixed: evidence/authentication-page-setup.png shows a gap above the button and the normal gap before Passkeys. The placeholder title is now Microsoft 365. That title change made two tests stale; see M10 and M11.

### M8 — Severity: nit — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/admin/site-settings/pages/AuthenticationPage.razor:415

The kept-list line showed when no list was stored. Fixed: it shows only when organizations are stored, and the all-combinations render test asserts it.

### M9 — Severity: nit — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/wwwroot/auth.md:157

auth.md and three Design texts were out of date. Fixed: auth.md, both resolve Design regions, the entra-tenant-ids Design region and the EntraAcceptedTenant description now match the code. The reworded description made an OpenAPI test stale; see M12.

### M10 — Severity: bug — Status: open

- Axis: general
- Location: tests/container-apps/web/web-spa-integration-tests/features/admin/assistant-settings-placement-render-tests.cs:34

Violation. The fix pass turned an existing render test red, and the recorded results did not run it. Trigger (produced): Omit_The_Assistant_Section_From_Authentication renders the unloaded page and expects `Microsoft 365 sign-in policy`. The M7 fix renamed that placeholder to `Microsoft 365`. Confirmed with one targeted command, run to check this suspected failure: `./bin/dev test --project web-spa-integration-tests --filter-class AssistantSettingsPlacement` reported Omit_The_Assistant_Section_From_Authentication failed. Impact: the suite is red. Fix: keep the new title and assert something the page still renders, such as `data-qa="AuthenticationSettings"`, so the test still proves that the Authentication page rendered. Recurrence: run the whole web-spa-integration-tests project after the fixes and record it in Results, because running only the edited files missed this.

### M11 — Severity: bug — Status: open

- Axis: general
- Location: tests/container-apps/web/web-server-integration-tests/features/identity/protected-page-deep-link-pages-tests.cs:163

Violation. The server test for the Admin, Authentication page is red, and the recorded results did not run it. Trigger (produced): Ok_Page_Given_Passkey_Administrator_Admin_Authentication_Html expects `data-qa="AuthenticationSettings"`, `data-qa="ConfigurationTenant"` and `Microsoft 365 sign-in policy`. Confirmed with one targeted command, run to check this suspected failure: `./bin/dev test --project web-server-integration-tests --filter-method Ok_Page_Given_Passkey_Administrator_Admin_Authentication_Html` gave 0 passed, 1 failed, at the AuthenticationSettings assertion. The other two strings no longer exist anywhere in source, so they would fail next. The ConfigurationTenant hook was removed in the first commit, so round 1 missed this. The likely reason for the first failure, read from the code and not confirmed in the HTML, is that prerender loads settings through AuthenticationStateListener and this host has no Microsoft 365 client ID. The page would then correctly show the not-set-up section, whose hook is `Microsoft365Setup`. Impact: the suite is red, and this test guards the signed-in prerender. Fix: check the returned HTML, then assert the hooks this state should show, for example `data-qa="Microsoft365Setup"` and `data-qa="PasskeyAccountSettings"`. Drop the removed strings and keep the sign-in fallback check. If the HTML shows neither section, treat it as a page bug and do not loosen the test. Recurrence: run the whole web-server-integration-tests project after the fixes and record it in Results.

### M12 — Severity: bug — Status: open

- Axis: general
- Location: tests/container-apps/web/web-server-integration-tests/open-api-typed-id-tests.cs:108

Violation. The fix pass turned the OpenAPI description test red, and the recorded results did not run it. Trigger (produced): Description_Attribute_Should_Reach_The_Document pins the EntraAcceptedTenant description as `An accepted Entra tenant id and the optional primary domain it was resolved from.` The M9 fix changed the attribute to `An accepted Entra tenant id with optional domain and display name.` Confirmed with one targeted command, run to check this suspected failure: `./bin/dev test --project web-server-integration-tests --filter-method Description_Attribute_Should_Reach_The_Document` gave 0 passed, 1 failed. Impact: the suite is red. Fix: keep the new description, which is accurate, and update the expected text. In the fix pass notes, say that the description changed because the record now carries a display name. Recurrence: the full web-server-integration-tests run asked for in M11 catches this.

### M13 — Severity: nit — Status: open

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/admin/site-settings/pages/AuthenticationPage.razor:296

Opportunity. The preview button keeps a stale label after its row is removed. Trigger (produced): look up a listed organization that lacks a domain, so the preview offers `Add domain`, then press Remove on that row. RemoveTenant clears the message but not Pending or AddLabel. The preview stays with `Add domain`, and pressing it adds the whole organization back. Before the fix pass the label came from the message, so it went back to `Add organization`. This was read from the code and not reproduced. Fix: set Pending to null in RemoveTenant when it is for the removed organization. Recurrence: a draft test that looks up a listed organization, removes it, and asserts that the preview is gone.

## Evidence

- authentication-page.png
- authentication-page-setup.png
- authentication-page-home.png

## Reviewer summary

Round 2 review of task 714 at a409844a9. I reviewed the fix commit 4007c977d and the code it reaches.

All nine round 1 findings are fixed. The product code is in good shape. The walk still needs a fix pass, because three existing tests are red and the recorded results never ran them. The changes needed are test updates, plus one small page fix.

- M10: the SPA placement test still expects the old heading `Microsoft 365 sign-in policy`, which the M7 fix removed.
- M11: the server deep-link test for Admin, Authentication still expects hooks and text from the old page. Its `ConfigurationTenant` hook was already gone in round 1, and I missed it then.
- M12: the OpenAPI test pins the old description of an accepted organization, which the M9 fix reworded.
- M13 (nit): the preview button keeps saying `Add domain` after its row is removed.

I ran three targeted test methods, one per suspected failure, and each gave 0 passed, 1 failed. The commands are in the findings. I did not run a full build, a full test run or an audit.

M1 is the same kind of miss as M10 to M12: a change broke a test outside the files that were run. The fix pass should therefore run all of web-spa-integration-tests and web-server-integration-tests and record both. I also searched the tests for every page hook and string this task removed, and found no other stale assertion. That search cannot find tests that depend on changed behaviour.

I opened the required screenshot and the two that changed in the fix pass; all three read well as product pages. There is no pull request yet, so there is no CI result. The branch was 5 commits behind master when I started. I wrote no kitchen files. The review disposition in Results waits for the round that closes the findings.

## Reviewer detail

fix pass needed for open findings M10, M11, M12, M13
