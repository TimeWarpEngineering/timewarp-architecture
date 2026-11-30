# Retarget classify, ci-group, pack-only, and skill-lint runs-on from twe-001/wslc to self-hosted linux

## Description

The weekly runner-label check (2026-11-30) still finds this repo on the old machine labels. In `.github/workflows/workflow.yml`, the `classify`, `ci-group`, `pack-only`, and `skill-lint` jobs use:

```yaml
fromJSON('["self-hosted", "twe-001", "wslc"]')
```

Change only that label list, in all four jobs, to:

```yaml
fromJSON('["self-hosted", "linux"]')
```

Keep the rest of each `runs-on` expression: `vars.CI_HOSTED_ONLY`, the same-repo `push` / `pull_request` guards, and the `ubuntu-latest` fallback. For `ci-group`, keep the existing `matrix.name != 'integration'` clause so the integration leg stays on `ubuntu-latest`. Jobs that already run on `ubuntu-latest` (`ci`, `template-smoke`, `release`, and the green-key writer) stay there. Update comments that still name the `wslc` / `twe-001` labels as the self-hosted target.

The four `twe-runner-01` instances already carry the `linux` label (timewarp-ganda task 508 is done). The old `twe-001` and `wslc` labels stay on the runners until these three holdouts retarget, then they can be dropped (timewarp-infrastructure task 006).

This repo already sets top-level `defaults.run.shell: pwsh`. Leave that in place. Do not change runner registration or labels in this task.

## Goal (implementer restatement)

Same-repo CI for `classify`, `ci-group`, `pack-only`, and `skill-lint` still asks GitHub for the machine labels `twe-001` and `wslc`. Those four jobs should ask for the capability label `linux` instead, and nothing else in the routing should move.

Acceptance:

- Each of those four `runs-on` expressions uses `fromJSON('["self-hosted", "linux"]')`. The `CI_HOSTED_ONLY` check, the same-repo `push` / `pull_request` guards, and the `ubuntu-latest` fallback stay as they are. `pack-only` keeps its `github.event_name == 'push'` guard.
- `ci-group` still sends the integration leg to `ubuntu-latest` through `matrix.name != 'integration'`.
- A fork pull request still falls through to `ubuntu-latest`. `CI_HOSTED_ONLY=true` still sends every run to `ubuntu-latest`.
- `ci`, `template-smoke`, `release`, and `green-key` stay on `ubuntu-latest`.
- Comments that name `twe-001` or `wslc` as the self-hosted target name the `linux` capability label. Comments that describe the wslc image (no Docker socket) stay, because that image fact is why integration and template-smoke remain hosted.
- `defaults.run.shell: pwsh` stays. Runner registration and runner labels are not changed here.

## Propagation

required

## Requirements

- In `.github/workflows/workflow.yml`, the `classify`, `ci-group`, `pack-only`, and `skill-lint` jobs' `fromJSON(...)` lists are `["self-hosted", "linux"]`. Every other token in those `runs-on` expressions stays the same.
- The `ci-group` integration leg still stays on `ubuntu-latest` (`matrix.name != 'integration'`).
- Fork pull requests still run on `ubuntu-latest`. `CI_HOSTED_ONLY=true` still sends every run to `ubuntu-latest`.
- The `ci` aggregator, `template-smoke`, `release`, and green-key writer jobs stay on `ubuntu-latest`.
- Comments that name `twe-001` / `wslc` as the self-hosted target are updated to the `linux` capability label.
- `defaults.run.shell: pwsh` stays. Do not change runner labels or registration.

## Checklist

- [x] Swap the `classify`, `ci-group`, `pack-only`, and `skill-lint` `fromJSON` label lists to `["self-hosted", "linux"]`
- [x] Keep the `ci-group` integration leg on `ubuntu-latest`
- [x] Update comments that still name `twe-001` / `wslc` as the self-hosted target
- [x] Confirm fork PRs and `CI_HOSTED_ONLY` still stay on `ubuntu-latest`
- [x] Leave the pwsh default, hosted-only jobs, and runner labels alone

## Review

- Round 1: Done

## Notes

- Filed by Msingi on 2026-11-30 after Steven asked to file a retarget task for each remaining holdout (kiini, nuru, architecture). Verified on `master` before filing.
- Precedent: timewarp-ganda task 508 (audit and `--fix` already expect `["self-hosted", "linux"]`). This repo was missed by last week's audit because Ganda's audit skips public repos.
- Companion boards: timewarp-kiini (the `test` job still uses `["self-hosted", "twe-001"]`) and timewarp-nuru (same `["self-hosted", "twe-001", "wslc"]` list); timewarp-infrastructure task 006 (drop the old labels once no workflow asks for them).
- Earlier routing: task 504 put same-repo CI onto `["self-hosted", "twe-001", "wslc"]`. This task only changes the label list.

## Session

- Created: 1666038 (2026-11-30)
- Filed by Msingi, weekly runner-label check (2026-11-30)
- 2026-11-30 implementer: retargeted the four `runs-on` label lists in `.github/workflows/workflow.yml` to `["self-hosted", "linux"]`. Header and integration comments now name `linux` as the target and keep the wslc image (no Docker socket) as the reason integration and template-smoke stay hosted. `setup-ci` and `green-key.cs` still say `wslc` where they describe that image's cache volume and dpkg status hash, not the runs-on labels.
- Implement oracle: implemented by implementer-cursor (cursor, vendor xai, model grok-4.7-high), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-11-30T10:28:25Z
- Review oracle: claude (claude-opus-5-5), effort 1, roster general, 1 round, disposition clean — 2026-11-30
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session a09d8a5b-2662-428e-91f9-c2513c8d0f5a, max-turns 80, artifacts general.md, merged.md, disposition.md — 2026-11-30T10:29:42Z

## Results

`classify`, `ci-group`, `pack-only`, and `skill-lint` now request `["self-hosted", "linux"]`. Each expression still checks `CI_HOSTED_ONLY`, still limits self-hosted runs to a same-repo push or pull request (pack-only still requires `push`), and still falls back to `ubuntu-latest`. `ci-group` still keeps `matrix.name != 'integration'`. `ci`, `template-smoke`, `release`, and `green-key` stay on `ubuntu-latest`. `defaults.run.shell` stays `pwsh`.

### How to validate

Smoke: `rg -n -e 'fromJSON\('"'"'\["self-hosted"' -e twe-001 -e "matrix.name != 'integration'" -e 'shell: pwsh' -e 'runs-on: ubuntu-latest' .github/workflows/workflow.yml`

Expect: four `fromJSON('["self-hosted", "linux"]')` lines (classify, ci-group, pack-only, skill-lint), no `twe-001`, one `matrix.name != 'integration'`, `shell: pwsh`, and `runs-on: ubuntu-latest` on `ci`, `release`, `template-smoke`, and `green-key`. Fork pull requests and `CI_HOSTED_ONLY=true` still take the `|| 'ubuntu-latest'` side of those four expressions. Confirmed on 2026-11-30.

- `./bin/dev build` — exit 0. Build completed successfully (93.1s). Warnings are errors, so this is 0 warnings and 0 errors.
- `./bin/dev test tests/tools/dev-cli-tests/app-ci-workflow-shape-tests.cs --no-build` — exit 0. 17 passed (4 + 11 + 2). Not a standalone runfile (no `#if !JARIBU_MULTI`); the dev CLI accepts the file. Parses this workflow and still requires the `wslc` image token.
- `./bin/dev test tests/tools/dev-cli-tests/workflow-path-classes-tests.cs --no-build` — exit 0. 23 passed (2 + 2 + 3 + 4 + 10 + 2). Not a standalone runfile (no `#if !JARIBU_MULTI`); the dev CLI accepts the file. Asserts `matrix.name != 'integration'`.
- `ganda repo audit` — exit 0. 43 passed, 0 failed, 1 warning (`vscode-window-icon`: gitignored `.vscode/settings.json` was missing). `ganda repo audit --fix` wrote that local file and passed: 44 passed, 0 failed, 0 warnings. No tracked file changed.

### Review

- Rounds: 1. Effort 1, roster: general.
- Final counts: 0 bug, 0 suggestion, 0 nit (0 open, 0 fixed, 0 wontfix).
- Disposition: clean.
- Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`, `review/disposition.md`.
