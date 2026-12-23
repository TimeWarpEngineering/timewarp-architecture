## Session

- Implementation on task 660, 2026-12-23.

## Goal (implementer restatement)

- Refresh outdated NuGet packages in TimeWarpEngineering/timewarp-architecture.
- Filter: (all)
- Outdated:
- TimeWarp.Amuru 3.0.0-beta.17 -> 3.0.0-beta.18
- TimeWarp.Amuru.Tools 3.0.0-beta.17 -> 3.0.0-beta.18
- TimeWarp.Ramani.UseCases 1.0.0-beta.34 -> 1.0.0-beta.36
- TimeWarp.Ramani.Classes 1.0.0-beta.34 -> 1.0.0-beta.36
- TimeWarp.Ramani.DevTools 1.0.0-beta.34 -> 1.0.0-beta.36
- TimeWarp.Ramani.Classes.Generators.Sources 1.0.0-beta.34 -> 1.0.0-beta.36
- TimeWarp.Muundo.Conformance 1.0.0-beta.10 -> 1.0.0-beta.12
- libphonenumber-csharp 9.0.45 -> 9.0.46
- MessagePack 4.1.1 -> 4.1.2
- Microsoft.CodeAnalysis.Workspaces.MSBuild 5.12.0 -> 5.13.0
- Scalar.AspNetCore 3.5.2 -> 3.6.0
- Microsoft.Playwright 1.66.0 -> 1.66.1
- Markdig 1.6.0 -> 1.8.0
- TimeWarp.State 12.0.0-beta.25 -> 12.0.0-beta.26
- TimeWarp.State.Blazor 12.0.0-beta.25 -> 12.0.0-beta.26
- TimeWarp.State.Plus 12.0.0-beta.25 -> 12.0.0-beta.26
- TimeWarp.State.Telemetry 12.0.0-beta.25 -> 12.0.0-beta.26
- TimeWarp.State.DevTools.Export 12.0.0-beta.25 -> 12.0.0-beta.26
- TimeWarp.State.DevTools.Wasm 12.0.0-beta.25 -> 12.0.0-beta.26
- TimeWarp.Muundo.DevTools 1.0.0-beta.10 -> 1.0.0-beta.12
- OpenTelemetry.Instrumentation.AspNetCore 1.21.0 -> 1.22.0
- OpenTelemetry.Instrumentation.Http 1.21.0 -> 1.22.0
- OpenTelemetry.Instrumentation.Runtime 1.21.0 -> 1.22.0
- Microsoft.CodeAnalysis.CSharp.Workspaces 5.12.0 -> 5.13.0
- Bump the dev-only pins in this same task, so one release carries them.
- After the bump, build. Commit the bump, then for each new diagnostic id run `ganda repo fix <ID> --dry-run`. When it applies a code fix the bumped analyzer package ships, run `ganda repo fix <ID>` and commit that diff. Hand-fix only the ids it reports with no code fix and the sites it leaves. Do not name an id whose fix deletes text (TWA0053 deletes every comment it reports); hand-fix those.
- Edit Directory.Packages.props in this repo only.
- Microsoft.CodeAnalysis.CSharp.CodeStyle ceiling Microsoft.CodeAnalysis.CSharp.CodeStyle=sdk-roslyn (5.12.0), selected 5.12.0, deferred incompatible 5.13.0
- Microsoft.CodeAnalysis.CSharp ceiling Microsoft.CodeAnalysis.CSharp=sdk-roslyn (5.12.0), selected 5.12.0, deferred incompatible 5.13.0
- Version: set <Version> in source/Directory.Build.props from 2.0.0-beta.45 to 2.0.0-beta.46 in this pull request. The prerelease suffix is -beta.N, never +beta.N. The wave releases it after merge.
