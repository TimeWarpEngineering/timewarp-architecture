# A linked agent acts on behalf of its human (delegation, not impersonation)

## Description

A human wants to say "let my agent do this stuff": an external agent, linked to that human,
calls the app's API and does what the human could do, within what the human allowed. CrunchIt
(an instance of this template) needs this now; the expected grant is close to "everything I can
do".

Decided with Steven (2026-12-17):

- **No impersonation.** A linked agent is always its own principal. It never signs in as the
  human and never holds the human's credentials. Every change it makes is recorded as made by the
  agent.
- **Delegation.** A request carries two identities: the **actor** (the agent: who did it) and the
  **subject** (the human: whose data and authority it uses). Authorization uses the subject's
  rights limited by the grant; audit, "changed by", and rate limits use the actor.
- **No OAuth.** The delegation is a fact in our own agent token, issued by our own key ceremony
  (`complete-agent-token-issuance`). No passwords or private material are added anywhere. The
  human's consent is the existing link approval, made in the human's passkey session.
- **API only.** Linked agents call contracts (HTTP, CLI, MCP from one definition). They never drive
  the UX. The in-app assistant, which runs inside the human's own session and calls UX actions, is
  out of scope: it is the human's own tool.

## What exists today (checked against master, 2026-12-17)

- **The link exists and grants nothing.** `web/features/agent-links/` (tasks 205, 603): an Agent
  principal requests a link to a Human principal; it is Pending until that human approves or
  denies; the human can revoke an approved link. Nothing outside the slice reads it
  (`IAgentHumanLinkStore`), and paid calls never consult it (locked 104 decision 3).
- **Agent tokens carry only the agent's own rights.** At issuance the approved scope set is
  `identity:read` plus the agent principal's effective-role agent scopes plus scopes granted on that
  principal; anything else is 403 `unapproved_scope` (task 466). Only an administrator grants
  scopes (`SetPrincipalAgentScopes`, `SetRoleAgentScopes`, `admin.principals.manage`), with no
  expiry. Tokens last `TokenLifetimeMinutes` (default 15, max 60), no refresh, bound to the key.
- **Scopes today** (`TimeWarp.Identity.AgentScopes`): `identity:read`, `demo:invoke`,
  `credential:manage`, `feedback:read|note|severity|status`. Human features authorize by
  `PermissionIds` (for example `ProfileRead`, `ProfileWrite`) through `[EndpointAuthorize]`.
- **Where agent tokens are accepted.** api-server registers the agent-token scheme. On web-server,
  only dual-scheme endpoints accept it (the credential surface, task 104-005 / 182-006). Most human
  features (profile, feedback, settings) are cookie-only today.
- **Caller resolution is one identity.** `ICurrentPrincipalAccessor` returns one `PrincipalId`,
  read from the shared principal-id claim for either scheme. Its Design region argues that a request
  carrying both a cookie and a bearer token is fail-safe because both identities belong to the
  caller. That argument does not hold once a token can carry another principal as subject.
  `IAgentCallerContext` / `AgentCaller` on api-server is likewise `(PrincipalId, Scopes)`.

## Requirements

1. **Grant on the link.** When approving a link (or later, on an approved link) the human chooses
   what the agent may do for them: "everything I can do" or a chosen set of their permissions, plus
   an optional expiry. The human can change or clear the grant; revoking the link ends it at once.
   The grant is stored with the link, in the agent-links slice.
2. **Never delegable,** whatever the grant says: managing the human's credentials or passkeys,
   approving, denying, or granting links, and changing the grant itself. No chains: an agent acting
   for H cannot delegate onward.
3. **Token.** An agent may ask, at issuance, to act for a human it has an approved, unexpired link
   to. The token then carries the subject (H) and the link id beside the actor (the agent). Without
   such a link the request is refused, as `unapproved_scope` is today.
4. **Effective rights** of a delegated request = H's current permissions ∩ the grant − the
   never-delegable set, evaluated per request, so a right H loses, a changed grant, an expiry, or a
   revoked link takes effect on the next request (and an issued token cannot outlive it).
5. **Caller resolution.** `ICurrentPrincipalAccessor` (and `AgentCaller`) expose the subject and
   the actor separately. Existing call sites that mean "whose data" read the subject; anything that
   records who did something reads the actor. Fix the merged-identity reasoning in the accessor's
   Design region for the delegated case (a delegated bearer plus a different cookie must not resolve
   to an arbitrary one).
6. **Reach.** An agent acting for H can call the human-feature contracts H can call, on whichever
   host serves them (today mostly web-server, cookie-only). Decide the route (accept the agent
   scheme on those endpoints, or another) and record why.
7. **Audit.** Every change made under delegation records the actor and the subject. Show it where
   the app already shows who changed something (for example "by Agent A for H").
8. **Human surface.** The human sees each linked agent, its grant, expiry, and last use, and can
   change or revoke it, from the existing link surface.
9. **Template scope.** Ship the mechanism with the grant choices above. Do not add per-resource
   grants, approval workflows for individual actions, or step-up prompts until a use case needs
   them; nothing in the design may block adding them later.

## Checklist

- [ ] Grant stored on the link, with expiry; change and revoke
- [ ] Never-delegable set enforced
- [ ] Token issuance for "act for H" on an approved link
- [ ] Effective rights evaluated per request (H's rights ∩ grant − never-delegable)
- [ ] Subject and actor separated in caller resolution; call sites updated
- [ ] Human-feature contracts reachable by a delegated agent; route decision recorded
- [ ] Actor and subject recorded on delegated changes and shown
- [ ] Human surface for grants on the link page
- [ ] Tests: allowed, beyond the grant, never-delegable, after H loses a right, after expiry, after
      revoke, no link, a delegated bearer plus another principal's cookie
- [ ] Gates: `dev build`, affected tests, `dev template-smoke --matrix` (flags affect which hosts
      exist), `ganda repo audit`

## Session

- Created: 291090 (2026-10-23)
- Assumptions checked against the code: 8617ceed-affd-42a4-9e40-3771671ae1d6 (2026-12-17), at Steven's request
- Rewritten as delegation, not impersonation, with Steven: 8617ceed-affd-42a4-9e40-3771671ae1d6 (2026-12-17)

## Notes

- Captured from Steven's chat on 2026-10-23. Owner: Architecture bot.
- Inspiration only: the intel evaluation of UniKon / Temper (denied actions become pending
  decisions a human approves at narrow, medium, or broad scope) is the shape of a later
  per-action approval, which requirement 9 leaves out:
  https://github.com/TimeWarpEngineering/timewarp-intel/blob/master/evaluations/2026-10-23-arni-unikon-temper-executable-statecharts.md
