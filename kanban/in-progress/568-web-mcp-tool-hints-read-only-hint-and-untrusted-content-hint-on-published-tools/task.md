# WebMCP tool hints: readOnlyHint and untrustedContentHint on published tools

## Description

`WebMcpToolDescriptor` (`features/application/agent/web-mcp-tool-descriptor.cs`) carries Name,
Description, InputSchemaJson and RequiresApproval. The browser agent gets no hint about which
tools only read, and no warning that tool results include user-authored text.

- Publish `annotations.readOnlyHint: true` on tools that do not change anything: catalog
  actions on the read-only allow-list (`catalog-agent-approval.cs`), `page_context`, `site_map`.
- Publish `untrustedContentHint: true` on tools whose results can carry user-authored content
  (page_context body summary, feedback, list queries).
- Reuse the tool-hint metadata from the TimeWarp.Contracts operation path (tasks 388, 391:
  title, destructive, open-world) where a catalog action maps to a contract, instead of a
  second source.
- `web-mcp.ts` passes annotations through `registerTool` / `provideContext`.

Prior art: vercel-labs/ui (UI SDK) marks `snapshot`/`query` readOnlyHint and every tool
untrustedContentHint.

## Goal (implementer restatement)

Every tool the SPA publishes to the browser model context carries an `annotations` object, so a
browser agent can tell which tools only read and which return text a person wrote.

- `readOnlyHint: true` on `page_context`, `site_map`, and each catalog action on the read-only
  allow-list in `CatalogAgentApproval`. The allow-list stays the one source; approval and the hint
  read the same set. Navigate, Prefill tools, and every other action get no read-only hint.
- `untrustedContentHint: true` on `page_context` and on catalog actions whose agent result can carry
  user-authored content (the feedback list and open actions, the screenshot). That fact is declared
  next to the action, not in a second name list.
- `title`, `destructiveHint`, and `openWorldHint` come from the TimeWarp.Contracts operation
  members (`OperationTitle`, `OperationDestructive`, `OperationOpenWorld`, task 391) of the request
  the action's handler sends, when the action maps to a contract. An unset hint is omitted.
- `web-mcp.ts` passes those annotations to `registerTool` and `provideContext`, and omits absent ones.

Acceptance: `WebMcpToolDescriptor` carries the annotations; the CatalogAgent WebMCP tests assert
the hints on a published list (read-only, untrusted, plain mutating tool) and the contract mapping
on a `[Destructive]` contract action; `./bin/dev build` is 0 warnings and 0 errors.

## Checklist

- [x] Check what 388/391 already emit and whether it reaches WebMCP
- [x] Descriptor + publisher + JS
- [x] Tests (`catalog-agent-webmcp-hints-tests.cs`, a partial of the same `CatalogAgent_Should` class, because `catalog-agent-webmcp-tests.cs` would pass the 500-line cap) and a browser proof

## Review

- Round 1: Done

## Notes

Follow-up from task 490 (Related follow-ups), 2026-11-14.

## Results

Every tool the SPA publishes to WebMCP now carries an `annotations` object. `WebMcpToolDescriptor` gains `WebMcpToolAnnotations` (title, readOnlyHint, destructiveHint, openWorldHint, untrustedContentHint), decided by the new `WebMcpToolHints`. `readOnlyHint` is true on `page_context`, `site_map`, and the actions on `CatalogAgentApproval`'s read-only allow-list (new `IsReadOnly`, which `RequiresApproval` now uses, so the hint and the approval bit cannot disagree). `untrustedContentHint` is true on `page_context` and on actions marked with the new `[UntrustedAgentResult]` attribute: `Feedback.ListMyFeedback`, `Feedback.OpenFeedback`, `Feedback.SubmitFeedback` (its receipt echoes the title and body), and `Screenshot.CaptureScreenshot`. `title`, `destructiveHint`, and `openWorldHint` are not restated: `CatalogAgentContractHints` finds the contract request the action's handler sends (`DefaultApiHandler<Action, TRequest, …>`) and reads the `OperationTitle`, `OperationDestructive`, and `OperationOpenWorld` constants the contracts generator emits (task 391). Task 388 adds only the CLI group and emits nothing for WebMCP. No catalog action in the template maps to a contract that states a hint today. The mapping is proved on `ClearXaiApiKey` (`[Destructive]`). `web-mcp.ts` registers those annotations through `registerTool` and `provideContext` and leaves out a null hint and a false read-only or untrusted hint. Navigate and Prefill tools publish no annotations. `tw-blazor` documents the rule.

### How to validate

Gates run on this branch:

- `./bin/dev build`: 0 warnings, 0 errors.
- `./bin/dev test --no-build tests/container-apps/web/web-spa-integration-tests/features/application/catalog-agent-webmcp-hints-tests.cs`: `CatalogAgent_Should` passed 57/57. The file filter selects the whole partial class, so this also covers `catalog-agent-webmcp-tests.cs`. These files are project files, not standalone runfiles.
- `./bin/dev test --no-build tests/container-apps/web/web-spa-playwright-tests/web-mcp-tool-hints-playwright-tests.cs`: 1/1 passed (new).
- `./bin/dev test --no-build tests/container-apps/web/web-spa-playwright-tests/web-mcp-page-load-playwright-tests.cs`: 1/1 passed (probe now records annotations).
- `./bin/dev lint-skills`: 17/17 skills passed (`tw-blazor` edited).
- No package reference changed, so `deps check` does not apply.

Smoke:

1. `./bin/dev build`
2. `./bin/dev test tests/container-apps/web/web-spa-integration-tests/features/application/catalog-agent-webmcp-hints-tests.cs`
3. `./bin/dev test tests/container-apps/web/web-spa-playwright-tests/web-mcp-tool-hints-playwright-tests.cs tests/container-apps/web/web-spa-playwright-tests/web-mcp-page-load-playwright-tests.cs`

Expect:

- The build has 0 warnings and 0 errors.
- `WebMcp_Publishes_ReadOnly_Untrusted_And_Contract_Hints` passes. On `/`, `page_context` is read-only and untrusted, `site_map` is read-only, `Screenshot.CaptureScreenshot` is untrusted, `Feedback.ListMyFeedback` (postgres) is read-only and untrusted, and navigate, `Credentials.AddPasskey`, and `Prefill.*` have no hints. Every read-only tool has `RequiresApproval` false. `ClearXaiApiKey`'s action maps to `ClearXaiApiKey.Command` with `DestructiveHint` true. `Counter.IncrementCounter` maps to no contract.
- The Playwright run prints `WEBMCP-PROOF browser tools=`. In the browser, `page_context` has `{"readOnlyHint":true,"untrustedContentHint":true}`, `site_map` has `{"readOnlyHint":true}`, and the navigate tool that Blazor publishes has `annotations: null`.

Evidence: [evidence/home.png](evidence/home.png), the `/` page an anonymous visitor saw when the list above was published. The in-process web host took it in the Playwright test. No Aspire AppHost was started, because a worker AppHost rewrites the shared user secrets. The change has no visible UI. The annotations are in the test's log line.

### Review

Round 1, effort 2, roster general only. Counts: bug 0, suggestion 0, nit 0 (open 0, fixed 0, wontfix 0). Disposition: clean. No wontfix and no escalation. Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`, `review/disposition.md`.

## Session

- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 59efd189-5dbb-4416-aa3b-4e4a48ad380d, max-turns 500, Done — 2026-12-05T15:24:27Z
- Review oracle: general (grok, cursor), session dfc5230c-8785-4edb-ae80-ce26dcecf78b, ganda session 1790133, max-turns 120, clean — 2026-12-05
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7), session dfc5230c-8785-4edb-ae80-ce26dcecf78b, max-turns 120, artifacts general.md, merged.md, disposition.md — 2026-12-05T15:34:07Z

## Learnings

The restatement's opening sentence says every published tool carries an annotations object. The original task does not. It asks for `readOnlyHint` on the allow-list, `page_context`, and `site_map`; `untrustedContentHint` on tools whose results can carry user-authored text; contract title, destructive, and open-world where a catalog action maps to a contract; and for `web-mcp.ts` to pass annotations through. The same restatement later says an unset hint is omitted. The code follows the original task and that later bullet: when every hint is absent, `registerTool` gets no annotations object. That is not a product defect.
