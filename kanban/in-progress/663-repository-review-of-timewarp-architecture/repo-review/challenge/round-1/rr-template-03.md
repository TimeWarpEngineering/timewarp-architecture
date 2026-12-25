# RR-template-03 by grok-4.7 (reviewer-grok)

I'll judge only RR-template-03 against the review standards, the finding's evidence, and the cited code. Reading those sources first.

The finding claims four hand-kept ship lists disagree. I'll read the pack project, template exclusions, CI filters, and the path-class code those lines cite.

The four lists are in the tree. Next I’ll check whether the cited omissions are real, whether PR 885 is a produced trigger, and whether the remedy matches the pack.

RR-template-03 Uphold

The pack is the ship list, and the two trigger lists leave shipped files uncovered. That gap is already produced.

The allow-list at `timewarp-architecture-template.csproj:74` ships `Directory.Build.targets`, `global.json`, `BannedSymbols.txt`, `aspire.config.json`, `.gitattributes`, `.gitignore`, `.envrc`, and `unlicense.md`. `TimeWarpStampAppEditorConfig` (`:80-94`) ships a stamped `.editorconfig`. `$(DevConfigPath)` (`:50-51`) ships `.tools/timewarp/dev-cli/dev.jsonc`. `.github/app-workflows/workflow.yml` (`:58-59`) ships. The master push `paths` at `.github/workflows/workflow.yml:77-94` name none of those. `TemplateRootFiles` (`workflow-path-classes.cs:113-114`) also misses `.editorconfig`, `Directory.Build.targets`, `global.json`, `BannedSymbols.txt`, and `aspire.config.json`. `IsTemplatePath` (`:136-141`) only adds `TemplateRoots` and the CI roots, so those five root files still do not start template smoke. `.envrc` and the dev-config file are already in `TemplateRootFiles`, and `.github/app-workflows/` is already a template root (`:110-111`). The push filter is the list that misses those three.

Pull request 885 is that case. Its only non-kanban file is `.editorconfig` (merge `88eaf0a1a`, 2026-12-23). The merge tree differs from master by that file alone. Run `51254084697` on the PR head skipped `template-smoke` and passed `ci (fast)`, `ci (integration)`, and `ci (publish)`. `gh run list` for `88eaf0a1a` is empty, so the master push never started. The same path rules are still in the tree. At that merge the raw `.editorconfig` was also on the allow-list; today the stamp target ships it instead.

`ReleaseGuard.NonShippingPathPrefix` is only `kanban/`, so `dev release` will not walk past an `.editorconfig` commit that has no `Packages-*`. `releasing.md:156-158` tells the operator to dispatch `mode: full` when the path filter skipped the push. `PullRequestBuildClassifier` still builds a pull request that touches `.editorconfig` (a file of that name is step 5, before non-build paths). The lost check is template smoke, plus the master artifact the release job promotes.

The six `template.json` excludes are outside every pack include: `artifacts/**` (`:32`), `goldens/domain-model/**` (`:33`), `.github/workflows/**` (`:35`), `tools/agent-identity-cli/**` (`:36`), `tools/fix-analyzer-debug.reg` (`:37`), and `documentation/**` (`:78`). The rename of `app-workflows/workflow.yml` is a different source path, so the workflows exclude does not strip the generated workflow. Deleting those six leaves the generated tree unchanged. `**/bin/**`, `**/obj/**`, and `skills/**/analysis/**` stay as backup strips of globs the pack does include.

Two boundaries stay outside the fix. `SkillKanbanAndGoldenPaths_Should_NotRunTemplateSmoke` asserts a skill path does not start smoke, and the push comment plus `ReleaseGuard` leave kanban-only pushes with no run. A recurrence test that demands every packed path on both lists has to keep those two out. The generated app workflow (`.github/app-workflows/workflow.yml:47-56`) already names the five build files and `.tools/**`. That is the app's own trigger list. It does not cover this repository's push filter or `TemplateRootFiles`.

Status: complete
