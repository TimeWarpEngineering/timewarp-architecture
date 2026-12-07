# Round 1 — general
**Date:** 2026-12-07
**Scope reviewed:** branch `task/579-bump-pins-in-time-warp-engineering-timewarp` vs `master`
(`Directory.Packages.props`, `source/Directory.Build.props`, `timewarp-templates/Directory.Build.props`, task.md)

## Summary

The change moves every pin the task lists to the released version, in one commit (`5c4d31268`).
`TimeWarp.Contracts` is `2.0.0-beta.37`. `TimeWarp.Mediator` and `TimeWarp.Mediator.Generators`
are `15.0.0-beta.11`. `TimeWarp.Nuru` is `4.0.0-beta.21`. The seven TimeWarp.State packages are
`12.0.0-beta.21`. Both `<Version>` properties are `2.0.0-beta.37` with a `-beta.N` suffix. The
eleven task-124 platform pins match that version. Risk is low.

Checks performed (read-only):

- Each package in the Description against the diff: all eleven wave pins and `source/Directory.Build.props` `<Version>` match the requested versions.
- Restatement against the original task: they agree on the wave pins and the `2.0.0-beta.37` release version. The restatement also moves `TimeWarp.Nuru.DevCli` (it sits on the same line as Nuru and is referenced from `tools/dev-cli/Directory.Build.props`), `timewarp-templates/Directory.Build.props` `<Version>`, and the eleven platform pins. `AGENTS.md` (the `dev check-version` row) and the pin comments require the version and those platform pins in the same commit, and the source props comment requires the templates `<Version>` to stay in sync. That is not a misread.
- A search outside `kanban/` for `2.0.0-beta.36`, `4.0.0-beta.20`, `12.0.0-beta.20`, and `15.0.0-beta.10` finds only the Mediator comment that records what `15.0.0-beta.10` added. The pin on the next line is `15.0.0-beta.11`. No `#:package` directive pins these packages.
- `HEAD` is two commits behind `master`. Both commits land this task's kitchen only. They do not touch pins or `<Version>`.
- Recorded gates in `## Results` / `### How to validate`: `./bin/dev build` passed with 0 warnings and 0 errors, and `./bin/dev check-version` passed (source `2.0.0-beta.37` is new and safe to release). That is the acceptance the task and the restatement set. No product type changed, so the full suite is left to CI. Audit stays with the host audit node. No gate was re-run.

## Issues

None.
