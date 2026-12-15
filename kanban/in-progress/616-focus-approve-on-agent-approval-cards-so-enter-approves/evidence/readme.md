# Evidence for task 616

Captured by `tests/container-apps/web/web-spa-playwright-tests/ask-approval-focus-playwright-tests.cs`
(in-process Web.Server, fake upstream, signed in with a new passkey).

- evidence/agent-ask.png route / principal signed-in passkey account (Ask before editing) look at the Ask card for Screenshot.CaptureScreenshot: Approve has keyboard focus with a solid focus ring, Reject does not, the composer is locked; covers AgentAsk, AgentAsk.razor.css, approval-focus
- evidence/agent-ask-navigate.png route / principal signed-in passkey account (Ask before editing) look at the newest card (navigate): only it has Approve, Approve is focused, and the earlier screenshot card reads Rejected after Escape
- evidence/web-mcp-agent-surface.png route / principal signed-in passkey account look at the WebMCP banner "Allow navigate?" raised by an outside agent: Approve has keyboard focus with a solid focus ring; covers WebMcpAgentSurface, WebMcpAgentSurface.razor.css, approval-focus
- evidence/web-mcp-agent-surface-draft.png route / principal signed-in passkey account look at the WebMCP banner appearing while a draft is typed in the Ask composer: the composer keeps focus and Approve is not focused
