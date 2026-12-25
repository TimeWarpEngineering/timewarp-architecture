# RR-hosts-01 by grok-4.7 (reviewer-grok)

I'll judge only RR-hosts-01 against the review standard, the finding, and the cited code. Reading those sources first.

The finding claims every factory HTTP client retries failed writes. I'll check the handler defaults, which clients get them, and whether a retried write can actually run twice.

RR-hosts-01 Uphold

The default factory pipeline retries unsafe writes. `AddServiceDefaults` calls `ConfigureHttpClientDefaults` and `AddStandardResilienceHandler()` with no options (`service-defaults-extensions.cs:62-67`). Microsoft.Extensions.Http.Resilience 11.1.0 treats 408, 429, and status 500 and above, plus `HttpRequestException` and `TimeoutRejectedException`, as transient, and the predicate does not look at the method. `DisableForUnsafeHttpMethods` exists to turn retries off for POST, PATCH, PUT, DELETE, and CONNECT, and nothing in this repo calls it. Polly's default `MaxRetryAttempts` is 3, so a fast 500 is four sends. That matches the scratch result `POST answered 500: attempts=4`. The per-attempt timeout is 10 seconds, and that timeout is one of the transient outcomes, so a write that passes the attempt timeout is sent again.

web-server's named self-call client is built by that factory (`web-server-http-clients.cs:36-44`). While InteractiveAuto is still interactive server, `RoleState.CreateRole` posts through `IWebServerApiService`. `CreateRole.Handler` calls `Role.Create`, which mints a new id, then `AddAsync`. The contract's Design region says a retried create makes a second role, and the store only rejects a duplicate id. `SubmitFeedback` likewise calls `FeedbackItem.File` and `AddAsync` on every request. `UpdateAssistantEnabled` is an `ICommand` whose Design region says a successful write advances `Version`, so a second send of the same body conflicts. Those are produced paths: a 408, 429, or 5xx after the handler has committed, or an attempt timeout while the first request is still running.

The finding already names the real opt-outs. `entra-tenant-discovery` and `chat-target-outbound` remove `ResilienceHandler` by type name. A file upload is `StreamContent` (`http-api-service.cs`), and the standard pipeline resends the same request message, so that body is not replayed. Browser factory clients never call `AddServiceDefaults`, so they are outside this pipeline. `json-rpc-evm-receipt-reader.cs` still gets the handler; its "No retries" line means the reader itself does not loop.

`options.Retry.DisableForUnsafeHttpMethods()` on the standard handler is the matching fix. The chat and Entra removals stay necessary for the 10-second attempt timeout and, for chat, service discovery. The call site has to suppress `EXTEXP0001`, because that extension is marked experimental and this repo builds with warnings as errors. A test that posts a failing request through a client built with `AddServiceDefaults` and expects one send matches the recurrence.

Status: complete
