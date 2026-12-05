# Template smoke uses a per-run package cache so concurrent smokes do not collide

## Description

`dev template-smoke` packs this branch's platform packages as version `2.0.0-smoke` and
restores them through the user-wide NuGet cache (`~/.nuget/packages/<id>/2.0.0-smoke`).
Two smokes on one machine (two task walks in two worktrees) share that folder. One run
rewrites the packages while the other is building, and the other fails.

Seen on the task 560 walk, 2026-12-02: the implementer's local smoke ran 500 seconds and
exited 1 at about 14:36Z with `error MSB3030` in the generated `timewarp-testing-tests`
project. Four `timewarp.*/2.0.0-smoke` DLLs were "not found". They had been rewritten
seconds earlier. Rebuilding that one project passed. The other writer was not identified.

## Requirements

- Two `dev template-smoke` runs on the same machine, in different worktrees, at the same
  time, do not read or write each other's smoke packages.
- Pick one: a package folder per run (`RestorePackagesPath` / `NUGET_PACKAGES` under the
  smoke's work folder), or a version that is unique per run. The per-run folder is the
  simpler one, because nothing else has to learn a new version string.
- A run leaves nothing in `~/.nuget/packages/*/2.0.0-smoke`. The CI step
  `Evict smoke packages from NuGet cache` in `.github/workflows/workflow.yml` goes away
  when nothing writes there.
- `--matrix` runs keep working, and variants inside one run may share that run's folder.

## Goal (implementer restatement)

`dev template-smoke` restores the branch's `2.0.0-smoke` platform packages through the
user-wide NuGet cache, so two smokes in two worktrees overwrite each other's extracted
packages. Make each smoke restore into a package folder under its own work root
(`artifacts/template-smoke/nuget-packages`), so nothing it builds reads or writes
`~/.nuget/packages/*/2.0.0-smoke`.

Acceptance:

- Every process the smoke starts after packing (generate, restore, build, runfiles, the
  generated dev CLI, aggregators, app tests) restores into the run's own folder. The user
  cache is only a read-only fallback for nuget.org packages.
- The run removes `2.0.0-smoke` entries from its own folder at the start (fresh bits) and
  at the end, and removes legacy `2.0.0-smoke` leftovers from the user cache so the
  fallback cannot serve stale platform code.
- The initializer import-graph check finds `_content` assets in the run folder or the
  fallback.
- The CI step `Evict smoke packages from NuGet cache` is gone; CI keeps the generated
  app's package set cached.
- `--matrix` variants share the run's folder. `dev build` passes; a unit test covers the
  folder/env/eviction helper; `dev template-smoke` passes.

## Checklist

- [x] Find where the smoke sets the package version and the restore source (`tools/dev-cli/`)
- [x] Give each run its own package folder, or its own version
- [x] Remove the CI evict step if the user-wide cache is no longer written
- [x] Test: two smokes started together in two worktrees both pass
- [x] `dev template-smoke` passes

## Session

- Created: 23acda48-c1c1-412d-a849-7c8fe2ca05da (2026-12-02)
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session a4e2eb49-7f4c-4ca1-b3b1-c13861100856, max-turns 500, Done — 2026-12-05T06:56:47Z
- Review oracle: general (grok), session 4fffad54-a7b9-4350-adb6-aa0fc28bf7b3, ganda session 4162579, effort 2, round 1, disposition clean (2026-12-05)
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7), session 4fffad54-a7b9-4350-adb6-aa0fc28bf7b3, max-turns 120, artifacts general.md, merged.md, disposition.md — 2026-12-05T07:07:35Z
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 065379ea-76fe-44a0-995b-9457bce0b03c, max-turns 500, Done — 2026-12-05T07:30:15Z
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7), session 1ff71065-3343-4633-bb52-beb5f1f1fa84, ganda session 311949, max-turns 120, effort 2, round 2, artifacts general.md, merged.md, disposition.md — 2026-12-05
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7), session 1ff71065-3343-4633-bb52-beb5f1f1fa84, max-turns 120, artifacts general.md, merged.md, disposition.md — 2026-12-05T07:36:20Z

## Review

- Round 1: Done
- Round 2: Done
## Notes

Source: walk retro of task 560 (PR #741), finding 3. Evidence was the implement session's
terminal log for the smoke command.

## Results

`dev template-smoke` no longer shares anything with a smoke in another worktree. After packing,
the run sets `NUGET_PACKAGES` to its own folder (`artifacts/template-smoke/nuget-packages`) and
`NUGET_FALLBACK_PACKAGES` to the user cache, so every generate, restore, build, runfile, and
generated-dev-CLI run restores the `2.0.0-smoke` platform packages into that folder. nuget.org
packages already in the user cache are read in place. The run clears `*/2.0.0-smoke` from its folder
before the first generation and after the last, and removes leftover `2.0.0-smoke` folders that
older smokes wrote to the user cache (the fallback would otherwise serve them). The template now
installs into, and generates from, a per-run hive (`DOTNET_CLI_HOME=artifacts/template-smoke/cli-home`)
for the `dotnet new` calls only, so another worktree's `dotnet new install` cannot swap the template
mid-run. The initializer import-graph check looks in the run folder and the fallback. CI drops the
`Evict smoke packages from NuGet cache` step; the template-smoke job caches `~/.nuget/packages` and the
run folder itself (setup-ci `nuget-cache: none` there), so the generated app's package set stays warm.
The fallback folder exposed a latent gap: `tools/Directory.Build.props` exempted package content files
(TimeWarp.Nuru.DevCli endpoints) from analyzers only under `$(NuGetPackageRoot)`, so the generated dev
CLI failed TW0007/TWA0023 on content read from the fallback. The exemption now covers every
`$(NuGetPackageFolders)` entry. That file ships to generated apps.

Follow-up (not fixed here): the smoke's in-proc test port base is derived from the generated app's
path into one of 8 slots. A first concurrent run had worktree B at `/tmp/tw564-smoke-b`, whose
`SmokeDefault` hashed to the same slot (30500) as this worktree's, and both runs failed the
co-located test tier with `address already in use` on 30755. That is the documented 8-slot limit in
`tests/common/timewarp-testing/in-proc-test-ports.cs`, not the package cache. Two concurrent walks
hit it about one time in eight.

### How to validate

Gates (run in this pass):

- `dotnet run --file tools/dev-cli/dev.cs -- self-install` (dev-cli changed): installed.
- `./bin/dev build`: Build completed successfully, 0 warnings, 0 errors (rerun after the props fix: passed).
- `./bin/dev test tests/tools/dev-cli-tests/template-smoke-package-cache-tests.cs tests/tools/dev-cli-tests/template-smoke-content-assets-tests.cs`: passed.
  - `tests/tools/dev-cli-tests/template-smoke-package-cache-tests.cs` (new; project file in dev-cli-tests, not a standalone runfile): 3 classes, 6 tests passed.
  - `tests/tools/dev-cli-tests/template-smoke-content-assets-tests.cs` (covers the `_content` resolver the import-graph check calls): passed.
- No package reference changed by hand, so no `dev deps check`.

CI fix pass (after the merge-gate park, 2026-12-05): the `ganda repo audit --fix` commit bumped
`TimeWarp.Nuru` and `TimeWarp.Nuru.DevCli` to 4.0.0-beta.20, whose renamed members
(`PackagesArtifactStatus`, `RunArtifact`, `AttestationConfig`, `PullRequestBuildConfig`,
`DefaultPrAttestationMode`, `DefaultReleaseAttestationMode`, `LastCheckVersionOutcome`,
`GitHubPackageFeedUnreadableException`) broke the dev-cli runfile compile in CI's `classify` job.
Commit 48770da43 follows the new names in the three `workflow-template-*` endpoints.

- `dotnet run --file tools/dev-cli/dev.cs -- self-install`: installed.
- `./bin/dev build` (includes the dev-cli runfile): Build completed successfully.
- `./bin/dev test tests/tools/dev-cli-tests/template-smoke-package-cache-tests.cs tests/tools/dev-cli-tests/template-smoke-content-assets-tests.cs`: 4 of 4 passed.
- CI `classify` on run 47493851804: pass.

Smoke: started `./bin/dev template-smoke` at the same moment in this worktree and in a temporary
detached worktree of the same commit (`/tmp/tw564-smoke-f`, removed afterwards), 06:48:02Z.

Expect:

- Both logs end `Template smoke SUCCEEDED` (both did, 06:56Z, about 8 minutes).
- Each log prints `NuGet packages folder: <its worktree>/artifacts/template-smoke/nuget-packages (fallback ~/.nuget/packages)`.
- `ls -d ~/.nuget/packages/*/2.0.0-smoke` lists nothing after the runs (0; there were 11 leftovers before the first run, removed by it).
- Neither run folder keeps a `*/2.0.0-smoke` entry after the run (0).
- `--matrix` was not run locally: variants share the same run folder and code path; CI's nightly runs the matrix.

### Review

Round 1, effort 2, roster general (grok session 4fffad54-a7b9-4350-adb6-aa0fc28bf7b3). Counts: bug 0 open / 0 fixed / 0 wontfix, suggestion 0, nit 0. Final open count 0. Disposition: clean. No wontfix and no escalation. The goal restatement matches the original task; no misread. Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`, `review/disposition.md`.

Round 2, effort 2, roster general (grok session 1ff71065-3343-4633-bb52-beb5f1f1fa84, ganda session 311949). Re-checked the unchanged smoke isolation and the post-review Nuru 4.0.0-beta.20 member renames. Counts: bug 0 open / 0 fixed / 0 wontfix, suggestion 0, nit 0. Final open count 0. Disposition: clean. No wontfix and no escalation. The goal restatement still matches the original task; no misread. Paths: `review/review-framework.md`, `review/round-2/general.md`, `review/round-2/merged.md`, `review/disposition.md`.

## Parked

2026-12-05 at merge: PR #761 CI is red; refusing merge. check 'classify' (run 47492717746) concluded failure.

No failing command output.
