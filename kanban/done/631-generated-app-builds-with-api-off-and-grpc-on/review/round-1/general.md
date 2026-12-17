# Round 1 — general
**Date:** 2026-12-17
**Scope reviewed:** branch `task/631-generated-app-builds-with-api-off-and-grpc-on` vs merge-base `ede326092`. Rubric: `tw-review-standards` Evidence policy and Review rubric.

## Summary

The two `#if api || grpc` directives in `ingress-resource.cs` are now `#if (api || grpc)`, so generation keeps the `ConfigureRoutes` parameter in the same branch as the grpc route that reads `appHostProjects`. `TemplateFlagConstantsAnalyzer` reports TWA0057 when a directive condition names a template.json bool flag, contains a binary operator, and is not one parenthesized expression. The recorded `./bin/dev build`, the 10 TWA0057 tests, the 6 TWA0010 tests, the pre-fix SmokeNoApi CS0103, and the post-fix `--matrix` (all 8 variants, including SmokeNoApi) cover that change. The implementer restatement matches the task. No issues.

## Issues
