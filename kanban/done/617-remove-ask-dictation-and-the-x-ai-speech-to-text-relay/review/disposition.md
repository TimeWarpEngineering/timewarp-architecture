# Disposition — task 617

**Date:** 2026-12-15
**Outcome:** accepted-exceptions
**Rounds:** 2
**Final open count:** 0

## Summary

Round 1 raised M1: deleting the host `UseWebSockets` would drop WebSockets from the chat hub and the InteractiveAuto circuit. Round 2 re-read that claim against ASP.NET Core 11.0.1. `MapHub` calls `MapConnections`, which calls `UseWebSockets()` on the negotiate pipeline and the connection pipeline. The host call existed for the deleted dictation socket. M1 stays wontfix. No new findings. The product tree is unchanged since the recorded gates.

## Exception log (if accepted-exceptions)

| ID | Severity | Rationale | Decided by |
|----|----------|-----------|------------|
| M1 | bug | Host `UseWebSockets` is not what offers WebSockets on SignalR hubs. Tag v11.0.1 `MapConnections` adds that middleware inside the negotiate and connection endpoint pipelines. Only the deleted dictation socket needed the host call. | implement-fix-2, confirmed by review round 2 |

## Escalations

- None.
