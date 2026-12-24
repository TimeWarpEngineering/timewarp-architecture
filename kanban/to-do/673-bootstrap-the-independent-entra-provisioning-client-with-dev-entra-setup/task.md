# Bootstrap the independent Entra provisioning client with dev entra setup

## Description

Extend `dev entra setup` so a tenant administrator onboarding a new Architecture-generated app can configure the independent Microsoft Entra client consumed by browser provisioning without manually creating or configuring its registration in the Azure portal. Preserve ordinary sign-in setup and the browser workflow's separate approval of target-application changes.

## Depends on

- 667

## Checklist

- [ ] Offer explicit opt-in to provisioning-client setup. Show the tenant, app identity, redirect URIs, requested permissions, and planned changes before applying. Provide read-only status and a dry run that makes no tenant or configuration changes.
- [ ] Create or reuse a dedicated provisioning registration and its tenant service principal idempotently. Match by verified identity and tenant, report ambiguity or drift, and resume safely after partial completion. Preserve the target sign-in registration, credentials, callbacks, and tenant policy. Keep the current command behavior when the operator does not opt in.
- [ ] Derive the browser provisioning callback URIs from the generated app's actual HTTPS origin and route configuration. Validate the origin, reconcile the intended callback set safely, and verify the Entra configuration by reading it back.
- [ ] Require only the delegated Microsoft Graph permissions the browser flow needs. Show the requested scopes and use interactive tenant administrator consent. Report missing or denied consent clearly and support a retry. Keep routine sign-in free of provisioning permissions.
- [ ] Store the client credential using the app's established protected secret configuration and keep setup state tenant-scoped and protected. Redact credentials and tokens from output, diagnostics, and fixtures. Document credential rotation, revocation, and recovery or rollback after partial setup, including preservation of reused resources.
- [ ] Verify the normal CLI flow on a generated app with deterministic coverage for opt-out, dry run, fresh creation, rerun or reuse, drift, consent denial, and interrupted setup. Verify that browser provisioning sees the configured client and that the CLI leaves the target registration untouched. Document the onboarding commands and expected status for each stage.

## Notes

Task 667 adds the guided browser flow and its separate Entra provisioning client requirement. Task 669 tracks live verification on the next generated app.

## Session

- Created: 01a2a8bc-8831-7720-b95a-4890a72cd960 (2026-12-24)
