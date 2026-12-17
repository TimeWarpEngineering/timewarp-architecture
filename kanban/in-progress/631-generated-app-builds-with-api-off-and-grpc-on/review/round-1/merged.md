# Round 1 — merged findings
**Date:** 2026-12-17
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues

None.

## Duplicates / conflicts

None. One reviewer.

## Evidence

The review prompt listed no screenshots under `evidence/`. None were viewed.

## What was checked

- Restatement in `work.md` against `task.md`. Both require a cause recorded from the generated `ingress-resource.cs`, a SmokeNoApi build with no suppression, a full matrix build, and a fix or a list for every other use of the same directive form. No misread.
- `ingress-resource.cs` call site (line 333) and `ConfigureRoutes` signature (line 340) both use `#if (api || grpc)`. The `#if grpc` route at line 367 still reads `appHostProjects.GrpcServerResourceBuilder`. `AppHostProjects.GrpcServerResourceBuilder` exists under `#if grpc` (`app-host-projects.cs` line 19). With api off and grpc on, the parenthesized condition keeps the parameter the route needs.
- Other compound flag directives in the tree are already one parenthesized expression: `tests/common/timewarp-testing/global-usings.cs` (`(postgres && web)`, `(web && yarp)`) and `tests/common/timewarp-testing/host-graph-factory.cs` (`(web && api)`, `(web && api && yarp)`, `(web && yarp)`). A search for `#if` / `#elif` / `<!--#if` lines containing `||` or `&&` found no bare compound form in source.
- TWA0057 (`template-flag-constants-analyzer.cs` lines 106–112) returns on a `ParenthesizedExpressionSyntax`, then requires a `BinaryExpressionSyntax` and a template-flag identifier. That matches the probed forms: bare `||` / `&&`, `!(api || grpc)`, and `(api) || (grpc)` are flagged; `(api || grpc)`, a single flag, and `!flag` are clean. The rule is silent when `template.json` is absent, same as TWA0010.
- No `#pragma`, `[SuppressMessage]`, or `NoWarn` was added. TWA0057 is the next id after TWA0056 and is listed in `AnalyzerReleases.Unshipped.md`. The release header now names TWA0058 as next.
- Recorded gates in `work.md` `## Results` and `### How to validate` cover the product diff: `./bin/dev build` 0/0, the new analyzer file 10/10, the existing TWA0010 file 6/6, SmokeNoApi failing CS0103 before the fix, `--matrix` succeeding for all 8 variants after the fix, and `ganda repo audit --fix` twice with no file changes. This review did not re-run those gates.
