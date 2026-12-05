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

## Checklist

- [ ] Check what 388/391 already emit and whether it reaches WebMCP
- [ ] Descriptor + publisher + JS
- [ ] Tests in `catalog-agent-webmcp-tests.cs`

## Notes

Follow-up from task 490 (Related follow-ups), 2026-11-14.

## Results
