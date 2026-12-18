# Round 1 — general
**Date:** 2026-12-18
**Scope reviewed:** 659ed8690..149292797 (product commit 1360047d4, branch vs `master`)

## Summary

The change moves Profile's structure and EF mapping onto `profiles-model.cs`. It deletes the
hand-written configuration and makes `profile-domain.cs` the behavior partial. To keep the private
constructor at its original five parameters, it adds an opt-in `«Column» OmitFromConstructor`
facet. TWE021 guards that facet: it rejects a value object, and it rejects a required reference
or many-valued attribute. I compared the generated root and configuration with the deleted
files. Base, interface, the six private-set properties, constructor parameter names and types,
`SchemaName`, `TableName`, and the `Version` property-access pin all match. The two length
constants are renamed and no longer exist under the old names on the domain type. The contract
validators keep their own literals (100, 254).

The recorded Results cover the proof the task asks for:

- `has-pending-model-changes` is clean.
- A reflection test checks the private constructor's accessibility and parameters.
- A mapping test checks `Version` as a concurrency token, required `Notifications`, and both
  max lengths.
- `ProfilesModel.Definition()` is tested.
- The golden is committed.
- Build, the Profile tests, template-smoke, lint-skills, and audit passed.

Risk is low. The one finding is an obsolete template exclusion this change left behind.

The goal restatement in `work.md` is the task text copied unchanged, so there is no misread.

## Issues

### Issue 1 — Severity: suggestion
- File: .template.config/template.json:153
- Description: Opportunity (deletion). The postgres-off exclusion list still names
  `source/container-apps/web/features/profile/profile-entity-type-configuration-infrastructure.cs`.
  This change deletes that file, so the entry now excludes a path that does not exist.
  Trigger: generate an app with postgres off. The entry matches nothing. Postgres-off output
  is unaffected, because the generated configuration comes from
  `EnableEntityTypeConfigurationGeneration`, which is off there, and Role has no such entry
  either. Impact: a dead fact in the template manifest. It reads as if Profile still has a
  hand-written mapping to strip, which contradicts the skill text this same change updated. A
  repo-wide search (`grep -rn profile-entity-type-configuration-infrastructure`, excluding
  `kanban/`, `bin/`, and `obj/`) finds this line as the only remaining reference.
- Suggestion: Delete line 153 of `.template.config/template.json`. Recurrence: a
  `dev template-smoke` or `ganda repo audit` check that every literal path in `template.json`
  `exclude` lists exists in the tree (proposed; no such check exists today) would catch the next
  port's leftover.
- Status: open
