# Guide Entra provisioning in browser setup and authentication admin

## Description

Give an Architecture administrator one browser flow to set up Microsoft 365 sign-in or upgrade an existing single-tenant registration to serve another organization. The same server-owned status and actions must be accessible during setup and later from Authentication. Configuration, Entra registration audience and SiteSettings acceptance must stay understandable and consistent.

## Depends on

- 666

## Checklist

- [x] Link the Setup checklist to a guided flow and make that flow available from Admin Authentication. Reuse task 666 status, discovery, plan and apply actions in both entry points. Support first-time creation and existing registration upgrade without assuming Microsoft 365 sign-in is already available. Preserve ordinary CLI and existing single-tenant administration.
- [x] Show the selected registration, verified or unknown audience, home tenant, active authority and configuration source, effective Restricted tenants, and drift or overrides. Explain the original AADSTS50020 case: Entra can reject sign-in before the local list is consulted. Let the administrator preview and explicitly approve exact changes, keeping the home tenant and the selected additional tenants without silently broadening acceptance.
- [x] Surface missing provisioning client, tenant consent, administrator approval and failed readback as distinct, actionable states. Provide the external tenant-admin approval path and safe resume or recovery. Never request routine Graph write access for normal sign-in. Keep local passkey administrator access and redact credentials.
- [x] Verify fresh creation and upgrade from both browser entry points with deterministic fixtures on a generated app. Cover failed and partial upgrade, denied permissions, configuration drift, and retry. The first live creation will be verified on the next actual generated app under task 669.
- [ ] Document the authorized in-place browser upgrade of the development app, the guide’s verified AzureADMultipleOrgs audience, and the operator’s report of successful native Crunchit sign-in after activation. Include the explanation of AADSTS50020 and sanitized evidence in work.md. Task 677 covers the remaining live checks.

## Notes

SetupPage.razor currently links checklist items to their controls. AuthenticationPage.razor owns policy editing. Keep setup status shared with ongoing administration and use the existing SiteSettings policy for tenant acceptance.

## Resume note

On 2026-12-25 Steven accepted the recorded live evidence and transferred the remaining checks to task 677. The checklist reflects that decision. Verify the last item against work.md without further live access or tenant changes. Merging the guide does not restore the development server settings. Continue normal verification, independent review, PR and merge. Include Co-authored-by: CodeAlta <noreply@codealta.io> on commits.
