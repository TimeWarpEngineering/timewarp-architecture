# Round 1 — merged findings
**Date:** 2026-12-15
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 1 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues

### M1 — Severity: bug — Status: wontfix
- File: source/container-apps/web/projects/web-server/program.cs:316
- Description: Violation. Removing `UseWebSockets` drops the WebSocket transport for every SignalR endpoint on this host, not only the deleted dictation socket. Trigger: a client negotiates the chat hub (`ChatHubConnection` at `source/container-apps/web/projects/web-spa/hubs/chat-hub-connection.cs:41`, default transports) or the Blazor circuit (default `BlazorSettings.RenderMode` is `InteractiveAuto` at `source/container-apps/web/projects/web-spa/configuration/blazor-settings.cs:17`, and `program.cs:346` maps interactive server). Impact: negotiate omits WebSockets, so those clients fall back to server-sent events or long polling. A client or proxy that only allows WebSockets cannot connect. The exclusion row at `web-server-open-api-excluded-routes.cs:53` still says the hub is "WebSocket, server-sent events, or long polling." The recorded Ask playwright run does not negotiate this hub, so `## Results` does not cover the deletion. Checked against ASP.NET Core `release/11.0` (the installed shared framework is 11.0.1): `HttpConnectionDispatcher.ServerHasWebSockets` is `features.Get<IHttpWebSocketFeature>() != null`, and `WriteNegotiatePayload` adds the WebSockets transport only when that is true; `WebSocketMiddleware.Invoke` is what sets `IHttpWebSocketFeature` whenever Kestrel has supplied an upgrade or extended-connect feature. `HubEndpointRouteBuilderExtensions.MapHub` only calls `MapConnections`. The framework's own Blazor test host still calls `app.UseWebSockets()` beside `AddInteractiveServerRenderMode`. No local build or test was run.
- Suggestion: Put `webApplication.UseWebSockets()` back between `UseRouting` and `UseRateLimiter`, and restore the pipeline comment. Leave the dictation route deleted. Recurrence: a test that `POST` negotiate on `ChatHubConstants.Route` lists `WebSockets` in `availableTransports`.
- Source: general
- Disposition notes: wontfix (implement-fix-2, 2026-12-15). The premise is wrong: SignalR adds the WebSocket middleware inside its own endpoints. Decompiled `Microsoft.AspNetCore.Http.Connections.dll` from the installed shared framework 11.0.1 (`ilspycmd -t Microsoft.AspNetCore.Builder.ConnectionEndpointRouteBuilderExtensions`): `MapConnections` builds the `<pattern>/negotiate` endpoint as `endpoints.CreateApplicationBuilder(); UseWebSockets(); Run(dispatcher.ExecuteNegotiateAsync)` and the `<pattern>` connection endpoint as `CreateApplicationBuilder(); UseWebSockets(); Run(dispatcher.ExecuteAsync)`. So `IHttpWebSocketFeature` is set on both the negotiate and connect requests for every hub, whatever the host pipeline holds. `MapHub<ChatHub>` and the Blazor circuit hub (`ComponentHub` through `MapHub`) both go through `MapConnections`, so negotiate still lists WebSockets for the chat hub and the InteractiveAuto circuit. The host-level `UseWebSockets` was only needed by the deleted raw dictation endpoint, which accepted the socket itself. The exclusion row text ("WebSocket, server-sent events, or long polling") stays true. No product change.

## Duplicates / conflicts

- One reviewer. Nothing to collapse.

## Evidence

Viewed `kanban/in-progress/617-remove-ask-dictation-and-the-x-ai-speech-to-text-relay/evidence/agent-ask.png` and `evidence/agent-ask-answer.png` as product pages.

`evidence/agent-ask.png`: the panel title is Akili and the subtitle is Akili conversation. That matches the empty-state greeting "Hi, I'm Akili — what can I help with?" and the host-target line under the header ("Deployment chat target: grok-4.7 at https://api.x.ai/v1. It overrides site and personal targets."). The composer sits at the bottom. Its lead row is Tag, the camera button, and the Ask first pill. The sliders control and the up-arrow send button sit on the right. There is no microphone button and no voice status line. The placeholder reads "Tell the app what you want. Type @ to reference a resource." The last starter card, Check approvals, is partly behind the pinned composer, which matches a scrolling body with a pinned footer. Title, placement, and copy agree.

`evidence/agent-ask-answer.png`: the same title and the same composer, still with no microphone. A user prompt is in the thread and an assistant turn has streamed. The assistant body is the test double's raw `page_context` JSON, including a visible `\u00B7` and run-together words. That shows a stream arrived. It is the fixture payload named in `evidence/readme.md`, and this diff does not change reply rendering. The composer copy and placement match the empty-state page.
