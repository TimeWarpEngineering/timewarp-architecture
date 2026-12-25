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
- [ ] With explicit authorization and an approved provisioning client, use the browser flow on the existing development app started by dev run to upgrade its existing registration in place. Confirm stable client ID, preserved redirects and credentials, verified audience, and the original home plus Crunchit in the Restricted list. Reproduce or document the original AADSTS50020 regression. Verify native TimeWarp and Crunchit sign-ins, third-tenant rejection, and continued issuer validation and passkey admin access. Check that SiteSettings tenant add and remove takes effect on subsequent sign-ins without restart. Preserve the registration and record sanitized evidence.

## Notes

SetupPage.razor currently links checklist items to their controls. AuthenticationPage.razor owns policy editing. Keep setup status shared with ongoing administration and use the existing SiteSettings policy for tenant acceptance.

## Resume note

2026-12-25

```text
Steven approved a scope change on 2026-12-25. Accept the recorded live in-place upgrade and reported native Crunchit success in work.md as sufficient live evidence for task 667. Architecture task 677 now owns ALL remaining live verification on this development app, including runtime configuration restoration, registration and Restricted list checks, home sign-in, rejected third tenant, issuer validation, passkey recovery and tenant add/remove without restart. It depends on 667. No further interactive access, live tenant changes or live checks are required or authorized here.

Update task.md before judging completion. Replace the last checklist item with the narrower accepted scope, mark only the demonstrated results complete, retain the documented AADSTS50020 explanation and link 677 for the outstanding checks. Update work.md to supersede the prior blocker and instruction to leave the original checklist open, preserve evidence and clearly distinguish the follow-up from passed tests. Merging the guide does not restore runtime settings. Keep fresh creation on 669. Complete normal verification, independent review, PR and merge via the walk. Preserve the existing implementation and address review findings. Include Co-authored-by: CodeAlta <noreply@codealta.io> on commits.
```
