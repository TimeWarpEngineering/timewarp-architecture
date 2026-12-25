# RR-analyzers-11 by grok-4.7 (reviewer-grok)

I'll judge only RR-analyzers-11 against the review standard, the finding's evidence, and the cited code.

The finding claims a full-assembly walk. I'll check where `PermissionIds` actually lives and whether the proposed narrower search would miss it.

RR-analyzers-11 Uphold

The harvest is on a produced path. `ReportUnregistered` calls `HarvestPermissionIdConstants` only after this compilation invokes `PermissionPolicyRegistration.AddPermissionPolicies`. `web-server` does that in `web-server-authentication.cs`. The harvest then walks `compilation.Assembly` and every `compilation.SourceModule.ReferencedAssemblySymbols` entry, and `GetAllTypes` yields every named type in each global namespace, keeping types named `PermissionIds`. That reference list includes the targeting pack and the server’s other compile references (ASP.NET Core, EF Design, `Microsoft.CodeAnalysis.CSharp.Workspaces`, BouncyCastle). `HostedRouteDiscovery`’s Design region says an unfiltered walk of that closure is what the endpoint marker exists to avoid. This rule does not use that marker.

The product registry is `TimeWarp.Architecture.Features.PermissionIds` in `permission-ids-contracts.cs`. The `*-contracts.cs` glob compiles that file into `web-contracts`. `GetPairedContractAssemblies` already selects `web-contracts` for a `web-server` compilation (both first segments are `web`, and the contracts assembly name contains `contracts`) and concatenates the compilation assembly. The endpoint scan in `ReportUnregistered` uses that set. The harvest does not. Limiting the harvest to that set still sees the registry this server build uses, and it still sees the in-compilation `PermissionIds` the analyzer tests place beside the endpoint. Nothing else in this repo defines a `PermissionIds` type, and no api or grpc project calls `AddPermissionPolicies`.

The name match has no namespace, assembly, or accessibility check, so a const string on any visible `PermissionIds` type joins the registered policy set. The finding states that as what the code accepts. No second type is present in this repo. The time cost is unmeasured, and the finding says so (`ReportAnalyzer` before and after). The extra assemblies are visible in the source. The remedy matches the assembly that holds the registry.

Status: complete
