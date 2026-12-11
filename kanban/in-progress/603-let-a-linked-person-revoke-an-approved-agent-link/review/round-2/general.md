# Round 2 — general
**Date:** 2026-12-11
**Scope reviewed:** branch `task/603-let-a-linked-person-revoke-an-approved-agent-link` vs merge-base `8a7e0358aafb9772d3b9895583f243c6606488cb`, the M1 fix commit `451a99d6e`, and `evidence/agent-links-page.png` plus `evidence/agent-links-page-revoked.png`.

## Summary

Round 1's nit is fixed. `AgentLinksState.KeysRevokedBody` writes "Revoked 1 agent key." or "Revoked N agent keys." and the page tests assert both. The revoke path still matches the task and the goal restatement: Approved goes to Revoked with `RevokedAt`, only the link's human succeeds, a revoked pair can be requested again, `GetHumanUx` returns 409, and `RevokeAgentKeys` is refused with nothing changed when another human holds an Approved link. The web bearer handler fails closed when the issuing credential is missing or revoked; the api-server handler fails only when its store holds that credential as revoked, which the handler Design region and `## Results` both record. Recorded gates cover the domain, handler, page, end-to-end, bearer, and readiness tests, plus build and template-smoke. No new issues.

The goal restatement matches the original task. The acceptance line says another human or the agent gets 403/404. The restatement, `auth.md`, and the end-to-end test say an agent bearer gets 401 because the route accepts only the session schemes. That is the status a session-only route returns, and it still meets "only the link's human can revoke." It is not a misread.

## Prior findings

### M1 — Severity: nit — Status: fixed
- File: source/container-apps/web/projects/web-spa/features/agent-links/agent-links-state/agent-links-state.revoke.cs:24
- Description: Round 1: the success bar said "Revoked 1 agent key(s)."
- Verification: `KeysRevokedBody` picks "key" or "keys" from the count. `Say_One_Agent_Key_When_One_Key_Was_Revoked` and `Say_Agent_Keys_When_More_Than_One_Key_Was_Revoked` assert the two bodies. The fix commit does not replace `evidence/agent-links-page-revoked.png`, which still shows the old sentence. That file is a pre-fix capture. The current string is the one the tests assert.
- Status: fixed

## Issues

No new issues.
