# Round 3 — general
**Date:** 2026-12-12
**Scope reviewed:** branch `task/603-let-a-linked-person-revoke-an-approved-agent-link` vs merge-base `8a7e0358aafb9772d3b9895583f243c6606488cb`, the post-round-2 commits through `ed29e6ec5` (audit mode change, analyzer-suppression drop, rotation-test fix), and `evidence/agent-links-page.png` plus `evidence/agent-links-page-revoked.png`.

## Summary

The linked human can revoke an approved link, and can revoke that agent's keys only when no other human holds an Approved link. That matches the task and the goal restatement. Round 1's nit stays fixed: `KeysRevokedBody` writes "Revoked 1 agent key." or "Revoked N agent keys.", and the page tests assert both. The CI fix does not weaken the rotation test. It still asserts exactly one active key that is not the original, and it now also asserts the revoked key's token gets 401 before listing with a token from the new key. `## Results` records that reason, the whole `web-server-integration-tests` run (609/609), the build, and template-smoke. No new issues.

The goal restatement matches the original task. The acceptance line says another human or the agent gets 403/404. The restatement, `auth.md`, and the end-to-end test say an agent bearer gets 401 because the route accepts only the session schemes. The handler still returns 403 when a non-human principal reaches it. That is not a misread.

## Prior findings

### M1 — Severity: nit — Status: fixed
- File: source/container-apps/web/projects/web-spa/features/agent-links/agent-links-state/agent-links-state.revoke.cs:24
- Description: Round 1: the success bar said "Revoked 1 agent key(s)."
- Verification: `KeysRevokedBody` picks "key" or "keys" from the count. `Say_One_Agent_Key_When_One_Key_Was_Revoked` and `Say_Agent_Keys_When_More_Than_One_Key_Was_Revoked` still assert the two bodies. `evidence/agent-links-page-revoked.png` was not recaptured and still shows the old sentence. The current string is the one the tests assert.
- Status: fixed

## Issues

No new issues.
