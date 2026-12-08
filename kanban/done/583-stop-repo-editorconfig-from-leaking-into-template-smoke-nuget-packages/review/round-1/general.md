# Round 1 — general
**Date:** 2026-12-08
**Scope reviewed:** `master...HEAD` (`tools/dev-cli/services/template-smoke/template-smoke-package-cache.cs`, `tools/dev-cli/services/template-smoke/template-smoke-runner.cs`, `tools/dev-cli/endpoints/template-publish-smoke-command.cs`, `tests/tools/dev-cli-tests/template-smoke-package-cache-tests.cs`, and task kitchen `task.md`), plus call sites and configuration in `.template.config/template.json`, `.github/workflows/workflow.yml`, `tools/Directory.Build.props`, `tests/tools/dev-cli-tests/dev-cli-tests.csproj`, and `.gitignore`.

## Summary

The change adds `TemplateSmokePackageCache.WriteEditorConfigBoundary(string smokeRoot)` to write `root = true\n` to `<smokeRoot>/.editorconfig`, and invokes it in both `TemplateSmokeRunner.RunWithRunPackageFolderAsync` (after creating `runFolder` and before switching `NUGET_PACKAGES` / running variants) and `TemplatePublishSmokeCommand.PrepareArtifactDirs` (after recreating `SmokeRoot` and its subdirectories). This cleanly isolates NuGet `contentFiles` restored inside `artifacts/template-smoke/nuget-packages` and `artifacts/template-publish-smoke/nuget-packages` from the monorepo root `.editorconfig` without moving the cached package path, relaxing `tools/dev-cli/Directory.Build.props`, or leaking into generated apps (`template.json` excludes both files and `.gitignore` ignores `artifacts/`). Unit tests in `template-smoke-package-cache-tests.cs` verify creation and idempotent overwrite without disturbing sibling directories, and the implementer's recorded validation covers `dev build`, `dev-cli-tests`, `dev template-smoke`, and a direct before/after repro of the `SYSLIB1045` failure. No bugs, suggestions, or nits were found.

## Issues

<!-- None. -->
