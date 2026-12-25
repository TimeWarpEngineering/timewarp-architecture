# RR-identity-13 by grok-4.7 (reviewer-grok)

I'll judge only RR-identity-13 against the review standard, the finding's evidence, and the cited code.

The finding claims a public store port can only be implemented through an internal `Snapshot`. I'll check that claim against the library and the generated app.

RR-identity-13 Revise

The port contract and the internal copy seam are real. The stated remedy does not open that port, and dropping the friend grant as written breaks another store in the same assembly.

`IPrincipalStore` requires every implementation to return a fresh snapshot and to advance `Version` by exactly one (`i-principal-store.cs:34-46`). `EntityVersion.Next` is public. Construction is not. `Principal.Create` and `Credential.Create` always pass version 0 (`principal.cs:73-81`, `credential.cs:169-182`). The generated constructors are private (`goldens/domain-model/principals/principal.g.cs:9`, `goldens/domain-model/credentials/credential.g.cs:11`). Both types are sealed, `Version` has a private setter (`entity.cs:66`), and the protected `Entity(TId, long)` constructor is unreachable from outside. The only copy seams are `internal Principal.Snapshot` (`principal.cs:84`) and `internal Credential.Snapshot` (`credential.cs:185`). `InMemoryPrincipalStore` can call them because it is in the same assembly. `EfPrincipalStore` can call them only through `InternalsVisibleTo` for the literal assembly name `web-infrastructure` (`timewarp-identity.csproj:114-116`). That project sets no `AssemblyName`, so the name is the project name. The template excludes `source/libraries/timewarp-identity/**` (`.template.config/template.json:69`) and `sourceName` is `TimeWarp.Architecture`, so a generated app takes the package and keeps the assembly name `web-infrastructure`.

Fakes such as `RacePrincipalStore` compile without friend access and return the caller's instance. They do not advance `Version` or return a new instance, so they do not meet the contract. No second production store exists outside the friend assemblies. Renaming `web-infrastructure` would make the current `Snapshot` calls fail to compile. That rename was not found.

Publishing only `Principal.AtVersion` leaves `Credential.Snapshot` internal, so an outside assembly still cannot implement the credential half of the port. The same grant is what `EfSiteSettingsStore` uses for `SiteSettings.Snapshot` (`ef-site-settings-store-infrastructure.cs:30`, `:39`, `:85`). Removing `web-infrastructure` from `InternalsVisibleTo` after a Principal-only method breaks that store. An instance method is the right shape: the Design region allows rehydration only from an existing instance, and EF can still materialize the private constructor by reflection.

Corrected claim: Opportunity. A store outside `TimeWarp.Identity`, `web-infrastructure`, `web-infrastructure-tests`, and `timewarp-identity-tests` cannot meet `IPrincipalStore`'s snapshot and version contract. Both copy methods are internal, both constructors are private, and the package friends a hard-coded assembly name that a generated app must keep. Fix: public instance rehydration on `Principal`, `Credential`, and `SiteSettings`, then remove the `web-infrastructure` friend grant. Recurrence: one store-contract test compiled in an assembly with no `InternalsVisibleTo`.

Status: complete
