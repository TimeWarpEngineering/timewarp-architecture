# Round 2 — merged findings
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
- Description: Re-checked. Not a Violation. Trigger round 1 named: a client negotiates the chat hub or the Blazor circuit. On tag v11.0.1, `HubEndpointRouteBuilderExtensions.MapHub` calls `endpoints.MapConnections`, and `ConnectionEndpointRouteBuilderExtensions.MapConnections` builds `<pattern>/negotiate` as `CreateApplicationBuilder(); UseWebSockets(); Run(dispatcher.ExecuteNegotiateAsync)` and `<pattern>` as `CreateApplicationBuilder(); UseWebSockets(); Run(dispatcher.ExecuteAsync)`. `WebSocketMiddleware.Invoke` sets `IHttpWebSocketFeature` when the server supplied an upgrade or extended-connect feature, then calls next, so negotiate still sees the feature. `program.cs` maps `ChatHub` with `MapHub` (line 358) and maps interactive server (line 346). The deleted comment said the host call was for the dictation socket (task 505). No other `UseWebSockets` remains under `source/`. The remaining WebSocket type is an outbound `ClientWebSocket` in TimeWarp.402, which does not use this middleware. The exclusion row at `web-server-open-api-excluded-routes.cs:53` stays true. Checked by reading those framework files at tag v11.0.1. No local build or test was run.
- Suggestion: Leave the host call deleted.
- Source: general
- Disposition notes: wontfix stands (review round 2, 2026-12-15). The fix pass changed no product code. The v11.0.1 sources above confirm SignalR registers `UseWebSockets` on the hub negotiate and connection endpoints, so removing the host middleware does not drop that transport. Decided by implement-fix-2; confirmed by this round.

## Resolved prior

- M1 carried from round 1. Status stays wontfix. No new ids.

## Duplicates / conflicts

- One reviewer. Nothing to collapse.

## Evidence

Viewed `kanban/in-progress/617-remove-ask-dictation-and-the-x-ai-speech-to-text-relay/evidence/agent-ask.png` as a product page.

`evidence/agent-ask.png`: the header title is Akili and the conversation name beside it is Akili conversation. That matches the empty-state greeting "Hi, I'm Akili — what can I help with?" (`AgentAsk.razor` builds the greeting from `AssistantName`, default Akili). The line under the header, "Deployment chat target: grok-4.7 at https://api.x.ai/v1. It overrides site and personal targets.", is the deployment-target notice the Design region places there. The body is the dotted empty state: orbs, greeting, tagline, and the starter cards. The composer is pinned at the bottom. Its lead row is Tag, the camera button, and the Ask first pill. The sliders control and the up-arrow send button sit on the right. There is no microphone button and no voice status line. The placeholder is "Tell the app what you want. Type @ to reference a resource.", the `AskPlaceholder` constant. The last starter card, Check approvals, sits partly behind that pinned composer, which is the scrolling body and pinned footer the Design region describes. Title, placement, and copy agree. The copy does not offer voice input.
