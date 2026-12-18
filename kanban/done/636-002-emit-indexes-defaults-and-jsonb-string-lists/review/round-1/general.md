# Round 1 — general
**Date:** 2026-12-18
**Scope reviewed:** branch vs master (commit fca80f342): `domain-class-reader-storage.cs` (new),
`domain-class-reader.cs`, `domain-model-model.cs`, `domain-model-reader.cs`,
`entity-type-configuration-emitter.cs`, `domain-profile-model.cs`,
`domain-model-source-generator-tests.cs`, `skills/tw-aggregate-pattern/SKILL.md`; consumers read:
`agent-human-link-entity-type-configuration-infrastructure.cs`,
`agent-human-link-open-index-tests.cs`, `domain-model-emitter.cs` (entity constructor and property
emission).

## Summary

The change adds «Index» (ordered keys, Unique, SQL Filter), «Column» DefaultValue (bool) and
DefaultValueSql, and «JsonbStringList» (Converter and Comparer named on a generated `partial`
configuration), with reader checks that keep the other refused shapes TWE021. Reader validation is
tight (non-root index, duplicate or unknown keys, list on a value object, single-valued or derived
list, non-identifier member names, DefaultValue on a non-bool all refuse), the emitted text matches
the hand-written AgentHumanLink mapping for G2 and G3, and the skill lists now put each facet in one
place. The one real gap is G1's filter: the facet takes only literal SQL, so the consumer's
`OpenLinkIndexFilter` (built with `nameof` and enum casts, task 606) cannot be expressed, and the
port would have to hard-code the column name and enum ordinals. Two Design regions were not updated
for the new facets.

The recorded `## Results` / `### How to validate` covers build, the generator test file (27 tests),
lint-skills, regenerate-generated (no golden change), check-version, template-smoke, and audit. No
gate was re-run in review and no targeted command was needed.

## Issues

### Issue 1 — Severity: bug
- File: source/analyzers/timewarp-architecture-analyzers/generators/entity-type-configuration-emitter.cs:156
  (also `domain-profile-model.cs` «Index» record, `domain-class-reader-storage.cs:35`)
- Description: Violation. G1 names the consumer shape as AgentHumanLink's unique index "with
  `OpenLinkIndexFilter`". That filter is
  `$"\"{nameof(AgentHumanLink.AgentHumanLinkStatus)}\" IN ({(int)AgentHumanLinkStatus.Pending}, {(int)AgentHumanLinkStatus.Approved})"`
  (agent-human-link-entity-type-configuration-infrastructure.cs:26), and its Design region records
  why: the column goes through `nameof` "so a property rename cannot leave the filter stale again
  (task 606)"; `agent-human-link-open-index-tests.cs:48` asserts the EF filter equals it. The new
  «Index» `Filter` tag is a compile-time-constant string (profile Design: "Every tag value is a
  compile-time constant"), and the emitter writes `.HasFilter(Literal(filter))`. Trigger: 636-003
  ports AgentHumanLink. Impact: the port must write `"\"AgentHumanLinkStatus\" IN (0, 1)"` in the
  model, losing the rename guard and hard-coding enum ordinals; `OpenLinkIndexFilter` and its test
  then either go away or become a second copy that must agree with the model literal (the repo hard
  rule "when two things must agree, generate one from the other"). The facet already solves the
  same problem for G3 by naming members of the configuration partial.
- Suggestion: Let «Index» name the filter the way «JsonbStringList» names its converter: a tag such
  as `FilterMember` (a valid identifier, mutually exclusive with literal `Filter`, or replacing it)
  that the emitter writes as `.HasFilter(OpenLinkIndexFilter)`, and make the configuration class
  `partial` when an index names a member. Assert `.HasFilter(<member>)` in
  `AggregateStorage_Should_EmitIndexDefaultsAndJsonbStringList` (the test configuration partial
  supplies the member), and say in the skill's "Aggregate storage" bullet which form to use.
  Recurrence: the reader's identifier check plus the generated-text test; the existing
  `agent-human-link-open-index-tests.cs` keeps guarding the port.
- Status: open

### Issue 2 — Severity: nit
- File: source/analyzers/timewarp-architecture-analyzers/generators/entity-type-configuration-emitter.cs:5
  and source/container-apps/web/platform/domain-model/domain-profile-model.cs:48
- Description: Opportunity (Design-region drift). The emitter's Design still says "One public sealed
  <Class>EntityTypeConfiguration" and lists the per-attribute statements as HasColumnName,
  HasMaxLength, HasPrecision and IsRequired "a statement only when one of those applies"; the
  emitter now writes `partial` for a jsonb list, `HasColumnType("jsonb").HasConversion(...)`,
  `HasDefaultValue`, `HasDefaultValueSql`, and `HasIndex(...).IsUnique().HasFilter(...)` before the
  Version pin. The profile's `Column:` Design entry does not mention DefaultValue (bool only, not
  with DefaultValueSql) or DefaultValueSql. Design regions are the intent source the next reader
  uses.
- Suggestion: Add the new statements, their order, and the partial rule to the emitter Design; add
  DefaultValue and DefaultValueSql to the profile's `Column:` entry.
- Status: open
