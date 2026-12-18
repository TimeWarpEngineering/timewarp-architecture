# Round 2 — merged findings
**Date:** 2026-12-18
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 1 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 1 | 0 |

## Issues

### M1 — Severity: bug — Status: fixed
- File: source/analyzers/timewarp-architecture-analyzers/generators/entity-type-configuration-emitter.cs:161
- Description: «Index» Filter was literal SQL only, so AgentHumanLink's rename-safe
  `OpenLinkIndexFilter` could not be expressed.
- Suggestion: Let «Index» name a configuration-partial member for the filter.
- Source: general (round 1)
- Disposition notes: Fixed in 85f736a9a. `FilterMember` tag added. The reader refuses it with
  `Filter` or when it is not an identifier. The emitter emits `.HasFilter(<member>)` and makes the
  configuration partial. A generator test compiles the partial and asserts the line, and two
  TWE021 tests cover the refusals. The skill's Aggregate storage bullet documents the form.

### M2 — Severity: nit — Status: fixed
- File: source/analyzers/timewarp-architecture-analyzers/generators/entity-type-configuration-emitter.cs:5;
  source/container-apps/web/platform/domain-model/domain-profile-model.cs:55
- Description: The emitter and profile Design regions omitted the new statements and tags.
- Suggestion: Update both Design regions.
- Source: general (round 1)
- Disposition notes: Fixed in 85f736a9a. Both regions, and the reader's region, are updated.

## Duplicates / conflicts

- None; single reviewer, no new findings this round.

## Evidence

- No screenshots under `evidence/` were listed for this round. This is a generator change with no page.
