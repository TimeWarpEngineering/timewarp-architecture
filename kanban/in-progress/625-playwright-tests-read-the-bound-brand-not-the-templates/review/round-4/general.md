# Round 4 — general
**Date:** 2026-12-17
**Scope reviewed:** the delta since round 3 (e0df6fc89). The only product change is commit
061cce0c0, `tests/tools/dev-cli-tests/design-system-name-guard-generation-tests.cs`. The other
commits (b64fc3cde, 4f6a31968, f673203a5, 78d21b6bf) change only this task's kanban files.

## Summary

`ci (fast)` failed `RejectedName_Should_DropTheGuardAndKeepTheContract`. That probe generates the
design-system contract with the app name set to a guarded client name. It used to assert that the
generated contract contains that name, because generation rewrote the contract's
`TimeWarp.Architecture` literal (the template `sourceName`) into it. This task replaced that
literal with `brandOptions.ProductName`, and `rg` finds no `TimeWarp.Architecture` or
`TimeWarp_Architecture` left in the design-system contract or its fixture. Nothing in the file is
rewritten any more, so the old assertion could not pass.

The fix replaces `ShouldContain(rejectedName)` with `ShouldContain("brandOptions.ProductName")`
and `ShouldNotContain(rejectedName)`. That is a deliberate change of what the probe expects, not a
weakening. The old check proved the generated contract still expects the product name. The new
check proves the same thing for the new source: the bound-brand read survives generation. The
commit message, the Design region, and `work.md` all say what changed and why. The guard-removal
checks did not change: `SourceProductName` and the template-repository directives are absent from
the contract and the fixture, and the csproj loses `templateRepository`. The new negative check
also fails if a later edit puts a source-name literal back into the contract. The Design region
drops the sentence about Playwright brand literals; this task removes those literals, so the
sentence was stale.

The record covers this change. The fix pass records `./bin/dev build` with 0 errors and 0 warnings,
and `./bin/dev test` of this file passing both classes. The work.md session note says the
`ci (publish)` failure on the same run happened in setup-ci while installing SDK 11.0.101. That is
an infrastructure failure, not this change. No misread: the restatement's new acceptance bullet
covers the name-guard probe, and it is consistent with the task.

Only read-only git and `rg` were run.

## Issues

None.
