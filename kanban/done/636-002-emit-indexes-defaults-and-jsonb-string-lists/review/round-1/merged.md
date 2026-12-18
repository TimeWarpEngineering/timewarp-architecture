# Round 1 — merged findings
**Date:** 2026-12-18
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 1 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 1 | 0 | 0 |

## Issues

### M1 — Severity: bug — Status: open
- File: source/analyzers/timewarp-architecture-analyzers/generators/entity-type-configuration-emitter.cs:156
  (also the «Index» record in `domain-profile-model.cs` and `domain-class-reader-storage.cs:35`)
- Description: The «Index» Filter is literal SQL only (a compile-time-constant tag emitted as
  `.HasFilter("<literal>")`). G1's consumer shape is the index with `OpenLinkIndexFilter`, which
  uses `nameof` and enum casts so a rename cannot stale it (task 606; guarded by
  `agent-human-link-open-index-tests.cs:48`). The 636-003 port would have to hard-code
  `"\"AgentHumanLinkStatus\" IN (0, 1)"` in the model and lose that guard, or keep two copies that
  must agree.
- Suggestion: Let «Index» name a static member of the configuration partial for the filter (as
  «JsonbStringList» does for Converter and Comparer), emit `.HasFilter(<member>)`, make the
  configuration `partial` when an index names one, assert it in the generator test, and document
  the form in the skill's "Aggregate storage" bullet.
- Source: general
- Disposition notes:

### M2 — Severity: nit — Status: open
- File: source/analyzers/timewarp-architecture-analyzers/generators/entity-type-configuration-emitter.cs:5;
  source/container-apps/web/platform/domain-model/domain-profile-model.cs:48
- Description: Design-region drift. The emitter Design still describes a `public sealed` class and
  only HasColumnName/HasMaxLength/HasPrecision/IsRequired per attribute; it omits the partial rule,
  jsonb conversion, HasDefaultValue, HasDefaultValueSql and HasIndex. The profile's `Column:` entry
  omits DefaultValue and DefaultValueSql.
- Suggestion: Update both Design regions to the emitted statements and the new tags.
- Source: general
- Disposition notes:

## Duplicates / conflicts

- None; single reviewer.
