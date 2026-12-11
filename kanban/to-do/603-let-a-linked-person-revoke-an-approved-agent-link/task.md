# Let a linked person revoke an approved agent link

## Description

A person can approve or deny an agent's link request on the Agent links page (`features/agent-links`, `AgentLinksPage.razor`), but approve and deny work only from Pending (`agent-human-link-domain.cs`). Once approved, the linked person has no way to undo it. If a linked agent's key leaks, today only the agent itself (`revoke-credential`) or an administrator (`set-principal-agent-scopes`) can act. OAuth users can revoke an app's access themselves; our linked person should have the same kill switch. (Steven, 2026-12-11, archived 575-005 `## Declined`.)

## Requirements

- New transition Approved → Revoked on the AgentHumanLink aggregate, callable only by the link's human (session auth), recorded with a timestamp. A revoked pair may be requested again (same as Denied).
- New contract `agent-human-links.revoke` (`POST api/agent-links/{AgentHumanLinkId}/revoke`), human session only.
- Revoking can also stop the agent: offer the person a second, explicit action "Revoke the agent's keys" that revokes every active agent-key credential of that agent principal and invalidates its outstanding agent tokens. Decide whether that action is allowed for any linked human or only when the agent has exactly one approved link, and record the decision in a Design region (an agent linked to two people must not be killable by one of them without that being the chosen rule).
- Agent links page: an Approved row shows Revoke; the confirmation names what happens.
- `GetHumanUx` refuses a revoked link. `auth.md` and the `timewarp-identity` skill describe revocation.
- EF migration for the new status and timestamp.

## Acceptance criteria

- [ ] A linked person revokes an approved link from the page; the agent's `GetHumanUx` call then fails.
- [ ] The key-revoke action, under the recorded rule, makes the agent's next API call with its existing token return 401.
- [ ] Only the link's human can revoke; another human or the agent gets 403/404.
- [ ] Domain, handler, and page tests; `./bin/dev build`, targeted tests, `dev template-smoke` green.
