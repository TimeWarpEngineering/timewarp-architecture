# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: c80719218149e913222f7615067972093852eb89..e407ee537da541531975367ea588b8a6e6a0d930
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-5)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: open

- Location: source/analyzers/timewarp-architecture-analyzers/generators/entity-type-configuration-emitter.cs:230

Trigger (produced): a «Row» with an optional [TypedId] attribute. ConsumedPaymentReference has `ConsumeId? ConsumeId` (consumed-payment-reference-infrastructure.cs:30), and task 638-010 ports that row. Facets writes `.HasConversion(id => id.Value, value => <TypeName>.From(value))` for every typed-id attribute on a Row, whether or not it is optional. On a `ConsumeId?` property, `id.Value` is `Nullable<ConsumeId>.Value`, so TProvider is inferred as ConsumeId. Then `ConsumeId.From(value)` has no overload that takes ConsumeId (the generated surface is `From(Guid)`, typed-id-emitter.cs:116), so the generated configuration fails to compile (CS1503). Impact: the first port with an optional typed-id key-less column breaks the build, and it surfaces only inside the generator output. Fix: for an optional typed id, either write the nullable form (for example `id => id.HasValue ? id.Value.Value : (global::System.Guid?)null, value => value.HasValue ? T.From(value.Value) : (T?)null`) or emit no explicit conversion and rely on the generated `ConfigureTypedIdConventions` (`Properties<T>().HaveConversion<TValueConverter>()`), which already maps the current hand-written ConsumedPaymentReference configuration. Add an optional typed-id attribute (for example on Grant) to `domain-model-row-tests.cs`, so the compile check in `Rows_Should_CompileWithPrivateConstructorsAndExplicitKeys` covers it.

### M2 — Severity: nit — Status: open

- Location: source/analyzers/timewarp-architecture-analyzers/generators/domain-model-model.cs:20

The DomainClassKind Design line reads "«AggregateRoot», «Entity» (a non-root entity) «Row» or «ValueObject»". A comma is missing after "(a non-root entity)". Fix: "«AggregateRoot», «Entity» (a non-root entity), «Row» or «ValueObject»".

## Reviewer notes

Correctness: I traced the reader, both emitters and the model record for every class kind. «Entity» and «AggregateRoot» output is unchanged: the header text matches because the enum names are the same, and the Roles golden does not move. Row output meets the spec: no base class, no IAggregateRoot, no Version, and a private constructor that only assigns. The domain type and its configuration both go in the holder namespace, and model enums are imported with `using global::<holder>.Domain`. HasKey takes the marked columns in declaration order, as an anonymous key for a composite, and ValueGeneratedNever is written only for a single key. Compositions refuse a Row as whole or part. Key is refused when the attribute is optional or many-valued. TWE021 covers a missing key and «Id». GeneratedTypeNames and the hint names use TypeNamespace. One correctness defect: an optional typed-id Row attribute gets a conversion that does not compile (M1), and the ConsumedPaymentReference port in 638-010 will hit it. Deletions and types: removing InfrastructureNamespace in favour of derived namespace methods leaves one fact (HolderNamespace) with one owner; this is good. The skill moves the namespace and construction rule from the placement list into the «Row» stereotype entry and adds the refusal to 'Refused vs. not expressible', so each sits in one place. Tests: the Jaribu class covers the string, typed-id and composite cases, both refusals, the fully qualified names, and the private constructor. It does not cover an optional typed id (part of M1). Record: the implementer's `## Results` cover build, the filtered tests, lint-skills, check-version, template-smoke and the audit. I found no misread between the restatement and task.md. M2 is a comment nit.
