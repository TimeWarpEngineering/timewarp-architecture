# Round 1 — general
**Date:** 2026-12-17
**Scope reviewed:** branch `task/623-generated-app-builds-with-api-and-grpc-off` vs `master` (`git diff master...HEAD`): `source/container-apps/aspire/projects/aspire-app-host/ingress-resource.cs`, `tools/dev-cli/services/template-smoke/template-smoke-matrix.cs`, `tools/dev-cli/services/template-smoke/template-smoke-runner.cs`, `tools/dev-cli/endpoints/template-smoke-command.cs`, `skills/tw-feature-placement/references/co-located-jaribu-runfiles.md`, and the kitchen `work.md` record. Rubric: `tw-review-standards` (Evidence policy, Review rubric).

## Summary

The change gates the `AppHostProjects` parameter of `IngressResource.ConfigureRoutes` (and the matching call site) on `#if api || grpc`. The parameter is read only inside the `#if api` and `#if grpc` regions, and the web routes use the named `web-server-http` cluster, so with both flags off the parameter is gone rather than suppressed. RCS1163 is fixed at the source, with no `#pragma` or `[SuppressMessage]`. `SmokeNoApiNoGrpc` (`--api false --grpc false`, so yarp and web stay on) is added to `TemplateSmokeMatrix.Variants`. The nightly `template-smoke --matrix` CI run iterates that list, so the shape is now built in template CI. The matrix Design note, the CLI option text, the runner hint, and the skill reference are updated to match. Risk is low.

Things I checked:

- **Call site and declaration agree.** Both use the same `#if api || grpc` / `#else` split, so every flag combination compiles one signature and one call.
- **Single-flag-off still reads the parameter.** api off keeps the `#if grpc` route, which reads `GrpcServerResourceBuilder`. grpc off keeps the `#if api` route, which reads `ApiServerResourceBuilder`. web off leaves both. yarp off excludes the file. The `Add` method still reads `appHostProjects` under `#if web`, so in the new shape that parameter is still used.
- **The template engine handles `||`.** This is the first compound `#if` in a template `.cs` file. The dotnet templating C-style evaluator supports `||`. The recorded `--variant SmokeNoApiNoGrpc` run confirms the `#else` branch is emitted ("The generated `ConfigureRoutes` takes only the YARP configuration builder"). The monorepo AppHost defines every flag (`aspire-app-host.csproj` DefineConstants), so the recorded `./bin/dev build` covers the `#if` branch. TWA0010 did not fire on the compound directive, because that build reports 0 warnings.
- **Comment placement.** The new comment is inside the file's Design region (TWA0053 and TWA0054 are satisfied).
- **Goal restatement against the task.** The restatement matches `task.md`: the build passes with no suppression, the other AppHost files were checked for each single flag off, and a generation test was added. I found no misread.
- **Recorded gates.** `## Results` / `### How to validate` record `./bin/dev build` (0/0), `template-smoke --variant SmokeNoApiNoGrpc` (SUCCEEDED, generated build 0/0, generated tests pass), and `./bin/dev lint-skills` (17/17) for the skill reference edit. Together these cover the change.

## Issues

None.
