# Round 1 — general
**Date:** 2026-12-15
**Scope reviewed:** branch `task/614-alias-dotted-catalog-tool-names-for-strict-chat` vs `master`. Catalog wire alias, Ask and WebMCP publish and dispatch, approval and reasoning labels, fake client, `llms.txt`, and the tests that pin those names. Rubric: `tw-review-standards` Evidence policy and Review rubric.

## Summary

`CatalogToolName` turns a catalog name into one wire alias by replacing each `.` with `_`, checks the strict-provider pattern, reports collisions, and resolves an incoming name (exact catalog name first, otherwise the single alias match, otherwise null). Ask's `AIFunction.Name`, the instructions list, both live `page_context.tools` lists, WebMCP descriptors, and `/.well-known/webmcp.json` route tools use that alias. Lookup, the approval banner, diagnostics, and result `action` fields keep the dotted name. The goal restatement matches the original task. The recorded `./bin/dev build`, the named Jaribu files, the Playwright proof, and `./bin/dev template-smoke` cover this change. No issues.

## Issues
