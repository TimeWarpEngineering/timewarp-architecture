# Generate MCP tools from Operation contracts

## Description

Task 575-006 shipped a live, anonymous, read-only Streamable-HTTP MCP server at `POST /mcp` on web-server with three hand-written discovery tools (`McpTools.All` in `mcp-tools-server.cs`, dispatch in `mcp-endpoint-server.cs`). Its Notes named this follow-on: generate MCP tools directly from `[Operation]`-annotated contracts (`TimeWarp.Contracts.OperationAttribute`), so one contract binds to HTTP, CLI, and MCP as `tw-web-api-contracts` describes.

## Requirements

- A source generator (or extension of the existing contract generators) emits one MCP tool per `[Operation]` contract that opts in: name, description, and JSON input schema from the contract request type; `tools/call` dispatches through TimeWarp.Mediator and maps `OneOf<Response, SharedProblemDetails>` to an MCP result or tool error.
- Generated tools join the existing list, so `tools/list`, the generated server card (`/.well-known/mcp/server-card.json`, `/.well-known/mcp.json`), and the ARD catalog stay one source.
- Auth: an operation that needs a signed-in caller requires a bearer token on `POST /mcp`; anonymous calls to it return a tool error and the endpoint advertises the auth requirement (link to the protected-resource metadata if 575-005 has shipped, otherwise `auth.md`). The three discovery tools stay anonymous.
- x402: an operation that documents a 402 propagates the payment requirement as an MCP tool error carrying the x402 payload, not a silent failure.
- Opt-in is explicit on the contract (decide the shape: an `[Operation]` property or a separate attribute) and recorded in a Design region.
- `tw-web-api-contracts` documents the MCP binding.

## Acceptance criteria

- [ ] At least one existing read operation and one authenticated operation are exposed as generated MCP tools; `tools/list` and the server card list them.
- [ ] `tools/call` on the authenticated tool without a bearer token returns a tool error; with a valid token it succeeds.
- [ ] A 402 operation returns the x402 requirement through MCP.
- [ ] Tests cover list, call, auth refusal, and 402; `./bin/dev build`, targeted tests, `dev lint-skills`, and `dev template-smoke` are green.
