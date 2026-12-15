# Round 1 — general
**Date:** 2026-12-15
**Scope reviewed:** branch `task/616-focus-approve-on-agent-approval-cards-so-enter` vs `master`, the task's Goal restatement, and the screenshots under `evidence/`. Rubric: `tw-review-standards` Evidence policy and Review rubric.

## Summary

A pending approval on the Ask card and the WebMCP banner now gets one keyboard default. `AgentApprovalFocus` resolves the wire alias or the catalog name and reads `CatalogAgentContractHints.DestructiveHint`. `approval-focus.ts` then focuses Approve, or the card itself when the hint is true, unless an enabled text field already holds a draft. Escape on the card rejects the same way Reject does. The Goal restatement matches the original task, including Prefill and hint-less tools as non-destructive and the non-empty-draft guard. The recorded build, the seven `AskAgentSession_Should_` tests, both new Playwright tests, the existing navigate Playwright file, and template-smoke cover the change. No product defect.

## Issues

<!-- None. -->
