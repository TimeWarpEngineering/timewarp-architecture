# Round 1 — general
**Date:** 2026-12-06
**Scope reviewed:** branch `task/555-stop-seeding-sign-in-policy-from-configuration` vs merge-base `a6ca24ff30d83150bf7a571d6754d7c1435ee0c8`, plus `evidence/login-page.png` and `evidence/authentication-page.png`.

## Summary

Configuration no longer copies sign-in policy into the site settings row. A missing row is `SiteSettings.Create()` (Microsoft 365 offered, bootstrap off, Restricted with an empty extra-tenant list, passkeys for anyone). Microsoft 365 is wired, and the named `entra` scheme is registered, only when `Authentication:Entra:ClientId` is set. A GUID `Authentication:Entra:TenantId` is accepted in Restricted mode in addition to the stored list and is shown once on `/Admin/Authentication` as a fixed row. Boot fails with a message that names the key and its replacement when `SignInOptions`, `Authentication:Entra:AllowBootstrap`, `Authentication:Entra:ReseedSiteSettings`, or `TrustedTenants` is still present. The implementer restatement matches the task. Recorded `## Results` and `### How to validate` cover the build, the changed tests, the version check, and the two screenshots; template-smoke and audit are left to CI and the host audit node, which is stated. No product defect.

## Issues

<!-- none -->
