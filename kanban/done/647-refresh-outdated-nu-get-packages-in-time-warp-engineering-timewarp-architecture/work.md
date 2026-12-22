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
- Original: `Edit Directory.Packages.props in this repo only.`
  Change: also add `<PackageReference Include="YamlDotNet" />` to
  `source/container-apps/aspire/projects/aspire-app-host/aspire-app-host.csproj`, next to the YamlDotNet 18.1.2 pin.
  During this walk, advisory GHSA-r5w3-c3gf-w53h (NU1903, high) started failing restore of every project that pulls
  Aspire.Hosting 17.0.2, which pins YamlDotNet 18.1.0. 17.0.2 is the newest Aspire. Master has the same failure. A
  central pin without a direct reference does not lift a transitive package (no transitive pinning here), so this follows the
  MessagePack / SSH.NET precedent: a pin plus one direct reference. Without it the bump PR cannot build.

## Review

- Round 1: Blocked — open M1
- Round 2: Done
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
inactive `#if` branches were renamed to match. It is a rename only: no behavior change. `ganda repo audit --fix`
also took newer Nuru, Amuru, Terminal and Jaribu betas. YamlDotNet is pinned to 18.1.2 with a direct reference on
the AppHost, because a new advisory (GHSA-r5w3-c3gf-w53h) against the 18.1.0 that Aspire 17.0.2 pulls now fails restore.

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
    and fails, in every run here and in master's nightly CI
    (https://github.com/TimeWarpEngineering/timewarp-architecture/actions/runs/50850881005, 2026-12-21, master at
    524f6705e, template-smoke: 7 failures, one in each variant that has the web app). It was already failing before
    this change; the only edit in this file is a lambda parameter rename.
  - New regressions: none found. AskSurface is the only failure that repeats here, and it is in the baseline. The other
    six each passed on a rerun.
- `ganda repo audit --fix` (first run): pass, 47 passed, 0 failed, 0 warnings. Its fixes went into `Directory.Packages.props`:
  TimeWarp.Nuru and Nuru.DevCli 4.0.0-beta.26 -> 4.0.0-beta.28, TimeWarp.Amuru and Amuru.Tools 3.0.0-beta.15 ->
  3.0.0-beta.17, TimeWarp.Terminal 2.0.0-beta.9 -> 2.0.0-beta.10, TimeWarp.Jaribu and Jaribu.TestingPlatform
  1.0.0-beta.23 -> 1.0.0-beta.25. They were committed with this work.
- Rerun after the audit fixes: `dotnet run --file tools/dev-cli/dev.cs -- self-install` (Nuru changed), then
  `./bin/dev build`: FAIL, 4 x NU1903 on YamlDotNet 18.1.0 (new advisory, see Spec corrections). After the YamlDotNet
  18.1.2 pin, `./bin/dev build`: PASS, 0 errors, 0 warnings (126.1s).
- After the pin, `./bin/dev test tests/container-apps/aspire/aspire-tests/aca-publish-secrets-tests.cs
  tests/tools/dev-cli-tests/platform-pin-rules-tests.cs
  source/container-apps/web/features/browser-logs/forward-browser-logs/forward-browser-logs-tests.cs`: 3 passed, 0 failed.
  These check the AppHost graph, the new Nuru in dev-cli, and a co-located Jaribu runfile. The audit fixes touched no
  test file; CI runs the full suite on the new Jaribu.
- After the pin, `./bin/dev template-smoke` (SmokeDefault, the PR CI gate): OK. The pin is outside every `#if` region.
- `ganda repo audit --fix` (rerun on the committed tree): pass, 47 passed, 0 failed, 0 warnings; no further changes.

Evidence (evidence gate send-back): the gate counts
`tests/container-apps/web/web-spa-integration-tests/features/application/page-registry-tests.cs` as UI because
its name contains `page-registry`. It is a test file with a lambda rename only. The screenshot shows the
`PageRegistry` side navigation on the bumped packages. Captured by
`./bin/dev test tests/container-apps/web/web-spa-playwright-tests/assistant-off-playwright-tests.cs`: 1 passed,
0 failed (in-process host; `dev run` could not start because another session's AppHost held ports 15217 and 22124).

- [page-registry-tests.png](evidence/page-registry-tests.png) (/Admin/Setup, side navigation from PageRegistry); readme: [evidence/readme.md](evidence/readme.md)
- `ganda repo audit --fix` (on the tree with the evidence): pass, 47 passed, 0 failed, 0 warnings; no changes.

Evidence for the page routes (resume, 2026-12-22): one shot per route `page-registry-tests.cs` names, on this branch's
build. A throwaway Playwright test (`evidence-shots-playwright-tests.cs`, deleted, not committed) signed in with a
passkey, filed two feedback items and visited each route: `./bin/dev test --verbose <file>`: 1 passed, 0 failed.
Principals and what to look at are in [evidence/readme.md](evidence/readme.md).

- [page.png](evidence/page.png) (/)
- [admin-roles.png](evidence/admin-roles.png) (/Admin/Roles)
- [admin-principals.png](evidence/admin-principals.png) (/Admin/Principals)
- [admin-feedback.png](evidence/admin-feedback.png) (/Admin/Feedback)
- [design-system.png](evidence/design-system.png) (/DesignSystem/)
- [counter.png](evidence/counter.png) (/Counter)

Resume pass gates: no product file changed since the gates above, so the build and test results stand and were not
rerun. Master was merged in; it added only this task's kitchen files.

- `ganda repo audit --fix` (tree with the six page shots): pass, 47 passed, 0 failed, 0 warnings; no changes.

Fix pass for review round 1 (M1), no product file changed, so the build and test results above stand:

- `./bin/dev check-version`: PASS, exit 0, "Version in source is new — safe to release". Source is `2.0.0-beta.44`, the
  latest on NuGet is `2.0.0-beta.42`. It checked the template and all platform packages: TimeWarp.402,
  TimeWarp.Architecture, TimeWarp.Architecture.Analyzers, TimeWarp.Architecture.Attributes,
  TimeWarp.Architecture.Generators, TimeWarp.Foundation.Application, TimeWarp.Foundation.Contracts,
  TimeWarp.Foundation.Domain, TimeWarp.Foundation.Infrastructure, TimeWarp.Foundation.Server, TimeWarp.Identity and
  TimeWarp.Modules. No version conflict.
  - It also notes "1 version(s) were bumped but never released". That is `2.0.0-beta.43`: master set it, and it has no
    tag or GitHub release. The task sets the version from beta.43 to beta.44, so beta.43 is skipped and its changes
    ship in beta.44.
- `ganda repo audit --fix` (tree with this record): pass, 47 passed, 0 failed, 0 warnings; no changes.

### Review disposition

Round 1 (effort 3, general) requests a fix pass for M1. Record the result of
`./bin/dev check-version` for `2.0.0-beta.44` across the template and platform packages.
The six route screenshots satisfy the earlier evidence request. The recorded AskSurface
failure matches the linked master baseline.

Round 2 (effort 1, general) closes M1. The recorded version check passed for the template and all 11 platform packages at `2.0.0-beta.44`. Both rounds are complete with a clean disposition, one fixed bug, zero suggestions or nits, and no open findings or exceptions. See [framework](review/review-framework.md), [merged review](review/round-2/merged.md), and [verdict](review/round-2/verdict.json).

## Session

- Round 1 review by Codex with a read-only C# diff scan by gpt-6.2-sol. Reviewed commit
  `3719ffa301565fd4141a8d1bfc1c5306b415ac74` and the recorded gates without rerunning them.

- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 2407d0c8-85c2-4e54-bc0f-54b7092d160e, max-turns 500, Done — 2026-12-22T05:13:52Z
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 5a5cee5a-7081-4eba-bbdd-6ebc902f4933, max-turns 500, Done — 2026-12-22T05:19:59Z
- Evidence gate: parked at the evidence gate: 1 of 1 changed UI files are not covered yet: missing /Counter (evidence/counter.png), missing /DesignSystem/ (evidence/design-system.png), missing /Admin/Roles (evidence/admin-roles.png), missing /Admin/Principals (evidence/admin-principals.png), missing / (evidence/page.png), missing /Admin/Feedback (evidence/admin-feedback.png)
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session fb434ec1-628c-4241-9480-eb64883c18ac, max-turns 500, Done — 2026-12-22T05:28:34Z
- Review oracle: review by reviewer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 200), artifacts verdict.json — 2026-12-22T05:30:39Z
- Implement oracle: implement-fix-2 by implementer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 56e162a1-a893-42a6-8432-a799010ff162, max-turns 500, Done — 2026-12-22T05:32:11Z

## Blocked

2026-12-22: parked at the evidence gate: 1 of 1 changed UI files are not covered yet: missing /Counter (evidence/counter.png), missing /DesignSystem/ (evidence/design-system.png), missing /Admin/Roles (evidence/admin-roles.png), missing /Admin/Principals (evidence/admin-principals.png), missing / (evidence/page.png), missing /Admin/Feedback (evidence/admin-feedback.png)
