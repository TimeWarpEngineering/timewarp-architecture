# Identity package persistence from the model

**Item:** Generate identity persistence from a class model. Task 580 left it out of the RFC
and asked for this evaluation after the Role pilot.

**Recommendation:** Leave identity persistence hand-written in the host. Leave the identity
library EF-free. Do not file a generation task.

## Where persistence lives

`TimeWarp.Identity` has no EF reference. Task 104-032 kept it that way. The host owns the
mappings, under the web feature folders, and `PostgresDbContext` picks them up:

- `features/identity/principal-entity-type-configuration-infrastructure.cs`
- `features/identity/credential-entity-type-configuration-infrastructure.cs`
- `features/settings/site-settings-entity-type-configuration-infrastructure.cs`

The domain types are `Principal`, `Credential`, and `SiteSettings`. They inherit `Entity<TId>`.
They do not implement `IAggregateRoot`. Each Design region says that was deliberate: the
marker opts a type into TWA0011, TWA0012, and the `AggregateDbContext` save hook, and this
library uses store-owned compare-and-swap instead. `Create` mints version 0. Stores rehydrate
with an internal `Snapshot(long version)` that calls `Entity(TId, long)`. The store advances
the token with `EntityVersion.Next`. `AggregateDbContext` does not bump `Version` for these
types, so the token is not applied twice. The host mapping calls `.IsConcurrencyToken()` and
`UsePropertyAccessMode(Property)` on `Version`. `tw-aggregate-pattern` records the same split.

## What the generator emits

A domain-profile root is `Entity<TId>, IAggregateRoot` with a private constructor that calls
`base(id)`. That is Role. It is not Principal. Emitting Principal from the current profile
would add `IAggregateRoot`, drop the version argument, and hand `Version` to
`AggregateDbContext`. That is the alignment the Design regions postponed. This evaluation
does not reopen it. The Role pilot gives no new reason to: the pilot's win was generating
structure for a type that was already an aggregate root.

The generators run inside the architecture analyzer package and emit into the web-domain and
web-infrastructure namespaces of the compilation that holds the `-model.cs` file. Pointing
them at the identity package would put a Ramani compile reference on a package that ships to
other repos, and the published package must not contain `TimeWarp.Ramani.Classes.dll`. The
server already follows that rule for its own model. The identity package is a library other
apps reference at run time, so the same exclude is a package-design change, not a project
flag on web-domain.

Credential adds facts the profile does not have: copied `byte[]` material, a handle, revoke
and restore, and a snapshot that has to copy `RevokedAt` or a revoked credential comes back
active. Those are behavior and representation. A generated structural partial would not carry
them, and the EF mapping's value conversions are host code on purpose.

## What would make this worth reopening

A separate decision, on its own task, that Principal and Credential become `IAggregateRoot`
and take the nested `Invariants` and the `AggregateDbContext` version bump. The Design regions
already name that as later work. After that decision, persistence-from-a-model can be
evaluated again, against types the generator knows how to emit. Until then the host mappings
stay the persistence layer, and the library stays free of EF and of Ramani.
