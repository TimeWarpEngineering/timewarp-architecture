# Round 3 — general
**Date:** 2026-12-17
**Scope reviewed:** the delta since round 2 (2ec08424b). That is merge commit e0df6fc89, which
brings origin/master into the branch (task 624's first-paint changes and the templateRepository
name guard), plus kanban commits f0c58c33f, 999f243ed, b64fc3cde, and 4f6a31968. The re-review
also checked `git diff master HEAD` for the product paths. The one commit on master that is not on
this branch (b6d8f7bbd) changes only this task's kanban files.

## Summary

The merge keeps both sides. `first-paint-playwright-tests.cs` keeps task 624's `RequireBoxes`,
its `search-end hint is missing` assertion, and `MissingBox_` and `MissingSearchEnd_Should_FailWithAnAssertion`.
Both missing-element tests now pass `new BrandOptions()`. That is sound: `AssertShellLayout` calls
`RequireBoxes` and the search-end null check before it reads any role, so the expected failure
message comes before any brand check. The header, logo height, theme color, logo source,
`/brand.css` declarations, and the Fluent ramp still read `BoundBrand.Read(hostGraph)`.

The Design region rule about measure-script keys now names the constructor parameters, which is
more precise than master's "property names". The measure script's keys (`appBarBox`, `logoBox`,
`searchEndLines`, `fluentBrand`, …) match. The fixture keeps `SourceProductName()` inside
`#if templateRepository`, and both uses in the contract tests are guarded too. The
`templateRepository` define comes from master's csproj group, which generation strips. The bound
`RenderAsync(…, BrandOptions?)` overload survives the merge.

The record covers this change. The merged tree built with 0 errors and 0 warnings. The first-paint,
bound-brand, and design-system contract files passed. Those are the only product files master
changed in the touched areas: the first-paint file, the contract test and its fixture, and the
csproj. The bound-brand run calls the rail, narrow-shell, breadcrumb, and drawer methods on the
rebranded host. Master did not change those files. No misread: the restatement extends the task
with the drawer heading and the merge, and it does not contradict the task.

No commands were run besides read-only git and rg.

## Issues

None.
