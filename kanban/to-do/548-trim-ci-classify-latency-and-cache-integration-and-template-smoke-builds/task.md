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

## Checklist

- [ ] Pull step timings for `classify`, `ci (integration)`, and `template-smoke` from PR #725 run `46214918795` (or latest master/PR run)
- [ ] Trim `classify` overhead in `.github/workflows/workflow.yml`
- [ ] Optimize restore/build caching or redundant work in `ci (integration)` and `template-smoke`
- [ ] Verify `./bin/dev build`, `./bin/dev template-smoke`, and `ganda repo audit` pass
- [ ] Record measured before/after CI job timings in `## Results`

## Session

- Created: 802885 (2026-12-01)

## Notes

- Source retro: `timewarp-architecture` task `545`, PR #725 (`https://github.com/TimeWarpEngineering/timewarp-architecture/pull/725`), run `46214918795`.
- Target files: `.github/workflows/workflow.yml`, `.github/actions/setup-ci/action.yml`, and (if affected) `.github/app-workflows/workflow.yml`.
- Second measurement, task `569` walk retro (2026-12-05), PR #764 (`https://github.com/TimeWarpEngineering/timewarp-architecture/pull/764`):
  - `classify` ran 15:56:16Z to 15:58:01Z (105s, against 83s on PR #725). No other job started until 15:58:03Z.
  - `template-smoke` 15:58:03Z to 16:07:35Z (9m32s). `ci (integration)` 15:58:03Z to 16:07:13Z (9m10s). `ci (publish)` 5m46s. `ci (fast)` 4m41s.
  - The walk's merge step waited 11m28s on CI, out of a 1h02m23s walk.
