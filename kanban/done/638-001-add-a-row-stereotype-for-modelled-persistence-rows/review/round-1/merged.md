# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: c80719218149e913222f7615067972093852eb89..e407ee537da541531975367ea588b8a6e6a0d930
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-5)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 1 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 1 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: open

- Axis: general
- Location: source/analyzers/timewarp-architecture-analyzers/generators/entity-type-configuration-emitter.cs:230

Trigger (produced): a «Row» with an optional [TypedId] attribute. ConsumedPaymentReference has `ConsumeId? ConsumeId` (consumed-payment-reference-infrastructure.cs:30), and task 638-010 ports that row. Facets writes `.HasConversion(id => id.Value, value => <TypeName>.From(value))` for every typed-id attribute on a Row, whether or not it is optional. On a `ConsumeId?` property, `id.Value` is `Nullable<ConsumeId>.Value`, so TProvider is inferred as ConsumeId. Then `ConsumeId.From(value)` has no overload that takes ConsumeId (the generated surface is `From(Guid)`, typed-id-emitter.cs:116), so the generated configuration fails to compile (CS1503). Impact: the first port with an optional typed-id key-less column breaks the build, and it surfaces only inside the generator output. Fix: for an optional typed id, either write the nullable form (for example `id => id.HasValue ? id.Value.Value : (global::System.Guid?)null, value => value.HasValue ? T.From(value.Value) : (T?)null`) or emit no explicit conversion and rely on the generated `ConfigureTypedIdConventions` (`Properties<T>().HaveConversion<TValueConverter>()`), which already maps the current hand-written ConsumedPaymentReference configuration. Add an optional typed-id attribute (for example on Grant) to `domain-model-row-tests.cs`, so the compile check in `Rows_Should_CompileWithPrivateConstructorsAndExplicitKeys` covers it.

### M2 — Severity: nit — Status: open

- Axis: general
- Location: source/analyzers/timewarp-architecture-analyzers/generators/domain-model-model.cs:20

The DomainClassKind Design line reads "«AggregateRoot», «Entity» (a non-root entity) «Row» or «ValueObject»". A comma is missing after "(a non-root entity)". Fix: "«AggregateRoot», «Entity» (a non-root entity), «Row» or «ValueObject»".

## Reviewer summary

Round 1, effort 2, one `general` reviewer. Reviewed e407ee537 against master: the «Row» stereotype in the profile, the reader changes (Row kind, TWE021 for a missing key and for «Id», Key allowed on Row scalars, Index on rows), the domain emitter (no base, private assigning constructor, holder namespace, `using` of `.Domain` for enums), the EF configuration emitter (HasKey over marked columns, ValueGeneratedNever on a single key, typed-id conversion, no Version), the new Jaribu test `domain-model-row-tests.cs`, and the `tw-aggregate-pattern` skill edits.

The goal restatement in work.md is a word-for-word copy of task.md, so I found no misread. Every requirement is met in the code and has a test: string, typed-id and composite keys; both TWE021 refusals; holder namespace with no suffix; private constructor; TableName and SchemaName; «Row» and its refusals each in one place in the skill. The Roles golden is unchanged because the «Entity»/«AggregateRoot» output is the same text. The implementer's record covers build, the filtered analyzer tests (39 passed), lint-skills, check-version, template-smoke and the audit.

I ran no gates and no targeted command. M1 follows from reading the code: the typed-id `From(Guid)` signature in typed-id-emitter.cs:116 and the existing `ConsumeId? ConsumeId` property on ConsumedPaymentReference.

Findings:
- **M1 (bug):** an optional typed-id attribute on a «Row» gets a conversion that does not compile. Task 638-010 will hit it when it ports ConsumedPaymentReference.
- **M2 (nit):** a missing comma in a Design comment.

Both are open, so this round asks for a fix pass.

## Reviewer detail

fix pass needed for open findings M1 M2
