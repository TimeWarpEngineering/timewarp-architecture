# Retarget classify, ci-group, pack-only, and skill-lint to runs-on self-hosted linux

## Description

Change the self-hosted `runs-on` expressions in `.github/workflows/workflow.yml` so `classify`, `ci-group`, `pack-only`, and `skill-lint` select `fromJSON('["self-hosted", "linux"]')` instead of `fromJSON('["self-hosted", "twe-001", "wslc"]')`. Keep every other token in those expressions: the `vars.CI_HOSTED_ONLY != 'true'` guard, the event and same-repo checks, `ci-group`'s `matrix.name != 'integration'` clause (the integration leg stays hosted), and the `ubuntu-latest` fallback. Fork pull requests must stay on GitHub-hosted runners. Do not change `ci`, `release`, `template-smoke`, or `green-key`, which already use `ubuntu-latest`.

Verified on `origin/master` (2026-11-30):

- `classify` (line 127): self-hosted for `push` or a same-repo pull request
- `ci-group` (line 172): same, except the `integration` matrix leg stays on `ubuntu-latest`
- `pack-only` (line 226): self-hosted only for `push`
- `skill-lint` (line 408): self-hosted for `push` or a same-repo pull request

timewarp-architecture is public, so `ganda repo audit --fix` will not rewrite these jobs (the `self-hosted-runner` check skips public repos). Edit the four `fromJSON` label arrays by hand, or with an equivalent surgical replace that leaves the rest of each expression alone.

This is the fleet standard from timewarp-ganda task 508 (done). The four `twe-runner-01` instances already carry the `linux` label. Do not drop `twe-001` or `wslc` from runner registrations; that is timewarp-infrastructure task 006, and it waits until this repo and the remaining holdouts (kiini and nuru) have retargeted.

## Propagation

required

## Requirements

- Only the label array changes: `["self-hosted", "twe-001", "wslc"]` becomes `["self-hosted", "linux"]` on `classify`, `ci-group`, `pack-only`, and `skill-lint`.
- `CI_HOSTED_ONLY`, event, and same-repo guards stay as they are. The `ci-group` integration matrix leg stays on `ubuntu-latest`. Fork PRs stay on `ubuntu-latest`.
- `ci`, `release`, `template-smoke`, and `green-key` stay on `ubuntu-latest`.
- Comments that name `twe-001` or `wslc` as the target labels are updated to the `linux` capability label.

## Checklist

- [ ] `classify`, `ci-group`, `pack-only`, and `skill-lint` use `fromJSON('["self-hosted", "linux"]')`
- [ ] Each job's `CI_HOSTED_ONLY`, event, and same-repo guards, and the `ubuntu-latest` fallback, are unchanged
- [ ] `ci-group` still sends the `integration` matrix leg to `ubuntu-latest`
- [ ] `ci`, `release`, `template-smoke`, and `green-key` remain on `ubuntu-latest`
- [ ] This PR's own same-repo run starts the self-hosted jobs on a `twe-runner-01` instance and is green

## Notes

- Predecessor that put CI on `twe-001,wslc`: `kanban/done/504-move-ci-onto-wslc-self-hosted-runners-and-adopt-green-key-skip/`
- Related: timewarp-ganda 508 (audit + `--fix` already expect `linux` in private repos); timewarp-infrastructure 006 (drop the old labels after every workflow retargets)
- Filed 2026-11-30 after a weekly runner-label check. No existing open or done kanban task, and no open GitHub issue or PR, already covered this retarget.

## Session

- Created: 1674563 (2026-11-30)
- Filed at Steven's request ("just file tasks for each"), after confirming no existing task
