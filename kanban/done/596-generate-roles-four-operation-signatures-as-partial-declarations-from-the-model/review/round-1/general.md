# Round 1 — general
**Date:** 2026-12-12
**Scope reviewed:** branch vs master merge-base: domain-class-reader.cs, domain-model-emitter.cs,
domain-model-model.cs, domain-model-reader.cs, role-domain.cs, roles-model.cs, the Role golden,
tw-aggregate-pattern SKILL.md, AnalyzerReleases.Unshipped.md, the generator tests and the
RolesModel definition test; task.md `## Results` / `### How to validate`.

## Summary

The change lifts the blanket operation TWE021, maps plain operations into `DomainOperation`,
emits `public partial` declarations on entity and value-object partials, and moves Role's four
mutations onto the model with `partial` bodies. Role's path is sound: the golden shows the four
signatures, the bodies are unchanged apart from `partial`, the recorded metadata dump and
`has-pending-model-changes` cover the "no surface change" proof, and the new tests cover Pre,
Guarded, missing body (CS8795), a many-valued parameter, and a body that compiles. The restatement's
departure from the card (parameter type `IEnumerable<T>` for a many-valued parameter rather than the
bound `TypeName` only) is the operator-approved option A in the resume note, not a misread. The
gap is in the general generator: operation multiplicities other than `1` and many are read
partly or not at all, so the generator emits a signature that disagrees with the model instead
of the TWE021 the reader's Design region promises.

## Issues

### Issue 1 — Severity: bug
- File: source/analyzers/timewarp-architecture-analyzers/generators/domain-class-reader.cs:188 (also :198, :220)
- Description: `MapOperations` ignores `ClassModelOperation.ReturnMultiplicity` entirely, and
  `ParameterType` handles only "many" (upper bound > 1). So `.Returns("string", "0..*")` emits
  `public partial string Name(...)`, and a parameter with multiplicity `0..1` on a reference type
  emits `string x` (not `string?`), while attributes treat `0..1` as optional (`T?`,
  domain-class-reader.cs:284) and refuse any other multiplicity as TWE021. The reader's Design
  region (domain-model-reader.cs:28) says "Anything else is TWE021 with the rule it breaks, so the
  author learns what the generators cannot express rather than getting partial output." Here the
  author gets a wrong signature and, on writing the body the model describes, a partial-signature
  compile error (CS8817 / nullability mismatch, which is an error under warnings-as-errors) that
  does not name the rule. The `Returns` path also has no test at all (no `.Returns(` in the
  generator tests).
- Suggestion: In `MapOperations`, either emit the multiplicity (a many-valued return as
  `IEnumerable<T>` or refuse it; a `0..1` parameter or return as `T?`) or refuse each unsupported
  multiplicity with a TWE021 that names it, in the same style as the attribute rule. Add generator
  tests for a `Returns` operation (single-valued) and for whichever multiplicity choice is made.
  Record the rule in the Design regions and `tw-aggregate-pattern` Operations bullet.
- Status: open

### Issue 2 — Severity: nit
- File: kanban/in-progress/596-generate-roles-four-operation-signatures-as-partial-declarations-from-the-model/task.md (`## Results`)
- Description: The change edits template content (`source/container-apps/web/features/admin/roles/role-domain.cs`,
  `roles-model.cs`) and the generator every generated app runs. AGENTS.md "Before a PR" lists
  `dev template-smoke` when template output changes; the recorded results list build, three test
  files, EF, regenerate, and lint-skills, but no template-smoke run and no reason it was skipped.
- Suggestion: Run `./bin/dev template-smoke` (default variant) and record the result, or record
  why it does not apply.
- Status: open
