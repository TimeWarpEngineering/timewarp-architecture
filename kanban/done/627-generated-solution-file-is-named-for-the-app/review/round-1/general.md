# Round 1 — general
**Date:** 2026-12-17
**Scope reviewed:** branch vs master (e537aa03a..a5cb29fd3): `.template.config/template.json`,
`tools/dev-cli/services/template-smoke/template-smoke-solution-file.cs` and its callers in
`template-smoke-runner.cs` / `template-smoke-generated-content.cs`, the new
`tests/tools/dev-cli-tests/template-smoke-solution-file-tests.cs`, the `dev-cli-tests.csproj`
include, and `tests/tools/architecture-start-sandbox/architecture-start-sandbox-support-tests.cs`.
Rubric: `tw-review-standards` Evidence policy and Review rubric.

## Summary

The change adds a derived template symbol `appSolutionFile` (`appNameKebab` + `.slnx` through a
`replace` transform) that renames `timewarp-architecture.slnx` with `fileRename` and rewrites the
same literal in shipped text. The rename is a generation-time symbol, so the monorepo keeps its own
solution name. A template-smoke check (`TemplateSmokeSolutionFile.Problems`) fails when the
renamed file is missing, the template file is still on disk, `build-command.cs` / `test-command.cs`
do not name the new file, or any other shipped text file still names the template solution. It runs
on the dotted `Contoso.Shop` generation and on every matrix generation. Risk is low and no defect
was found.

## Verification notes

- Every shipped literal follows. `rg 'timewarp-architecture\.slnx'` outside `kanban/` hits
  `tools/dev-cli/endpoints/build-command.cs:134`, `test-command.cs:173,242`,
  `tools/dev-cli/services/workflow-path-classes.cs:114`, and the repo-root lookups in shipped tests
  (`tests/container-apps/...`, `tests/architecture/...`, one co-located runfile under
  `source/container-apps/web/features/agent-chat/`). All of these are text that the `replaces`
  token rewrites, and the generated-tree scan is the check that none survive. The remaining hits are
  template-excluded (`tools/dev-cli/services/template-smoke/**` at `template.json:59`,
  `tests/tools/**`, the monorepo `.github/workflows/workflow.yml`, the template pack csproj).
- `aspire.config.json` names the AppHost csproj, not the solution, and the app CI workflow source
  `.github/app-workflows/workflow.yml:51` globs `*.slnx`, so neither needs a rewrite (the task's
  "every reference follows" holds).
- `TemplateSmokeSolutionFile` holds the literal `timewarp-architecture.slnx` as its constant. It is
  safe only because `tools/dev-cli/services/template-smoke/**` is excluded from the template; the
  `replaces` token would otherwise rewrite it. That exclusion predates this change.
- `SourceNameLiteralScanRelativeFiles` (`source-name-literal-scan-sets.cs:38`) still lists
  `timewarp-architecture.slnx`. Its consumer (`template-smoke-platform-pins.cs:195`) scans the
  monorepo `RepoRoot`, not the generated app, and skips a missing file, so it is correct as is.
- `dev test` reads the solution at `test-command.cs:173`, the path the recorded
  `dev test --project timewarp-testing --no-build` in the generated NorthwindTraders app takes, so the
  recorded run exercised the renamed file. The generated `dev build` is recorded as passing.
- Derived-from-derived (`valueSource: appNameKebab`) is accepted by the template engine: the
  recorded template smoke found `contoso-shop.slnx` and the default-variant solution file.
- The new unit tests cover the clean tree, the leftover template file, a dev CLI that still names
  the template solution, a skill that still names it, a missing solution, and the not-renamed case
  (app kebab name equals the template name). The test file has Purpose/Design regions and no
  comments outside them; the sandbox edit adds its lines inside the existing Design region.
- Goal restatement matches `task.md`; no misread.

## Issues

None.

Observation (not a finding): the architecture-start sandbox repeats a narrower version of the
dev CLI check inline instead of calling `TemplateSmokeSolutionFile.Problems`. Both read the same
generated output, so a drift fails loudly rather than passing wrongly, and the sandbox is a
separate end-to-end lane against the installed package. No change requested.
