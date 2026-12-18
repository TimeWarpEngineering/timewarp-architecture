# Round 1 — merged findings
**Date:** 2026-12-18
**Sources:** general
**Scope reviewed:** d705d9817..cd4a6f04f

## Summary

The change is correct for AgentHumanLink. The goldens, the Design region, and the recorded gates (regenerate, build, targeted tests, pending EF model changes, audit) all line up with `task.md`. One open suggestion: the reader should refuse `«ReadOnly»` where it is unreachable or meaningless.

## Evidence

No screenshots were listed under evidence/ for this task, so none were viewed.

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 1 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues

### M1 — Severity: suggestion — Status: open
- File: source/analyzers/timewarp-architecture-analyzers/generators/domain-class-reader-storage.cs:161
- Description: The reader never validates `«ReadOnly»` against the other facets. Combined with `Column(OmitFromConstructor: true)`, it emits a get-only property that neither the constructor nor the partial can assign, which contradicts the facet's Design-region intent ("assigned at construction"). On a derived attribute or a `«ValueObject»` attribute it is a silent no-op. Every other facet in this reader refuses its illegal combinations.
- Suggestion: Add a reader error when `ReadOnly` is combined with `OmitFromConstructor`, a derived attribute, or a value-object attribute. Add a `ShouldRefuse` case beside the existing `OmitFromConstructor` refusal test (domain-model-source-generator-tests.cs:300).
- Source: general
- Disposition notes:

## Duplicates / conflicts

- None (single reviewer).
