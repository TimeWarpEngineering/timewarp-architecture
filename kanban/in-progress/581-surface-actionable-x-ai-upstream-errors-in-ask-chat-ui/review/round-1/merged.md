# Round 1 — merged findings
**Date:** 2026-12-08
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Goal alignment & recorded gates

- **Goal restatement vs. original task:** Aligned. No misread detected between `## Goal (implementer restatement)` and `## Description` / `## Requirements`.
- **Recorded gates:** `## Results` and `### Gates` record `./bin/dev build` (0 errors, 0 warnings) and targeted `./bin/dev test` passes for the new/updated server and SPA suites (`xai-chat-telemetry-tests.cs`, `xai-upstream-failure-tests.cs`, `ask-turn-error-tests.cs`) plus covering suites (`xai-chat-upstream-key-tests.cs`, `xai-chat-upstream-policy-tests.cs`, `xai-chat-upstream-fake-tests.cs`, `ask-rejection-tests.cs`, `agent-ask-readiness-tests.cs`, `catalog-agent-relay-tests.cs`, `complete-agent-chat-tests.cs`).
- **Existing test update verified:** Updating `ErrorBody` in `xai-chat-telemetry-tests.cs` (`CompleteAsync_Given_.ClientResult_Should_LogStatusAndBodyAndReturnUpstreamFailed`) from `"Incorrect API key provided."` to `"Unsupported argument: temperature."` reflects the deliberate contract change that `400` naming the API key now maps to `KeyRejected` (separately pinned in `xai-upstream-failure-tests.cs`), while keeping the unclassified-400 generic fallback and redaction assertions intact.
- **Library parity verified:** Decompiling `Microsoft.AspNetCore.Components.AI.MessageList.RenderDefaultFooter` and `ConversationStatus` confirmed that `AskTurnFooter.razor` preserves all non-error footer states (`Streaming` typing dots with identical classes/ARIA, nothing for `Idle`/`AwaitingInput`) while customizing `Error`.

## Evidence

All screenshots under `evidence/` were opened and judged as product pages (title vs. content, placement, copy, and contrast):

- `evidence/agent-ask.png`: Full-page light-mode view of Home with the `Akili` ("Akili conversation") Ask drawer open. Title matches drawer content. After the user turn ("What can you do?"), the error alert sits cleanly below the message bubble with proper inset alignment. Copy reads `"The site's AI service has run out of credits or reached its spending limit. Contact a site administrator. You can also set your own xAI API key on Profile."` — clear, actionable, no `"Your team"` wording or team UUID. The outline `Retry` button is vertically centered beside the wrapped text with no clipping or crowding.
- `evidence/ask-turn-footer.png`: Focused dark-mode view of the `AskTurnFooter` error alert. Background (`--twe-danger-tint`) and coral-red text (`--twe-danger`) have strong contrast (replacing the low-contrast pink-on-pink Bootstrap default), and the outline `Retry` button has crisp white text and border aligned beside the 4-line message.
- `evidence/ask-turn-error-light.png`: Full-page light-mode capture with Admin nav visible; banner placement, typography, copy, and `Retry` button match `evidence/agent-ask.png`.
- `evidence/ask-turn-error-dark.png`: Full-page dark-mode capture confirming the Ask drawer error banner integrates cleanly with the dark shell and dotted transcript canvas while remaining easily legible.

## Issues

<!-- Zero issues raised in round 1. -->

## Duplicates / conflicts

- None (single general reviewer, zero issues raised).
