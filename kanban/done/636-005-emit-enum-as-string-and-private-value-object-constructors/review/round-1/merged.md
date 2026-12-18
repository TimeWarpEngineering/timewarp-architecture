# Round 1 — merged findings
**Date:** 2026-12-18
**Sources:** general
**Scope reviewed:** c0caf0388..aab9483aa

## Summary

Correctness of G4 and G5 holds on the traced paths and the generated output the new test asserts.
Two open items remain: a test for the unmarked owned-key branch, and Design-region drift.

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 1 | 0 | 0 |
| nit | 1 | 0 | 0 |

## Issues

### M1 — Severity: suggestion — Status: open
- File: source/analyzers/timewarp-architecture-analyzers/generators/entity-type-configuration-emitter.cs:130
- Description: The default owned-key branch (no `Key` marks) now skips optional and derived
  attributes from `HasKey`, emits `.Property(...)` for optional ones and `Ignore` for derived ones,
  and no test pins it. A regression would put a nullable column in the key, which EF rejects only at
  runtime.
- Suggestion: Add a generator test with an unmarked value object holding a required, an optional,
  and a derived attribute; assert the `HasKey` line, the optional `.Property(entry => entry.X)`, and
  the derived `Ignore`.
- Source: general
- Disposition notes:

### M2 — Severity: nit — Status: open
- File: source/analyzers/timewarp-architecture-analyzers/generators/entity-type-configuration-emitter.cs:16
- Description: Design regions drift from the new behavior. The EF emitter does not name
  `HasConversion<string>()`, derived owned `Ignore`, or the explicit `.Property(...)` for non-key and
  optional owned members. `domain-model-emitter.cs:22` omits the `public partial` derived declaration
  and the null-guarded optional string checks. `domain-profile-model.cs:53` places the
  EnumAsString/Key sentence before the «Column» definition sentence.
- Suggestion: Add the clauses to both generator Design regions and reorder the profile sentence.
- Source: general
- Disposition notes:

## Duplicates / conflicts

- None; single reviewer.
