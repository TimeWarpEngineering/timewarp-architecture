# Round 2 — merged findings
**Date:** 2026-12-12
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 1 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 1 | 0 |

## Issues

### M1 — Severity: bug — Status: fixed
- File: source/analyzers/timewarp-architecture-analyzers/generators/domain-class-reader.cs:188
- Description: (round 1) Operation multiplicities were only partly read. A many-valued return and
  a `0..1` parameter or return emitted a signature that disagreed with the model.
- Suggestion: (round 1) Emit or TWE021-refuse each multiplicity, add tests, and update Design regions and the skill.
- Source: general (round 1)
- Disposition notes: Re-verified in round 2 on `b3edb6f98`. `1` is the bound type and `0..1` is `T?`
  for a parameter and a return. A many-valued parameter is `IEnumerable<T>`. Anything else is TWE021
  naming the rule. Three generator tests were added, and the Design regions and `tw-aggregate-pattern`
  agree.

### M2 — Severity: nit — Status: fixed
- File: kanban/in-progress/596-generate-roles-four-operation-signatures-as-partial-declarations-from-the-model/task.md (`## Results`)
- Description: (round 1) No `dev template-smoke` run was recorded.
- Suggestion: (round 1) Run it and record the result, or record why it does not apply.
- Source: general (round 1)
- Disposition notes: Re-verified in round 2. `./bin/dev template-smoke` PASS is recorded, and the
  record says why `--matrix` was not needed.

## Duplicates / conflicts

- None. Round 2 raised no new findings.

## Evidence

- No screenshots were listed for this launch (no UI change), so none were viewed.

## Notes

- No targeted command was run.
- The parameter refusal branch for a multiplicity such as `1..1` has no dedicated test. It shares
  `SingleValuedType` with the tested return refusal, so it was not raised.
