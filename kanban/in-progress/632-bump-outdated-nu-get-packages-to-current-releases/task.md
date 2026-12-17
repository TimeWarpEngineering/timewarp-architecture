# Bump outdated NuGet packages to current releases

## Description

`ganda nuget outdated` on master (2026-12-17) lists 18 outdated pins in root
`Directory.Packages.props`. Steven asked for all of them in one task, MessagePack's major
included.

| Package | Current | Target | Where it is used |
|---|---|---|---|
| MessagePack | 3.1.12 | 4.1.1 (major) | aspire-app-host |
| Microsoft.Build.Framework | 18.12.2 | 18.13.1 | dev-only (architecture-conformance-tests) |
| Microsoft.NET.StringTools | 18.12.2 | 18.13.1 | dev-only (architecture-conformance-tests) |
| Microsoft.CodeAnalysis.Analyzers | 5.12.0 | 5.13.0 | dev-only (analyzers) |
| Roslynator.Analyzers | 5.0.1 | 5.1.0 | dev-only (Directory.Build.props) |
| Roslynator.CodeAnalysis.Analyzers | 5.0.1 | 5.1.0 | dev-only (Directory.Build.props) |
| Roslynator.Formatting.Analyzers | 5.0.1 | 5.1.0 | dev-only (Directory.Build.props) |
| Microsoft.Playwright | 1.65.1 | 1.66.0 | web-spa-playwright-tests |
| NBitcoin.Secp256k1 | 4.0.4 | 4.0.5 | timewarp-402 |
| OpenTelemetry.Exporter.OpenTelemetryProtocol | 1.21.0 | 1.22.0 | aspire-service-defaults |
| OpenTelemetry.Extensions.Hosting | 1.21.0 | 1.22.0 | aspire-service-defaults |
| Scalar.AspNetCore | 3.3.0 | 3.5.2 | foundation-server |
| libphonenumber-csharp | 9.0.44 | 9.0.45 | foundation-contracts |
| timewarp-simple-icons | 16.38.1 | 16.41.0 | web-spa |

MessagePack: no first-party code calls it. The direct pin in `aspire-app-host.csproj` exists only
to lift StreamJsonRpc's vulnerable transitive MessagePack in graphs without Aspire.Hosting.Yarp
(comment at the pin in `Directory.Packages.props`). The 3.x bump was proven by aspire-tests
(the real AppHost plus an HTTP round-trip through api-server); the same proof covers 4.x.

The Aspire packages read `$(AspireVersion)` and are not part of this task.

Out of scope (Steven, 2026-12-17): Microsoft.CodeAnalysis.CSharp, CSharp.CodeStyle,
CSharp.Workspaces and Workspaces.MSBuild stay on 5.12.0. SDK 11.0.101 (the newest .NET 11 SDK,
2026-12-08, the `global.json` pin) ships compiler 5.12.0-1.26569.104, and the 5.13.0 packages fail
with CS9057 on it. They move when an SDK that ships compiler 5.13 is pinned; the comment at those
pins says so. That leaves 14 pins.

## Requirements

- Every package in the table is at its target, or a later stable release at implement time.
- `dev build` is 0 warnings and 0 errors with no new suppressions. Roslyn 5.13 and Roslynator 5.1
  may raise new diagnostics: fix the code. If a new rule is wrong for this repo, record the
  reason in Results before changing its severity.
- MessagePack 4: aspire-tests pass. Update the pin comment in `Directory.Packages.props` to name
  4.x and this task. If the pin is no longer needed (StreamJsonRpc's own floor is no longer
  vulnerable in a no-Yarp graph), remove it and say why in Results.
- Generated apps carry these pins: `dev template-smoke --matrix` passes.

## Checklist

- [x] Bump the 14 pins in the table
- [x] `dev build` 0/0; new analyzer findings fixed or recorded
- [x] aspire-tests pass on MessagePack 4; pin comment updated, or pin removed with the reason
- [x] `dev test` for the affected projects (analyzer tests, architecture-conformance, foundation, timewarp-402)
- [x] `dev template-smoke --matrix`
- [x] `ganda nuget outdated` shows none of these 14 outdated (the four Roslyn 5.13 pins may remain)

## Session

- Spec correction: 8617ceed-affd-42a4-9e40-3771671ae1d6 (2026-12-17), dropped the four Roslyn 5.13 pins after the implement park (CS9057 on SDK 11.0.101); Steven approved.

- Created: 8617ceed-affd-42a4-9e40-3771671ae1d6 (2026-12-17), from Steven's `ganda nuget outdated` run.

## Depends on

- 309
