# Round 1 — general
**Date:** 2026-11-30
**Scope reviewed:** `git diff master...HEAD -- .github/workflows/workflow.yml`, the task's `## Goal (implementer restatement)`, `## Results`, and `### How to validate`; remaining `twe-001` / `wslc` references across the repo (excluding `kanban/`).

## Summary

The change swaps the `fromJSON` label list in the four same-repo `runs-on` expressions
(`classify` line 132, `ci-group` line 177, `pack-only` line 229, `skill-lint` line 413) from
`["self-hosted", "twe-001", "wslc"]` to `["self-hosted", "linux"]`. Every other token in those
expressions is unchanged: the `CI_HOSTED_ONLY` check, the same-repo `push` / `pull_request` guard
(`pack-only` keeps `github.event_name == 'push'`), the `matrix.name != 'integration'` clause on
`ci-group`, and the `|| 'ubuntu-latest'` fallback. `ci`, `release`, `template-smoke`, and
`green-key` stay on `ubuntu-latest`; `defaults.run.shell: pwsh` is untouched. The header comment now
names the `linux` label, adds `pack-only` to the list of self-hosted jobs (it was already
self-hosted on push but missing from the comment), and keeps the wslc image (no Docker socket) as
the reason integration and template-smoke stay hosted. Risk is low.

Remaining `twe-001` / `wslc` hits are not runs-on targets: `app-ci-workflow-shape.cs:73-74` lists
them as template-only text forbidden in the generated app workflow (still correct as a guard),
`green-key.cs:25` and `setup-ci` describe the wslc image itself. `readme.md:64` already suggests
`["self-hosted", "linux"]` for an app's `CI_RUNNER_LABELS`.

The implementer restatement matches the task; no misread.

The recorded gates cover the change: build exit 0, the two workflow-shape test files that parse
this workflow (17 and 23 passed), `ganda repo audit` exit 0, and a smoke `rg` that matches the diff.

## Issues

None.

## Observations (not findings)

- The header comment reflow leaves a short line (`# template-smoke runs the generated app's`, line 31)
  followed by the pre-existing 147-column line 32. Cosmetic; there is no line-length rule for YAML in
  `.editorconfig`, and other lines in this file run longer.
