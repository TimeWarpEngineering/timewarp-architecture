# Review round 3 — general

Written by the host from review/round-3/verdict.json.

- Scope reviewed: 4efcfc81bc867e0e2470de388cb0370399ec9360..3a553ae538af5d361b8438dbe334a9a8aef22c43
- Round: 3
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/container-apps/web/projects/web-server/entra-provisioning-endpoints.cs:68

Violation. The granted-scope check compared the token response scope only with the bare permission name, while the request uses the fully qualified https://graph.microsoft.com/ form, so live discover and confirm would return 403. Fixed in round 2: both forms are accepted, case-insensitively, and the TestServer test redeems both. This file is unchanged in the round 3 delta.

### M2 — Severity: bug — Status: fixed

- Location: source/container-apps/web/projects/web-server/entra-provisioning-endpoints.cs:68

Violation. A read session was rejected when the token also carried Application.ReadWrite.All, which blocked rediscovery after write consent. Fixed in round 2: read accepts either grant and can still only plan; write still requires the write scope. This file is unchanged in the round 3 delta.

### M3 — Severity: bug — Status: fixed

- Location: source/container-apps/web/projects/web-server/entra-provisioning.cs:229

Violation. A definite addPassword refusal was recorded as a lost password, and a browser disconnect could lose an issued secret. Fixed in round 2: a 4xx other than 408 clears the pending state and allows retry, and issuance no longer follows the browser's cancellation. Tests cover 403, 404 and a disconnect. This file is unchanged in the round 3 delta.

### M4 — Severity: bug — Status: fixed

- Location: tests/container-apps/web/web-server-integration-tests/features/identity/entra-provisioning-tests.cs:321

Violation. The endpoint authorization layer had no tests. Fixed in round 2: a TestServer test runs the real OIDC callbacks with signed synthetic tokens across the denial cases and one confirmed apply, and a second test proves no route is mapped when provisioning is disabled. This file is unchanged in the round 3 delta.

### M5 — Severity: suggestion — Status: fixed

- Location: skills/tw-deploy/references/entra-provisioning.md:1

Opportunity. The operator guide did not ship with generated apps. Fixed in round 2: the content lives in skills/tw-deploy/references/entra-provisioning.md, is linked from SKILL.md, and documentation/ keeps only a pointer.

### M6 — Severity: suggestion — Status: fixed

- Location: source/container-apps/web/projects/web-server/entra-provisioning.cs:64

Opportunity. The baseline digest included the target ClientSecret, so rotating it stopped activation. Fixed in round 2: the digest covers only the identifying settings. The test shows a rotated secret stays Active and a changed client ID or authority still conflicts.

### M7 — Severity: nit — Status: fixed

- Location: source/container-apps/web/features/settings/authentication-wiring-application.cs:8

Opportunity. Three Design regions said the home tenant is only a GUID TenantId. Fixed in round 2: they point at EntraAuthenticationOptions.HomeTenantId.

### M8 — Severity: nit — Status: fixed

- Location: source/container-apps/web/projects/web-server/entra-provisioning.cs:168

Opportunity. Personal-account audiences were reported as unknown. Fixed in round 2: they return an Unsupported audience action that names the needed change, unrecognized values stay Unknown, and an explicit flag blocks writes.

### M9 — Severity: suggestion — Status: fixed

- Location: source/container-apps/web/projects/web-spa/features/admin/site-settings/pages/AuthenticationPage.razor:530

Opportunity. Shipped copy gave the old home tenant rule and sent the administrator to a setting that holds organizations once managed wiring is active. Fixed in round 3: the page help, wwwroot/auth.md and the ConfigurationHomeTenantId description name RegistrationHomeTenantId for organizations and common, and say that without a home tenant only listed tenants are accepted. This matches EntraAuthenticationOptions.HomeTenantId. The five Design regions and overview.md named in the finding are corrected, the render test asserts that the help names RegistrationHomeTenantId, and the screenshot was retaken.

## Reviewer notes

Reviewed the round 3 fix delta 4efcfc81b..3a553ae53: page help text, auth.md, the site settings API description, five Design regions, overview.md, one render assertion, the retaken screenshot, and the round 2 fix record in work.md. The delta changes copy, comments and one test assertion, with no behavior change.

Compared the new wording with EntraAuthenticationOptions.HomeTenantId, which takes a GUID TenantId first and otherwise RegistrationHomeTenantId. The wording is accurate in every changed place. A search of source, skills, tests, tools and documentation found no remaining copy that says organizations or common gives no home tenant. The TrustedTenants validator message still says a GUID TenantId is always accepted, which remains true.

The new assertion is tied to the TenantAcceptanceHelp element, so it fails if that help stops naming the setting. No check was weakened.

Judged the Authentication page from the screenshot. The title matches the content, the fixed home row sits in the accepted tenant list with its label, and the help directly below explains where the home tenant comes from. The authority line reads organizations, which agrees with that help. The tenant is masked.

M1 to M8 stay fixed; this delta does not touch the provisioning service, endpoints or their tests. The recorded Results cover the delta with a build, the filtered page test class and the audit. No targeted command, build, test or audit was run for this review. The implementer restatement matches the task. No open findings.
