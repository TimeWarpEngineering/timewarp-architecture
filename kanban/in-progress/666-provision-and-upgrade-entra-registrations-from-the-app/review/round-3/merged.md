# Review round 3 — merged

Written by the host from review/round-3/verdict.json.

- Scope reviewed: 4efcfc81bc867e0e2470de388cb0370399ec9360..3a553ae538af5d361b8438dbe334a9a8aef22c43
- Round: 3
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 4 | 0 |
| suggestion | 0 | 3 | 0 |
| nit | 0 | 2 | 0 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-server/entra-provisioning-endpoints.cs:68

Violation. The granted-scope check compared the token response scope only with the bare permission name, while the request uses the fully qualified https://graph.microsoft.com/ form, so live discover and confirm would return 403. Fixed in round 2: both forms are accepted, case-insensitively, and the TestServer test redeems both. This file is unchanged in the round 3 delta.

### M2 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-server/entra-provisioning-endpoints.cs:68

Violation. A read session was rejected when the token also carried Application.ReadWrite.All, which blocked rediscovery after write consent. Fixed in round 2: read accepts either grant and can still only plan; write still requires the write scope. This file is unchanged in the round 3 delta.

### M3 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-server/entra-provisioning.cs:229

Violation. A definite addPassword refusal was recorded as a lost password, and a browser disconnect could lose an issued secret. Fixed in round 2: a 4xx other than 408 clears the pending state and allows retry, and issuance no longer follows the browser's cancellation. Tests cover 403, 404 and a disconnect. This file is unchanged in the round 3 delta.

### M4 — Severity: bug — Status: fixed

- Axis: general
- Location: tests/container-apps/web/web-server-integration-tests/features/identity/entra-provisioning-tests.cs:321

Violation. The endpoint authorization layer had no tests. Fixed in round 2: a TestServer test runs the real OIDC callbacks with signed synthetic tokens across the denial cases and one confirmed apply, and a second test proves no route is mapped when provisioning is disabled. This file is unchanged in the round 3 delta.

### M5 — Severity: suggestion — Status: fixed

- Axis: general
- Location: skills/tw-deploy/references/entra-provisioning.md:1

Opportunity. The operator guide did not ship with generated apps. Fixed in round 2: the content lives in skills/tw-deploy/references/entra-provisioning.md, is linked from SKILL.md, and documentation/ keeps only a pointer.

### M6 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-server/entra-provisioning.cs:64

Opportunity. The baseline digest included the target ClientSecret, so rotating it stopped activation. Fixed in round 2: the digest covers only the identifying settings. The test shows a rotated secret stays Active and a changed client ID or authority still conflicts.

### M7 — Severity: nit — Status: fixed

- Axis: general
- Location: source/container-apps/web/features/settings/authentication-wiring-application.cs:8

Opportunity. Three Design regions said the home tenant is only a GUID TenantId. Fixed in round 2: they point at EntraAuthenticationOptions.HomeTenantId.

### M8 — Severity: nit — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-server/entra-provisioning.cs:168

Opportunity. Personal-account audiences were reported as unknown. Fixed in round 2: they return an Unsupported audience action that names the needed change, unrecognized values stay Unknown, and an explicit flag blocks writes.

### M9 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/admin/site-settings/pages/AuthenticationPage.razor:530

Opportunity. Shipped copy gave the old home tenant rule and sent the administrator to a setting that holds organizations once managed wiring is active. Fixed in round 3: the page help, wwwroot/auth.md and the ConfigurationHomeTenantId description name RegistrationHomeTenantId for organizations and common, and say that without a home tenant only listed tenants are accepted. This matches EntraAuthenticationOptions.HomeTenantId. The five Design regions and overview.md named in the finding are corrected, the render test asserts that the help names RegistrationHomeTenantId, and the screenshot was retaken.

## Evidence

- authentication-page.png

## Reviewer summary

Round 3 reviewed the fix delta 4efcfc81b..3a553ae53. M9, the only open finding, is fixed, and I found nothing new. All nine findings are now fixed and the disposition is clean.

The Authentication page help, the shipped auth.md and the API field description now match the code. A tenant GUID in Authentication:Entra:TenantId is the home tenant. For organizations or common, the home tenant comes from RegistrationHomeTenantId. With neither, Restricted mode accepts only listed tenants. The five Design regions and overview.md named in M9 were corrected too, and a render test now checks that the help names RegistrationHomeTenantId.

I opened the retaken screenshot. The page shows the organizations authority, the masked fixed home row and the new help text, and they agree with each other.

I ran no build, test or audit. The recorded Results for this fix show a build with no warnings or errors, the Authentication page test class passing, and the repo audit passing with one unrelated warning for task 663. Template smoke was not rerun after this copy-only change; it last passed in the round 1 fix pass. No live tenant was contacted. The implementer restatement matches the task, so I recorded no misread. I added the round 3 disposition under Results in work.md.

Follow-up outside this task: the `dotnet user-secrets set` command at auth.md line 306 uses curly quotes, so pasting it into a shell would put the quote characters into the key and value. This branch did not touch that line, so I did not raise it as a finding.
