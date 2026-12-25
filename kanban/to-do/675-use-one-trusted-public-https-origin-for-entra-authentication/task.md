# Use one trusted public HTTPS origin for Entra authentication

## Description

Use a shared, explicitly configured public HTTPS origin for ordinary Entra sign-in and browser provisioning. A development instance served behind a dedicated HTTPS hostname set Authentication:Entra:PublicOrigin to that hostname while EntraProvisioning:Origin was set to localhost. The guide blocked discovery with a generic configuration conflict even though the target home tenant, registration and credential were valid. Eliminate the need to configure the same value twice and identify exactly what must be corrected when the settings disagree.

## Checklist

- [ ] Define one authoritative public origin and shared resolution and validation for Web.Server, deployment configuration and dev entra setup. Derive normal sign-in and both provisioning callback URIs from that origin with their existing paths. Use trusted explicit configuration or a documented development-only loopback setting. Never trust a request Host or forwarded host to pick an OAuth redirect or silently infer a public domain.
- [ ] Document precedence and migration for Authentication:Entra:PublicOrigin and EntraProvisioning:Origin, including generated apps, Aspire and proxy termination. Keep supported existing single-tenant, multitenant and local development sign-in working. Handle equivalent legacy settings, absent keys and conflicting explicit values without silently switching a registered callback. Warn or block at the appropriate point while keeping passkey administrator access.
- [ ] Make the Setup and Authentication guide report the exact mismatched or missing setting and effective non-secret origin. Tie readiness to the target and provisioner callback readback where applicable. Provide safe corrections without changing registrations, tenant policy or permissions automatically. Keep existing issuer checks and authorization gates.
- [ ] Verify dedicated HTTPS behind a reverse proxy and the localhost development path, matching and conflicting legacy settings, missing origin, and hostile Host and forwarded host values. Cover normal OIDC challenge and callback, both provisioning callbacks, Graph readback and the browser's discovery-blocking regression. Run relevant tests, build, audit and generated-app smoke and document migration and rollback.

## Notes

Coordinate with task 667's browser setup and diagnostics and task 673's provisioning client bootstrap and callback reconciliation. Start at EntraAuthenticationOptions, EntraAuthenticationRegistration, EntraProvisioning, EntraProvisioningGuide and the dev CLI setup flow. Use generic domains and synthetic IDs in shipped files and test evidence.
