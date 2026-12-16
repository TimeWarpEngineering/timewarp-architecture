# Round 1 — general
**Date:** 2026-12-16
**Scope reviewed:** branch `task/618-template-package-version-comes-from-source` vs `master`. Rubric: `tw-review-standards` Evidence policy and Review rubric.

## Summary

`timewarp-templates/Directory.Build.props` no longer stores a version. At evaluation it reads the single `<Version>` element from `source/Directory.Build.props` (2.0.0-beta.39) and fails the build when that read is empty. A global `/p:Version` still overrides the assignment, which is what template smoke uses. Classify writes `pack_check`. It is on for every master staging run and for a pull request whose diff includes a package-set path. `ci (publish)` then passes `--pack`, which packs the 12 projects and runs the same `VerifyPackageSet` check master runs. Upload stays gated on `packages`, so a pull request still uploads nothing. The publish leg stays on for those paths, including a dev-CLI-only edit of the three package-rule files.

The recorded `## Results` and `### How to validate` cover the build, the classify and version tests, `dev check-version`, a local pack of the 12 packages at 2.0.0-beta.39, and template smoke. `ganda repo audit` is left to the host audit step, which the notes state. The goal restatement matches the task. No product defect.

## Issues

<!-- None. -->
