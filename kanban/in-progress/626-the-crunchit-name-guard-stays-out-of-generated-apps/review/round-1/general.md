# Round 1 — general
**Date:** 2026-12-17
**Scope reviewed:** branch `task/626-the-crunchit-name-guard-stays-out-of-generated` vs `master` (merge base): the two design-system contract files, the SPA integration csproj, the new `tests/tools/dev-cli-tests/design-system-name-guard-generation*.cs` files, the dev-cli-tests csproj. Checked against `task.md` and the `## Results` / `### How to validate` record in `work.md`.

## Summary

The two absence assertions and the `SourceProductName()` helper now sit inside `#if templateRepository`. The SPA integration test project defines that constant inside a `<!--#if (templateRepository)-->` group. This is the same pattern `tools/dev-cli/Directory.Build.props` uses, and `.template.config/template.json` computes `templateRepository` as `(false)`. So the repo still runs the guard, and generation strips the guard, the helper, and the constant. A probe `dotnet new` test generates with the guarded name and checks the result. A second test scans shipping `.cs` and `.razor` files for client names composed with `string.Concat` or a `+` chain outside template-repository regions. The new test files live under `tests/tools/dev-cli-tests/**`, which `template.json` excludes, so they do not ship. The goal restatement matches the task. The one finding: the shipping-source scan leaves out a tree that does ship.

## Issues

### Issue 1 — Severity: suggestion
- File: tests/tools/dev-cli-tests/design-system-name-guard-generation.cs:35
- Description: `ShippingRoots` is `["source", "tests/container-apps", "tests/common"]`. That list is how checklist item 2 ("Check for other template-only guards that name a specific product and ship in generated apps") is enforced, and `## Results` describes it as a scan of "shipping `.cs` and `.razor` files". But `tools/dev-cli/` also ships in every generated app (AGENTS.md; task 530; `template.json` excludes only named files under it). A composed client name added to a shipping dev-cli file, for example a new guard in a shared service, would pass this scan and ship. The same gap applies to `tests/tools/` outside the excluded test projects, but nothing there ships today. The list is also a hand-kept copy of what `template.json` ships, and the two can drift.
- Suggestion: Add `tools/dev-cli` to `ShippingRoots`. It has template-only regions, and `WithoutTemplateRepository` already strips them. The excluded files (`check-client-names-command.cs`, `client-name-scan.cs`, and so on) only read names from the list file and do not compose them. A stronger fix is to take the roots and exclusions from `.template.config/template.json`, the way the repo prefers generating one list from the other. Today's `rg 'string\.Concat\("' tools/dev-cli` finds only `RunfileGuard` (`"#", "if !JARIBU_MULTI"`), which contains no client name, so adding the root should not produce a hit.
- Status: open
