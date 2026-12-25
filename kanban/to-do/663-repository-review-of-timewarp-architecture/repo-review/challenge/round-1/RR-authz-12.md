# RR-authz-12 by grok-4.7 (reviewer-grok)

I'll judge only RR-authz-12 against the review standard, the finding's evidence, and the cited code. Reading those sources first.

The finding claims the MCP Purpose text says three tools while the code lists four. I'll check those files and the tool list.

RR-authz-12 Uphold

Trigger. The count is in the tree today. `mcp-endpoint-server.cs:2` says the server has "the three discovery tools." Line 6 says "three read-only tools." `mcp-tools-server.cs:2` says "The three read-only discovery tools the /mcp server exposes." `McpTools.All` (`mcp-tools-server.cs:45-93`) is four entries: `site_overview`, `list_api_operations`, `search_site`, and `agent_authentication`. `mcp-endpoint-tests.cs:134` expects that same list, in that order. `auth.md` calls the same four "read-only discovery tools," so the fourth tool is in the set those sentences count.

Impact. A reader who stops on those sentences undercounts the server by one and skips `agent_authentication`. The endpoint file never names that tool. Task 604 added it to `McpTools.All`. The Purpose lines and the endpoint Design line were left on the old count. The code, the tests, and `auth.md` are the later decision. The fix is to edit the sentences.

Counterexamples. They limit who is misled. They do not remove the stale count. The Design region in `mcp-tools-server.cs:21-23` names `agent_authentication`. `tools/list` and the server card render `McpTools.All` (`mcp-server-card-server.cs:58`). The `llms.txt` tool table lists all four. An MCP client that calls `tools/list` does not miss the tool. `llms.txt:65` still says "three read-only tools" in the card note. That sentence is outside this finding. The tool table under it lists four, so it does not make the three cited sentences true.

Remedy. Drop the number from the three sentences. Writing "four" would go stale the same way. `McpTools.All` is already the list the card and `tools/list` render. No analyzer is needed once those sentences no longer state a count.

ORACLE_RESULT: Done

Status: complete
