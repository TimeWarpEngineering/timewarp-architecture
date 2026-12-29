## Goal (implementer restatement)

Bump pins in TimeWarpEngineering/timewarp-architecture.
An upstream repo released these packages in this wave, and the central pin is behind that version:
- TimeWarp.Amuru 3.0.0-beta.20 -> 3.0.0-beta.22 (library: tools/agent-identity-cli/Directory.Build.props has no PrivateAssets=all; a dev-only reference does not relax this pin)
- TimeWarp.Muundo.DevTools 1.0.0-beta.14 -> 1.0.0-beta.15 (library: source/container-apps/web/projects/dev-tools-host/dev-tools-host.csproj has no PrivateAssets=all)
- TimeWarp.Nuru 4.0.0-beta.33 -> 4.0.0-beta.35 (library: tools/agent-identity-cli/Directory.Build.props has no PrivateAssets=all; a dev-only reference does not relax this pin)
- TimeWarp.Ramani.Classes 1.0.0-beta.38 -> 1.0.0-beta.39 (dev-only: PrivateAssets=all on source/libraries/timewarp-identity/timewarp-identity.csproj)
- TimeWarp.Ramani.Classes.Generators.Sources 1.0.0-beta.38 -> 1.0.0-beta.39 (dev-only: PrivateAssets=all on source/analyzers/timewarp-architecture-analyzers/timewarp-architecture-analyzers.csproj)
- TimeWarp.Ramani.DevTools 1.0.0-beta.38 -> 1.0.0-beta.39 (library: source/container-apps/web/projects/dev-tools-host/dev-tools-host.csproj has no PrivateAssets=all)
Move each pin to the released version.

Version: set <Version> in source/Directory.Build.props from 2.0.0-beta.49 to 2.0.0-beta.50 in this pull request. The prerelease suffix is -beta.N, never +beta.N. The wave releases it after merge.

## Session

- Implementation: 01a2c209-5d6c-7b11-8ea6-1fb762e34ef9 (2026-12-29)
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-29T14:25:36Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session bc49edff-d9ce-4ebf-b433-3d425dc81715, max-turns 80, artifacts verdict.json — 2026-12-29T14:27:18Z

## Results

Update the six central Amuru, Muundo.DevTools, Nuru and Ramani pins for the upstream release wave. Also align Amuru.Tools, Nuru.DevCli, Muundo.Conformance, Ramani.UseCases, Jaribu and Jaribu.TestingPlatform through the package-pin-currency audit. Set the shared platform and template version to 2.0.0-beta.50 so generated apps pick up the new release.

### How to validate

- Smoke — Run `./bin/dev build`, `./bin/dev check-version` and `./bin/dev template-smoke`.
- Expect — The solution and generated default app build cleanly, the platform version is new, and the generated Directory.Packages.props contains all six versions listed above.

### Gate results

- `./bin/dev build` passed with 0 warnings and 0 errors.
- No test files or production types changed. The edits are confined to MSBuild properties and central package versions.
- `./bin/dev check-version` passed for 2.0.0-beta.50. It found 2.0.0-beta.48 as the latest published version and flagged the gap at beta.49.
- Python XML checks confirmed all six requested versions and verified that Contoso.Shop and SmokeDefault inherited all 12 updated pins.
- `./bin/dev template-smoke` passed for the default template, including the generated CLI build and these generated tests.
  - source/container-apps/web/features/admin/roles/create-role/create-role-tests.cs: 6/6 passed standalone.
  - source/container-apps/api/features/weather-forecast/get-weather-forecasts/get-weather-forecasts-tests.cs: 5/5 passed standalone.
  - source/container-apps/web/features/hello/hello/hello-tests.cs: 4/4 passed standalone.
  - tests/container-apps/web/web-jaribu-tests: 701/701 succeeded via MTP.
  - tests/container-apps/api/api-jaribu-tests: 14/14 succeeded via MTP.
  - tests/common/timewarp-testing-tests: 19/19 succeeded via MTP.
- `ganda repo audit --fix` exited 0 with 49 passes, 0 failures and 5 warnings (build-settings, gitignore-scope, kanban-landed for active task 717, workflow-settings and written-paths). The final audit left the validated pins unchanged.

### Review disposition

- Round 1, effort 1, roster: general (reviewer session on claude-opus-5-6, 2026-12-29). Reviewed commit 425f8c9df.
- Findings: 0 bug, 0 suggestion, 0 nit.
- Disposition: clean.
- Paths: `review/review-framework.md`, `review/round-1/`.

## Review

- Round 1: Done
