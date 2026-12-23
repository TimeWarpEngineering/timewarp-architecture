## Goal (implementer restatement)

Give Architecture a server-owned provisioning flow for an authorized administrator to create a multitenant Microsoft Entra app registration or upgrade an existing registration in place, without the Azure portal or a terminal for routine operation. Keep the flow explicit about authorization, consent, and the distinction between the registration audience, OIDC authority, home tenant, and restricted SiteSettings policy. This serves the browser setup and ongoing administration task.
- Design and implement secure first-run bootstrap when the target registration does not yet exist. Document how a trusted provisioning client is supplied, configured and approved independently of the target. Define minimum delegated Microsoft Graph authorization, credential and token lifetime, administrator access, and the external tenant-admin approval path. Require deliberate confirmation and granted permission before writes. Keep ongoing sign-in free of provisioning Graph write access and never silently grant consent.
- Provide shared server status, read-only discovery, plan, and authorized apply operations. Identify registrations by tenant and stable ID. Read back the actual supported account audience or surface it as unknown with an actionable reason. Create once or update the existing app in place, preserving its client ID, redirects, credentials and applicable service principals. Use a shared multitenant registration, without creating a separate app registration per accepted tenant. Review CLI parity and preserve current single-tenant installs and ordinary CLI operation.
- Trace current host configuration sources and precedence, including user secrets and Aspire deployment settings. Define a supported protected store and activation path for managed wiring. Surface conflicts and drift; an override must never masquerade as active settings. Keep issuer validation on. Separate home tenant identity from OIDC authority, carry the current home tenant into effective Restricted policy before switching to organizations, and never silently change Restricted to Any. Support tenant add and remove through SiteSettings without restart.
- Make create and upgrade resumable, idempotent and observable across Graph, local writes and activation. Prove handling of cancellation, lost authorization, policy denial, concurrent change, failed readback and partial writes. Provide safe recovery and a passkey administrator path; redact credentials and tenant-user data from logs and evidence.
- Test fresh creation, existing single-tenant compatibility, an in-place upgrade, and a denied third tenant. Reproduce the original TimeWarp/Crunchit AADSTS50020 failure with sanitized fixtures, then verify both intended tenants can complete the simulated sign-in and issuer validation remains enforced. Keep tenant IDs and emails out of tracked fixtures and evidence.

- 2026-12-23. The owner approved deterministic verification for this task. Finish the server provisioning workflow, managed activation, durable reconciliation and recovery, and verify them with deterministic Graph integration tests. Exercise fresh creation, in-place upgrade, authorization failures, partial writes, retries and third-tenant rejection. Run the normal review and CI gates. The operations still require an independently approved provisioning client and explicit authorization in live use. Do not make live tenant changes in this task. Task 667 owns the authorized in-place browser upgrade on the existing development app. Task 669 owns live creation on the next actual generated app. These live checks are no longer prerequisites for task 666.

## Session

The Web.Server configuration and Aspire publish trace, CLI parity review, recovery steps and proposed authorization boundary are in documentation/developer/guides/entra-provisioning.md. The ordinary CLI still writes the selected tenant GUID. OIDC still requests openid and profile and pins issuer to tid. SiteSettings is fetched for each policy evaluation.

No approved disposable targets, independent provisioning client or authorized cross-directory test accounts were identified in the task, deployment environment or Web.Server provisioning settings. An available Azure CLI login does not designate disposable resources. No directory changes attempted. The host must retain the task in progress. The server Graph workflow, durable reconciliation, managed activation and end-to-end proof remain outstanding.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Blocked — 2026-12-23T15:31:36Z
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Blocked — 2026-12-23T16:09:46Z
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-23T16:25:23Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 255c01cf-12a0-4722-a281-4dfa8fc30247, max-turns 200, artifacts verdict.json — 2026-12-23T16:29:04Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-23T16:49:27Z
- Implement oracle: implement-fix-3 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-23T17:00:45Z

## Previous results

Preserve the home tenant in Restricted policy when the OIDC authority changes to organizations. Existing GUID authorities continue to imply home. A configured registration home must agree with a single-tenant authority. This is partial progress and does not provision a registration.

### How to validate

- Smoke with a legacy GUID authority, then organizations with RegistrationHomeTenantId and one additional Restricted tenant. Expect home and the listed tenant to pass local policy and a third to fail. Expect a conflicting single-tenant home to fail startup validation.
- `./bin/dev build` passed with 0 warnings and 0 errors after correcting TWA0023 parameter names.
- `./bin/dev test source/container-apps/web/features/identity/entra-sign-in-policy-tests.cs` passed all 16 tests.
- `ganda repo audit --fix` passed 45 checks with zero failures and one unrelated task 663 kanban warning.

## Previous blocker (superseded by the resume note)

2026-12-23: Authorize live verification and provide an independently approved provisioning client, disposable registrations and test accounts across the intended and denied tenants. Verify creation, in-place upgrade, both intended sign-ins and third-tenant rejection.

## Session follow-up

Resumed under the 2026-12-23 offline-only instruction. No live tenant calls or changes. The implementation supports one server with a persistent protected directory and a vault-supplied independent key. An explicit restart activates verified wiring. The prior CLI and the passkey session path are unchanged. The protocol serves the browser setup task. This change adds server operations and no new page.

The sanitized directory fixture models AADSTS50020 before the ticket reaches the server. After upgrade it feeds synthetic issuer and tenant data through EntraIssuerValidator and SiteSettingsEntraSignInPolicy. This exercises issuer matching and tenant decisions. It cannot establish that Microsoft issues a real ticket or accepts the bootstrap client's delegated grants.

## Session verification

The revised scope assigns live upgrade to 667 and live creation to 669. Verify the existing home sign-in before changing the registration, and check that unknown audience discovery cannot authorize a write. Use synthetic directories only.

## Results

Add opt-in server operations for a SettingsWrite administrator to discover, confirm and reconcile one shared Entra registration. Separate delegated Graph challenges from ordinary sign-in. Preserve existing redirects and credentials on upgrade, store recovery state encrypted, and activate verified organizations wiring with the original home tenant after restart. Ship operator setup, consent, credential recovery and rollback instructions with generated apps. Accept both Graph scope formats and keep discovery read-only even with prior write consent. Allow retries after definite password refusals, preserve issued secrets across browser disconnects and accept credential rotation on existing registrations. Distinguish unsupported personal audiences from unknown values.

### How to validate

- Smoke with the protected directory and a separate approved client as described in documentation/developer/guides/entra-provisioning.md. Expect discovery to perform only Graph reads and stale or denied writes to stop before activation.
- Smoke creation and in-place upgrade using the synthetic Graph handler. Expect AADSTS50020 for the partner before upgrade and no writes for an unknown audience. Expect the original client ID on upgrade, no duplicate registration after retry, home and partner sign-in success, rejection of a third organization, and continued passkey access. Live verification belongs to tasks 667 and 669.
- `./bin/dev check-version` passed for the template and platform pins.
- `./bin/dev build` passed with zero errors and zero warnings on resume. The following three files ran together in one command.
- `./bin/dev test tests/container-apps/web/web-server-integration-tests/features/identity/entra-provisioning-tests.cs --no-build` passed 3 tests including the new legacy home and unknown audience checks. This project file has no standalone guard. The CLI filtered the Jaribu project by class.
- `./bin/dev test tests/container-apps/web/web-server-integration-tests/features/identity/entra-issuer-validator-tests.cs --no-build` passed 5 project tests in the combined file run. No standalone guard.
- `./bin/dev test source/container-apps/web/features/identity/entra-sign-in-policy-tests.cs --no-build` passed 16 tests in the combined file run.
- `./bin/dev template-smoke` passed on the default generated application after correcting CA1307.
- `ganda repo audit --fix` passed 45 checks with no failures and one unrelated kanban-landed warning for task 663.

### Round 1 fixes and validation

- M1, M2 and M4. Smoke the real TestServer OIDC callbacks with signed synthetic tokens. Expect both scope formats, read with prior write consent, and only one confirmed session-bound apply. Expect denial for a missing permission, missing antiforgery token, wrong tenant, missing scope, replay, wrong session, mismatched action or stale confirmation. Expect no route when disabled.
- M3, M6 and M8. Smoke Graph refusals, disconnect during issuance, restart with a rotated secret, changed client or authority, and both personal audiences. Expect 403 and 404 to allow retry, one password after disconnect, active rotated wiring, conflicts for changed identity and zero writes for unsupported audiences.
- M5 and M7. See [Authentication](evidence/authentication-page.png) and [evidence notes](evidence/readme.md). The page change updates Design text only. Aspire could not bind port 22124 with `./bin/dev run`. Ran the built Web.Server on an isolated HTTPS port with local service discovery and used playwright-cli with a virtual passkey. Masked tenant information at capture.
- `./bin/dev build` passed with zero errors and warnings after fixing TWA0023 test names.
- Ran both project files together with `./bin/dev test <files> --no-build`. Neither has a standalone JARIBU_MULTI guard.
- `tests/container-apps/web/web-server-integration-tests/features/identity/entra-provisioning-tests.cs` passed 6 tests.
- `tests/container-apps/web/web-server-integration-tests/features/identity/entra-oidc-handler-round-trip-tests.cs` passed 1 test including unchanged ordinary sign-in scopes.
- `./bin/dev lint-skills` passed.
- `./bin/dev check-version` passed.
- `./bin/dev template-smoke` passed. Both SmokeDefault and Contoso.Shop contain an identical deployment guide.
- `ganda repo audit --fix` passed 45 checks with zero failures and one unrelated kanban-landed warning for task 663.

### Round 2 fix and validation

- M9. Smoke Restricted mode with an organizations authority and a configured registration home. Expect a fixed home row and help identifying RegistrationHomeTenantId. Without a home, only listed tenants qualify. Updated the page, API description, shipped guides and Design regions together.
- `./bin/dev build` passed with zero warnings and errors after shortening the render assertion to resolve TWA0038.
- `./bin/dev test tests/container-apps/web/web-spa-integration-tests/features/admin/authentication-page-draft-tests.cs` passed the filtered integration class. This is a project test without a standalone JARIBU_MULTI guard.
- `./bin/dev run` could not bind Aspire port 22124. Used the built Development Web.Server on isolated HTTPS with local discovery and a virtual passkey. Playwright CLI verified the help and captured the [Authentication page](evidence/authentication-page.png) with the synthetic tenant masked.
- `ganda repo audit --fix` passed 45 checks with zero failures and one unrelated kanban-landed warning for task 663.

### Review disposition

- Round 1, effort 3, roster general: 4 bugs, 2 suggestions and 2 nits open (M1 to M8). No disposition yet; a fix pass is needed. See review/round-1/.
- Round 2, effort 2, roster general: M1 to M8 fixed. One new suggestion open (M9, home tenant copy on the Authentication page and in auth.md). No final disposition yet; a fix pass is needed. See review/round-2/.
- Round 3, effort 2, roster general: M9 fixed, no new findings. Final counts: 4 bugs, 3 suggestions and 2 nits fixed, 0 open, 0 wontfix. Disposition: clean. See review/round-3/.

## Review

- Round 1: Blocked — open M1, M2, M3, M4, M5, M6, M7, M8
- Round 2: Blocked — open M9
- Round 3: Done
## Session fix pass

The goal and all five task items above still apply. Address round 1 M1 through M8 with deterministic callbacks and Graph responses, retry and activation checks, shipped operator guidance and corrected home tenant descriptions.

Round 2 M9. Keep the authority and home tenant distinct in the page, shipped guidance, API description and Design regions. Check the rendered help and refresh the evidence.
