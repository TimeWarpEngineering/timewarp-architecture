# Round 1 — general
**Date:** 2026-12-05
**Scope reviewed:** branch `task/568-web-mcp-tool-hints-read-only-hint-and-untrusted` vs merge-base `1d8a500a3` (head `60c6ee49e`), plus `evidence/home.png`

## Summary

The SPA now publishes WebMCP annotations from one place. `readOnlyHint` is true for `page_context`, `site_map`, and the three names on `CatalogAgentApproval`'s allow-list, and `RequiresApproval` is the inverse of that same list. `untrustedContentHint` is true for `page_context` and for actions marked `[UntrustedAgentResult]`: the three feedback tools whose `AgentCallOutcome` payload is filer text, and the screenshot whose image can show that text. `title`, `destructiveHint`, and `openWorldHint` are read from the request constants the contracts generator emits, by finding the `DefaultApiHandler<Action, TRequest, …>` nested in the action set. `web-mcp.ts` passes the object to both `registerTool` and `provideContext`, and drops a null hint and a false read-only or untrusted hint.

That matches the original task. The only catalog list tool whose agent payload is person-written text is `Feedback.ListMyFeedback`. Other list contracts (`GetRoles`, `credentials.list`) do not write `AgentCallOutcome`, so their tool results do not carry that text; `page_context` is already marked untrusted and is where the page body shows up. Navigate and prefill publish no annotations: navigate is not read-only, and a prefill tool stores a draft instead of sending the submit contract. The recorded gates cover the change (build 0/0, hints integration test 57/57, both Playwright tests 1/1, skill lint 17/17). I did not re-run them.

The home screenshot is the Home page an anonymous visitor gets. Its heading, cards, and sign-in copy agree, and the new hints are not on the page.

## Issues

None.
