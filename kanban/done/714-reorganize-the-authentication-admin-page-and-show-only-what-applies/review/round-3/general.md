# Review round 3 — general

Written by the host from review/round-3/verdict.json.

- Scope reviewed: a409844a9c7852405b0e386b8bd861e4b71e8f3f..cc7c5d30aa1762065a21b538f4abac78e8af399f
- Round: 3
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: tests/container-apps/web/web-server-integration-tests/features/identity/passkey-audience-tests.cs:246

The new save refusal broke an existing integration test. Fixed in round 2: the test expects 400 when Microsoft 365 is on with no accepted organization, and 200 with Any. The full server project is now recorded as passing.

### M2 — Severity: bug — Status: fixed

- Location: source/container-apps/web/projects/web-spa/features/admin/site-settings/pages/AuthenticationPage.razor:255

A home organization with no configured domain could not get one from the page. Fixed in round 2: a home lookup says it is already listed and offers Add domain, and the home row stays without a Remove button.

### M3 — Severity: bug — Status: fixed

- Location: source/container-apps/web/projects/web-spa/features/settings/site-settings-state/site-settings-state.agent-page-facts.cs:43

The agent facts omitted the organization name, so an agent save erased it. Fixed in round 2: displayName is in each entraAcceptedTenants fact, and a round-trip test compares the whole record.

### M4 — Severity: suggestion — Status: fixed

- Location: source/libraries/timewarp-identity/settings/entra-tenant-ids.cs:73

A listed organization could never gain a name, and a merge could drop a known one. Fixed in round 2: lookup offers the missing details, and TryNormalize merges field by field and keeps known values.

### M5 — Severity: suggestion — Status: fixed

- Location: source/container-apps/web/projects/web-spa/features/settings/site-settings-state/site-settings-state.resolve-entra-tenant.cs:65

Messages at the box ignored organization IDs and used configuration terms. Fixed in round 2: the client and the validator name both input types in plain words.

### M6 — Severity: suggestion — Status: fixed

- Location: source/container-apps/web/projects/web-spa/features/admin/site-settings/pages/AuthenticationPage.razor:55

Dead label formatters and a duplicate already-listed decision were left behind. Fixed in round 2: they are gone with their tests, and the decision lives only in ApplyLookup.

### M7 — Severity: nit — Status: fixed

- Location: source/container-apps/web/projects/web-spa/features/admin/site-settings/pages/AuthenticationPage.razor:319

The setup state had poor spacing and the loading heading changed. Fixed in round 2: the spacing is corrected and the placeholder title is Microsoft 365. The tests that change made stale are fixed under M10 and M11.

### M8 — Severity: nit — Status: fixed

- Location: source/container-apps/web/projects/web-spa/features/admin/site-settings/pages/AuthenticationPage.razor:415

The kept-list line showed when no list was stored. Fixed in round 2: it shows only when organizations are stored.

### M9 — Severity: nit — Status: fixed

- Location: source/container-apps/web/projects/web-spa/wwwroot/auth.md:157

auth.md and several Design texts were out of date. Fixed in round 2: they match the code. The OpenAPI test the reworded description made stale is fixed under M12.

### M10 — Severity: bug — Status: fixed

- Location: tests/container-apps/web/web-spa-integration-tests/features/admin/assistant-settings-placement-render-tests.cs:34

The placement test expected the old heading. Fixed: it now asserts data-qa="AuthenticationSettings", which the unloaded page renders, so it still proves the Authentication page rendered. Results record this file passing 2/2 and the full SPA project 838/838.

### M11 — Severity: bug — Status: fixed

- Location: tests/container-apps/web/web-server-integration-tests/features/identity/protected-page-deep-link-pages-tests.cs:163

The server deep-link test expected hooks and text from the old page. Fixed: it asserts Microsoft365Setup, OpenEntraGuide, PasskeyAccountSettings and AuthenticationSave, and still rejects the sign-in fallback. The implementer recorded inspecting the signed-in server HTML first. This is not a weakened test: the dropped hooks exist nowhere in source, and the new assertions prove settings loaded during prerender. Results record this file passing 9/9 and the full server project 786/786.

### M12 — Severity: bug — Status: fixed

- Location: tests/container-apps/web/web-server-integration-tests/open-api-typed-id-tests.cs:108

The OpenAPI test pinned the old description of an accepted organization. Fixed: the expected text matches the new attribute, and the fix pass notes give the reason, that the record now carries a display name. Results record this file passing 5/5.

### M13 — Severity: nit — Status: fixed

- Location: source/container-apps/web/projects/web-spa/features/admin/site-settings/pages/AuthenticationPage.razor:299

The preview kept a stale Add domain label after its row was removed. Fixed: RemoveTenant clears Pending when it is for the removed organization, and leaves a preview of another organization alone. The draft test Clear_The_Domain_Preview_When_Removing_The_Organization covers it, and evidence/authentication-page-removed.png shows the result.

## Reviewer notes

Reviewed the delta since round 2 (a409844a9 to cc7c5d30a): the RemoveTenant change in AuthenticationPage.razor, the three updated tests, the new draft test, the new screenshot and the recorded results.

The RemoveTenant change is correct. It clears the preview only for the removed organization. A preview for another organization keeps its label, which stays accurate. The home row has no Remove button, so it cannot reach this path. The new test uses settings with Microsoft 365 set up and on, so the organization list renders and the test would fail without the fix.

The three test updates match current behaviour and do not weaken the checks. A search finds no remaining use of the old heading or the removed hooks.

The recorded results now include full runs of both integration projects, which was the gap behind M1 and M10 to M12. I ran no commands beyond reading.

Product page check: authentication-page.png has a title that matches its content, two clear sections, the home organization marked and fixed, plain labels, and the reminder under Passkeys. authentication-page-removed.png shows the row and preview gone, the home organization kept, and Unsaved changes next to Cancel and Save.

The implementer's restatement matches the task. No new findings.
