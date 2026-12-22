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

## Spec corrections

- Original: `TimeWarp.State 12.0.0-beta.23 -> 12.0.0-beta.24` and `TimeWarp.State.Blazor 12.0.0-beta.23 -> 12.0.0-beta.24`.
  Change: both go to `12.0.0-beta.25`. `TimeWarp.State.Plus 12.0.0-beta.25` (in this task's list) depends on
  `TimeWarp.State >= 12.0.0-beta.25` and `TimeWarp.State.Blazor >= 12.0.0-beta.25`, so the beta.24 pins failed
  restore with NU1605 (downgrade). beta.25 of both is on nuget.org. The goal (refresh the TimeWarp* pins) is unchanged.

## Notes

- `TimeWarp.SourceGenerators 1.0.0-beta.23` widens TWA0023 to lambda, anonymous-method and local-function
  parameters (timewarp-source-generators task 055-002). After the bump the build reported TWA0023 only; no other new id.
- `ganda repo fix TWA0023 --dry-run`: "no code fix in the project's analyzer packages; 2397 remain". The rename code fix
  is timewarp-source-generators task 054 (backlog). So every site was hand-fixed, per this task's procedure.
- The hand fix was mechanical, by a throwaway Roslyn syntax tool outside the repo, driven by the build's own TWA0023
  list (file, line, column, identifier, stem). Every site was a lambda or local-function parameter. It renamed the
  declaration and its references inside the lambda only (not member names after `.`, named arguments, or initializer
  targets). It camel-cased the stem (`AITool` -> `aiTool`) and kept a meaningful old name as the prefix for
  container stems (`offer` -> `offerJsonNode`, matching names already in the repo). Same-type pairs became left/right,
  and a name already used in the lambda got a prefix. Two sites where an inner lambda redeclared the outer name were
  renamed by hand (`turnInlineValidator`, `entryInlineValidator`).
- Sites per build: solution 2361, `tools/dev-cli/dev.cs` and `tools/agent-identity-cli/agent.cs` runfiles 28, the three
  jaribu projects outside the solution (`web-jaribu-tests`, `api-jaribu-tests`, `timewarp-testing-tests`) 201.
  Total 2590, all renamed.
- Inactive `#if` branches: the repo build never compiles them, but a generated app or a flag-off variant does
  (`#else` of `templateRepository`, `#if !postgres`, `#if DEBUG`). A scan of disabled preprocessor text for lambdas
  found 18 such lines, all renamed to match their active twins (for example `tools/dev-cli/dev.cs` `#else` branch,
  `web-spa/program.cs` DEBUG `timeWarpStateTelemetryOptions`, `ingress-resource.cs` `#else` `yarpConfigurationBuilder`).
  `dev template-smoke --matrix` (all 8 variants) builds them.

## Results

Refresh the TimeWarp* NuGet pins in `Directory.Packages.props` (TimeWarp.Terminal, Build.Tasks, Multiavatar,
Contracts, Ramani.*, Muundo.Conformance, Mediator(.Generators), State.*, DevTools.*, SourceGenerators) and set
`<Version>` to `2.0.0-beta.44`. TimeWarp.State and State.Blazor go to 12.0.0-beta.25, not beta.24, because State.Plus
beta.25 needs them (see Spec corrections). TimeWarp.SourceGenerators 1.0.0-beta.23 now checks lambda,
anonymous-method and local-function parameters under TWA0023, and the package ships no code fix. So 2590 parameters
across the solution, the dev-cli and agent-identity runfiles, and the jaribu test projects were renamed to end in
their type stem (`services` -> `serviceCollection`, `options` -> `aiChatOptions`, `a` -> `attributeData`). Lambdas in
inactive `#if` branches were renamed to match. It is a rename only: no behavior change.

### How to validate

Smoke: `./bin/dev build`, then `./bin/dev template-smoke --matrix`.
Expect: build PASS with 0 errors and 0 warnings (this includes `web-jaribu-tests` and the `dev.cs` runfile), and
every smoke variant OK (SmokeDefault, SmokeNoPostgres, SmokeNoApi, SmokeNoWeb, SmokeNoGrpc, SmokeNoYarp,
SmokeNoApiNoGrpc, SmokeWebOnly).

Gates run on this tree:

- `./bin/dev build`: PASS, 0 errors, 0 warnings (100.5s).
- Extra builds: `dotnet build source/container-apps/web/projects/web-spa/web-spa.csproj -c Debug` (the `#if DEBUG`
  code) PASS, 0 diagnostics; `dotnet build tools/agent-identity-cli/agent.cs` (not in `dev build`) PASS, 0 diagnostics.
- `./bin/dev template-smoke --matrix`: SmokeDefault, SmokeNoPostgres, SmokeNoApi, SmokeNoWeb and SmokeNoGrpc OK. The
  run was stopped at the shell time limit, so SmokeNoYarp, SmokeNoApiNoGrpc and SmokeWebOnly ran as
  `./bin/dev template-smoke --variant <name>`: each OK.
- Test files: the 293 edited test files ran in one call, `./bin/dev test <files>`: 314 passed, 7 failed (all
  `web-spa-playwright-tests`). The full list is the `*-tests.cs` / `*-test.cs` files in this diff.
  `source/container-apps/web/features/feedback/feedback-attachment-world-tests.cs` and
  `feedback-triage-world-tests.cs` are shared helpers, not test files (no test project, no `#if !JARIBU_MULTI` guard),
  so `dev test` refuses them. CI runs them through the classes that use them.
  - `first-paint-playwright-tests.cs`, `screenshot-playwright-tests.cs`, `shell-nav-playwright-tests.cs`: failed on
    `net::ERR_NETWORK_CHANGED` (local network). Rerun: passed (shell-nav failed once more the same way, then passed alone).
  - `answer-scope-playwright-tests.cs`, `ask-sign-in-search-focus-playwright-tests.cs`: timed out waiting for
    `.twe-appbar` after passkey sign-in. Rerun together: both passed.
  - `feedback-attachment-picker-playwright-tests.cs`: FileChooser timeout, also failing on master's nightly. Rerun: passed.
  - `ask-surface-playwright-tests.cs`: `CtrlK_Should_ShowAsk_And_TheKeyState` waits for `[data-qa=AgentAskNotConfigured]`
    and fails, in every run here and in master's nightly CI (run 50850881005, 2026-12-21, template-smoke on every
    variant). It was already failing before this change; the only edit in this file is a lambda parameter rename.
- `ganda repo audit --fix`: pass, 47 passed, 0 failed, 0 warnings; it changed no files.
