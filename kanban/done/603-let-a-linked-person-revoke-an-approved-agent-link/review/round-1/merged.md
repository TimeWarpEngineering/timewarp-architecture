# Round 1 — merged findings
**Date:** 2026-12-11
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 1 | 0 |

## Issues

### M1 — Severity: nit — Status: fixed
- File: source/container-apps/web/projects/web-spa/features/agent-links/agent-links-state/agent-links-state.revoke.cs:76
- Description: The success bar after revoking the link and the agent's keys says "Revoked 1 agent key(s)." The parenthetical plural is unfinished product copy. The title "Link and agent keys revoked." and the following sentence about current tokens are clear, and the row correctly reads Status: Revoked with no Revoke button.
- Suggestion: Pluralize from `RevokedAgentKeyCount` ("Revoked 1 agent key." / "Revoked 2 agent keys.") and drop "(s)".
- Source: general
- Disposition notes: Fixed. `AgentLinksState.KeysRevokedBody` picks "key" or "keys" from `RevokedAgentKeyCount`; the handler uses it. Page tests `Say_One_Agent_Key_When_One_Key_Was_Revoked` and `Say_Agent_Keys_When_More_Than_One_Key_Was_Revoked` assert the success bar body for 1 and 2 keys.

## Evidence

Viewed `evidence/agent-links-page.png` and `evidence/agent-links-page-revoked.png`.

`evidence/agent-links-page.png` is the Agent links page scrolled so the H1 is above the frame. The first visible heading is the section "What linking means", clipped at the top. That is the capture, not a missing title: the same route in the other shot renders "Agent links", which matches a page about linking an agent to the signed-in person. Placement of the decision is right: inside "Optional agent ↔ human links", under the Approved row, after Revoke. The two paragraphs match the two buttons. "Revoke link" says the handoff stops and the keys keep working. "Revoke link and the agent's keys" says every signing key is revoked, current tokens stop on the next call, and this works only when no other person has an approved link. Both destructive buttons are outline danger (red text, red stroke) and Keep is the neutral outline. The explainer above still says the person can revoke a link and stop the agent's keys with it; the confirmation, which is what the person reads before either button, separates the two outcomes.

`evidence/agent-links-page-revoked.png` shows the same route with the H1 "Agent links", the breadcrumb Home / Agent links, and the signed-in principal Member. The title matches the content: the linking explanation, the account id, and one optional agent-to-human row. The success bar sits at the top of the page content, which is where an outcome notification belongs, and the row under it reads Status: Revoked with no Revoke control. The bar's title and the token sentence are accurate. The count sentence is M1.

## Duplicates / conflicts

- None. One reviewer.
