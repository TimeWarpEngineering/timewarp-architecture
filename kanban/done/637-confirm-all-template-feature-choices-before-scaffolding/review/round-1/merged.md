# Round 1 — merged findings
**Date:** 2026-12-18
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 1 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues

### M1 — Severity: bug — Status: open
- File: skills/tw-architecture-start/SKILL.md:86
- Description: Violation. The flag table tells the person that YARP sends every `/api/*` path to the api container, and that everything else goes to web-server. Trigger: the agent explains `--api` or `--yarp` from the table (the api row at line 84 says the same `/api/*` route). Impact: web-server owns the hosted product API. `ingress-resource.cs` adds `/api/{**catch-all}` to the api app only inside `#if api` (line 361), then sends each `WebServerApiRoutePrefixes` prefix (`api/identity`, `api/settings`, `api/admin`, and the rest of `goldens/ingress/WebServerApiRoutePrefixes.g.cs`) plus exact `/api` and `/api/health` to web-server (lines 369–375), which outrank that catch-all. `/grpc/{**catch-all}` does go to grpc (`IngressPaths.GrpcPathPrefix` is `/grpc`, line 382). The pathless route to web-server (line 386) is the Blazor catch-all, not "everything that is not `/api` or `/grpc`". The same cell says that with YARP off the published web-server is the public edge; `program.cs` calls `PublishAsContainerAppsEdge` only when yarp is off and web is on (lines 92–97). The task required these includes and dependencies to be checked against the template sources. The work-log note repeats the same `/api/*` sentence and is not a source for the table.
- Suggestion: Rewrite the api dependency and the yarp Includes cell from the ingress routes: `/grpc/*` to grpc; web-hosted `/api/<segment>/*`, `/api`, and `/api/health` to web-server; the remaining `/api/*` catch-all to the api app; other paths to web-server. Say the published web-server is the Container Apps edge only when yarp is off and web is on. Recurrence: extend `Skill_Given_.Text_Should_StateTheBootstrapFlow` so the skill must state that web-server owns the hosted `/api/<segment>` routes, and must not say that `/api/*` routes to the api app.
- Source: general
- Disposition notes:

## Duplicates / conflicts

- One reviewer. The api-row sentence and the yarp-row sentence are the same wrong route, so they are one finding.

## Evidence

No screenshots were listed for this review. None were viewed.
