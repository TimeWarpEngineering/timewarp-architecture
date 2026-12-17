# Work: 631 Generated app builds with api off and grpc on

## Goal (implementer restatement)

The `SmokeNoApi` template-smoke variant (`--api false`, grpc on) fails to build: the generated
AspireAppHost `ingress-resource.cs` calls `appHostProjects` inside `ConfigureRoutes` where that
parameter does not exist. Find the real cause by generating the variant and reading the output,
record it, then fix the template so the variant builds without any suppression.

Acceptance:

- The cause is recorded in Results from the generated file, before the code change.
- `./bin/dev template-smoke --variant SmokeNoApi` builds.
- `./bin/dev template-smoke --matrix` builds every variant.
- If the cause is a directive form the template engine reads differently from C#, every other
  use of that form in the template is fixed or listed.
- `./bin/dev build` is clean.

## Cause (recorded before the fix)

Reproduced with `./bin/dev template-smoke --variant SmokeNoApi` (exit 1, `ingress-resource.cs(345,129): error CS0103: The name 'appHostProjects' does not exist`).
The generated `artifacts/template-smoke/work/SmokeNoApi/.../aspire-app-host/ingress-resource.cs` had:

- line 324: `ConfigureRoutes(yarpConfiguration)` (the `#else` branch of `#if api || grpc`),
- line 327: `private static void ConfigureRoutes(IYarpConfigurationBuilder yarpConfigurationBuilder)` (also the `#else` branch),
- line 345: the grpc route reading `appHostProjects.GrpcServerResourceBuilder` (the `#if grpc` branch, correctly kept).

So the dotnet-new engine read `#if api || grpc` as false with api off and grpc on. A throwaway
probe template (custom hive under `/tmp`, SDK 11.0.101) pinned the rule down:

| Condition (api off, grpc on unless noted) | Engine result | C# result |
|---|---|---|
| `api \|\| grpc` | false | true |
| `grpc \|\| api` | true | true |
| `(api \|\| grpc)` and `(api\|\|grpc)` with no space after the directive | true | true |
| `api && grpc` (api on, grpc off) | true | false |
| `(api && grpc)` (api on, grpc off) | false | false |
| `!(api \|\| grpc)` | true | false |
| `(api) \|\| (grpc)` | engine crash, `dotnet new` exit 100 (NullReferenceException) | true |
| `!api`, `(!api && grpc)` | true | true |

The engine evaluates a bare compound condition by its first operand only. Only a condition
wrapped whole in one pair of parentheses evaluates as C# does. The C# compiler reads every form
correctly, so the repo build was green and only the generated variant failed.

## Same pattern elsewhere

`git grep` over the whole tree for an if or elif directive with `||` or `&&` found only the two
lines in `ingress-resource.cs`. Every other compound flag directive is already wrapped whole:
`tests/common/timewarp-testing/global-usings.cs` (`(postgres && web)`, `(web && yarp)`) and
`tests/common/timewarp-testing/host-graph-factory.cs` (`(web && api)`, `(web && api && yarp)`,
`(web && yarp)`). No `!(…)` or `(a) || (b)` form exists. Razor and XML comment-conditionals all
use the `(flag)` form.

## Results

The SmokeNoApi variant (api off, grpc on) failed to build because the dotnet-new engine evaluates
a compound preprocessor condition without outer parentheses by its first operand only: it read
`#if api || grpc` in the AspireAppHost `ingress-resource.cs` as `#if api`, so the generated app got
the parameterless `ConfigureRoutes` together with the grpc route that reads `appHostProjects`.
The two directives are now `#if (api || grpc)`. To stop the form from coming back, the
`TemplateFlagConstantsAnalyzer` gains rule TWA0057: a directive condition that holds a binary
operator, names a template.json flag, and is not one parenthesized expression is a build error
(warnings are errors). The C# compiler reads the bare form correctly, so before this nothing in
the repo build or PR CI could see the drift; only the nightly `--matrix` smoke did. The probe
table above records how the engine reads each form (SDK 11.0.101).

### How to validate

Smoke: `./bin/dev template-smoke --variant SmokeNoApi`, then read
`artifacts/template-smoke/work/SmokeNoApi/source/container-apps/aspire/projects/aspire-app-host/ingress-resource.cs`.
Expect: the smoke passes, and the generated `ConfigureRoutes` takes `AppHostProjects appHostProjects`.

Smoke: write `#if api || grpc` (no parentheses) on any directive in a project under `source/` and run `./bin/dev build`.
Expect: TWA0057 on that line naming `(api || grpc)` as the fix.

Gates run on this tree:

- `./bin/dev build`: PASS, 0 errors, 0 warnings (first run failed TWA0023 on a parameter name; renamed and rebuilt).
- `./bin/dev test tests/analyzers/timewarp-architecture-analyzers-tests/template-flag-condition-parentheses-analyzer-tests.cs`: PASS, 10/10.
- `./bin/dev test tests/analyzers/timewarp-architecture-analyzers-tests/template-flag-constants-analyzer-tests.cs`: PASS, 6/6 (same run).
- `./bin/dev template-smoke --variant SmokeNoApi` before the fix: FAIL, CS0103 (the reproduction).
- `./bin/dev template-smoke --matrix` after the fix: SUCCEEDED, all 8 variants (SmokeDefault, SmokeNoPostgres, SmokeNoApi, SmokeNoWeb, SmokeNoGrpc, SmokeNoYarp, SmokeNoApiNoGrpc, SmokeWebOnly) generated and passed `dev build`.
- `ganda repo audit --fix`: PASS, 47 passed, 0 failed, 0 warnings; no files changed. Rerun after the last edit (an XML comment in root `Directory.Build.props` naming TWA0057 beside TWA0010, made after the build): result on the next line.
- `ganda repo audit --fix` (rerun on the committed tree): PASS, 47 passed, 0 failed, 0 warnings; no files changed.

### Review

Round 1, effort 2, roster general (one reviewer). The implementer restatement matches the task; no misread. Counts: bug 0 open / 0 fixed / 0 wontfix, suggestion 0/0/0, nit 0/0/0. Final open count 0. Disposition: clean (`review/disposition.md`). Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`, `review/disposition.md`. The review read the diff and this record and did not re-run build, test, or audit.

## Review

- Round 1: Done

## Notes

- The task description mentions an earlier local generation that failed with `dotnet new` exit
  100. The probe shows the engine crashes with exit 100 on `(api) || (grpc)`; whether that earlier
  attempt hit the same crash is not known. TWA0057 flags that form too.
- TWA0057 sits in `TemplateFlagConstantsAnalyzer` beside TWA0010: same directive walk, same
  template.json flag set. Next free id is now TWA0058.

## Session

- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session a8b1e817-11f3-4e66-804e-d2b1dd52998a, max-turns 500, Done — 2026-12-17T07:42:42Z
- Review oracle: general reviewer, effort 2, roster general, turn cap 120. Grok session 01a282f5-2de6-7002-a2bd-c6b27a544811, ganda session 2228715. Round 1 disposition clean — 2026-12-17
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a282f5-2de6-7002-a2bd-c6b27a544811, max-turns 120, artifacts general.md, merged.md, disposition.md — 2026-12-17T07:51:29Z
- Installed ganda changed during this walk: was 12288 bytes c7488fc3b0db7c859ea434267ebabd7ca9240fedb6c22f13ddb4ccf33a638e64; now 12288 bytes f4aa354618020c29c185ed56e44b9e35888628b705cb0062c9bd09df98754ed8
