# Make dev db add-migration work with the compile-only Ramani assembly

## Description

`./bin/dev db add-migration` fails: the EF Core design-time scaffolder cannot load the compile-only `TimeWarp.Ramani.Classes` assembly (the class-model profile types used by the domain and EF-mapping generators, task 585/586). Because of that, task 603's `AddAgentHumanLinkRevokedAt` migration, designer, and snapshot edit were written by hand, as was `20261211040000_RenameSiteSettingsByokMode`. Every task that adds a migration hits this. Found by the task 603 implementer (2026-12-11).

## Requirements

- Reproduce with `./bin/dev db add-migration <Name>` on a clean tree and record the exact error.
- Make design-time work without loading Ramani at run time. Options to evaluate and record in a Design region: keep the `-model.cs` class models out of the assembly EF loads (separate compile-only item or `#if` the model out of the design-time build), mark the reference so it is copied for design time only, or provide an `IDesignTimeDbContextFactory` path that avoids touching the model types.
- `dotnet ef migrations has-pending-model-changes` must also work, since CI or task proofs use it.
- No change to runtime behavior or to the generated goldens.

## Acceptance criteria

- [x] `./bin/dev db add-migration ProbeMigration` scaffolds a migration (then delete it) on a clean tree.
- [x] `dotnet ef migrations has-pending-model-changes` reports clean on master.
- [x] `./bin/dev build` and template-smoke are green; the class-model golden is unchanged.

## Goal (implementer restatement)

`dev db add-migration` and `dotnet ef migrations has-pending-model-changes` must succeed against the compile-only `TimeWarp.Ramani.Classes` reference. The class-model files (`*-model.cs`) and `DomainProfile` compile into web-domain and web-infrastructure so the generators can see them, but Ramani is `ExcludeAssets="runtime"` so the published server never copies it. EF design-time then fails when it loads those assemblies. Fix design-time without putting Ramani in the runtime graph or changing generated goldens.

Acceptance:

- `./bin/dev db add-migration ProbeMigration` scaffolds, then the probe files are deleted.
- `dotnet ef migrations has-pending-model-changes` reports no pending change on a clean tree.
- `./bin/dev build` is 0 warnings; template-smoke is green; `goldens/domain-model/` is unchanged.
- Web-server copy-local and publish list still have no `TimeWarp.Ramani` assembly.
- The publish-list probe works after a Release-only build (CI's `dev build`), not only when Debug `obj/` leftovers exist.

## Results

EF design-time can load the compile-only `TimeWarp.Ramani.Classes` assembly without shipping it at runtime. `MigrationsScaffolder.ContainsForeignMigrations` reads `Type.Namespace` on every `TypeInfo` in web-infrastructure, which loads nested `DomainProfile` stereotypes and then Ramani. The existing `IDesignTimeDbContextFactory` never names a Ramani type, so it cannot skip that scan. Omitting `*-model.cs` from the EF compilation would hide the chains from the mapping generator and scaffold a wrong model. `ExcludeAssets=runtime` keeps the DLL out of copy-local, so web-infrastructure now copies `TimeWarp.Ramani.Classes.dll` from the package lib folder next to its output (`CopyToPublishDirectory=Never`, flattened with `TargetPath`). `CopyToPublishDirectory=Never` already keeps it out of the web server's `ResolvedFileToPublish` list (checked with the strip target turned off), and a web-server target strips it from that list as a backstop. A test pins that publish list with no Ramani and passes the test assembly's `AssemblyConfiguration` into the MSBuild probe, so CI's Release-only `dev build` is enough. `goldens/domain-model/` is unchanged.

Reproduced error (before the copy): `System.IO.FileNotFoundException: Could not load file or assembly 'TimeWarp.Ramani.Classes, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null'. Requested by: web-infrastructure` from `MigrationsScaffolder.ContainsForeignMigrations`. `./bin/dev db add-migration ProbeMigration` then scaffolded an empty migration; the probe files and snapshot rewrite were deleted.

### How to validate

Smoke: `./bin/dev build`, then `./bin/dev test tests/tools/dev-cli-tests/domain-model-runtime-assets-tests.cs tests/tools/dev-cli-tests/db-ef-tests.cs`, then `./bin/dev db add-migration ProbeMigration` (delete the probe files and restore the snapshot), then `dotnet tool run dotnet-ef migrations has-pending-model-changes --project source/container-apps/web/projects/web-infrastructure/web-infrastructure.csproj --startup-project source/container-apps/web/projects/web-server/web-server.csproj --context PostgresDbContext --configuration Release --no-build`, then `./bin/dev template-smoke`. Expect: build 0 warnings; both test files pass; ProbeMigration scaffolds; has-pending reports "No changes have been made to the model since the last migration."; template-smoke SUCCEEDED; `goldens/domain-model/` unchanged.

Gates:
- `./bin/dev build`: PASS 0 Error(s), 0 Warning(s) in 105.8s.
- `./bin/dev test --no-build tests/tools/dev-cli-tests/domain-model-runtime-assets-tests.cs`: PASS (`RuntimeCopyLocal_Given_RamaniCompileOnly`, 44.0s). Not a standalone runfile (no `#if !JARIBU_MULTI` guard); `./bin/dev test <file>` ran the project's classes.
- Fix pass (review round 1, M1 and M2): `./bin/dev build`: PASS 0 Error(s), 0 Warning(s) in 145.8s.
- Fix pass: `./bin/dev test --no-build tests/tools/dev-cli-tests/domain-model-runtime-assets-tests.cs`: PASS (`RuntimeCopyLocal_Given_RamaniCompileOnly`, 45.7s), now with `WebServer_Should_PublishNoRamaniAssembly` (web-server `ComputeResolvedFilesToPublishList`, 222 publish items, no `TimeWarp.Ramani*`). With the strip target's `AfterTargets` pointed at a missing target, the same probe also listed no Ramani file, so the strip is a backstop, not the cause.
- `./bin/dev test --no-build tests/tools/dev-cli-tests/db-ef-tests.cs`: PASS (4 classes: `Paths_Given_`, `IsValidMigrationName_Given_`, `BuildAddMigrationArguments_Given_`, `ReconcileSnapshot_Given_`). Not a standalone runfile; same one `./bin/dev test` call as the assets file.
- `./bin/dev db add-migration ProbeMigration`: PASS (empty migration scaffolded, then deleted; snapshot restored).
- `dotnet tool run dotnet-ef migrations has-pending-model-changes --project source/container-apps/web/projects/web-infrastructure/web-infrastructure.csproj --startup-project source/container-apps/web/projects/web-server/web-server.csproj --context PostgresDbContext --configuration Release --no-build`: "No changes have been made to the model since the last migration."
- `./bin/dev template-smoke`: SUCCEEDED (SmokeDefault).
- `./bin/dev deps check`: not run; no package reference version changed, and this dev CLI has no `deps` command.
- `goldens/domain-model/`: unchanged.
- No UI change, so no screenshot evidence.
- CI fix pass (PR #809 `ci (fast)`): `./bin/dev build`: PASS 0 Error(s), 0 Warning(s) in 169.9s.
- CI fix pass: `./bin/dev test --no-build tests/tools/dev-cli-tests/domain-model-runtime-assets-tests.cs`: PASS (`RuntimeCopyLocal_Given_RamaniCompileOnly`, 48.7s) with Debug `staticwebassets.build.json` files hidden, matching a Release-only tree. `WebServer_Should_PublishNoRamaniAssembly` now passes `-p:Configuration=<test assembly Configuration>`. Not a standalone runfile (no `#if !JARIBU_MULTI` guard).
- Diagnostic before the fix: hiding those Debug manifests, the default (Debug) probe exited 1 with `Manifest file at 'obj/Debug/net11.0/staticwebassets.build.json' not found`; `-p:Configuration=Release` listed 221 publish items and no `TimeWarp.Ramani*`.

### Review

- Round 1 (effort 1, roster: general): 0 bug, 1 suggestion open (M1), 1 nit open (M2). Not yet disposed; a fix pass is needed. M1: add a web-server `ResolvedFileToPublish` test for the Ramani publish strip. M2: fix the `_._` wording, which gives the wrong cause.
- Fix pass for round 1: M1 fixed (`WebServer_Should_PublishNoRamaniAssembly` reads web-server `ResolvedFileToPublish`; the web-server comment now says the strip is a backstop). M2 fixed in the web-infrastructure comment, the test Design region, and this Results summary. Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`.
- Round 2 (effort 1, roster: general): re-verified M1 and M2 as fixed on the fix delta (commit 2fd2188a5); no new findings. Final counts: bug 0; suggestion 1 fixed; nit 1 fixed; 0 open, 0 wontfix.
- Round 3 (effort 2, roster: general): reviewed the `ci (fast)` fix (commit 25e91da37), where `WebServer_Should_PublishNoRamaniAssembly` now passes the test assembly's `AssemblyConfiguration` to the probe, and reread the whole branch diff. No new findings; M1 and M2 stay fixed. Final counts: bug 0; suggestion 1 fixed; nit 1 fixed; 0 open, 0 wontfix. CI on the pushed fix is still the final proof. `gh pr checks 809` reported no checks for the branch when read.
- Disposition: **clean** (3 rounds, final open count 0). Paths: `review/review-framework.md`, `review/round-3/general.md`, `review/round-3/merged.md`, `review/disposition.md`.

## Session

- Implement oracle: implemented by implementer-cursor (cursor, vendor unknown, model cursor-grok-4.6-high), session 10112e87-da8c-44e0-9b9e-560b38dd1dba, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-12T02:57:13Z
- Review oracle round 1: reviewer claude-opus-5-5 (print mode), effort 1, roster general, turn cap 80. Outcome: 2 open findings (M1 suggestion, M2 nit), fix pass requested — 2026-12-12
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session fcfcb6f3-ee3b-4945-8261-056cf6032347, max-turns 80, artifacts general.md, merged.md — 2026-12-12T02:59:00Z
- Implement oracle: implement-fix-2 by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 00de54c1-017d-4828-a103-197cf984d9e9, max-turns 500, Done — 2026-12-12T03:04:05Z
- Review oracle round 2: reviewer claude-opus-5-5 (print mode), effort 1, roster general, turn cap 80. Outcome: M1 and M2 fixed, no new findings, disposition clean — 2026-12-12
- Implement oracle: implemented by implementer-cursor (cursor, vendor unknown, model cursor-grok-4.6-high, response model Grok 4.6 High), session 54ec2ad0-fc40-4af6-940e-cd2baa93fd43, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-12T03:24:15Z
- Review oracle round 3: reviewer claude-opus-5-5 (print mode), effort 2, roster general, turn cap 120. Outcome: CI fix delta reviewed, no new findings, disposition clean — 2026-12-12
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 2f17b17b-9fcd-4413-b8f6-0378b57a4d37, max-turns 120, artifacts general.md, merged.md, disposition.md — 2026-12-12T03:25:33Z

## Review

- Round 1: Blocked — open M1, M2
- Round 2: Done
- Round 3: Done
## Parked

2026-12-12 at merge: PR #809 CI is red; refusing merge. check 'ci (fast)' (run 48923345007) concluded failure.

No failing command output.

## Resume note (2026-12-12): ci (fast) red on PR #809

Failing test: `tests/tools/dev-cli-tests/domain-model-runtime-assets-tests.cs`, `DomainModelRuntimeAssets_.RuntimeCopyLocal_Given_RamaniCompileOnly.WebServer_Should_PublishNoRamaniAssembly`. The `dotnet msbuild ... -restore -t:ComputeResolvedFilesToPublishList -getItem:ResolvedFileToPublish` probe on web-server exits 1 in CI:

> Microsoft.NET.Sdk.StaticWebAssets.References.targets(16,5): error : Manifest file at 'obj/Debug/net11.0/staticwebassets.build.json' not found.

The probe runs in the default Debug configuration and needs static-web-asset manifests from a prior Debug build of the referenced projects. Locally a Debug build existed; CI builds Release only, so it fails.

Fix: make the test independent of any earlier build and configuration. Prefer asserting on package assets (`ResolvePackageAssets` / `RuntimeCopyLocalItems`, which the other probe already uses) for the "no Ramani assembly ships" claim; if the publish list is still needed, run a target chain that produces its own inputs, or pass the configuration the test assembly was built with and build first. Verify on a clean clone with only a Release build (`git clean -xfd` in a scratch copy, `./bin/dev build`, then the test).
