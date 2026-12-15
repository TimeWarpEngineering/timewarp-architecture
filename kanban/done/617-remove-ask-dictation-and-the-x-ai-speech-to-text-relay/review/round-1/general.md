# Round 1 — general
**Date:** 2026-12-15
**Scope reviewed:** branch `task/617-remove-ask-dictation-and-the-x-ai-speech-to-text` vs `master`, plus call sites the deletion reaches (chat hub, Blazor circuit, Ask composer). Rubric: `tw-review-standards` Evidence policy and Review rubric.

## Summary

Ask dictation is gone: the composer has no mic button, the transcription route and its OpenAPI rows are gone, and the speech-name grep over `source/`, `tests/`, and `skills/` is empty. Chat send and stream still show in the recorded screenshots, and the recorded build and named tests pass. One deletion is not speech-only. `UseWebSockets` is what lets the chat hub and the default InteractiveAuto circuit negotiate a WebSocket. `MapHub` does not register that middleware.

## Issues

### Issue 1 — Severity: bug
- File: source/container-apps/web/projects/web-server/program.cs:316
- Description: Violation. Removing `UseWebSockets` drops the WebSocket transport for every SignalR endpoint on this host, not only the deleted dictation socket. Trigger: a client negotiates the chat hub (`ChatHubConnection` at `source/container-apps/web/projects/web-spa/hubs/chat-hub-connection.cs:41`, default transports) or the Blazor circuit (default `BlazorSettings.RenderMode` is `InteractiveAuto` at `source/container-apps/web/projects/web-spa/configuration/blazor-settings.cs:17`, and `program.cs:346` maps interactive server). Impact: negotiate omits WebSockets, so those clients fall back to server-sent events or long polling. A client or proxy that only allows WebSockets cannot connect. The exclusion row at `web-server-open-api-excluded-routes.cs:53` still says the hub is "WebSocket, server-sent events, or long polling." The recorded Ask playwright run does not negotiate this hub, so `## Results` does not cover the deletion. Checked against ASP.NET Core `release/11.0` (the installed shared framework is 11.0.1): `HttpConnectionDispatcher.ServerHasWebSockets` is `features.Get<IHttpWebSocketFeature>() != null`, and `WriteNegotiatePayload` adds the WebSockets transport only when that is true; `WebSocketMiddleware.Invoke` is what sets `IHttpWebSocketFeature` whenever Kestrel has supplied an upgrade or extended-connect feature. `HubEndpointRouteBuilderExtensions.MapHub` only calls `MapConnections`. The framework's own Blazor test host still calls `app.UseWebSockets()` beside `AddInteractiveServerRenderMode`. No local build or test was run.
- Suggestion: Put `webApplication.UseWebSockets()` back between `UseRouting` and `UseRateLimiter`, and restore the pipeline comment. Leave the dictation route deleted. Recurrence: a test that `POST` negotiate on `ChatHubConstants.Route` lists `WebSockets` in `availableTransports`.
- Status: open
