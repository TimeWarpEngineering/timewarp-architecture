# Make dev db add-migration work with the compile-only Ramani assembly

## Description

`./bin/dev db add-migration` fails: the EF Core design-time scaffolder cannot load the compile-only `TimeWarp.Ramani.Classes` assembly (the class-model profile types used by the domain and EF-mapping generators, task 585/586). Because of that, task 603's `AddAgentHumanLinkRevokedAt` migration, designer, and snapshot edit were written by hand, as was `20261211040000_RenameSiteSettingsByokMode`. Every task that adds a migration hits this. Found by the task 603 implementer (2026-12-11).

## Requirements

- Reproduce with `./bin/dev db add-migration <Name>` on a clean tree and record the exact error.
- Make design-time work without loading Ramani at run time. Options to evaluate and record in a Design region: keep the `-model.cs` class models out of the assembly EF loads (separate compile-only item or `#if` the model out of the design-time build), mark the reference so it is copied for design time only, or provide an `IDesignTimeDbContextFactory` path that avoids touching the model types.
- `dotnet ef migrations has-pending-model-changes` must also work, since CI or task proofs use it.
- No change to runtime behavior or to the generated goldens.

## Acceptance criteria

- [ ] `./bin/dev db add-migration ProbeMigration` scaffolds a migration (then delete it) on a clean tree.
- [ ] `dotnet ef migrations has-pending-model-changes` reports clean on master.
- [ ] `./bin/dev build` and template-smoke are green; the class-model golden is unchanged.
