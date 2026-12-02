# Round 2 — general
**Date:** 2026-12-02
**Scope reviewed:** the round-1 fix delta, `git diff 1f27b34d8 34850e4d9` (commit 34850e4d9 "fix: persist a closed passkey-registration switch") plus the kitchen record of that pass in `task.md`.

## Summary

The fix pass addresses all three round-1 findings. `AllowNewPasskeyAccounts` is now mapped
`.HasDefaultValue(true).HasSentinel(true)`, so an explicit `false` is sent on INSERT and existing
rows still get the migration default `true`. The Design region states why. Two new tests cover
it: a model test asserts default and sentinel are both `true`, and a Postgres store test inserts
`false` and reads it back `false`. That store test does discriminate: without the sentinel EF
omits the column, and because `HasDefaultValue` makes the property generated on add, EF reads the
store value `true` back into the entity, so the assertion would fail. Each test mints its own
database, so the new test does not share a row with the existing round-trip test. The
SignInChoices comment has one space, and the duplicate screenshots and their readme lines are
gone. No new defects in the delta.

## Re-verified prior findings

- M1 — fixed. `site-settings-entity-type-configuration-infrastructure.cs:63-66` and Design region
  lines 16-19. Tests `identity-model-mapping-tests.cs:96` and `ef-site-settings-store-tests.cs:122`.
  `## Results` records both test runs passing and `migrations has-pending-model-changes` reporting
  no model change (the sentinel is not a migration annotation, so no new migration is expected).
- M2 — fixed. `SignInChoices.razor:6`.
- M3 — fixed. `evidence/login.png` and `evidence/admin-authentication.png` deleted, readme has one
  line per remaining shot, `## Results` lists each shot once. The closed `/Login` shot stays
  optional; the render test covers that state.

## Issues

None.
