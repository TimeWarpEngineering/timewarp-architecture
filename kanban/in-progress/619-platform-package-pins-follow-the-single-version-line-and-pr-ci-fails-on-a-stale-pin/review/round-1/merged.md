# Round 1 — merged findings
**Date:** 2026-12-16
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 1 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues

### M1 — Severity: bug — Status: open
- File: Directory.Packages.props:68
- Description: Violation. The recorded gates do not cover commit `cf2abda2f`. Trigger: that commit lands six minutes after the Results commit (`e1bf8f304`, 15:45 +0700; audit 15:51 +0700) and changes only `Directory.Packages.props`. It moves `TimeWarp.Ramani.UseCases`, `TimeWarp.Ramani.Classes`, and `TimeWarp.Ramani.Classes.Generators.Sources` from `1.0.0-beta.30` to `1.0.0-beta.32` (lines 68, 73, 74), `TimeWarp.Muundo.Conformance` from `1.0.0-beta.7` to `1.0.0-beta.8` (line 77), and `TimeWarp.DevTools.Shell`, `TimeWarp.DevTools.State`, and `TimeWarp.DevTools.Hosting` from `1.0.0-beta.5` to `1.0.0-beta.6` (lines 250–252). Impact: `work.md` `### How to validate` records `./bin/dev build`, the five pin tests, `./bin/dev template-smoke`, and the local pack against the earlier tree. This file ships in the template, and the generated app restores the DevTools pins. A restore or API break from those bumps is unrecorded. No gate was re-run for this finding.
- Suggestion: Re-run `./bin/dev build` and `./bin/dev template-smoke` on the tree that contains `cf2abda2f`, and record those results under `### How to validate`. Recurrence: put `ganda repo audit --fix` package bumps in the same commit as the gate record, or re-record the gates after that commit.
- Source: general
- Disposition notes:

## Duplicates / conflicts

- One reviewer. Nothing to collapse.

## Evidence

The review prompt listed no screenshots under `evidence/`. The task kitchen has no screenshot files. None were viewed.
