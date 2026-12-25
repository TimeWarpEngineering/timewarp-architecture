# RR-template-06 by grok-4.7 (reviewer-grok)

I'll judge only RR-template-06 against the review standard, the finding's evidence, and the cited code on master.

The claim is that generated apps inherit unused package pins and stale comments. I'll check those pins against the template and the master tree.

RR-template-06 Uphold
The claim holds on master at bc91c56f2. Every generated app copies `Directory.Packages.props` and keeps these pins: the unconditional excludes in `.template.config/template.json` drop the only projects that reference them, and the pins sit outside the `templateRepository` regions (lines 22–31 and 46–62), which are the only regions generation strips.

`ManagePackageVersionsCentrally` is set at line 12. `CentralPackageTransitivePinningEnabled` is not set in any props or project file. A `PackageVersion` with no `PackageReference` is not applied to a transitive dependency, so these twenty pins do not change restore.

Each exact `Include` is only in a folder that exclude removes:

- `TimeWarp.Contracts` (line 87): `source/foundation/foundation-contracts` and `tests/analyzers/**`
- `TimeWarp.Ramani.UseCases` (line 88): `tests/tools/architecture-start-tests` and the excluded sandbox runfile
- `TimeWarp.Ramani.Classes.Generators.Sources` (line 95): `source/analyzers/**`
- `TimeWarp.Muundo.Conformance` (line 98), `Microsoft.Build.Framework` (line 105), `Microsoft.NET.StringTools` (line 106): `tests/architecture/**`. The comment at lines 96–97 already calls the Muundo pin monorepo-only.
- `Microsoft.Extensions.Http` (line 118): foundation-contracts, `source/libraries/timewarp-identity`, and identity tests. The shipped reference is `Microsoft.Extensions.Http.Resilience` (`aspire-service-defaults.csproj:15`), a different pin.
- `libphonenumber-csharp` (line 128): foundation-contracts only
- `Microsoft.EntityFrameworkCore` (line 188): foundation-infrastructure only. Shipped web projects reference `Microsoft.EntityFrameworkCore.Design` and `.Tools`, which have their own pins.
- `Microsoft.EntityFrameworkCore.InMemory` (line 190): `tests/foundation/**`
- `NBitcoin.Secp256k1` (line 209): `source/libraries/timewarp-402`
- `System.Formats.Cbor` (line 214): timewarp-identity and its tests
- `FastEndpoints.OpenApi`, `Microsoft.AspNetCore.OpenApi`, `Microsoft.OpenApi`, `Scalar.AspNetCore` (lines 228–232): `foundation-server` only
- `Microsoft.CodeAnalysis.CSharp` (line 314) and `Microsoft.CodeAnalysis.Analyzers` (line 315): `source/analyzers/**` and foundation-contracts-generators. The global reference in `Directory.Build.props:126` is `Microsoft.CodeAnalysis.CSharp.CodeStyle`.
- `Microsoft.CodeAnalysis.CSharp.Analyzer.Testing` (line 330) and `System.Security.Cryptography.Pkcs` (line 336): `tests/analyzers/**`

Generated apps set `UseFoundationPackages` because `source/foundation` is gone (`Directory.Build.props:16`), so they reference the packed foundation libraries rather than those projects. No flag adds a direct reference to any of the twenty.

The six comments ship and name an older version than the current pin. MessagePack’s comment still says tests passed on 4.1.1 while the pin at line 172 is 4.1.2. The OpenAI comment at line 243 says `Microsoft.Extensions.AI` is 11.0.1; the pin at line 242 is 11.1.0. Line 238 names `TimeWarp.State.DevTools.Wasm` beta.22; the pin at line 272 is beta.26, and `web-spa.csproj` references it. Line 196 names `TimeWarp.SourceGenerators` beta.17; the pin at line 342 is beta.23, and `Directory.Build.props:135` references it for every project. Lines 40 and 217 name `TimeWarp.Nuru` beta.19; the pin at line 35 is beta.30. Lines 40–43 say Build.Tasks beta.2 is the current prerelease; the pin at line 44 is beta.4, and `Directory.Build.props:184` references it for every project.

The near misses are real references and are not in the unused list: MessagePack (`aspire-app-host.csproj:64`), Nuru, Build.Tasks, SourceGenerators, and DevTools.Wasm. Stripping those would break the app. The remedy follows the file’s own pattern: wrap the twenty monorepo pins in a `templateRepository` region, and delete the stale version numbers from the comments while keeping the constraints those comments still state (the MessagePack lift, the Build.Tasks floor, the WebAssembly floor). The cited ranges 40–44, 164–172, and 196–243 are the comment blocks and only part of the pin list. The package names in the finding are the full set.
ORACLE_RESULT: Done

Status: complete
