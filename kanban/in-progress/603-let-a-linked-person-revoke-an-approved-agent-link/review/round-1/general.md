# Round 1 — general
**Date:** 2026-12-11
**Scope reviewed:** branch `task/603-let-a-linked-person-revoke-an-approved-agent-link` vs merge-base `8a7e0358aafb9772d3b9895583f243c6606488cb`, plus `evidence/agent-links-page.png` and `evidence/agent-links-page-revoked.png`.

## Summary

The change matches the task. An approved agent link can move to Revoked, stamped with `RevokedAt`, and the same pair can be requested again. `POST api/agent-links/{id}/revoke` is human-session only; only that human succeeds. The page's second button sets `RevokeAgentKeys`, and the handler allows that only when no other human holds an Approved link, which is the "exactly one approved link" rule for a pair-unique open row. `GetHumanUx` still requires Approved, so a revoked link returns 409. `auth.md`, `llms.txt`, and the `timewarp-identity` skill describe revocation. The web bearer handler rejects a token whose issuing credential is missing or revoked, and the end-to-end record says the old token then gets 401 on `/api/identity/agent/me`. The recorded `## Results` and `### How to validate` name the build, the handler, page, and end-to-end tests, template-smoke, and the manual page steps. The goal restatement matches the original task; the agent-bearer 401 on a session-only route is the status the restatement, `auth.md`, and the end-to-end test all state, and it meets "only the link's human can revoke." The success bar on the revoked page uses a parenthetical plural.

## Issues

### Issue 1 — Severity: nit
- File: source/container-apps/web/projects/web-spa/features/agent-links/agent-links-state/agent-links-state.revoke.cs:76
- Description: After "Revoke link and the agent's keys", the success bar reads "Link and agent keys revoked. Revoked 1 agent key(s). The agent's current tokens no longer work." The parenthetical plural is unfinished product copy. `evidence/agent-links-page-revoked.png` shows that sentence on the page. The title, the row status, and the rest of the sentence are clear.
- Suggestion: Pluralize from `RevokedAgentKeyCount` ("Revoked 1 agent key." / "Revoked 2 agent keys.") and drop "(s)".
- Status: open
