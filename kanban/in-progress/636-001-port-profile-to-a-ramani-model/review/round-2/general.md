# Round 2 — general
**Date:** 2026-12-18
**Scope reviewed:** 149292797..b440a3f75 (fix commit 83b47b529; b41d51c4c and b440a3f75 are kitchen-only)

## Summary

This round covers the fix delta for round 1. Commit 83b47b529 deletes one line from
`.template.config/template.json`: the `(!postgres)` exclusion entry for
`source/container-apps/web/features/profile/profile-entity-type-configuration-infrastructure.cs`.
Task 636-001 deleted that file and replaced it with the mapping generated from `profiles-model.cs`.
The other Profile exclusions stay: `ef-profile-store`, `ef-profile-avatar-store`,
`profile-avatar-infrastructure` and `profile-avatar-entity-type-configuration`. All four files
still exist. `git grep profile-entity-type-configuration-infrastructure -- ':!kanban'` returns
nothing. That was a read-only check that no stale reference remains.

The implementer's `### Round 1 fix validation` in `work.md` covers the delta. It records a
`dev build` pass and a JSON-equality comparison of both template.json revisions with the dead path
removed. It also records a `git grep` with no remaining reference and an audit pass. A one-line
removal of a path that matches nothing cannot change generated output, so that record is enough.

M1 is fixed. The fix delta has no new defects.

## Issues

### Issue 1 (round 1 M1) — Severity: suggestion
- File: .template.config/template.json:153
- Description: The stale exclusion of the deleted Profile mapping file has been removed.
- Suggestion: none.
- Status: fixed
