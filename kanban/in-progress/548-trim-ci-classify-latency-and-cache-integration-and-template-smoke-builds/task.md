# Trim CI classify latency and cache integration and template-smoke builds

## Description

From the `/tw-walk-retro` on `timewarp-architecture` task `545` (PR #725, `2026-11-29T02:01:01Z`–`02:27:03Z`), PR CI wait was the largest wall-time sink in the walk (`9m47s` in `merge`, `10m05s` PR open to merge; across merged `timewarp-architecture` walks, `merge` median is `11m41s` vs `2m27s` across all repos).

Measured CI check durations on PR #725 (`statusCheckRollup`):
- `classify`: `83s` (`02:15:18Z–02:16:41Z`) before any downstream job could start.
- `ci (integration)`: `483s` (`8m03s`, critical path).
- `template-smoke`: `457s` (`7m37s`).
- `ci (publish)`: `286s` (`4m46s`).
- `ci (fast)`: `230s` (`3m50s`).

Inspect `.github/workflows/workflow.yml` and `.github/actions/setup-ci/action.yml` to remove avoidable startup latency in `classify` and reduce repeated restore/build work in `ci (integration)` and `template-smoke` without weakening test coverage or template verification.

## Requirements

- Measure step-level timings inside `classify`, `ci (integration)`, and `template-smoke` on a recent CI run (e.g. run `46214918795` from PR #725) before making edits, and record the before/after breakdown in `## Results`.
- Trim `classify` startup overhead (checkout depth, runner/action setup, or script startup) so fan-out begins without unnecessary setup work.
- Reduce cold restore/build cost in `ci (integration)` and `template-smoke` (e.g. NuGet/SDK caching, avoiding redundant builds, or reusing compiled artifacts where safe on the self-hosted/GitHub runner) while preserving full integration and template-smoke test assertions.
- Keep `.github/app-workflows/workflow.yml` (generated-app template CI) consistent if shared actions or patterns change.
- Do not skip `ci (integration)` or `template-smoke` on `Directory.Packages.props` / dependency-pin changes.

## Goal (implementer restatement)

PR CI in this repo waits on `classify` before anything fans out, then on `ci (integration)` and
`template-smoke`, which both pay a cold start. Make those three jobs start and finish sooner
without dropping any test, check, or smoke assertion.

Acceptance:
- Step timings for `classify`, `ci (integration)`, and `template-smoke` are measured from a real
  run before the edit and recorded in `## Results`, with what the change removes from each.
- `classify` no longer pays avoidable setup before it writes its outputs.
- `ci (integration)` and `template-smoke` stop repeating restore/build work another step or job
  already did, and still run every test and smoke check they ran before.
- The generated-app workflow (`.github/app-workflows/workflow.yml`) and the shared `setup-ci`
  action stay consistent with the repo workflow, and the template-smoke shape checks still pass.
- A `Directory.Packages.props` change still runs `ci (integration)` and `template-smoke`.
- `./bin/dev build` passes, and the dev-cli tests that read the workflow text pass.

## Checklist

- [x] Pull step timings for `classify`, `ci (integration)`, and `template-smoke` from PR #725 run `46214918795` (or latest master/PR run)
- [x] Trim `classify` overhead in `.github/workflows/workflow.yml`
- [x] Optimize restore/build caching or redundant work in `ci (integration)` and `template-smoke`
- [x] Verify `./bin/dev build` and `./bin/dev template-smoke` pass (`ganda repo audit` is the host audit step)
- [ ] Record measured before/after CI job timings in `## Results` (before recorded; after is this pull request's CI run)

## Session

- Created: 802885 (2026-12-01)
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 5ecdfa64-9a58-42fa-92fb-8210f470f605, max-turns 500, Done — 2026-12-06T01:35:10Z
- Review oracle: grok, general, effort 2, round 1 (2026-12-06). Open finding M1 in `review/round-1/merged.md`. No vendor session id was exposed.
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7), session cebcb397-c5ed-4dd5-b985-2449f6ff7c3f, max-turns 120, artifacts general.md, merged.md — 2026-12-06T01:43:11Z
- Implement oracle: implement-fix-2 by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 5700a355-9f22-447f-89d9-15bb03b3c744, max-turns 500, Done — 2026-12-06T01:46:39Z
- Review oracle: grok, general, effort 1, round 2 (2026-12-06). M1 fixed, no new findings. Disposition clean in `review/disposition.md`. No vendor session id was exposed.

## Review

- Round 1: Blocked — open M1
- Round 1 fix pass (2026-12-06): M1 fixed. The dev CLI cache key in `.github/actions/setup-ci/action.yml` now hashes `tests/common/timewarp-testing/in-proc-test-ports.cs`, the one file `tools/dev-cli/Directory.Build.props` compiles from outside `tools/dev-cli/**`.
- Round 2: Done
## Notes

- Review round 1: `review/round-1/merged.md` (M1 was open). Framework: `review/review-framework.md`.
- Review round 2: `review/round-2/merged.md` (M1 fixed, no new findings). Disposition: `review/disposition.md` (clean).
- Source retro: `timewarp-architecture` task `545`, PR #725 (`https://github.com/TimeWarpEngineering/timewarp-architecture/pull/725`), run `46214918795`.
- Target files: `.github/workflows/workflow.yml`, `.github/actions/setup-ci/action.yml`, and (if affected) `.github/app-workflows/workflow.yml`.
- Second measurement, task `569` walk retro (2026-12-05), PR #764 (`https://github.com/TimeWarpEngineering/timewarp-architecture/pull/764`):
  - `classify` ran 15:56:16Z to 15:58:01Z (105s, against 83s on PR #725). No other job started until 15:58:03Z.
  - `template-smoke` 15:58:03Z to 16:07:35Z (9m32s). `ci (integration)` 15:58:03Z to 16:07:13Z (9m10s). `ci (publish)` 5m46s. `ci (fast)` 4m41s.
  - The walk's merge step waited 11m28s on CI, out of a 1h02m23s walk.

## Results

Every CI job compiled the dev CLI runfile (`dotnet run --file tools/dev-cli/dev.cs`) before doing
its own work: 59s of classify's 105s, and 75 to 87s at the start of `template-smoke` and
`ci (integration)`. `.github/actions/setup-ci` now builds the dev CLI once per content hash
(its sources and props, the linked test-port file, the package pins, the convention analyzers, the SDK version), keeps it in
the Actions cache, and puts it on `PATH` as `dev`. A miss compiles and saves at once, so classify's
build serves every job after it; a pull request that does not touch those inputs compiles nothing.
Both workflows now call `dev …`, and a new `AppCiWorkflowShape` check fails a job that runs `dev`
before setup-ci (or with `dev-cli: 'false'`). Classify and skill-lint restore the NuGet cache only
on a dev CLI miss (`nuget-cache: dev-cli`), and template-smoke restores its package cache before
setup-ci. `dev workflow` now runs the full `dev build` (unlisted test projects and the Release dev
CLI compile) only in a leg that includes the fast group; the integration and publish legs build the
`.slnx` alone, and the integration test step still builds the Jaribu aggregators it runs. Every
test, smoke check, and the `Directory.Packages.props` trigger of `ci (integration)` and
`template-smoke` are unchanged.

### Review disposition

Two rounds, roster general. Round 1 (effort 2) raised one bug, M1, open: the dev CLI cache key omitted `tests/common/timewarp-testing/in-proc-test-ports.cs`. The fix pass added that path. Round 2 (effort 1) re-read commit `30f9e8bf3`: M1 is fixed, and there are no new findings. Disposition: clean. Final counts: bug 0 open, 1 fixed, 0 wontfix; suggestion 0; nit 0. No wontfix and no escalation. Paths: `review/review-framework.md`, `review/round-2/general.md`, `review/round-2/merged.md`, `review/disposition.md`.

Before (PR #764, run 47539059353, step times from the job logs):

| Job | Total | Setup (.NET, caches, certs, Aspire) | Dev CLI runfile compile | Work after the compile |
|-----|-------|-------------------------------------|-------------------------|------------------------|
| classify (self-hosted) | 105s | checkout 6s, setup-dotnet 18s (SDK download) | 59s | classify 5s |
| ci (integration) (hosted) | 9m10s | 33s (NuGet cache 14s, certs 7s, Aspire 11s) | 87s | clean+build 169s (dev CLI Release 40s, unlisted tests 34s), test-step rebuild of 2 aggregators 12s, tests 3m58s |
| template-smoke (hosted) | 9m32s | 16s | 75s | pack 42s, generate 11s, build 62s, generated dev CLI + `dev build` 166s, generated tests 166s |
| ci (publish) (self-hosted) | 5m46s | setup-dotnet 46s, Aspire 29s | 50s | build 108s (dev CLI 30s, unlisted 18s), publish 84s |
| ci (fast) (self-hosted) | 4m41s | setup-dotnet 42s, Aspire 26s | 48s | build 106s, tests 31s |

PR #725 (run 46214918795): classify 83s (setup-ci 22s, classify step 46s), ci (integration) 8m03s
(CI pipeline step 7m10s), template-smoke 7m37s (smoke step 6m46s).

What this change removes per run, on a dev CLI cache hit:
- classify: the 59s compile, leaving checkout, setup-dotnet, a cache restore, and the 5s classify.
- ci (integration): the 87s compile, the 40s Release dev CLI compile, the 12s timewarp-testing-tests
  build, and one of the two aggregator builds (about 12s), about 150s.
- template-smoke: the 75s compile.
- ci (publish): the ~50s compile, 30s dev CLI and 18s unlisted builds. ci (fast): the ~48s compile.

After: this pull request changes `tools/dev-cli/`, so its own run is a dev CLI cache miss in
classify (classify compiles and saves; every later job restores). Read the after times from that
run's `classify`, `ci (integration)`, and `template-smoke`, and from the next pull request that does
not touch the dev CLI (a hit in classify too).

Not changed: setup-dotnet downloads the 211 MB SDK on every self-hosted job (18 to 46s); baking the
SDK into the wslc runner image is timewarp-infrastructure work. The template smoke's generated-app
steps (generated dev CLI, `dev build`, standalone and aggregator tests) are its assertions and stay.

### How to validate

Gates run in this worktree:
- `./bin/dev build`: PASS, 0 errors, 0 warnings (after one CA1307 fix in `app-ci-workflow-shape.cs`).
- `./bin/dev test` with these files, one call: PASS, 30 test classes passed, 0 failed (a rerun of the
  shape and deploy files alone: 4 passed, 0 failed).
  - `tests/tools/dev-cli-tests/app-ci-workflow-shape-tests.cs` (edited): passed (Source 5, Check 13, ParseKeyPaths 2).
  - `tests/tools/dev-cli-tests/skill-spec-lint-tests.cs` (edited): passed.
  - `tests/tools/dev-cli-tests/test-groups-tests.cs` (edited): passed.
  - `tests/tools/dev-cli-tests/workflow-path-classes-tests.cs` (reads workflow.yml): passed.
  - `tests/tools/dev-cli-tests/release-packages-tests.cs` (reads workflow.yml): passed.
  - `tests/tools/dev-cli-tests/green-key-tests.cs`: passed.
  - `tests/tools/dev-cli-tests/aspire-run-tests.cs` (Aspire install check over the workflows): passed.
  - `tests/tools/dev-cli-tests/aspire-deploy-release-only-given-tests.cs` (DeployCommandLine): passed.
  - `tests/tools/dev-cli-tests/template-smoke-dev-cli-tests.cs`: passed.
- `./bin/dev template-smoke`: SUCCEEDED in 7m00s (generated app ships its CI workflow and setup-ci,
  the shape check passes, generated `dev build` passed).
- `./bin/dev lint-skills`: passed (tw-dev-cli and tw-deploy text edited).
- Review round 1 fix pass (M1, cache key now hashes `tests/common/timewarp-testing/in-proc-test-ports.cs`):
  - `./bin/dev build`: PASS, 0 errors, 0 warnings.
  - `./bin/dev test tests/tools/dev-cli-tests/app-ci-workflow-shape-tests.cs` (reads setup-ci): PASS, 3 passed, 0 failed.
- The setup-ci launcher step was run under pwsh with a prebuilt `dev.dll`: `dev --capabilities`
  printed the JSON, and a failing `dev workflow --phase nope` set `$LASTEXITCODE` to 1.

Smoke on the pull request's CI:
- Expect classify's log to show `Restore dev CLI` (miss on this PR), `Build dev CLI`, `Save dev CLI`,
  `Put dev on PATH`, then `run: dev workflow --phase classify` with the usual outputs.
- Expect `ci (integration)`, `ci (fast)`, `ci (publish)`, `template-smoke`, and `Lint skill specs` to
  show `Cache restored from key: dev-cli-v1-Linux-…` and no `Build dev CLI` step, and the
  `Run CI pipeline` step to print `GITHUB_EVENT_NAME` within seconds of starting.
- Expect `ci (integration)` and `ci (publish)` to show only `Building timewarp-architecture.slnx`
  in the build step (no unlisted projects, no dev CLI runfile), and `ci (fast)` to show the full list.
- Expect every check green, with the same test counts as before.

