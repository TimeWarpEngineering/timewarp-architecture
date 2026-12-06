# Round 2 — general
**Date:** 2026-12-06
**Scope reviewed:** branch `task/561-passkey-audience-setting-anyone-existing-accounts` vs `master`, the fix delta `ac9950500`, and the six screenshots named in this round's evidence. Round 1 stays frozen. No prior finding ids to re-open.

## Summary

Round 1 raised nothing. The only product-adjacent change since then is `Renders_The_Setup_Checklist_When_Items_Are_Present`. It now expects the sentence `Anyone can create an account with a passkey, without Microsoft 365.` and the anchor `setup-passkey-audience`. That is the catalog row in `AuthenticationSetupChecklist` and the `id` on the Authentication page passkey field. The handler runfile already asserts the same sentence and anchor. The commit message and `## Results` say why: CI still had the task 553 anchor. The assertions were retargeted at the three-way checklist the task asks for. They were not loosened, skipped, or pointed at a weaker sentence.

The rest of the change is unchanged from round 1. `PasskeyAudience` replaces `AllowNewPasskeyAccounts`. The migration maps true to `Anyone` and false to `ExistingAccounts`. New-account registration is 403 unless the audience is `Anyone`. Under `AdministratorsOnly`, add-passkey and passkey sign-in are 403 for a non-administrator, and sign-in is refused only after the assertion verifies. Administrator is `admin.access` through `IPermissionEvaluator`. Saving `AdministratorsOnly` needs Microsoft 365 offered. `CanAddPasskey` drives the Settings add buttons, the soft prompt, and the Required gate.

Recorded results cover the fix: `./bin/dev build` PASS, and `./bin/dev test --project web-spa-integration-tests --filter-class AuthenticationDraft` 9 of 9. No gate was re-run here.

The restatement still says "version and pins bumped." The task does not ask for a bump. `## Learnings` already records that, and `check-version` found source `2.0.0-beta.36` already ahead of the published package. No new misread.

## Issues

<!-- none -->
