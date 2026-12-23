# Provision and upgrade Entra registrations from the app

## Description

Give Architecture a server-owned provisioning flow for an authorized administrator to create a multitenant Microsoft Entra app registration or upgrade an existing registration in place, without the Azure portal or a terminal for routine operation. Keep the flow explicit about authorization, consent, and the distinction between the registration audience, OIDC authority, home tenant, and restricted SiteSettings policy. This serves the browser setup and ongoing administration task.

## Checklist

- [x] Design and implement secure first-run bootstrap when the target registration does not yet exist. Document how a trusted provisioning client is supplied, configured and approved independently of the target. Define minimum delegated Microsoft Graph authorization, credential and token lifetime, administrator access, and the external tenant-admin approval path. Require deliberate confirmation and granted permission before writes. Keep ongoing sign-in free of provisioning Graph write access and never silently grant consent.
- [x] Provide shared server status, read-only discovery, plan, and authorized apply operations. Identify registrations by tenant and stable ID. Read back the actual supported account audience or surface it as unknown with an actionable reason. Create once or update the existing app in place, preserving its client ID, redirects, credentials and applicable service principals. Use a shared multitenant registration, without creating a separate app registration per accepted tenant. Review CLI parity and preserve current single-tenant installs and ordinary CLI operation.
- [x] Trace current host configuration sources and precedence, including user secrets and Aspire deployment settings. Define a supported protected store and activation path for managed wiring. Surface conflicts and drift; an override must never masquerade as active settings. Keep issuer validation on. Separate home tenant identity from OIDC authority, carry the current home tenant into effective Restricted policy before switching to organizations, and never silently change Restricted to Any. Support tenant add and remove through SiteSettings without restart.
- [x] Make create and upgrade resumable, idempotent and observable across Graph, local writes and activation. Prove handling of cancellation, lost authorization, policy denial, concurrent change, failed readback and partial writes. Provide safe recovery and a passkey administrator path; redact credentials and tenant-user data from logs and evidence.
- [ ] Test fresh creation, existing single-tenant compatibility, an in-place upgrade, and a denied third tenant. Reproduce the original TimeWarp/Crunchit AADSTS50020 failure with sanitized fixtures, then verify both intended tenants can complete the simulated sign-in and issuer validation remains enforced. Keep tenant IDs and emails out of tracked fixtures and evidence.

## Notes

Start with the CLI provisioning sequence in tools/dev-cli/services/entra-setup-runner.cs and configuration in source/container-apps/web/features/identity/entra-authentication-options-application.cs and entra-authentication-registration-server.cs. Task 555 removed startup policy seeding. Existing SiteSettings remains the ongoing acceptance policy.

## Resume note

2026-12-23. The owner approved deterministic verification for this task. Finish the server provisioning workflow, managed activation, durable reconciliation and recovery, and verify them with deterministic Graph integration tests. Exercise fresh creation, in-place upgrade, authorization failures, partial writes, retries and third-tenant rejection. Run the normal review and CI gates. The operations still require an independently approved provisioning client and explicit authorization in live use. Do not make live tenant changes in this task. Task 667 owns the authorized in-place browser upgrade on the existing development app. Task 669 owns live creation on the next actual generated app. These live checks are no longer prerequisites for task 666.
