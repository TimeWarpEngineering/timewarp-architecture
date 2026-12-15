# Round 2 — general
**Date:** 2026-12-15
**Scope reviewed:** Delta since round 1. `eb1e9c292` and `79aacede1` change only this kitchen (M1 marked wontfix). Product files are unchanged since `4096172a6`, the commit the recorded gates cover. Rubric: `tw-review-standards` Evidence policy and Review rubric.

## Summary

Round 1's M1 said removing the host `UseWebSockets` drops WebSockets from the chat hub and the InteractiveAuto circuit. The fix pass changed no product code and marked M1 wontfix. That premise does not hold on ASP.NET Core 11.0.1: `MapHub` calls `MapConnections`, and `MapConnections` calls `UseWebSockets()` on the negotiate pipeline and on the connection pipeline before the dispatcher runs. The removed host call's comment named only the deleted dictation socket. The Goal restatement matches the task. No new defect on this delta. Gates were not re-run; the recorded `## Results` still cover the product tree.

## Issues

### M1 — Severity: bug — Status: wontfix
- File: source/container-apps/web/projects/web-server/program.cs:316
- Description: Re-checked. Not a Violation. Trigger round 1 named: a client negotiates the chat hub or the Blazor circuit. On tag v11.0.1, `HubEndpointRouteBuilderExtensions.MapHub` calls `endpoints.MapConnections`, and `ConnectionEndpointRouteBuilderExtensions.MapConnections` builds `<pattern>/negotiate` as `CreateApplicationBuilder(); UseWebSockets(); Run(dispatcher.ExecuteNegotiateAsync)` and `<pattern>` as `CreateApplicationBuilder(); UseWebSockets(); Run(dispatcher.ExecuteAsync)`. `WebSocketMiddleware.Invoke` sets `IHttpWebSocketFeature` when the server supplied an upgrade or extended-connect feature, then calls next, so negotiate still sees the feature. `program.cs` maps `ChatHub` with `MapHub` (line 358) and maps interactive server (line 346). The deleted comment said the host call was for the dictation socket (task 505). No other `UseWebSockets` remains under `source/`. The remaining WebSocket type is an outbound `ClientWebSocket` in TimeWarp.402, which does not use this middleware. The exclusion row at `web-server-open-api-excluded-routes.cs:53` stays true. Checked by reading those framework files at tag v11.0.1. No local build or test was run.
- Suggestion: Leave the host call deleted.
- Status: wontfix

No new issues. The restatement matches the original task (mic gone, transcription route and exclusion row gone, speech names gone from `source/`, `tests/`, and `skills/`, chat kept, no speech-only package removed). No misread.
