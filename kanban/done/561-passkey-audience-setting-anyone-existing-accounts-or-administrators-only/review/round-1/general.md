# Round 1 — general
**Date:** 2026-12-06
**Scope reviewed:** branch `task/561-passkey-audience-setting-anyone-existing-accounts` vs `master`, plus the eight screenshots under `evidence/`.

## Summary

`AllowNewPasskeyAccounts` is gone from the live domain, contracts, and SPA. `PasskeyAudience` defaults to `Anyone`. The migration maps true to `Anyone` and false to `ExistingAccounts`. Server handlers refuse a new passkey account unless the audience is `Anyone` (task 553's 403 Registration closed, including a ceremony that started under `Anyone`). Under `AdministratorsOnly`, add-passkey returns 403 for a non-administrator, and passkey sign-in returns 403 "Sign in with Microsoft 365" only after the assertion verifies. Administrator is `admin.access` through `IPermissionEvaluator` on the identity-session scheme, the same expansion admin pages use, so a bootstrap administrator and a role change both count. A stored passkey is left in place. Saving `AdministratorsOnly` is a 400 unless Microsoft 365 is listed and offered on that save. `GetCredentials.CanAddPasskey` hides the Settings add buttons, the soft banner, and the Required gate for a caller who may not add one. Login, the authentication page, the setup checklist, and `auth.md` match the three values.

The recorded `## Results` name `./bin/dev build`, the changed test files (including the migration test on Postgres and the eight passkey-audience HTTP methods), `check-version`, and template-smoke. The settings render test's first failure is explained: the anonymous render never fetched credentials, and the rerun signs the principal in. That edit adds the `CanAddPasskey` false case. It does not loosen an assertion. No gate was re-run in this review.

The restatement's acceptance line says the version and pins are bumped. The task does not ask for a bump, and Results record that `check-version` found source `2.0.0-beta.36` already ahead of the published package. That mismatch is under `## Learnings` on `task.md`. The behavior matches the task.

## Issues

<!-- none -->
