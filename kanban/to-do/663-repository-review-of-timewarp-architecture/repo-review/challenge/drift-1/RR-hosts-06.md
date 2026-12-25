# RR-hosts-06 by grok-4.7 (reviewer-grok)

I'll judge only RR-hosts-06 against the review standard, the finding, and the cited code. Reading those sources first.

The claim hinges on what an unhandled throw actually returns. I'll read the host pipeline and FastEndpoints' default exception path.

RR-hosts-06 Uphold

The claim holds. Outside Development, an exception that leaves the pipeline and starts no response is HTTP 500 with an empty body and no trace id.

`program.cs:300-308` calls `CommonServerModule.ConfigureMiddleware` (empty at `common-server-module.cs:110`), then `UseDeveloperExceptionPage` only when `IsDevelopment()`. A search of this tree finds no `UseExceptionHandler`, `AddProblemDetails`, `IExceptionHandler`, or `UseStatusCodePages`. `RoleResolutionFailureMiddleware` catches only `RoleResolutionFailedException` and writes 503 with no body. FastEndpoints 9.0.0 captures a handler exception, runs post-processors, and rethrows unless one calls `MarkExceptionAsHandled`. Nothing here does. `DontCatchExceptions` applies only to validation failures. `HttpClient.SendAsync` connection failures in `http-facilitator-client.cs:84-86` and `InsufficientCreditException` from `DebitAsync` (`metered-capability-gate.cs:82-84`) are not caught by `InvokeMeteredCapability` or `PaymentGate`. The duplicate-member read in `mcp-endpoint-server.cs:130` is outside the `JsonException` catch. Those throws reach the server. ASP.NET Core's server, when it catches an exception before headers are sent, returns 500 with no body. After headers are sent it closes the connection. The cited throws happen before a body is written.

Returned `SharedProblemDetails` are a different path. `BaseFastEndpoint` writes `application/problem+json` for that arm, and validation returns the same shape instead of throwing. The empty 500 is the escaped exception. `HttpApiService` then fails to read a problem body and synthesizes "Unhandled Error" (`http-api-service.cs:190-217`). No response header carries a trace id.

`api-server` never calls `UseDeveloperExceptionPage`, so the same empty 500 happens there in Development too. That widens the trigger. It does not remove it. A browser `Accept: text/html` is not a counterexample to the current behavior.

The remedy works. Parameterless `UseExceptionHandler()` throws at startup unless `AddProblemDetails()` registered `IProblemDetailsService`. With both, the middleware writes `application/problem+json` and `DefaultProblemDetailsWriter` sets `extensions.traceId` when `Accept` is empty, JSON, or `*/*`. `HttpApiService` sends no `Accept`, and `SharedProblemDetails` keeps `traceId` in its extension dictionary. Both FastEndpoints hosts call `CommonServerModule.ConfigureServices` and `ConfigureMiddleware`. On web-server that middleware is outside the developer page, so Development still shows the detailed page. `text/html`-only requests stay an empty 500 after the change, because the writer refuses that `Accept`. The in-repo API client does not send that header.

Status: complete
