## Goal (implementer restatement)

Make the architecture template showcase the complete released TimeWarp DevTools plugin suite in its existing Aspire-launched development host. The installed DevTools 1.0.0-beta.8 package set includes State, Repo Explorer, and Diagrams. The shell supplies About. Verify the plugin inventory against the matching upstream release.
- Register Repo Explorer and Diagrams alongside the existing State plugin, with compatible central package pins and the built-in About page intact.
- Supply a usable repository root for Repo Explorer and Diagrams during the normal Aspire development launch in both this repo and generated apps. Honor supported configuration overrides and avoid inferring the repository from arbitrary enclosing directories.
- Preserve State telemetry and the run-mode-only DevTools resource. Keep DevTools out of publish and preserve template feature flags, including web-off generation.
- Show users how to open DevTools from Aspire and what the bundled plugins do in the relevant existing docs.
- Verify a normal development launch exposes the plugin inventory and that State, Repo Explorer, and Diagrams open and use the intended data. Run the repo build and template smoke gates, including the flag matrix if template symbols change.

## Session

- 2026-12-22 — Implement task 648 in the claimed worktree.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-22T09:33:53Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session cfafa1d7-54af-4587-bc9c-afacd506bb4b, max-turns 80, artifacts verdict.json — 2026-12-22T09:37:31Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-22T09:44:13Z

## Review

- Round 1: Blocked — open M1, M2, M3
- Round 2: Done
## Notes

- Checked the [beta.8 source tree](https://github.com/TimeWarpEngineering/timewarp-dev-tools/tree/v1.0.0-beta.8/source) and the shell's About registration at that tag. State, Repo Explorer and Diagrams are the three plugin projects. The shell adds About. The old run-graph comment described a plugin outside this release.
- The default root is five levels above the host project, gated by the template's exact solution filename. Generation rewrites that filename. An explicit Repo Explorer setting wins, and Diagrams retains its own override and upstream fallback.
- Diagrams requires a reader. Muundo supplies the observed package diagram from the solution. Tried the optional Ramani provider too. Its class reader reported CM010 and CM015 on the app's domain profiles and selected an undrawable model at startup. Left that reader out so the first view is a working diagram.
- The original beta.44 had shipped. Advanced the shared version to beta.45. No release was cut.
- The default Aspire resource service port 22124 was occupied during `./bin/dev run`. Used the same AppHost with Aspire's isolated ports and no repository settings. No other AppHost was stopped.
- On this checkout the diagram loader reported missing matching metadata references for api-contracts and web-contracts. The solution graph still rendered, including web-server. The viewer also distinguishes its one solution diagram from the empty C# model list.

## Results

The Aspire dashboard's TimeWarp DevTools link now opens State, Repo Explorer, Diagrams and About in one development host. Repo Explorer and Diagrams default to the app's solution and respect separate repository overrides. Muundo draws project dependencies. The host remains limited to web apps in run mode. The deployment guide explains that visitors can view source and browse server folders without signing in. The README and app overview describe the views. The Aspire smoke test checks the inventory and rendered pages with separate timeouts for startup and solution loading.

### How to validate

- Smoke — run `./bin/dev run` with web enabled, open the web app and follow **TimeWarp DevTools** in Aspire. Visit all four pages and inspect `/_devtools/plugins`.
- Expect — [State](evidence/state.png) shows server actions, [Repo Explorer](evidence/repo-explorer.png) maps this solution, [Diagrams](evidence/diagrams.png) opens its observed packages and [About](evidence/about.png) lists all four entries at beta.8.
- `./bin/dev check-version` passed after advancing the source version to 2.0.0-beta.45.
- `./bin/dev test tests/container-apps/aspire/aspire-tests/ingress-smoke-tests.cs --no-build --verbose` passed all 13 tests across both classes. The CLI ran the project because this file has no standalone guard. Microsoft.Testing.Platform recorded 55.68 seconds for `DevToolsHost_Should_ListAndRenderPlugins`.
- `./bin/dev lint-skills` passed all 17 skills and both eval specs.
- `aspire run --apphost source/container-apps/aspire/projects/aspire-app-host/aspire-app-host.csproj --isolated --non-interactive` and Playwright CLI passed. The final launch showed 23 server events, 55 projects, 5,519 types, 96 routes and one solution diagram.
- `dotnet new timewarp-architecture --name NoWeb648 --web false` with the smoke hive passed. No web directory or DevTools host solution entry. No template symbols changed.
- `./bin/dev build` passed with zero warnings and zero errors on the fix pass.
- Ran the generated SmokeDefault host from its project directory. Both repository views selected `smokedefault.slnx` inside SmokeDefault. Repo Explorer reported 31 projects, 4,173 types and 96 routes. Diagrams selected Observed packages.
- Ran the built host with two temporary solutions. Verified `RepoExplorer__RepositoryRoot` selected the first for both views, then `Diagrams__RepositoryRoot` selected the second only for Diagrams.
- `./bin/dev template-smoke` passed after removing the literal resource ID from rebrandable app text. Contoso.Shop and SmokeDefault used their own solution names. Generated build, CLI, standalone tests and Jaribu aggregators passed.
- `ganda repo audit --fix` passed all 47 checks with zero warnings and zero failures.

### Review

- Round 1 (effort 1, general): 3 open findings, M1 and M2 (suggestion) and M3 (nit). The fix pass addressed M1 with a two-minute startup limit and a separate five-minute HTTP budget shared by the catalog and pages. The client timeout matches that budget. M2 is covered by the timed test above. M3 updates the existing Never ships row in tw-deploy. Details are in `review/round-1/`.
- M1 check: ran the built DevTools host alone on 4 cores. The first `GET /repo-explorer` took 38.0 s and the first `GET /diagrams` 16.1 s, because prerender waits for the solution load.
- Round 2 (effort 1, general): M1, M2 and M3 are fixed and there are no new findings. Final count: 0 open, 3 fixed (2 suggestion, 1 nit), 0 wontfix. Disposition: clean. Details are in `review/round-2/`.
