# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: d003576a73f629fdae9127e07693b63a9393c372..4efcfc81bc867e0e2470de388cb0370399ec9360
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/container-apps/web/projects/web-server/entra-provisioning-endpoints.cs:68

Violation. The granted-scope check compared the token response scope only with the bare permission name, while the request uses the fully qualified https://graph.microsoft.com/ form, so live discover and confirm would return 403. Fixed: Granted accepts the bare and the qualified form, case-insensitively. The TestServer test redeems both forms.

### M2 — Severity: bug — Status: fixed

- Location: source/container-apps/web/projects/web-server/entra-provisioning-endpoints.cs:68

Violation. A read session was rejected when the token also carried Application.ReadWrite.All, which blocked rediscovery after write consent. Fixed: read accepts either grant and still stores a null revision, so it can only plan. Write still requires the write scope. The test covers a read response with both scopes, and a read-only response refused for confirm. The guide now says the token may carry more.

### M3 — Severity: bug — Status: fixed

- Location: source/container-apps/web/projects/web-server/entra-provisioning.cs:229

Violation. A definite addPassword refusal was recorded as a lost password, and a browser disconnect could lose an issued secret. Fixed: 4xx except 408 clears PasswordPending and saves Password refused. Cancellation is checked before the pending save, and the call then runs with CancellationToken.None. Tests cover 403, 404 and a disconnect during issuance, with one password issued. No response, timeout and 5xx stay pending.

### M4 — Severity: bug — Status: fixed

- Location: tests/container-apps/web/web-server-integration-tests/features/identity/entra-provisioning-tests.cs:321

Violation. The endpoint authorization layer had no tests. Fixed: a TestServer test runs Register and Map through real OIDC callbacks with signed synthetic tokens. It covers a missing permission, missing antiforgery token, missing scope, wrong tenant, another session, replay, plan and apply mismatch, a stale revision and one confirmed apply. A second test proves no route when disabled, and the ordinary sign-in test asserts openid profile. The runs are recorded in Results.

### M5 — Severity: suggestion — Status: fixed

- Location: skills/tw-deploy/references/entra-provisioning.md:1

Opportunity. The operator guide did not ship with generated apps. Fixed: the content moved to skills/tw-deploy/references/entra-provisioning.md and is linked from SKILL.md. documentation/ keeps only a pointer, and Results record the shipped copy in both smoke apps.

### M6 — Severity: suggestion — Status: fixed

- Location: source/container-apps/web/projects/web-server/entra-provisioning.cs:64

Opportunity. The baseline digest included the target ClientSecret, so rotating it stopped activation. Fixed: the digest lists the identifying settings without the secret. The test shows a rotated secret stays Active with the new value, and a changed client ID or authority still conflicts. The guide documents rotation.

### M7 — Severity: nit — Status: fixed

- Location: source/container-apps/web/features/settings/authentication-wiring-application.cs:8

Opportunity. Three Design regions said the home tenant is only a GUID TenantId. Fixed: all three named places now point at EntraAuthenticationOptions.HomeTenantId. The same outdated rule in user-visible copy and other files is raised separately as M9.

### M8 — Severity: nit — Status: fixed

- Location: source/container-apps/web/projects/web-server/entra-provisioning.cs:168

Opportunity. Personal-account audiences were reported as unknown. Fixed: they return an Unsupported audience action that names the needed change, an unrecognized or missing value stays Unknown, and an explicit supported flag blocks writes. The test covers both personal audiences and an unrecognized value with zero writes.

### M9 — Severity: suggestion — Status: open

- Location: source/container-apps/web/projects/web-spa/features/admin/site-settings/pages/AuthenticationPage.razor:530

Opportunity. Shipped copy still gives the old home tenant rule, which this feature makes untrue. The page help says the home tenant is Authentication:Entra:TenantId when it is a tenant id, change it in configuration. wwwroot/auth.md lines 209 to 213 say organizations and common give no home tenant and the stored list is the whole rule. The ConfigurationHomeTenantId description at get-site-settings-contracts.cs:72 says the home is a GUID TenantId. Trigger (produced): managed wiring activates, which sets TenantId to organizations and RegistrationHomeTenantId to the home. Impact: the page shows a fixed home tenant row while its help points the administrator to a setting that holds organizations, and auth.md tells readers that no home tenant is accepted when one is. The task asks for an explicit distinction between authority and home tenant. Fix: in all three places say the home tenant is the tenant GUID in TenantId, or RegistrationHomeTenantId when TenantId is organizations or common, and that without it only the stored list applies. In the same pass, correct the same sentence in the Design regions of entra-sign-in-mode-application.cs:9, i-entra-sign-in-policy-application.cs:8, site-settings-entra-sign-in-policy-application.cs:11, authentication-setup-checklist-application.cs:30 and site-settings.cs:24, and in source/libraries/timewarp-identity/overview.md:67, by pointing at EntraAuthenticationOptions.HomeTenantId or using the same wording. Retake evidence/authentication-page.png after the help text changes. Recurrence: assert the TenantAcceptanceHelp text names RegistrationHomeTenantId in the existing Authentication page render tests.

## Reviewer notes

Reviewed the fix delta d003576a7..4efcfc81b: the provisioning endpoints, the reconciler, the new tests, the moved guide, the edited Design regions, the recorded Results and the Authentication page screenshot. Each round 1 fix was traced through the code and matched to a test or a recorded run, and M1 to M8 are fixed. The password state change is correct on its failure paths: a definite refusal is retryable, an ambiguous outcome still needs operator reconciliation, and an issued secret is saved before any cancellable call. The write grant stays bound to the session and the confirmed revision. Requesting only openid is sufficient for the tid check, because the Microsoft claims reference lists no scope requirement for tid. The recorded gates cover the delta, so no gate was run. In the screenshot, the title, breadcrumb, sections and the fixed home tenant row match the page's purpose, and tenant data is masked. The help paragraph below the tenant list describes the home tenant by the old rule, and auth.md and the contract description repeat it. That is M9, the only open finding.
