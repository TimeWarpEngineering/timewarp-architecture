# Release pending in TimeWarpEngineering/timewarp-architecture

## Description

Release pending in TimeWarpEngineering/timewarp-architecture.
State: needs-release
shipping commits on the default branch since v2.0.0-beta.32
The version is not already ahead of the feed. Plan one bump for this change. Do not bump twice.

Version: set <Version> in source/Directory.Build.props from 2.0.0-beta.32 to 2.0.0-beta.33 in this pull request. The prerelease suffix is -beta.N, never +beta.N. The wave releases it after merge.

## Goal (implementer restatement)

Shipping commits have landed on master since the `v2.0.0-beta.32` cut, and that version is already on the feed. This pull request raises the repo version one prerelease step so the wave can cut `v2.0.0-beta.33` after merge. The suffix stays `-beta.N`. The template tree version and the platform package pins that must equal the release version move in the same change. Do not bump a second time.

Acceptance:

- `<Version>` in `source/Directory.Build.props` is `2.0.0-beta.33`.
- `<Version>` in `timewarp-templates/Directory.Build.props` is the same value.
- The platform `PackageVersion` pins in `Directory.Packages.props` that track the release version are `2.0.0-beta.33`. `TimeWarp.Contracts` stays on its own line.
- `./bin/dev check-version` reports the source version one prerelease ahead of published `2.0.0-beta.32`.
- The wave releases after merge. This task does not tag or push packages.

## Session

- Minted by ganda task wave run 20261128T201439Z-9785fe
- 2026-11-29 implementer: `./bin/dev check-version` refused `2.0.0-beta.32` as already released. One bump to `2.0.0-beta.33` in `source/Directory.Build.props`, `timewarp-templates/Directory.Build.props`, and the eleven platform pins. `TimeWarp.Contracts` stays `2.0.0-beta.35`. `vscode-window-icon` remains a warning.
- Implement oracle: implemented by implementer-cursor (cursor, vendor xai, model grok-4.7-high), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-11-28T22:04:34Z
- Review oracle: reviewer (claude, model claude-opus-5-5), effort 1, roster general, round 1, disposition clean — 2026-11-29
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 1d9f3f32-cf8f-475d-8a3a-e7358744f667, max-turns 80, artifacts general.md, merged.md, disposition.md — 2026-11-28T22:05:35Z

## Results

`2.0.0-beta.32` is on NuGet. This pull request sets the next prerelease, `2.0.0-beta.33`, in both `<Version>` properties and the eleven platform pins that must equal it (Foundation, Modules, analyzers, generators, attributes, Identity, and 402). The wave cuts the release after merge.

### How to validate

Smoke: `./bin/dev check-version`

Expect: source `2.0.0-beta.33`, latest NuGet `2.0.0-beta.32`, and "Version in source is new — safe to release."

- `./bin/dev build` — exit 0. Build completed successfully (94.3s). Warnings are errors, so this is 0 warnings and 0 errors.
- No test file was added or edited. No test names these version pins, so no test file was run. CI runs the suite on the pull request.
- `./bin/dev check-version` — exit 0. Source `2.0.0-beta.33` is one prerelease increment ahead of NuGet `2.0.0-beta.32`.
- `ganda repo audit` — exit 0. 43 passed, 0 failed, 1 warning (`vscode-window-icon`, already present).

### Review disposition

- Rounds: 1. Roster: general. Effort: 1 (by-diff budget, 69 lines).
- Final counts: bug 0, suggestion 0, nit 0 (0 open, 0 fixed, 0 wontfix).
- Disposition: `clean`. No wontfix and no escalation.
- Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`, `review/disposition.md`.

## Review

- Round 1: Done
