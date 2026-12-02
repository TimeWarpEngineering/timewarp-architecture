# Round 3 — general
**Date:** 2026-12-02
**Scope reviewed:** the CI fix `76ec0d559` (action-catalog roster), the kitchen record added since round 2, and a new pass over the branch diff against the merge base. That pass covered the server catalog, the Get, Update, and Mark handlers and contracts, the Identity column and version pins, the page card, `SetupChecklistPoint`, the SPA mark action, and `auth.md`.

## Summary

Since round 2, one product line changed. `SiteSettings.MarkAuthenticationSetupIntended` is now in the expected roster in `action-catalog-tests.cs`. That is the right fix. The roster is meant to change by hand when a `[CatalogAction]` is added (Design region, task 239-002). The action is tagged `Visibility = Agent` with `SettingsWrite`, and the new comment agrees with that. The commit and `## Results` say why the roster changed, so this is a deliberate change to the expected list, not a weakened check. The recorded build, the targeted action-catalog test (10 passed), and the audit cover it.

The new pass over the branch found one stale Design statement. The rest still matches what rounds 1 and 2 verified. Master is ahead of the branch only by kanban landing commits, so the version pins (`2.0.0-beta.36`) do not conflict.

## Issues

### Issue 1 — Severity: nit
- File: source/container-apps/web/features/settings/mark-authentication-setup-intended/mark-authentication-setup-intended-contracts.cs:7
- Description: the contract's Design region says "The handler ignores an id that is not on the checklist right now (unknown, or its condition is false)." The handler does not ignore it. It returns `SiteSettingsProblems.NotOnChecklist()`, which is 400 (`mark-authentication-setup-intended-handler-application.cs:50`, `site-settings-problems-application.cs:36`), and the runfile test asserts 400 (`mark-authentication-setup-intended-tests.cs:175`). The handler and problems Design regions both say 400. The contract is the place an agent or API caller reads first, and it describes a no-op success that never happens.
- Suggestion: change that sentence to say the handler answers 400 (`NotOnChecklist`) and leaves the row unchanged when the id is unknown or its condition is false. Comment-only change, with no behavior or test change.
- Status: open
