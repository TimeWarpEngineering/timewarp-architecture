# Task 647 work notes

## Goal (implementer restatement)

Refresh outdated NuGet packages in TimeWarpEngineering/timewarp-architecture (filter TimeWarp*), editing Directory.Packages.props in this repo only.

- TimeWarp.Terminal 2.0.0-beta.8 -> 2.0.0-beta.9
- TimeWarp.Build.Tasks 2.0.1-beta.3 -> 2.0.1-beta.4 (dev-only)
- TimeWarp.Multiavatar 1.0.0-beta.18 -> 1.0.0-beta.20
- TimeWarp.Contracts 2.0.0-beta.38 -> 2.0.0-beta.40
- TimeWarp.Ramani.UseCases 1.0.0-beta.32 -> 1.0.0-beta.34 (dev-only)
- TimeWarp.Ramani.Classes 1.0.0-beta.32 -> 1.0.0-beta.34 (dev-only)
- TimeWarp.Ramani.Classes.Generators.Sources 1.0.0-beta.32 -> 1.0.0-beta.34 (dev-only)
- TimeWarp.Muundo.Conformance 1.0.0-beta.8 -> 1.0.0-beta.10 (dev-only)
- TimeWarp.Mediator 15.0.0-beta.12 -> 15.0.0-beta.13
- TimeWarp.Mediator.Generators 15.0.0-beta.12 -> 15.0.0-beta.13 (dev-only)
- TimeWarp.State 12.0.0-beta.23 -> 12.0.0-beta.24
- TimeWarp.State.Blazor 12.0.0-beta.23 -> 12.0.0-beta.24
- TimeWarp.State.Plus 12.0.0-beta.23 -> 12.0.0-beta.25
- TimeWarp.State.Telemetry 12.0.0-beta.23 -> 12.0.0-beta.25
- TimeWarp.State.DevTools.Export 12.0.0-beta.23 -> 12.0.0-beta.25
- TimeWarp.State.DevTools.Wasm 12.0.0-beta.23 -> 12.0.0-beta.25
- TimeWarp.DevTools.Shell 1.0.0-beta.6 -> 1.0.0-beta.8
- TimeWarp.DevTools.State 1.0.0-beta.6 -> 1.0.0-beta.8
- TimeWarp.DevTools.Hosting 1.0.0-beta.6 -> 1.0.0-beta.8
- TimeWarp.SourceGenerators 1.0.0-beta.22 -> 1.0.0-beta.23 (dev-only)
- Bump the dev-only pins in this same task, so one release carries them.
- After the bump, build. Commit the bump, then for each new diagnostic id run `ganda repo fix <ID> --dry-run`; apply shipped code fixes with `ganda repo fix <ID>` and commit; hand-fix ids with no code fix, the sites it leaves, and ids whose fix deletes text (TWA0053).
- Version: set <Version> in source/Directory.Build.props from 2.0.0-beta.43 to 2.0.0-beta.44 (suffix -beta.N).
