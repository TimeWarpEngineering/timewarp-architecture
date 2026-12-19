## Goal (implementer restatement)

Task 638 placed all nine plain persistence rows as modelled rows of their own: each keeps its
own store as writer, its table, and its key, and none is loaded with an aggregate. The profile
has no shape for them. «Entity» needs one «Id» of a `[TypedId]` type and emits
`Entity<TId>` with `Version`; these rows have a string key, a typed-id key that is not named
`Id`, or a composite key, and no `Version`.

Add a «Row» class stereotype and generate its structure and its EF configuration. This task
ports no row. 638-006 to 638-010 do that and depend on this one.

The rule is `skills/tw-aggregate-pattern` ("Which types are modelled" and "Model-sourced aggregate"), as task 638 folded it in.

Propagation: required

Requirements

- «Row» (Table, Schema) on a class: a persistence row with no identity base. No `Entity<TId>`, no `Version`, no `IAggregateRoot`, no «Id». Its key is the attributes marked `Column(Key: true)`, in model order: one attribute (string or typed id) or several (composite). A «Row» with no key attribute, or with an «Id», is TWE021.
- Namespaces: a «Row»'s domain type and its EF configuration both go in the model holder's namespace, with no `.Domain` or `.Infrastructure` suffix (the suffixes `domain-model-reader.cs` appends today stay for «Entity» models). Each existing row and its configuration share a namespace except `PrincipalRoleAssignment` (row `TimeWarp.Architecture.Features`, configuration `TimeWarp.Architecture.Features.Admin.Principals.Infrastructure`); 638-007 settles that one. Name the rule in the profile Design region.
- Domain output: `public sealed partial class <Name>` in the holder namespace, a private constructor over the stored attributes (EF binds it by parameter name), get-only or private-set properties as for «Entity» (`ReadOnly`, `OmitFromConstructor`), and the `<Attribute>MaxLength` constants. The constructor only assigns. Callers outside EF build a row through a factory on the hand-written partial (`Create`, as `ProtectedSecret` and `ConsumedPaymentReference` have today), which holds the argument checks; `Replace` and rule checks stay there too. A port whose row has a public constructor or public setters today names its factory and changes its call sites (638-007, 638-009, 638-010).
- EF output, when `postgres` is on: an `IEntityTypeConfiguration<T>` with `ToTable(Table, Schema)`, `HasKey` over the key attributes (an anonymous key for a composite), `ValueGeneratedNever()` on a single key, `IsRequired`, `HasMaxLength`, `HasPrecision`, typed-id conversions as the «Entity» mapping writes them, «Index», and column defaults. Keep `public const string TableName` and `SchemaName`, which other configurations read today.
- Tests with the analyzers (Jaribu) assert the generated domain and configuration text for a string-keyed row, a typed-id-keyed row, and a composite-keyed row, plus TWE021 for a «Row» with no key and for a «Row» with an «Id». They assert the fully qualified names of the generated row and configuration (holder namespace, no suffix) and that the constructor is private.
- Update `skills/tw-aggregate-pattern` ("Model-sourced aggregate" stereotypes, and "Refused vs. not expressible") so «Row» and its refusals each sit in one place. Run `dev lint-skills`.
- Generators live in `source/analyzers/timewarp-architecture-analyzers/generators/`. The profile is `source/container-apps/web/platform/domain-model/domain-profile-model.cs`; `timewarp-identity` compiles a copy of it (`CompileDomainProfile` in `timewarp-identity.csproj`), so the profile file stays the one source.

Checklist

- «Row» stereotype in the profile; domain and EF emitters
- Row and configuration in the holder namespace; private constructor
- TWE021 for a keyless «Row» and a «Row» with an «Id»
- Analyzer tests for string, typed-id and composite keys
- Skill updated; `dev lint-skills`

## Session

- 2026-12-19 · Implementer · Codex · uncapped
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-19T02:49:32Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 59c2a5de-38a9-4c31-ba73-ecfe4141ff31, max-turns 120, artifacts verdict.json — 2026-12-19T02:52:12Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-19T02:56:49Z

## Results

Add «Row» to the shared Ramani profile so independent persistence rows can keep their existing keys and writers. The generator places each private-constructor partial class and its EF configuration in the holder namespace, uses marked columns in declaration order, and rejects missing keys and «Id» with TWE021. Optional typed IDs map to nullable GUIDs and preserve nulls in both directions. The aggregate skill documents construction and key selection. No existing row or database schema changes in this task.

### How to validate

- Smoke with `./bin/dev build`. Passed with zero warnings and zero errors.
- `tests/analyzers/timewarp-architecture-sourcegenerator-tests/domain-model-row-tests.cs` has no `#if !JARIBU_MULTI` guard. CI runs it as part of the project. Locally, `./bin/dev test --project timewarp-architecture-sourcegenerator-tests --filter-class DomainModelGenerators` passed all 39 tests.
- Expect the generated Receipt, Badge and Grant classes and configurations to compile in the holder namespace. Check single string and typed-id keys for ValueGeneratedNever, the composite key for Widget then Code, and both invalid models for TWE021 and no generated output.
- `./bin/dev lint-skills` passed all 17 skills and the eval specifications.
- `./bin/dev check-version` passed for 2.0.0-beta.43.
- `./bin/dev template-smoke` passed the default generated app build and tests.
- `ganda repo audit --fix` passed 47 checks with zero failures or warnings.

### Round 1 fixes

- M1. Grant now includes an optional PreviousWidget typed ID. Expect its generated configuration to compile with nullable GUID conversion and the required Widget key to retain its original conversion.
- M2. Added the missing comma after the non-root entity description in the Design region.
- `./bin/dev build` passed with zero warnings and zero errors.
- `domain-model-row-tests.cs` has no standalone guard. Both tests passed with `./bin/dev test --project timewarp-architecture-sourcegenerator-tests --filter-class DomainModelGenerators_Given_Rows`.
- `ganda repo audit --fix` passed all 47 checks with zero warnings.

### Review disposition

- Round 1 (effort 2, general): M1 bug, M2 nit, both open.
- Round 2 (effort 1, general, head 547ec44e6): M1 fixed (optional typed id on a «Row» now maps through a nullable Guid conversion, covered by Grant.PreviousWidget in the compile test). M2 fixed. No new findings. Disposition: approved.

## Review

- Round 1: Blocked — open M1, M2
- Round 2: Done
