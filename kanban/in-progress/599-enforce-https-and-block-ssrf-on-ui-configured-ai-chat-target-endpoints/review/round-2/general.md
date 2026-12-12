# Round 2 — general
**Date:** 2026-12-12
**Scope reviewed:** fix delta `af0766f65..HEAD` (cd4db203d plus the kanban land 0397fe9c7): `chat-target-outbound-server.cs`, `chat-target-outbound-address-application.cs`, `ai-chat-registration-server.cs`, `ai-chat-upstream-server.cs`, `chat-target-outbound-address-tests.cs`, `chat-target-outbound-tests.cs`, and the task.md `## Results` fix-pass record.

## Summary

The fix pass covers all five round-1 findings, and the code matches what each disposition note says. `ChatTargetOutbound.Register` owns the named client. It sets `HttpClient.Timeout` to infinite, uses the SSRF handler as the primary handler, and in `ConfigureAdditionalHttpMessageHandlers` removes the Aspire `ResilienceHandler` and the service-discovery `ResolvingHttpDelegatingHandler`, both matched by type name. That follows the `entra-tenant-resolver.cs` precedent. The test registers real `AddStandardResilienceHandler` and `AddServiceDiscovery` client defaults with a control client, so the removal is shown against the actual handler chain. The probe keeps its own `CancelAfter(Budget)`. The completion path falls back to the System.ClientModel pipeline `NetworkTimeout`, so the infinite `HttpClient.Timeout` leaves both deadlines in place, as the Design region says. `UseProxy = false` and `NoDelay = true` are in the handler and are asserted. The classifier now blocks `240.0.0.0/4` and, as whole prefixes, the IPv6 forms that carry an IPv4 address. The public IPv6 test inputs (`2001:4860:4860::8888`, `2606:4700:4700::1111`) are outside `2001::/32`, so the Teredo prefix does not block real providers. The no-resolver fallback in `AiChatUpstream` labels a host key `Host` with `AiByokMode.Allow`, the same mode the old fallback used.

The recorded gates cover the delta: build PASS with 0 warnings, and the four touched or affected test files pass. One registration test failed first because its fixture was missing `IConfiguration`. The fix was test-only, and the rerun passed. That is a fixture fix and does not weaken the test.

No new issues.

## Issues

None.
