# Focus Approve on agent approval cards so Enter approves

## Description

When the agent asks "Allow navigate?", neither button has focus, so the user has to reach for the
mouse. Give the pending approval a keyboard default: Enter approves a non-destructive tool call,
Escape rejects any pending call. A destructive tool call gets no default, so a reflex Enter cannot
approve a delete or revoke.

Two cards, same behavior:

- Ask: `source/container-apps/web/projects/web-spa/features/application/modals/agent-ask/AgentAsk.razor`
  (`FunctionApprovalBlock`, buttons `AgentApprove` / `AgentReject`).
- WebMCP banner: `source/container-apps/web/projects/web-spa/components/WebMcpAgentSurface.razor`
  (buttons `WebMcpApprove` / `WebMcpReject`).

Destructive is the contract's operation hint, already read by
`features/application/agent/catalog-agent-contract-hints.cs` (`DestructiveHint`) and carried on
`WebMcpToolAnnotations.DestructiveHint`. Resolve the approval's tool name (wire alias or dotted,
task 614) to the catalog entry and read that hint. `DestructiveHint == true` means no default
focus. A tool with no contract (`navigate`, `site_map`, `page_context`) or `DestructiveHint`
false or null gets Approve focused.

The focus must not steal a keystroke. If the user is typing in the composer when the card
appears, Enter must still do what it did before and must not approve. Check how the composer
behaves while an approval is pending (disabled, or still editable) and pick the rule that holds:
focus Approve only when the composer is empty or not focused, or only once the composer is
locked. Record the choice and why in the Design region of the file that moves focus.

## Requirements

- A pending non-destructive approval in Ask: Approve has keyboard focus once the card renders.
  Enter approves.
- The same on the WebMCP banner.
- A pending destructive approval: neither button is focused. Clicking still works.
- Escape with a pending approval (either card) rejects it, the same as clicking Reject.
- Typing in a non-empty composer when the card appears: focus stays in the composer and Enter does
  not approve.
- Only the newest pending approval takes focus. A restored thread with recorded approvals moves no
  focus.
- Approve keeps a visible focus ring, so the user can see what Enter will do.

## Checklist

- [ ] Read the composer behavior while an approval is pending; pick and record the focus rule
- [ ] Ask card: focus Approve for a non-destructive pending approval
- [ ] WebMCP banner: same
- [ ] Destructive tool: no default focus on either card
- [ ] Escape rejects on both cards
- [ ] Focus ring visible on the focused Approve
- [ ] Tests: render or Playwright tests for focus on non-destructive, no focus on destructive,
      Escape rejects, and a non-empty composer keeping focus
- [ ] `./bin/dev build` and the targeted tests pass; `./bin/dev template-smoke`

## Notes

- Source: Steven 2026-12-15, looking at "Allow navigate?" in Ask: "it would be nice if the approve
  or reject button was highlighted so pressing enter could just accept it. I would prefer the
  approve."
- The destructive exception and the composer guard were proposed in chat and approved with "yes
  file it and launch it". The approval card exists to stop an unintended action; a default Enter
  on a delete defeats it.

## Session

- Created: 8617ceed-affd-42a4-9e40-3771671ae1d6 (2026-12-15)
