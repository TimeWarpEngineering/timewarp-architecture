# Round 3 — general
**Date:** 2026-12-10
**Scope reviewed:** branch `task/589-declare-a-package-model-and-check-dependencies` vs `master`, including the fix since round 2 that lifts the Components.WebAssembly family to 11.0.1. Checked against `task.md` Requirements and `## Goal (implementer restatement)`.

## Summary

The package model still matches the solution. It binds all 54 `timewarp-architecture.slnx` projects, plus `Microsoft.Extensions.AI.OpenAI`. Reading every `ProjectReference` in those projects finds no edge outside `AllowedEdges`; the convention-analyzer edge comes from root `Directory.Build.props` and the model grants it to every bound project except the analyzer project itself. Documented refusals stay out of the allow-list and are listed in `Refusals`: contracts must not reference domain (`skills/tw-aggregate-pattern`), web-ids references only the `[TypedId]` generator (`skills/tw-feature-placement`), the AppHost has no project reference to the servers (`aspire-app-host.csproj`), and the xAI client stays in web-server (`web-server.csproj`). Slice rules stay with TWA0009. The test tree is excluded in `template.json`, and the solution entry sits in the existing `#if (false)` block. Restore is nuget.org only.

The restatement matches the updated Requirements (1.0.0-beta.6, nuget.org only). The Description still names 1.0.0-beta.3 and the GitHub Packages feed. The implementation follows the Requirements, so that stale paragraph is not an implementer misread.

The fix pass moves `Microsoft.AspNetCore.Components.WebAssembly`, `.Server`, `.Authentication`, and `.DevServer` to 11.0.1 together. `web-spa.csproj` references `TimeWarp.State.DevTools.Wasm` only when `Configuration` is Debug, which is why a Release build hid the NU1605. Recorded gates cover that change and the conformance test: Debug restore before and after the pin, `./bin/dev build`, Debug `dotnet build`, `./bin/dev template-smoke`, `./bin/dev workflow --mode pr --phase publish`, and `./bin/dev test` of `architecture-conformance-tests.cs`. `ganda repo audit` stays with the host audit node. No suspected bug needed a targeted command. The project-reference comparison was a read of the tree.

## Issues

None.
