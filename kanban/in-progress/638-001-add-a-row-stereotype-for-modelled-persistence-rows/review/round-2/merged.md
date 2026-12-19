# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: e407ee537da541531975367ea588b8a6e6a0d930..547ec44e666d8039c3e145d5e1b276358d7f4197
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-5)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 1 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 1 | 0 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: source/analyzers/timewarp-architecture-analyzers/generators/entity-type-configuration-emitter.cs:230

An optional typed-ID attribute on a «Row» got `.HasConversion(id => id.Value, value => T.From(value))`, which does not compile on `T?`. Fixed in 230cb9399: an optional typed ID now gets a nullable Guid conversion in both directions. The new Grant.PreviousWidget column (`WidgetId`, `0..1`) in domain-model-row-tests.cs is covered by the compile check, which expects no errors, and by an assertion on the conversion text.

### M2 — Severity: nit — Status: fixed

- Axis: general
- Location: source/analyzers/timewarp-architecture-analyzers/generators/domain-model-model.cs:20

The DomainClassKind Design line was missing a comma after "(a non-root entity)". Fixed: it now reads "«AggregateRoot», «Entity» (a non-root entity), «Row» or «ValueObject»".

## Reviewer summary

Round 2 review of task 638-001 at commit 547ec44e6, effort 1, one `general` axis. I reviewed only what changed since round 1 (e407ee537..547ec44e6). Both findings from round 1 are fixed, and I found nothing new.

M1 (bug, fixed): in `entity-type-configuration-emitter.cs`, a «Row» attribute that holds an optional typed ID now gets a nullable conversion: `id => id.HasValue ? id.Value.Value : (Guid?)null`, and back to `T.From(value.Value)` or `(T?)null`. This matches the generated typed-ID surface, whose only `From` takes a Guid (`typed-id-emitter.cs`). A required typed ID keeps its old conversion. The test adds an optional `PreviousWidget` typed-ID column to the Grant row. The test `Rows_Should_CompileWithPrivateConstructorsAndExplicitKeys` checks that the generated output compiles with no errors and that the nullable conversion text appears, so the case that task 638-010 will hit (ConsumedPaymentReference) is now covered.

M2 (nit, fixed): the missing comma is now in the DomainClassKind Design line.

The implementer's `## Results` record a passing `./bin/dev build`, the filtered `DomainModelGenerators_Given_Rows` tests and `ganda repo audit --fix` for this fix pass. I ran no gates and no targeted command. The goal restatement in `work.md` still matches `task.md`, so nothing was misread.

I added a review-disposition subsection under `## Results` in `work.md` and wrote `review/disposition.md` (approved, no accepted exceptions). I left both files unstaged for the host to commit.
