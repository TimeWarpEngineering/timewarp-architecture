# Task 628 work

## Goal (implementer restatement)

Two web-server integration tests fail in every generated app because they compare against values
`dotnet new` rewrites. Fix the cause, not the symptom:

- The served agent skills (`timewarp-identity`, `host-discovery`) and their `index.json` stop being
  static files under `web-spa/wwwroot/.well-known/agent-skills/`. The web server builds them from
  code: protocol text that is the same on every host lives once in TimeWarp.Identity; host facts
  (ceremony routes from the identity contracts' `[ApiRoute]`s, the app's scopes, the product name,
  links, the discovery surfaces) come from the app's own constants and contracts.
- The three URLs and their media types keep working. Build time or serve time is chosen and the
  reason recorded in the owning file's Design region.
- Every `index.json` digest is the sha256 of the bytes served at its URL, computed from those
  bytes. No digest literal is committed.
- A test fails when a route, scope, or surface named in a served skill is not in the app.
- The digest test reports every mismatched URL, not only the first.
- `Description_Attribute_Should_Reach_The_Document` derives the schema keys from the app's types.
- The generated-app tests are searched for other literals that generation rewrites; each is fixed
  or listed.

Acceptance: `./bin/dev build` clean; the edited test files pass; both tests pass in an app
generated with a name other than the template's.

## Results

The web server now builds the Agent Skills from code instead of serving static files whose
hard-coded sha256 digests went stale whenever `dotnet new` renamed the app. The protocol text that
every host shares (ES256, SPKI DER keys, DER signatures, key id rule, the two signed-data prefixes,
DPoP token rules, key custody, and the CLI and .NET clients) is written once in TimeWarp.Identity
(`AgentKeySkillProtocol`). The web server renders `timewarp-identity` and `host-discovery` around
it with the app's own facts: ceremony and related routes read from the contracts' `[ApiRoute]`s,
the scopes in `AgentScopes.All` (each needs a purpose, or rendering fails), the brand product
name, the discovery constants, `McpTools.All`, and the WebMCP route rows shared with
`/.well-known/webmcp.json`. The index digests are SHA-256 over the exact bytes each skill route
serves, computed at serve time; there is no digest literal left. The three URLs, media types, and
HEAD support are unchanged. A new drift test reads the served skills and fails on any route,
surface, or scope they name that the running host does not have. The digest test now reports
every mismatched URL. The OpenAPI typed-id test derives its schema keys from the response types,
so it passes in an app with a different namespace. Both formerly failing tests pass in a
generated app named `SmokeDefault`.

- Protocol text: `source/libraries/timewarp-identity/clients/agent-key/agent-key-skill-protocol.cs`.
- Renderer and routes: `source/container-apps/web/platform/agent-discovery/agent-skills-server.cs`
  (index, `ContractRoute`, GET and HEAD mapping; serve-time choice in its Design region),
  `time-warp-identity-skill-server.cs`, `host-discovery-skill-server.cs`.
- Removed: `web-spa/wwwroot/.well-known/agent-skills/` (both `SKILL.md` files and `index.json`).
- Wiring: `AgentDiscoveryEndpoints.Map` maps the skills; the search corpus and the MCP
  `agent_authentication` tool use the same render; `WebServerOpenApiExcludedRoutes` lists the new
  HEAD and skill rows; the shared OpenAPI row no longer says "Static".
- `WebMcpDiscoveryCatalog.AgentToolRouteTemplates` extracts the route-row filter that
  `/.well-known/webmcp.json` already used, so the skill and the document share one source.
- Tests: `agent-readiness-tests.cs` (digest test collects every mismatch; HEAD covers the three
  skill URLs), new `agent-readiness-skills-tests.cs` (index lists every served skill; drift test),
  `open-api-typed-id-tests.cs` (`SchemaKey(typeof(...))`; the feedback response is under
  `#if postgres` because the feedback feature ships only with postgres),
  `open-api-discovery-coverage-tests.cs` (renders the skill instead of reading the deleted file),
  `navigation-destinations-tests.cs` (drops the deleted static skill from the WebMCP citation
  check; the generated skill takes its routes from the same catalog rows).
- `markdown-content-negotiation-tests.cs`: the served host-discovery skill must name every WebMCP
  route row the host's catalog publishes, instead of the literal `/Feedback` and `/Settings`. The
  old static file named `/Feedback` in every variant; the generated skill names it only when the
  feedback feature ships (postgres on), which the matrix run caught in SmokeNoPostgres.

### How to validate

Gates run on this tree:

- `./bin/dev build` — PASS, 0 errors, 0 warnings.
- `./bin/dev test <files>` (one call) — PASS:
  - `tests/container-apps/web/web-server-integration-tests/agent-readiness-tests.cs` — passed (28 tests in the class)
  - `tests/container-apps/web/web-server-integration-tests/agent-readiness-skills-tests.cs` — passed (same partial class)
  - `tests/container-apps/web/web-server-integration-tests/open-api-typed-id-tests.cs` — passed
  - `tests/container-apps/web/web-server-integration-tests/open-api-discovery-coverage-tests.cs` — passed
  - `tests/container-apps/web/web-server-integration-tests/open-api-served-route-coverage-tests.cs` — passed (covers the new routes)
  - `tests/container-apps/web/web-spa-integration-tests/features/application/navigation-destinations-tests.cs` — passed
  - `source/container-apps/web/platform/agent-discovery/markdown-content-negotiation-tests.cs` — passed (runfile)
  - `source/container-apps/web/platform/agent-discovery/mcp-endpoint-tests.cs` — passed (runfile)
  - `source/container-apps/web/platform/agent-discovery/agent-site-search-tests.cs` — passed (runfile)
- Drift test mutation check: adding `` `/api/no-such-route` `` and `` `bogus:scope` `` to the
  host-discovery render made `Agent_Skills_Should_Name_Only_Routes_And_Scopes_The_Host_Has` fail
  naming both; reverted.
- `./bin/dev template-smoke` (SmokeDefault) — SUCCEEDED.
- `./bin/dev template-smoke --matrix` — 6 of 8 variants passed (SmokeDefault, SmokeNoWeb,
  SmokeNoGrpc, SmokeNoYarp, SmokeNoApiNoGrpc, SmokeWebOnly). SmokeNoPostgres failed on
  `WebMcpDiscovery_Should_BeReadableWithoutJavaScript` (`/Feedback` expected in the skill); fixed
  in `markdown-content-negotiation-tests.cs`, then `./bin/dev template-smoke --variant
  SmokeNoPostgres` SUCCEEDED. SmokeNoApi failed to build: pre-existing, see Notes.
- After that fix: `./bin/dev build` PASS (0 warnings), and
  `./bin/dev test source/container-apps/web/platform/agent-discovery/markdown-content-negotiation-tests.cs` — passed (runfile).
- Generated app `artifacts/template-smoke/work/SmokeDefault` (namespace `SmokeDefault`): ran the
  built `web-server-integration-tests.dll --filter-class AgentReadiness_.WebServer_Given_` — 28/28
  passed (includes `Agent_Skill_Digests_Should_Match_The_Served_Bytes` and the drift test), and
  `--filter-class OpenApiTypedId_.Document_Given_` — 5/5 passed (includes
  `Description_Attribute_Should_Reach_The_Document`).

Smoke: `./bin/dev test tests/container-apps/web/web-server-integration-tests/agent-readiness-tests.cs tests/container-apps/web/web-server-integration-tests/open-api-typed-id-tests.cs`.
Expect: both classes pass. `curl -sk https://localhost:63611/.well-known/agent-skills/index.json`
on `dev run` lists two skills whose digests equal `sha256sum` of the two `SKILL.md` URLs.

### Review disposition

Round 1, roster general, effort 3. Counts: bug 0, suggestion 0, nit 0 (all open/fixed/wontfix zero). Disposition: **clean**. No wontfix and no escalation.

- Framework: `review/review-framework.md`
- Merged: `review/round-1/merged.md`
- Disposition: `review/disposition.md`

## Review

- Round 1: Done

## Notes

- `dev test` inside the generated app under `artifacts/template-smoke/work/SmokeDefault` aborted
  the test host at startup (`PAL_SEHException`, exit 134, "did not connect to the controller's
  named pipe", zero tests ran) for both classes. Running the same built test assembly directly
  with `--filter-class` passed, so the abort is in the `dotnet test` controller handshake, not in
  the tests. The very long work path is a guess at the cause; it was not investigated.
- Rewritten-literal search (`TimeWarp.Architecture`, `TimeWarpArchitecture`,
  `timewarp-architecture`, `UserSecretsId`) over `tests/common`, `tests/container-apps`, and the
  co-located `source/container-apps/**/*-tests.cs`: the only form generation does not rewrite is the
  concatenated `TimeWarpArchitecture…` OpenAPI key, now derived. Dotted `TimeWarp.Architecture`
  literals and the kebab `timewarp-architecture` (and `.slnx`) are rewritten in the test and in the
  product file alike, so they still agree. `UserSecretsId` comparisons go through
  `AiChatDefaults.UserSecretsId`, the constant the product uses.
- The skill text now lists every agent scope (`AgentScopes.All`), including the four feedback
  scopes the static file left out, and names the template repository for the agent CLI, which
  `template.json` excludes from generated apps.
- **Pre-existing, not this task:** `./bin/dev template-smoke --matrix` fails SmokeNoApi (api off,
  grpc on) at build: `aspire-app-host/ingress-resource.cs(345)` CS0103 `appHostProjects` does not
  exist in the current context. The grpc route at that line uses `appHostProjects` outside the
  `#if api` region that brings it into scope. This branch does not touch
  `source/container-apps/aspire`, and `origin/master` has the same file. It needs its own task.

## Checklist additions

- The last checklist item is left unticked: the matrix is red on SmokeNoApi for the pre-existing
  aspire build error above, and the generated-app tests were run for the two named classes in
  SmokeDefault (see How to validate), not through `--app-tests` for every variant.
- Follow-up: file a task for the SmokeNoApi `appHostProjects` build error in
  `source/container-apps/aspire/projects/aspire-app-host/ingress-resource.cs`.

## Spec corrections

- Checklist line: "`./bin/dev build`, both test files, and `./bin/dev template-smoke --matrix`
  with generated-app tests." Change: run the matrix without `--app-tests`, and prove the two tests
  in a generated app by running their classes in SmokeDefault. `--app-tests` runs every generated
  test project in every variant (Playwright included), which includes the failures the task's
  Notes put out of scope. The goal line ("both tests pass in a generated app with a name other
  than the template's") is unchanged and is what was run.

## Learnings

- Misread: `## Goal (implementer restatement)` sets acceptance to a clean build, the edited test files, and both tests in one generated app whose name is not the template's. That matches the Requirements proof sentence. It drops the checklist's last item, `./bin/dev template-smoke --matrix` with generated-app tests. The implementer later recorded the same narrowing under Spec corrections (matrix without `--app-tests`, the two classes in SmokeDefault). The checklist item stays unticked. Not a product defect.

## Session

- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 2367b704-3433-44fb-af46-bc5487823ac9, max-turns 500, Done — 2026-12-17T04:24:37Z
- Review oracle: general, effort 3, round 1, disposition clean — 2026-12-17. Paths under `review/`.
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a28240-a883-7e20-8a0c-f59768cf3b0f, max-turns 200, artifacts general.md, merged.md, disposition.md — 2026-12-17T04:41:28Z
- Installed ganda changed during this walk: was 12288 bytes 2a6223180b7ec2a9f55bf3e6899b9ff1afccd379be7a4efc3e928a45debdb551; now 12288 bytes 3a335ed2a62ed4c5218efe1c23dae9092f7ba52fb1b7b90d282d321c784ecc3e
