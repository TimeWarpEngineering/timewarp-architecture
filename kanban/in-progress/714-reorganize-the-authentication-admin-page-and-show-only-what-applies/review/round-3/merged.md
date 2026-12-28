# Review round 3 — merged

Written by the host from review/round-3/verdict.json.

- Scope reviewed: a409844a9c7852405b0e386b8bd861e4b71e8f3f..cc7c5d30aa1762065a21b538f4abac78e8af399f
- Round: 3
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 6 | 0 |
| suggestion | 0 | 3 | 0 |
| nit | 0 | 4 | 0 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: tests/container-apps/web/web-server-integration-tests/features/identity/passkey-audience-tests.cs:246

The new save refusal broke an existing integration test. Fixed in round 2: the test expects 400 when Microsoft 365 is on with no accepted organization, and 200 with Any. The full server project is now recorded as passing.

### M2 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/admin/site-settings/pages/AuthenticationPage.razor:255

A home organization with no configured domain could not get one from the page. Fixed in round 2: a home lookup says it is already listed and offers Add domain, and the home row stays without a Remove button.

### M3 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/settings/site-settings-state/site-settings-state.agent-page-facts.cs:43

The agent facts omitted the organization name, so an agent save erased it. Fixed in round 2: displayName is in each entraAcceptedTenants fact, and a round-trip test compares the whole record.

### M4 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/libraries/timewarp-identity/settings/entra-tenant-ids.cs:73

A listed organization could never gain a name, and a merge could drop a known one. Fixed in round 2: lookup offers the missing details, and TryNormalize merges field by field and keeps known values.

### M5 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/settings/site-settings-state/site-settings-state.resolve-entra-tenant.cs:65

Messages at the box ignored organization IDs and used configuration terms. Fixed in round 2: the client and the validator name both input types in plain words.

### M6 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/admin/site-settings/pages/AuthenticationPage.razor:55

Dead label formatters and a duplicate already-listed decision were left behind. Fixed in round 2: they are gone with their tests, and the decision lives only in ApplyLookup.

### M7 — Severity: nit — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/admin/site-settings/pages/AuthenticationPage.razor:319

The setup state had poor spacing and the loading heading changed. Fixed in round 2: the spacing is corrected and the placeholder title is Microsoft 365. The tests that change made stale are fixed under M10 and M11.

### M8 — Severity: nit — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/admin/site-settings/pages/AuthenticationPage.razor:415

The kept-list line showed when no list was stored. Fixed in round 2: it shows only when organizations are stored.

### M9 — Severity: nit — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/wwwroot/auth.md:157

auth.md and several Design texts were out of date. Fixed in round 2: they match the code. The OpenAPI test the reworded description made stale is fixed under M12.

### M10 — Severity: bug — Status: fixed

- Axis: general
- Location: tests/container-apps/web/web-spa-integration-tests/features/admin/assistant-settings-placement-render-tests.cs:34

The placement test expected the old heading. Fixed: it now asserts data-qa="AuthenticationSettings", which the unloaded page renders, so it still proves the Authentication page rendered. Results record this file passing 2/2 and the full SPA project 838/838.

### M11 — Severity: bug — Status: fixed

- Axis: general
- Location: tests/container-apps/web/web-server-integration-tests/features/identity/protected-page-deep-link-pages-tests.cs:163

The server deep-link test expected hooks and text from the old page. Fixed: it asserts Microsoft365Setup, OpenEntraGuide, PasskeyAccountSettings and AuthenticationSave, and still rejects the sign-in fallback. The implementer recorded inspecting the signed-in server HTML first. This is not a weakened test: the dropped hooks exist nowhere in source, and the new assertions prove settings loaded during prerender. Results record this file passing 9/9 and the full server project 786/786.

### M12 — Severity: bug — Status: fixed

- Axis: general
- Location: tests/container-apps/web/web-server-integration-tests/open-api-typed-id-tests.cs:108

The OpenAPI test pinned the old description of an accepted organization. Fixed: the expected text matches the new attribute, and the fix pass notes give the reason, that the record now carries a display name. Results record this file passing 5/5.

### M13 — Severity: nit — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/admin/site-settings/pages/AuthenticationPage.razor:299

The preview kept a stale Add domain label after its row was removed. Fixed: RemoveTenant clears Pending when it is for the removed organization, and leaves a preview of another organization alone. The draft test Clear_The_Domain_Preview_When_Removing_The_Organization covers it, and evidence/authentication-page-removed.png shows the result.

## Evidence

- authentication-page.png
- authentication-page-removed.png

## Reviewer summary

Round 3 review of task 714 at cc7c5d30a. I reviewed the round 2 fix commit a02a22ef0 and the code it reaches. All four open findings are fixed, I found nothing new, and all 13 findings from the three rounds are now closed.

- M10, M11, M12: the three red tests now match the page and the API description. The Authentication deep-link test checks the not-set-up section, the guide button, the passkey section and the Save button, and it still rejects the sign-in fallback. The implementer recorded that they inspected the real server HTML before changing it.
- M13: removing an organization now also dismisses its pending preview. A new draft test covers this, and it would fail without the fix.

I ran no tests, build or audit this round. The recorded results cover the change: the build has zero warnings and errors, both full integration projects pass (SPA 838/838, server 786/786, no skips), and the audit has zero failures and five warnings.

I opened the required screenshot and the new one for the removal case. Both read well as product pages. The implementer's restatement matches the task, so there is no misread to record.

I added the review disposition (clean) to Results in work.md and left it unstaged for the host. I did not check for a pull request or CI. The branch was 7 commits behind master when I started; those commits are all kanban landings by title.
