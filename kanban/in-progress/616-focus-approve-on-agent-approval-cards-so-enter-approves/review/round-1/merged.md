# Round 1 — merged findings
**Date:** 2026-12-15
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues

<!-- None. -->

## Duplicates / conflicts

- Single reviewer. Nothing to collapse.

## Evidence

Viewed each file below as a product page (title against the content, placement, and copy). Gates were not re-run. The implementer's `## Results` record the build, the targeted tests, and template-smoke as passing.

### evidence/agent-ask.png

The Ask panel is titled Akili, "Akili conversation". The user line is "Take a screenshot". The card asks "Allow Screenshot.CaptureScreenshot?", which is the dotted catalog name for that tool, so the title of the card matches the action being confirmed. Approve is the filled primary button and carries a dark focus ring. Reject is the outline button and has no ring. In this narrow panel the question and Approve share the first row, and Reject wraps to the next line, because this card has no argument block to force a full-width row. Both labels are readable, and the ring marks what Enter will do. The composer shows its placeholder and is not the focused control. Placement in the transcript, under the user bubble, is the right place for an in-chat approval.

### evidence/web-mcp-agent-surface.png

The page title is TimeWarp.Architecture, the breadcrumb is Home, and the welcome copy below matches that page. The banner asks "Allow navigate?" and shows `{"url":"/Settings"}`, so the title matches the payload. Approve and Reject sit side by side under the JSON. Approve has a darker border than Reject, the focus ring on the white page (`--twe-focus-ring` drawn with `outline-offset` so it sits on the paper, not on the purple fill). The banner is in the main column above the welcome card, in the banner's existing slot. It does not cover the page. The copy is the action a person is confirming.

### evidence/agent-ask-navigate.png

Also cited by Results. The newest card asks "Allow navigate?" and shows a formatted `"url": "/Settings"`, which matches the user line "Take me there". Approve has a thick focus ring and sits beside Reject, because the argument block takes the full row. The earlier screenshot card is not in this capture (the panel is scrolled to the newest card), so this image does not itself show that card as Rejected. The page that is visible is the right one: only the newest pending card offers Approve, and that button is focused.

### evidence/web-mcp-agent-surface-draft.png

Also cited by Results. The same Home banner is up ("Allow navigate?", `{"url":"/Settings"}`). Approve has no focus ring. The Ask composer on the right holds "Where can I add a passkey?" and shows the composer's own focus outline. Title, payload, and placement match the other banner shot, and the copy still describes the navigate call. Focus stayed with the draft.
