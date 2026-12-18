# Round 1 — general
**Date:** 2026-12-18
**Scope reviewed:** c0caf0388..aab9483aa (product commit 79a2f327c)

## Summary

The change adds `Column(EnumAsString, Key)` and `ValueObject(PrivateConstructor)` to the domain
profile, lifts the reader's TWE021 for optional and derived «ValueObject» attributes, and teaches
the record and EF emitters a private constructor, stored-only constructor parameters, null-guarded
optional string checks, `public partial` derived declarations, `HasConversion<string>()`, and an
owned key of the owner id plus the marked (or all required stored) attributes. I traced the reader,
both emitters, and the new test's generated output; correctness looks sound. EF Core binds private
constructors, every constructor parameter maps to a mapped property (key members through `HasKey`,
non-key and optional members through the new explicit `.Property(...)`), and derived members are
`Ignore`d. Existing models (Roles' PermissionGrant) emit the same text, which matches the recorded
`regenerate-generated` with no golden change. Goal restatement matches `task.md`; no misread. The
recorded `## Results` covers build, the two test files, lint-skills, regenerate-generated,
template-smoke, and audit. Two open items: one untested new key branch and Design-region drift.

## Issues

### Issue 1 — Severity: suggestion
- File: source/analyzers/timewarp-architecture-analyzers/generators/entity-type-configuration-emitter.cs:130
- Description: Opportunity (test coverage). The default owned-key path changed: with no `Key`
  marks, optional and derived attributes are now skipped from `HasKey` and optional ones get an
  explicit `.Property(...)`. No test pins that branch. Before this change the default was safe by
  construction (the reader refused optional and derived value-object attributes); now it depends on
  the `IsDerived || IsOptional` skip. Trigger: a value object with no `Key` marks plus a `0..1`
  attribute and a derived one. Impact if regressed: an optional column joins the key (EF rejects a
  nullable key at runtime, not at build) or a derived member reaches `HasKey`.
- Suggestion: Add one generator test (or extend `domain-model-owned-activity-tests.cs`) with an
  unmarked value object holding a required, an optional, and a derived attribute; assert the
  `HasKey` line names only the required one, the optional one gets `.Property(entry => entry.X)`,
  and the derived one is `Ignore`d. Recurrence: that test.
- Status: open

### Issue 2 — Severity: nit
- File: source/analyzers/timewarp-architecture-analyzers/generators/entity-type-configuration-emitter.cs:16
- Description: Opportunity (Design-region drift, `tw-agent-context-regions`). The EF emitter's
  Design region lists the per-attribute facets but not the new `HasConversion<string>()` for
  EnumAsString, and the owned paragraph does not say derived owned members are `Ignore`d or that
  non-key and optional owned members get an explicit `.Property(...)` (needed because the record's
  get-only properties are not mapped by convention and EF must bind every constructor parameter).
  The value-object shape in `domain-model-emitter.cs:22` does not say derived members are emitted as
  `public partial` declarations with no constructor parameter, or that optional string checks sit
  inside `if (x is not null)`. In `domain-profile-model.cs:53` the new EnumAsString/Key sentence sits
  before "Storage facets of an attribute.", the sentence that defines «Column».
- Suggestion: Add those clauses to the two generator Design regions, and move the EnumAsString/Key
  sentence after the «Column» definition sentence.
- Status: open
