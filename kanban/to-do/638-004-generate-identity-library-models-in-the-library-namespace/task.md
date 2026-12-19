# Generate identity library models in the library namespace

## Parent

638

## Description

Task 638 made the domain profile and the domain model generator available to
`timewarp-identity`: the library compiles a copy of the profile under
`TimeWarp.Identity.DomainModel` and sets `EnableDomainModelGeneration`. A probe model in the
library generated its aggregate. Four things are still missing before Principal, Credential
and SiteSettings can port:

- The generator writes types into `<holder namespace>.Domain`. The library's public types live
  in `TimeWarp.Identity`, so a port would move them and break the package's public surface.
- `dev regenerate-generated` writes goldens only from web-domain and web-infrastructure.
- `timewarp-identity-tests` has no Ramani runtime reference, so no test can call a library
  model's `Definition()`.
- The domain emitter's constructor calls `base(id)`, which sets `Version` to 0, and
  `Entity<TId>.Version` has a private setter. The three library types are rebuilt by their stores
  through `Snapshot(version)` over a private constructor that calls `base(id, version)`. Leaving
  them off `IAggregateRoot` keeps `AggregateDbContext` from bumping `Version` a second time, but a
  generated constructor would still drop the stored version.

The rule is `skills/tw-aggregate-pattern` ("Which types are modelled" and "Model-sourced aggregate"), as task 638 folded it in.

Propagation: required

## Requirements

- A model can put its generated domain types in the holder's namespace instead of
  `<holder>.Domain`. Name the switch (a profile tag or a model-level setting) in the profile
  Design region. Web models keep `.Domain`.
- `dev regenerate-generated` writes the goldens of models compiled into `timewarp-identity`
  under `goldens/domain-model/<model>/`, and the fast CI group's diff check covers them.
- `timewarp-identity-tests` can run a library model's `Definition()` (a normal
  `TimeWarp.Ramani.Classes` reference, as `web-domain-tests` has). `domain-model-runtime-assets-tests`
  still shows no Ramani package in the web server's graph.
- Tests assert the generated namespace for both settings.
- Store-owned version: an «Entity» can ask for a generated constructor that takes a trailing
  `long version` and calls `base(id, version)`. Name the switch (a profile tag on «Entity») in the
  profile Design region. Models without it keep `base(id)` and their goldens do not change. Analyzer
  tests assert both constructor shapes. 638-011, 638-012 and 638-013 set it and keep their
  `Snapshot(version)` methods on the hand-written partial.
- Generators live in `source/analyzers/timewarp-architecture-analyzers/generators/`. The profile is `source/container-apps/web/platform/domain-model/domain-profile-model.cs`; `timewarp-identity` compiles a copy of it (`CompileDomainProfile` in `timewarp-identity.csproj`), so the profile file stays the one source.

## Checklist

- [ ] Holder-namespace switch in the generator
- [ ] Store-owned version constructor switch
- [ ] Library goldens in `dev regenerate-generated` and the CI diff
- [ ] Library tests can call `Definition()`
- [ ] Analyzer tests; runtime-assets test still green

## Session

- Created: implement walk on 638 (2026-12-19)

## Notes

- Parent 638. No `## Depends on`. 638-011, 638-012 and 638-013 wait on this id.
- The library stays EF-free: no EF configuration generator runs there, and the host keeps
  mapping these entities.
