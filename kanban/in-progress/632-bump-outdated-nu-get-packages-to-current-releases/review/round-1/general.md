# Round 1 — general
**Date:** 2026-12-17
**Scope reviewed:** branch `task/632-bump-outdated-nu-get-packages-to-current-releases` vs merge-base with `master`. Product: `Directory.Packages.props` and `source/container-apps/aspire/projects/aspire-app-host/ingress-resource.cs`. Rubric: `tw-review-standards` Evidence policy and Review rubric. Gates taken from `work.md` ## Results and ### How to validate. No build, test, audit, or hook was run.

## Summary

The 14 pins in the task table are at the listed targets. MessagePack is 4.1.1, and its comment names 4.x, task 632, and why the pin stays (StreamJsonRpc 2.25.29 still floors a vulnerable 2.5.302). The four compiler-bound Roslyn pins stay at 5.12.0, with a comment that names CS9057 on the SDK 11.0.101 compiler. The diff adds no suppression, pragma, or NoWarn. Aspire package versions still read `$(AspireVersion)`. The ingress change moves one blank line into the `#if web` region so a web-off generation keeps a single blank line before `RandomizePortsConfigurationKey` (IDE2000). The goal restatement matches `task.md`. The recorded build, affected-project tests, aspire-tests, matrix plus the SmokeNoWeb re-run, audit, and `ganda nuget outdated` cover that change.

## Issues
