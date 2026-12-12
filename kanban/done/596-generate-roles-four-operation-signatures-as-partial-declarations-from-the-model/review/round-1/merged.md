# Round 1 — merged findings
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
- File: source/analyzers/timewarp-architecture-analyzers/generators/domain-class-reader.cs:188 (also :198, :220)
- Description: Operation multiplicities are only partly read. `ReturnMultiplicity` is ignored, so
  a many-valued `Returns` emits a scalar return type; a `0..1` parameter on a reference type emits a
  non-nullable type, unlike attributes (`0..1` is `T?`, anything else TWE021). The author gets a
  signature that disagrees with the model and a compiler partial-signature error that names no
  rule, contrary to domain-model-reader.cs:28 ("Anything else is TWE021 with the rule it
  breaks"). The `Returns` path has no generator test.
- Suggestion: Emit or TWE021-refuse each multiplicity (many-valued return; `0..1` parameter and
  return), add generator tests for a single-valued `Returns` and the chosen multiplicity rule, and
  update the Design regions and `tw-aggregate-pattern`.
- Source: general
- Disposition notes: Fixed. `1` is the bound type and `0..1` is `T?` for a parameter or return; a many-valued parameter is `IEnumerable<T>`; a many-valued return or any other parameter multiplicity is TWE021 naming the rule. Tests: `OperationReturns_Should_EmitBoundReturnType`, `OperationOptionalParameterAndReturn_Should_EmitNullable`, `OperationManyValuedReturn_Should_ReportTwe021`. Design regions (reader, class reader, model, emitter) and `tw-aggregate-pattern` updated.

### M2 — Severity: nit — Status: fixed
- File: kanban/in-progress/596-generate-roles-four-operation-signatures-as-partial-declarations-from-the-model/task.md (`## Results`)
- Description: Template content and the domain generator changed, but the recorded results have no
  `dev template-smoke` run (AGENTS.md "Before a PR": run it when template output changes) and no
  reason for skipping it.
- Suggestion: Run `./bin/dev template-smoke` and record the result, or record why it does not apply.
- Source: general
- Disposition notes: Fixed. `./bin/dev template-smoke` passed on the fix tree; recorded under `## Results`.

## Duplicates / conflicts

- None.

## Evidence

- No screenshots were listed for this launch (no UI change), so none were viewed.

## Notes

- No targeted command was run; M1 was established by reading `ClassModelOperation`
  (Ramani 1.0.0-beta.30 sources: `ReturnMultiplicity` field) against `MapOperations`.
- Restatement vs task: the `IEnumerable<T>` rule for many-valued parameters departs from the
  card's "bound `TypeName`" wording, but it is Steven's option A (resume note 2026-12-12), so it is
  not recorded as a misread.
