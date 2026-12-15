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

## Goal (implementer restatement)

A pending agent approval gets a keyboard default so the person does not need the mouse. On both the
Ask card and the WebMCP banner, a non-destructive tool call puts keyboard focus on Approve when the
card appears, so Enter approves. Escape rejects a pending call on either card. A tool whose
contract says `DestructiveHint == true` gets no default: neither button takes focus, so a reflex
Enter cannot approve a delete. The tool name is resolved (wire alias or dotted) to the catalog
entry, and its contract hint decides; navigate, site_map, page_context, Prefill and actions with
no hint count as non-destructive.

Acceptance:

- Ask: a live non-destructive pending approval puts focus on `AgentApprove`; Enter approves.
- WebMCP banner: the same for `WebMcpApprove`.
- Destructive pending approval: neither button is focused; clicking still works.
- Escape with a pending approval rejects it, the same as Reject.
- Focus never steals a draft: when an editable field with text has focus as the card appears, focus
  stays there and Enter does what it did before.
- Only the newest pending approval takes focus; restoring a thread with recorded approvals moves no
  focus.
- The focused Approve shows a visible focus ring.
- The rule and why are recorded in the Design region of the code that moves focus.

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

- [x] Read the composer behavior while an approval is pending; pick and record the focus rule
- [x] Ask card: focus Approve for a non-destructive pending approval
- [x] WebMCP banner: same
- [x] Destructive tool: no default focus on either card
- [x] Escape rejects on both cards
- [x] Focus ring visible on the focused Approve
- [x] Tests: render or Playwright tests for focus on non-destructive, no focus on destructive,
      Escape rejects, and a non-empty composer keeping focus
- [x] `./bin/dev build` and the targeted tests pass; `./bin/dev template-smoke`

## Review

- Round 1: Done

## Notes

- Source: Steven 2026-12-15, looking at "Allow navigate?" in Ask: "it would be nice if the approve
  or reject button was highlighted so pressing enter could just accept it. I would prefer the
  approve."
- The destructive exception and the composer guard were proposed in chat and approved with "yes
  file it and launch it". The approval card exists to stop an unintended action; a default Enter
  on a delete defeats it.

## Results

Pending agent approvals now have a keyboard default. When the Ask conversation starts waiting on
an approval, or the WebMCP banner shows a new call, the new `approval-focus.ts` module moves focus
to the newest pending card. For a non-destructive tool, Approve gets focus with a visible ring, so
Enter approves. For a tool whose contract has `DestructiveHint == true`, the card itself gets focus
and neither button does, so Enter does nothing. `AgentApprovalFocus` decides which. It resolves
the wire alias or the dotted name to the catalog entry and reads `CatalogAgentContractHints`.
Escape on either card rejects, the same as Reject. On the composer: the library `MessageInput`
disables its textarea while a turn streams or waits on an approval, so the Ask card always takes
focus. The module never takes focus from an enabled text field that already holds text. That
covers the WebMCP banner appearing while the person types in the composer or a page form. Only the
status change to AwaitingInput (Ask), or a new call id (WebMCP), asks for focus. So a restored
thread, a remount, and a recorded card move nothing. The rule and the reasons are in the Design
regions of `AgentAsk.razor`, `WebMcpAgentSurface.razor`, and `approval-focus.ts`.

Gates (tree committed with this change):

- `./bin/dev build`: PASS, 0 errors, 0 warnings.
- `./bin/dev test tests/container-apps/web/web-spa-integration-tests/features/application/ask-approval-focus-tests.cs`: PASS. The run covers the whole `AskAgentSession_Should_` class, 7/7, including the edited `ask-agent-session-test-doubles.cs`. Project test, not a standalone runfile.
- `./bin/dev test tests/container-apps/web/web-spa-playwright-tests/ask-approval-focus-playwright-tests.cs`: PASS, 2/2.
- `./bin/dev test tests/container-apps/web/web-spa-playwright-tests/ask-sign-in-rename-navigate-playwright-tests.cs`: PASS, 2/2. This existing file covers the navigate approval card.
- `./bin/dev template-smoke`: PASS (default variant).
- `./bin/dev deps check`: not run, because no package reference changed.

Evidence (see `evidence/readme.md`):

- [evidence/agent-ask.png](evidence/agent-ask.png): the Ask card with Approve focused and its ring showing.
- [evidence/agent-ask-navigate.png](evidence/agent-ask-navigate.png): only the newest card is focused; the earlier card shows Rejected after Escape.
- [evidence/web-mcp-agent-surface.png](evidence/web-mcp-agent-surface.png): the WebMCP banner with Approve focused.
- [evidence/web-mcp-agent-surface-draft.png](evidence/web-mcp-agent-surface-draft.png): a draft in the composer keeps focus when the banner appears.

Limits: the template has no destructive catalog action. The no-default path is therefore proven in
render tests with the `ClearChatTarget` contract (`[Destructive]`) as a catalog entry, not in a
browser.
Escape is bound on the card, not page-wide. It works whenever focus is on the card or inside it,
which is where the card puts focus when it appears. Escape elsewhere (a page form, the palette, or
a draft the guard left alone) keeps its old meaning.

### How to validate

Smoke: run `./bin/dev test tests/container-apps/web/web-spa-playwright-tests/ask-approval-focus-playwright-tests.cs`.
Or, by hand, sign in, open Ask, type "Take a screenshot" and press Enter.

Expect:

- Approve on the "Allow Screenshot.CaptureScreenshot?" card has focus with a ring.
- Escape marks the card Rejected.
- After "Where can I add a passkey?" then "Take me there", Approve on the navigate card has focus, and Enter lands on /Settings.
- For WebMCP, an outside agent's navigate call shows the banner with Approve focused, and Escape returns `{"action":"navigate","approved":false}`.
- With a draft typed in the Ask composer, the banner appears and the composer keeps focus. Enter sends the draft and does not approve.
- Render tests: a `DestructiveHint` tool's card renders `data-approval-default="none"`.

### Review disposition

Round 1, general only, effort 3. Counts: bug 0, suggestion 0, nit 0 (all open 0). Disposition: clean. The Goal restatement matches the task. No misread.

Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`, `review/disposition.md`.

## Session

- Created: 8617ceed-affd-42a4-9e40-3771671ae1d6 (2026-12-15)
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 37384ade-e59f-402b-86ed-7cbed38546ea, max-turns 500, Done — 2026-12-15T04:29:20Z
- Review oracle: general, effort 3, round 1, Grok session 01a277f6-5e0d-7d03-8910-16bb65027b07, GANDA_SESSION 1145398, disposition clean — 2026-12-15
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a277f6-5e0d-7d03-8910-16bb65027b07, max-turns 200, artifacts general.md, merged.md, disposition.md — 2026-12-15T04:38:42Z
