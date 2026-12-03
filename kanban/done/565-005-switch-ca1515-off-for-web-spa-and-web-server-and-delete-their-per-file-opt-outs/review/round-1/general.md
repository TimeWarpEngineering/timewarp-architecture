# Round 1 — general
**Date:** 2026-12-03
**Scope reviewed:** branch vs master: `.editorconfig`, `.timewarp/suppression-baseline.json`, `web-spa.csproj`, `web-server.csproj`, kanban move

## Summary

The change adds `<NoWarn>$(NoWarn);CA1515</NoWarn>` with a one-line reason to web-spa.csproj and web-server.csproj, removes 92 `.editorconfig` sections that each held only `dotnet_diagnostic.CA1515.severity = none`, and moves the baseline from 96 to 4 for `.editorconfig` plus one CA1515 entry per project file. Risk is low. No source file changed, so no type visibility changed.

## What was checked

- **Removed sections held nothing else.** Every removed non-header, non-comment line is `dotnet_diagnostic.CA1515.severity = none` (92 lines, 92 headers). No other rule lost a suppression.
- **No removed glob covers a file where CA1515 stays on.** All 92 headers are under `source/container-apps/web/`. The only other project that compiles files from that tree is web-jaribu-tests, which includes only `web/features/**/*-tests.cs` and `web/platform/**/*-tests.cs`; every removed `web/features`/`web/platform` section names a `*-server.cs` file. No `.csproj`/`.props`/`.targets` links a web-spa or web-server file elsewhere.
- **Kept sections match the task.** Remaining CA1515 sections: api-server `program.cs`, yarp `program.cs`, yarp `trusted-proxy-forwarded-headers.cs`, `in-proc-test-ports.cs` (4, matching the baseline). The `*-tests.cs` CA1852 section is untouched.
- **Referencing-assembly lists in the csproj comments are accurate.** ProjectReference search: web-spa is referenced by web-server, web-spa-integration-tests, web-spa-playwright-tests; web-server by timewarp-testing, web-server-integration-tests, web-spa-integration-tests, web-spa-playwright-tests.
- **New lines are not inside a template `#if` region**, so every generated variant gets them.
- **Design regions.** No `.cs`/`.razor` file under `source/container-apps/web/` mentions CA1515.
- **Recorded gates.** `## Results` / `### How to validate` record `dev build` (0 warnings), `dev template-smoke` (default variant passed), `ganda repo audit` (analyzer-suppressions passed at 796), and a grpc-server probe showing CA1515 still fails the build where it stays on. That covers the change.

## Issues

None.

## Notes (not findings)

- The task said 91 of 96 sections were for these projects and named five remaining exceptions; the tree had 92 and 4. The restatement states the real counts; this is a count correction, not a misread.
