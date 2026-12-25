# RR-hosts-09 by grok-4.7 (reviewer-grok)

I'll judge only RR-hosts-09 against the review standard, the finding's evidence, and the cited code on master.

The finding claims the published server package hard-codes this app's routes. I'll read the cited sources and how those routes are actually owned.

RR-hosts-09 Revise

The published package does hardcode this web app's discovery paths, and only when a host opts in. The written trigger, the Design citation, the `/api/tip` claim, the contracts location, and the remedy do not hold.

`TimeWarp.Foundation.Server` is packable (`source/foundation/Directory.Build.props:27`, `foundation-server.csproj:3`). `.template.config/template.json` excludes `source/foundation/**`, so a generated app cannot edit it. `OpenApiDiscoveryCoverage.SharedRoutes` (`open-api-discovery-coverage.cs:60-67`) names `GET /.well-known/mcp/server-card.json`, `/.well-known/mcp.json`, `/.well-known/agent-skills/index.json`, `/.well-known/agent-card.json`, `/.well-known/agent.json`, and `/.well-known/webmcp.json`. `Register` runs only when `documentPublicWebRoutes` is true (`common-server-module.cs:178-180`). Web-server is the only product caller and passes true (`web-server/program.cs:284`). Api-server calls `AddOpenApi` without the flag (`api-server/program.cs:123-130`).

`TipPath` (`open-api-discovery-coverage.cs:47`) is the copy source for the `GET`/`POST /api` alias. The class does not add `/api/tip`. FastEndpoints publishes that operation from the web contracts. If it is absent, `NoteCanonicalTip` returns and `AddTipAlias` still inserts `/api` with a fallback description (`:198-201`, `:223-227`). `ingress-paths.cs:35` is `TipDiscoveryAliasPath = "/api"` on `TimeWarp.Foundation.Contracts`. Ingress and the document both read that constant. It is not a route list inside the server package.

`common-server-module.cs:65-66` is the `configureOpenApi` hook for payment 402/503 responses. The same Design region says the flag adds `GET /api/health`, the `/api` tip alias, and the `/.well-known` list (`:56-59`, `:74-76`). `web-server-open-api-excluded-routes.cs:12-19` records the same split: those GET rows stay in the package, and the host list holds the other methods. This repo maps the documents (`program.cs:338-346`, `TipDiscoveryAlias` at `:314`, `MapHealthChecks` at `:357`). `WebServer_Given_.Every_Served_Route_Should_Be_An_Operation_Or_Listed` fails only when a served route is missing from the document (`open-api-served-route-coverage-tests.cs:72-84`). No template symbol removes tip, MCP, A2A, skills, or WebMCP. A generated app that deletes one and leaves the flag on is a constructed setup. The document this host serves matches today.

`excludedWebRoutes` is appended to `SharedRoutes` and only fills the exclusion note and `x-timewarp-excluded-routes` (`open-api-discovery-coverage.cs:89-92`, `:243-277`). It does not replace `AddHealth` or `AddTipAlias`.

Corrected claim: Opportunity. With `documentPublicWebRoutes`, `TimeWarp.Foundation.Server` hardcodes this app's discovery GET paths and synthesizes `GET /api/health` and `GET`/`POST /api`.

Trigger (constructed for a stripped app). The produced fact is the split: those literals live in the packable assembly, and the host that maps the routes keeps the other methods in `WebServerOpenApiExcludedRoutes`. No template flag removes the features. Api-server does not opt in.

Impact. Changing one of the duplicated well-known strings, or the `/api/tip` copy source, is a foundation-server release. The served-route walk does not fail a listed path or a synthetic `/api` or `/api/health` operation that the host no longer maps. `IngressPaths.TipDiscoveryAliasPath` stays in the contracts package because ingress reads it.

Fix. Move the well-known GET rows into `WebServerOpenApiExcludedRoutes`. Move `AddHealth` and `AddTipAlias`, including the `/api/tip` copy, to a host transformer on `configureOpenApi`. Leave `Register` as the combiner, with an empty shared list.

Recurrence. Extend `WebServer_Given_` so an excluded path, `/api`, or `/api/health` that the host does not map fails the test.

ORACLE_RESULT: Done

Status: complete
