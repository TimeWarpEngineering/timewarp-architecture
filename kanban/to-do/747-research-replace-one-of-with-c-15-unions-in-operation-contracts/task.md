# Research: replace OneOf with C# 15 unions in operation contracts

## Description

Research whether C# 15 union types can replace the `OneOf` package in operation contracts and the response handling built on them, and recommend go or no-go.

Filed Jan 1, 2027 at Steven's request (via Amina). Research only.

## Background

This was parked in timewarp-intel from the Roth .NET 11 / ASP.NET Core / Blazor evaluation (Busara verdict 2026-10-20): https://github.com/TimeWarpEngineering/timewarp-intel/blob/master/evaluations/2026-10-20-dotnet11-aspnetcore-blazor-roth-video.md#busara-verdict-2026-10-20 . It was parked until .NET 11 GA and stable System.Text.Json serialization for unions; both were in place by Dec 1, 2026.

Related done work: task 442 / PR #606 (`kanban/done/442-replace-oneof-wrapper-schemas-with-clean-oneof/task.md`), which publishes OneOf unions as a clean `oneOf` in OpenAPI.

## Requirements

Use the `tw-csharp-15` skill for C# 15 union behavior on net11.0. Answer the following questions.

1. **Where is OneOf used in contracts and response handling?** Inventory the current usage, including tests, and identify the central abstractions a migration would have to change.
   - Package: `Directory.Packages.props` pins `OneOf` (3.0.271 when filed). Direct references are in `source/foundation/foundation-contracts/foundation-contracts.csproj`, `source/foundation/foundation-server/foundation-server.csproj`, `source/container-apps/web/projects/web-contracts/web-contracts.csproj`, and `source/container-apps/api/projects/api-contracts/api-contracts.csproj`.
   - Contracts and handlers: a typical operation declares `IQuery<OneOf<Response, SharedProblemDetails>>` and returns the same type from its handler, as in `source/container-apps/web/features/hello/hello/hello-contracts.cs` and `source/container-apps/web/features/hello/hello/hello-handler-application.cs`. The convention is documented in `skills/tw-web-api-contracts/SKILL.md` and `skills/tw-web-api-contracts/references/neutral-operations.md`.
   - Validation and endpoints: `source/foundation/foundation-contracts/behaviors/fluent-validation-behavior.cs` builds the failure arm by reflection through `OneOf<,>` and `FromT1`. `source/foundation/foundation-server/base/base-fast-endpoint.cs` uses `Match` to write success as the bare response and failure as `application/problem+json`.
   - Client transport: `source/foundation/foundation-contracts/services/i-api-service.cs`, `http-api-service.cs`, and `null-api-service.cs` return `OneOf<TResponse, FileResponse, SharedProblemDetails>`. See also `source/foundation/foundation-contracts/types/file-response.cs`.

2. **Do C# 15 unions cover those cases?** Per `tw-csharp-15`, a union such as `public union Result<T>(Ok<T>, Error);` needs no preview features on net11.0. It is a union of types with implicit conversions from each case and exhaustive `switch` checking. Evaluate:
   - Whether a shared generic union can replace `OneOf<T0, T1>` and `OneOf<T0, T1, T2>` across operations, or whether each operation needs its own named union.
   - Equivalent replacements for `Match`, `Switch`, `AsT*`, `IsT*`, and `FromT*` APIs, and for the reflection-based construction in the validation behavior.
   - Ambiguous conversions when cases overlap, and generic type parameters as cases.
   - Generated unions lower to structs without record equality, and value-type cases are boxed.
   - Null and default values: `default` of a union holds null contents, and exhaustiveness applies to `switch` expressions. The skill recommends `null` arms over `_` so a newly added case still warns.
   - When a closed hierarchy (`closed class` / `closed record class`) or a custom hand-written `[Union]` type would fit better.

3. **System.Text.Json round-trips.** Determine how stable System.Text.Json serializes and deserializes unions, with both reflection and source-generated contexts, including trimming and AOT. Check whether the result round-trips every case, how it distinguishes cases with similar JSON shapes, and how it handles null, default, and malformed input. Compare against current behavior: `base-fast-endpoint.cs` writes the inner success value or problem details, and task 442 recorded that the contract JSON options had no OneOf converter. Use `tests/container-apps/web/web-contracts-tests/contract-serialization.cs` and `tests/container-apps/web/web-contracts-tests/types/shared-problem-details-serialization-tests.cs` as existing contract serialization references. Identify any change to the public wire format.

4. **OpenAPI `oneOf` output.** Determine what is needed to keep the task 442 behavior in `source/foundation/foundation-server/open-api-one-of.cs`, which is registered in `source/foundation/foundation-server/common-server-module.cs`. That behavior: no wrapper component schemas; a union that reaches a schema is published inline as `oneOf` over its arms; a contract operation publishes 200 as the bare `Response` in `application/json` and the problem arm as `SharedProblemDetails` under `application/problem+json` (normally `default`); a union without a problem arm, or with several success arms, keeps `oneOf`; unexpected shapes throw an explicit error. Include related transformers such as `open-api-binary-content.cs`, `open-api-problem-details.cs`, `open-api-description.cs`, `open-api-example.cs`, and `open-api-typed-id.cs` in the same directory, and the tests in `tests/container-apps/web/web-server-integration-tests/open-api-one-of-tests.cs`.

5. **Client and SPA impact.** Assess the C# client and mocks (`source/foundation/foundation-contracts/services/`, `source/container-apps/web/projects/web-spa/services/mocks/`) and SPA dispatch in `source/container-apps/web/projects/web-spa/features/base/api-handler.cs` and `default-api-handler.cs`, plus SPA state and Razor components that pattern-match results. Consider breaking changes for consumers of published packages and apps generated from the template, and whether errors continue to surface unchanged.

6. **MCP/CLI contract path (TimeWarp.Contracts).** `TimeWarp.Contracts` is consumed from `TimeWarpEngineering/timewarp-contracts` and pinned in `Directory.Packages.props`; it is referenced by `source/foundation/foundation-contracts/foundation-contracts.csproj`. HTTP, CLI, and MCP bind the same `[Operation]` contracts, whose result is `OneOf<Response, SharedProblemDetails>` (`skills/tw-web-api-contracts/references/neutral-operations.md`). CLI and MCP are derived by TimeWarp.Nuru. Determine what must change in `TimeWarp.Contracts` (which references `OneOf` itself and owns `SharedProblemDetails`; see `source/foundation/foundation-contracts/types/shared-problem-details-type-forward.cs`), in TimeWarp.Nuru, and in this repo. Check CLI output, MCP output schemas and error results, and `source/foundation/foundation-contracts-generators/contracts-collector.cs`. Also check the MCP discovery tools in `source/container-apps/web/platform/agent-discovery/mcp-tools-server.cs`, which read the OpenAPI document.

7. **Source generators and analyzers.** Assess `source/analyzers/timewarp-architecture-analyzers/generators/fast-endpoint-emitter.cs` (emits `using OneOf`), `source/analyzers/timewarp-architecture-analyzers/models/endpoint-metadata.cs`, `source/analyzers/timewarp-architecture-convention-analyzers/contract-agreement-analyzer.cs` (takes the response from the first `OneOf` type argument), and `source/foundation/foundation-contracts-generators/`, plus the external `TimeWarp.SourceGenerators` package. Determine how generators and analyzers should recognize C# 15 unions, which Roslyn version is required, and whether existing analyzer tests such as `tests/analyzers/timewarp-architecture-analyzers-tests/contract-agreement-test-fixture.cs` need changes.

8. **Migration path and multi-targeting.** Propose an incremental or single-step migration, including ordering across repositories, coexistence of old and new types during the transition, public API and versioning impact, documentation and skill updates, and when the `OneOf` package can be removed. As filed, root `Directory.Build.props` sets `<TargetFramework>net11.0</TargetFramework>` and `<LangVersion>latest</LangVersion>`, and `global.json` selects SDK 11.0.101. Task 387 originally multi-targeted `TimeWarp.Contracts` to net10.0 and net11.0; the current `timewarp-contracts` project `source/timewarp-contracts/timewarp-contracts.csproj` targets only net11.0 because TimeWarp.Mediator dropped net10.0. Recheck this state and evaluate any remaining or future net10.0 consumers. Per `tw-csharp-15`, `UnionAttribute` and `IUnion` ship in the .NET 11 runtime and the compiler does not synthesize them, so an older TFM must reference or define them. The skill also advises against `LangVersion=latest`; check whether it matters here.

9. **Go/no-go recommendation.** Weigh the benefits against compatibility, serialization, and multi-repository costs, and give a clear go or no-go recommendation with reasons.

### Deliverable

Write the analysis to `report/analysis.md` in this task folder, following the `tw-analysis-report` conventions (Executive Summary, Scope, Methodology, Findings, Recommendations, References). End with a go/no-go recommendation and, if go, proposed follow-up implementation tasks with their dependencies. No code changes; this task does not implement a migration.

## Checklist

- [ ] Inventory where OneOf is used in contracts and response handling.
- [ ] Assess whether C# 15 unions cover those cases, per `tw-csharp-15`.
- [ ] Assess System.Text.Json round-trips for unions and any wire-format change.
- [ ] Determine how to preserve the task 442 OpenAPI `oneOf` output.
- [ ] Assess client and SPA impact.
- [ ] Assess the MCP/CLI contract path through `TimeWarp.Contracts`.
- [ ] Assess source generators and analyzers.
- [ ] Describe the migration path and the effect of net10/net11 multi-targeting.
- [ ] Write `report/analysis.md` with a go/no-go recommendation and, if go, proposed follow-up implementation tasks.

## Session

- Created: 240127 (2027-01-01)

## Notes

Rough size on master at filing (`rg -c -i OneOf -g '!kanban/**' .`): 431 files and 1,289 matching lines outside `kanban/`. Of these, `source/` has 326 files (829 lines) and `tests/` has 97 files (431 lines). These counts include comments and OpenAPI `oneOf` mentions, so some lines are not actual `OneOf` package usage.
