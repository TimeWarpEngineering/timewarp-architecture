# TimeWarp domain profile with domain and EF mapping generators on a throwaway model

## Description

Build the TimeWarp domain profile and the two generators that read a Ramani class model, proven on a
throwaway model, not Role (task 580, Decisions 1 consumer profile, 2.2 Q1 (i), 3C).

Source: task 580, `rfc/rfc.md` (RFC, ballots, Tally, **Steven's resolution** 2026-12-09, **Fold-in proposal**). Read those sections before starting.

Ramani 042 (profiles), 043 (navigability, isDerived, configure lambdas) and 044 (reader source
package, record-emission opt-out) are merged and released on nuget.org at 1.0.0-beta.29. Pin
`TimeWarp.Ramani.Classes` and `TimeWarp.Ramani.Classes.Generators.Sources` at 1.0.0-beta.29 or
newer. The record-emission opt-out is `ClassModelBuilder.Records(RecordEmission)`.

why: groom 2026-12-09, the Ramani blocker is satisfied

## Requirements

- Profile types (AggregateRoot, Entity, ValueObject, Id, Column, Owned, …) in the attributes
  project, which web-infrastructure sees transitively.
- Domain generator in web-domain: aggregate partial structure (header, `Entity<TId>,
  IAggregateRoot`, backing lists, private constructor, properties with private set, owned
  navigations) and value objects. Operations are not generated (Q2 (a)).
- EF mapping generator in web-infrastructure: `IEntityTypeConfiguration` (table, schema, key, id
  converter from the `[TypedId]` metadata, `OwnsMany`, lengths). Emits nothing when Postgres is
  off.
- Model holder is `internal static class XModel` in a `-model.cs` file, `InternalsVisibleTo` the
  domain tests. `TimeWarp.Ramani.Classes` is a compile-only reference (`ExcludeAssets="runtime"`)
  in the generating layers; tests keep a normal reference so `Definition()` runs.
- The model's `.Records(RecordEmission.Off)` keeps Ramani's emitter off.
- `MaxLength` constant naming convention in a Design region.
- Tests: generated output golden for the throwaway model; a second class model in the same
  compilation is not dropped on `typeKey`; published server output has no Ramani or Builder DLL.

## Checklist

- [ ] Domain profile types
- [ ] Domain generator
- [ ] EF mapping generator
- [ ] Throwaway model, golden and tests
- [ ] `dev build`, `dev template-smoke --matrix`

## Session

- Created: 8617ceed-affd-42a4-9e40-3771671ae1d6 (2026-12-09), task 580 fold-in

## Depends on

- 584
