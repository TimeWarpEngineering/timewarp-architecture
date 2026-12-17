# Round 1 — merged findings
**Date:** 2026-12-17
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues

No issues raised.

## Duplicates / conflicts

None. One reviewer.

## Evidence

The review prompt listed no screenshots under `evidence/`. None were viewed.

Checked by reading the diff and the surrounding pins and call sites:

- `Directory.Packages.props`: the 14 table pins are at the task targets (MessagePack 4.1.1, Microsoft.Build.Framework and Microsoft.NET.StringTools 18.13.1, Microsoft.CodeAnalysis.Analyzers 5.13.0, the three Roslynator packages 5.1.0, Microsoft.Playwright 1.66.0, NBitcoin.Secp256k1 4.0.5, OpenTelemetry.Exporter.OpenTelemetryProtocol and OpenTelemetry.Extensions.Hosting 1.22.0, Scalar.AspNetCore 3.5.2, libphonenumber-csharp 9.0.45, timewarp-simple-icons 16.41.0). Microsoft.CodeAnalysis.CSharp, CSharp.CodeStyle, CSharp.Workspaces, and Workspaces.MSBuild remain 5.12.0. Aspire rows still use `$(AspireVersion)`.
- MessagePack comment at `Directory.Packages.props:157` names 4.1.1 and task 632 and keeps the pin because StreamJsonRpc 2.25.29 floors MessagePack at 2.5.302 (GHSA-qhrr-8q5h-9q3h). The direct reference remains `aspire-app-host.csproj:64`. No first-party MessagePack API call is in the tree.
- Scalar call site `source/foundation/foundation-server/common-server-module.cs:205` still uses WithTitle, AddDocument, SortTagsAlphabetically, ExpandAllTags, and AddPreferredSecuritySchemes. The pin comment matches that call.
- Microsoft.Build.Framework and Microsoft.NET.StringTools stay compile-only (`ExcludeAssets="runtime"`) in `tests/architecture/architecture-conformance-tests/architecture-conformance-tests.csproj:15`.
- `ingress-resource.cs:389`: the blank line sits inside `#if web`, and the blank line after that region's `#endif` (line 408) is the one a web-off strip leaves before `RandomizePortsConfigurationKey`.
- `work.md` ## Results records `./bin/dev build` 0/0 (including a rerun after the ingress edit), the affected test projects (129 passed, 0 failed) including aspire-tests, `./bin/dev template-smoke --matrix` with SmokeNoWeb failing IDE2000 then `./bin/dev template-smoke --variant SmokeNoWeb` OK after the fix, `ganda repo audit --fix` 47 passed, and `ganda nuget outdated` listing only the four Roslyn 5.12.0 pins. No new suppression is in the diff. This review did not re-run those gates.
