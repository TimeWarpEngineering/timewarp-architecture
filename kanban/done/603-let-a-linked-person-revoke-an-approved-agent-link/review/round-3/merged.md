# Round 3 — merged findings
**Date:** 2026-12-12
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 1 | 0 |

## Issues

### M1 — Severity: nit — Status: fixed
- File: source/container-apps/web/projects/web-spa/features/agent-links/agent-links-state/agent-links-state.revoke.cs:24
- Description: The success bar after revoking the link and the agent's keys said "Revoked 1 agent key(s)."
- Suggestion: Pluralize from `RevokedAgentKeyCount` ("Revoked 1 agent key." / "Revoked 2 agent keys.") and drop "(s)".
- Source: general (round 1)
- Disposition notes: Fixed in `451a99d6e`. `AgentLinksState.KeysRevokedBody` picks "key" or "keys". Page tests `Say_One_Agent_Key_When_One_Key_Was_Revoked` and `Say_Agent_Keys_When_More_Than_One_Key_Was_Revoked` assert the bodies. Re-verified in round 3 by reading that method and those tests. `evidence/agent-links-page-revoked.png` was not recaptured and still shows the old sentence.

## Evidence

Viewed `evidence/agent-links-page.png` and `evidence/agent-links-page-revoked.png`.

`evidence/agent-links-page.png` is the Agent links page scrolled so the H1 sits above the frame. The first visible heading is "What linking means", clipped at the top, and the paragraph under it matches that heading: the agent proves its key and asks to link, the person approves or denies, paid service does not need a linked human, and after approval the person can revoke the link and stop the agent's keys with it. The page title "Agent links" is the `TimeWarpPage` title. The other capture on this route shows that title, the breadcrumb Home / Agent links, and the signed-in principal Member. Placement of the decision is inside "Optional agent ↔ human links", under the Approved row, after Revoke. The two paragraphs match the two buttons. "Revoke link" says the handoff stops and the keys keep working. "Revoke link and the agent's keys" says every signing key is revoked, current tokens stop on the next call, and this works only when no other person has an approved link. Both destructive buttons are outline danger and Keep is the neutral outline. The explainer above and the confirmation agree. The confirmation is what the person reads before either button.

`evidence/agent-links-page-revoked.png` shows the same route with the H1 "Agent links", the breadcrumb Home / Agent links, and the signed-in principal Member. The title matches the content: the linking explanation, the account id, and one optional agent-to-human row. The success bar sits at the top of the page content, and the row under it reads Status: Revoked with no Revoke control. The bar title and the token sentence are accurate. The count sentence in this file still reads "Revoked 1 agent key(s)." That is the pre-fix capture. The current product sentence is "Revoked 1 agent key." or "Revoked N agent keys.", which the page tests assert. This image does not show that current sentence.

## Duplicates / conflicts

- None. One reviewer. M1 is carried from round 1 with status fixed. No new findings.
