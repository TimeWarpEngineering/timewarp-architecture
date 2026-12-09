# Round 1 — general
**Date:** 2026-12-09
**Scope reviewed:** branch `task/589-declare-a-package-model-and-check-dependencies` vs `master`, checked against `task.md` Requirements and `## Goal (implementer restatement)`.

## Summary

The branch adds a monorepo-only conformance test for `timewarp-architecture.slnx`. `tests/architecture/architecture-conformance-tests` pins TimeWarp.Muundo.Conformance 1.0.0-beta.3, declares one Ramani package per solution project bound to its assembly name, and runs `SolutionConformance.Check`. The root `nuget.config` maps those four GitHub Packages ids, CI's ci-group and pack-only jobs get `packages: read` and the matching credential, and `dev` fills the same variable from `gh auth token` for build, test, and workflow inside a `templateRepository` region. The test project, the credential helper, and `nuget.config` stay out of a generated app: `template.json` excludes the test tree and the helper, the solution entry sits in the existing `#if (false)` block, and the template pack's root allow-list does not name `nuget.config`.

The restatement matches the task. Documented refusals I re-read are in the model and absent from the allow-list: contracts must not reference domain (`skills/tw-aggregate-pattern`), web-ids references only the `[TypedId]` generator (`skills/tw-feature-placement`), the AppHost has no project reference to the servers (`aspire-app-host.csproj`), and the xAI client stays in web-server (`web-server.csproj`). Edges the docs do not direct are allowed and written up as Q1–Q3. Slice rules stay with TWA0009; the model binds no namespace. Every solution project has a package. Notes record the ~140 s check, the fast-group placement (`tests/architecture/` is outside `tests/container-apps/`), the TWA0009 overlap, and the Muundo and Ramani friction.

Recorded gates cover the change: `./bin/dev build` passed with 0 warnings, the conformance file passed (4 tests), and the two dev-cli tests that read `template.json` passed. `ganda repo audit` is not in that record; it stays with the host audit node. No suspected bug needed a targeted command. Residual risk, already in Notes Q8: the four packages are private, so CI restore still depends on each package granting this repo Actions access. The branch is 11 commits behind master; those commits do not change the solution or project files.

## Issues

None.
