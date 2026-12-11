# Generate MCP tools from Operation contracts

## Description

Task 575-006 shipped a live, anonymous, read-only Streamable-HTTP MCP server at `POST /mcp` on web-server with three hand-written discovery tools (`McpTools.All` in `mcp-tools-server.cs`, dispatch in `mcp-endpoint-server.cs`). Its Notes named a follow-on: generate MCP tools from `[Operation]`-annotated contracts (`TimeWarp.Contracts.OperationAttribute`).

Scope decision (Steven, 2026-12-11; see archived 575-005 `## Declined`): MCP is the discovery and teaching channel, not a second copy of the API. An agent with a shell performs the agent-key ceremony and calls the public REST API (OpenAPI) directly with its bearer token. So this task generates MCP tools only for anonymous operations, and adds one tool that teaches the ceremony. Authenticated operations are not exposed as MCP tools, and no tool takes a bearer token as an argument.

## Requirements

- A source generator (or an extension of the existing contract generators) emits one MCP tool per `[Operation]` contract that is anonymous (no `[EndpointAuthorize]`) and opts in: name, description, and JSON input schema from the request type; `tools/call` dispatches through TimeWarp.Mediator and maps `OneOf<Response, SharedProblemDetails>` to an MCP result or tool error.
- Opt-in is explicit on the contract (decide the shape: an `[Operation]` property or a separate attribute) and recorded in a Design region. A build error (analyzer or generator diagnostic) refuses opt-in on a contract that requires authorization.
- x402: an anonymous operation that documents a 402 returns the x402 payment requirement as an MCP tool error carrying the payload.
- Add a hand-written `agent_authentication` tool (name may change) that returns the ceremony: the `auth.md` content or a summary of it, the `timewarp-identity` skill URL, the register and token endpoints, the OpenAPI document URL, and a statement that authenticated calls go to the REST API with `Authorization: Bearer <token>`, not through MCP.
- Generated and hand-written tools stay in one list, so `tools/list`, the generated server card (`/.well-known/mcp/server-card.json`, `/.well-known/mcp.json`), and the ARD catalog stay one source.
- `tw-web-api-contracts` documents the MCP binding and the anonymous-only rule; `auth.md` and `llms.txt` say authenticated work uses REST after the ceremony.

## Acceptance criteria

- [ ] At least one existing anonymous read operation is exposed as a generated MCP tool; `tools/list` and the server card list it.
- [ ] Opting in an authorized contract fails the build with a diagnostic that names the fix.
- [ ] The ceremony tool returns the register, token, skill, and OpenAPI URLs as absolute links.
- [ ] A 402 operation, if any anonymous one is exposed, returns the x402 requirement through MCP.
- [ ] Tests cover list, call, the authorized-opt-in diagnostic, and the ceremony tool; `./bin/dev build`, targeted tests, `dev lint-skills`, and `dev template-smoke` are green.

## Declined (2026-12-11)

Archived (Steven). Anonymous MCP tools give an agent nothing a URL to `auth.md` does not; MCP is kept for distribution (server card discovery, registries, the agent-readiness scan), and 575-006's three hand-written tools already cover that. Generating tools from `[Operation]` contracts waits until an agent needs an operation through MCP rather than REST. The ceremony-explainer tool moved to task 604.
