# Review framework — task 575-006

**Date:** 2026-12-11
**Host task:** kanban/in-progress/575-006-live-streamable-http-mcp-server-with-3-tool-discovery-v1/
**Diff scope:** branch `task/575-006-live-streamable-http-mcp-server-with-3-tool` vs `master` (3 commits, 1782 lines). Product diff is `1862ff03c`. Kitchen `task.md` moved in `79514718b` and `a86adcc22`. Untracked kitchen writes from this review stay unstaged.
**Plan / brief:** Replace the `/mcp` stub with an anonymous read-only Streamable-HTTP MCP server (`site_overview`, `list_api_operations`, `search_site`) and advertise it on the server card, ARD catalog, API Catalog, and the discovery docs named in the task.
**Effort:** 3
**Reviewer roster:** general
**Session IDs:** review oracle grok session `01a26537-3d7e-7013-8d1e-9aa0decf8161`; implementer session `a1cb1c24-a2f5-48e8-b40f-29831e4a69ca`

## Budget (by-diff)

- Lines changed: 1782
- Effort: 3
- TCB hits: none
- Roster axes: general
- Turn cap: 200 (--max-turns; cursor uncapped)

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/` and the kitchen `task.md` sections this oracle owns
- Severity: bug | suggestion | nit — Status starts as open
- Do not invent issues to fill space; zero issues is a valid outcome
- Address the diff and surrounding call sites; re-verify falsifiable claims by reading the diff and the kitchen `## Results` and `### How to validate` record
- Do not re-run a full build, a full test run, an audit, or the hooks; those belong to the implementer's recorded results, the host audit node, and CI
- Exception: one targeted command may check one suspected bug; the finding names the command and the reason. A full build, full test run, or audit is never that command
- A missing or thin recorded result is a finding, not a reason to run the gates
- Prior rounds are immutable; new work goes in `round-(N+1)/`
