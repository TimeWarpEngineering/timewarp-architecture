# Add a Row stereotype for modelled persistence rows

## Parent

638

## Description

Task 638 placed all nine plain persistence rows as modelled rows of their own: each keeps its
own store as writer, its table, and its key, and none is loaded with an aggregate. The profile
has no shape for them. «Entity» needs one «Id» of a `[TypedId]` type and emits
`Entity<TId>` with `Version`; these rows have a string key, a typed-id key that is not named
`Id`, or a composite key, and no `Version`.

Add a «Row» class stereotype and generate its structure and its EF configuration. This task
ports no row. 638-006 to 638-010 do that and depend on this one.

The rule is `skills/tw-aggregate-pattern` ("Which types are modelled" and "Model-sourced aggregate"), as task 638 folded it in.

Propagation: required

## Requirements

- «Row» (Table, Schema) on a class: a persistence row with no identity base. No `Entity<TId>`,
  no `Version`, no `IAggregateRoot`, no «Id». Its key is the attributes marked
  `Column(Key: true)`, in model order: one attribute (string or typed id) or several (composite).
  A «Row» with no key attribute, or with an «Id», is TWE021.
- Namespaces: a «Row»'s domain type and its EF configuration both go in the model holder's
  namespace, with no `.Domain` or `.Infrastructure` suffix (the suffixes `domain-model-reader.cs`
  appends today stay for «Entity» models). Each existing row and its configuration share a
  namespace except `PrincipalRoleAssignment` (row `TimeWarp.Architecture.Features`, configuration
  `TimeWarp.Architecture.Features.Admin.Principals.Infrastructure`); 638-007 settles that one.
  Name the rule in the profile Design region.
- Domain output: `public sealed partial class <Name>` in the holder namespace, a
  private constructor over the stored attributes (EF binds it by parameter name), get-only or
  private-set properties as for «Entity» (`ReadOnly`, `OmitFromConstructor`), and the
  `<Attribute>MaxLength` constants. The constructor only assigns. Callers outside EF build a row
  through a factory on the hand-written partial (`Create`, as `ProtectedSecret` and
  `ConsumedPaymentReference` have today), which holds the argument checks; `Replace` and rule
  checks stay there too. A port whose row has a public constructor or public setters today names
  its factory and changes its call sites (638-007, 638-009, 638-010).
- EF output, when `postgres` is on: an `IEntityTypeConfiguration<T>` with `ToTable(Table, Schema)`,
  `HasKey` over the key attributes (an anonymous key for a composite), `ValueGeneratedNever()` on a
  single key, `IsRequired`, `HasMaxLength`, `HasPrecision`, typed-id conversions as the «Entity»
  mapping writes them, «Index», and column defaults. Keep `public const string TableName` and
  `SchemaName`, which other configurations read today.
- Tests with the analyzers (Jaribu) assert the generated domain and configuration text for a
  string-keyed row, a typed-id-keyed row, and a composite-keyed row, plus TWE021 for a «Row» with
  no key and for a «Row» with an «Id». They assert the fully qualified names of the generated row
  and configuration (holder namespace, no suffix) and that the constructor is private.
- Update `skills/tw-aggregate-pattern` ("Model-sourced aggregate" stereotypes, and
  "Refused vs. not expressible") so «Row» and its refusals each sit in one place. Run
  `dev lint-skills`.
- Generators live in `source/analyzers/timewarp-architecture-analyzers/generators/`. The profile is `source/container-apps/web/platform/domain-model/domain-profile-model.cs`; `timewarp-identity` compiles a copy of it (`CompileDomainProfile` in `timewarp-identity.csproj`), so the profile file stays the one source.

## Checklist

- [ ] «Row» stereotype in the profile; domain and EF emitters
- [ ] Row and configuration in the holder namespace; private constructor
- [ ] TWE021 for a keyless «Row» and a «Row» with an «Id»
- [ ] Analyzer tests for string, typed-id and composite keys
- [ ] Skill updated; `dev lint-skills`

## Session

- Created: implement walk on 638 (2026-12-19)

## Notes

- Parent 638. No `## Depends on`. 638-006, 638-007, 638-008, 638-009 and 638-010 wait on this id.
- Out of scope: binary attributes (638-002), foreign keys and check constraints (638-003), and porting any row.
