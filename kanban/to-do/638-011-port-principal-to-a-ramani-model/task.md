# Port Principal to a Ramani model

## Parent

638

## Depends on

- 638-004

## Description

Model `Principal` (`libraries/timewarp-identity/principals/principal.cs`) in `timewarp-identity`
and generate its structure. Behavior stays hand-written. It has the fewest gaps of the three
library types, so it goes first and proves 638-004.

The library types stay non-root «Entity» classes, off `IAggregateRoot`: the principal and
site-settings stores own `Version`, and a root would be bumped again by `AggregateDbContext`.
`Version` comes from `Entity<TId>` as it does today, and the model sets 638-004's store-owned
version switch so the generated constructor passes the stored version to `base(id, version)`. The host's hand-written EF configuration in
the web app keeps mapping the type, so the generated structure must keep every member it binds.

The rule is `skills/tw-aggregate-pattern` ("Which types are modelled" and "Model-sourced aggregate"), as task 638 folded it in.

Propagation: required

## Requirements

- Model holder in `principals/`, generated into `TimeWarp.Identity` (638-004). «Entity», «Id»
  `PrincipalId`. `PrincipalKind` and `CreatedAt` are `ReadOnly`. `MergedIntoPrincipalId` is an
  optional `PrincipalId`. `IsActive` and `IsFundedAndActive` are derived members with bodies on
  the partial.
- The package's public members do not change. Compare the public API of `TimeWarp.Identity`
  before and after and record the result.
- Proof, from the skill: no member diff on the type or its configuration (private constructor, backing fields and constants EF or callers bind by name) except what this task names; `dotnet ef migrations has-pending-model-changes` clean, or a migration that says why the schema moved; existing tests that cover the type pass. Say which of constructor accessibility, public members, and `Version` handling this port checked, since `has-pending-model-changes` proves only the store model.
- Version: tests round-trip a nonzero `Version` through `Snapshot` and the in-memory principal store, and an
  update from a stale copy is refused. Use the existing store contract tests where they already
  cover this and name them.
- A test calls the model's `Definition()`. Run `dev regenerate-generated` and commit the golden under `goldens/domain-model/<model>/`.
- Reconcile the type's Design region with the model. Comments stay inside Purpose, Design, and Open Questions (TWA0054).

## Checklist

- [ ] Model and hand-written partial in the library
- [ ] Public API unchanged
- [ ] Host mapping, pending-model check and existing tests
- [ ] Golden committed; Design region reconciled

## Session

- Created: implement walk on 638 (2026-12-19)

## Notes

- Parent 638. Depends on 638-004.
