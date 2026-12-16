# Round 1 — general
**Date:** 2026-12-16
**Scope reviewed:** branch `task/619-platform-package-pins-follow-the-single-version` vs `master` (`01b52e0a2`..`cf2abda2f`). Rubric: `tw-review-standards` Evidence policy and Review rubric.

## Summary

The 11 platform pins in root `Directory.Packages.props` are literals at `2.0.0-beta.40`, matching `<Version>` in `source/Directory.Build.props`. `PlatformPinRules.Report` names every pin that differs. `ci (fast)` calls it before clean (`workflow-command.cs`, `golden` when the test phase group is null or `fast`), `dev template-smoke` calls it on the generated app before `RewritePins`, and the release pipeline calls it after `check-version` and before the push. The recorded build, pin tests, template smoke, and local pack describe the tree at the Results commit. They do not cover the later audit commit that bumps seven other package pins.

## Issues

### Issue 1 — Severity: bug
- File: Directory.Packages.props:68
- Description: Violation. The recorded gates do not cover commit `cf2abda2f`. Trigger: that commit lands six minutes after the Results commit (`e1bf8f304`, 15:45 +0700; audit 15:51 +0700) and changes only `Directory.Packages.props`. It moves `TimeWarp.Ramani.UseCases`, `TimeWarp.Ramani.Classes`, and `TimeWarp.Ramani.Classes.Generators.Sources` from `1.0.0-beta.30` to `1.0.0-beta.32` (lines 68, 73, 74), `TimeWarp.Muundo.Conformance` from `1.0.0-beta.7` to `1.0.0-beta.8` (line 77), and `TimeWarp.DevTools.Shell`, `TimeWarp.DevTools.State`, and `TimeWarp.DevTools.Hosting` from `1.0.0-beta.5` to `1.0.0-beta.6` (lines 250–252). Impact: `work.md` `### How to validate` records `./bin/dev build`, the five pin tests, `./bin/dev template-smoke`, and the local pack against the earlier tree. This file ships in the template, and the generated app restores the DevTools pins. A restore or API break from those bumps is unrecorded. No gate was re-run for this finding.
- Suggestion: Re-run `./bin/dev build` and `./bin/dev template-smoke` on the tree that contains `cf2abda2f`, and record those results under `### How to validate`. Recurrence: put `ganda repo audit --fix` package bumps in the same commit as the gate record, or re-record the gates after that commit.
- Status: open

## Evidence

The review prompt listed no screenshots. The task kitchen has no `evidence/` images. None were viewed.
