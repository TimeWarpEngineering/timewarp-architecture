# Agent temporary access requests: agent asks, principal grants or rejects

## Description

An idea, not a design. Steven's words:

> We have ability to link an agent to a principal and often we would want them to have read access
> but occasionally they need more access, would be nice if they could request temp access and the
> principal could Grant or reject.

The shape of the idea:

- An agent is linked to a principal (this already exists).
- The agent's default access is read-only.
- When the agent needs more, it can request elevated access for a bounded time.
- The principal approves or rejects the request.
- Approved access ends on its own when the time is up.

## What exists today (checked against master, 2026-12-17)

The idea above assumes two things the code does not do. Read this before answering the questions.

- **The link exists, but it grants nothing.** `web/features/agent-links/` (task 205, revoke in
  603): an Agent principal requests a link to a Human principal, it starts Pending, only that human
  can approve or deny it, and the human can revoke an approved link. Nothing outside that slice reads
  the link: `IAgentHumanLinkStore` is used only there, and paid calls never consult it (locked 104
  decision 3). An approved link gives the agent no access to the human's data or actions.
- **There is no "read-only by default" level tied to the link.** An agent is its own principal
  (`PrincipalKind.Agent`) with an agent key. A token's scopes are approved at issuance
  (`complete-agent-token-issuance`, task 466): `identity:read` (the agent's own identity), plus the
  agent scopes of its effective roles, plus scopes granted directly on that principal. Asking for
  more returns 403 `unapproved_scope`.
- **Only an administrator widens an agent's scopes, and the grant has no expiry.**
  `SetPrincipalAgentScopes` and `SetRoleAgentScopes` are admin endpoints
  (`admin.principals.manage`). The linked human has no say in the agent's scopes.
- **What is time-bounded today is the token, not the grant.** Agent tokens last
  `TokenLifetimeMinutes` (default 15, max 60), with no refresh, and are DPoP-bound.
- **The scopes that exist** (`TimeWarp.Identity.AgentScopes`): `identity:read`, `demo:invoke`,
  `credential:manage` (the agent's own credentials), and `feedback:read` / `note` / `severity` /
  `status`. None of these reads or acts on a linked human's data.

So the real shape of this idea is two pieces, not one:

1. **Make the link mean something:** an approved link gives the agent some access on the human's
   behalf. Nothing does this today, so "the agent's default access" has to be defined first.
2. **Temporary elevation:** the agent asks for a scope it does not have, the linked human (not
   only an admin) grants it for a bounded time, and the grant expires on its own. The natural
   place is a time-bounded entry in the same approved-scopes set issuance already checks; the
   15-minute token lifetime means an expired grant stops working within one token.

Nothing below is decided. This task exists to capture the idea and the questions so a later pass
can turn it into a spec (and, if it earns it, a spike).

## Open questions

- **Scope:** what can be requested? A single resource, an action type, a whole area, or a named
  role? Who defines the levels?
- **Duration:** is the time bound chosen by the agent, by the principal, or fixed by policy? Is
  there a maximum?
- **Expiry:** what happens at expiry, and to work in flight? Can a grant be renewed or revoked
  early?
- **Request content:** what must the agent say (reason, resource, requested level, duration)?
- **Decision options:** only grant or reject, or also grant a narrower scope or shorter time than
  asked?
- **Audit trail:** what is recorded for each request, decision and use of the elevated access, and
  where is it kept and shown?
- **Notification channel:** how does the principal learn a request is waiting (in-app, email,
  chat, push), and what happens when nobody answers (timeout, default reject)?
- **Principal absent or delegated:** can a principal delegate approval, or set standing rules
  (for example, auto-approve a given scope)?
- **Abuse limits:** rate limits or repeated-request handling so an agent cannot wear the principal
  down.
- **Where it lives:** the link is the `agent-links` product slice and scopes are TimeWarp.Identity
  plus the admin principal/role grants. Does a human-granted, expiring scope live with the link, or
  as a new kind of grant in the approved-scopes set?
- **Acting on behalf:** what can a linked agent touch on the human's behalf at all? Today no scope
  names a human's resources.

## Related pattern (inspiration pointer only)

The intel evaluation of UniKon / Temper describes a similar pattern: denied actions become pending
decisions that a human approves at narrow, medium or broad scope. It is an inspiration pointer, not
a decision to adopt it.

- https://github.com/TimeWarpEngineering/timewarp-intel/blob/master/evaluations/2026-10-23-arni-unikon-temper-executable-statecharts.md

## Checklist

- [x] Review how the agent-to-principal link works today (see What exists today)
- [ ] Answer the open questions above
- [ ] Decide whether this becomes a spec, a spike, or stays an idea
- [ ] Write the spec or spike task if it proceeds

## Session

- Created: 291090 (2026-10-23)
- Assumptions checked against the code: 8617ceed-affd-42a4-9e40-3771671ae1d6 (2026-12-17), at Steven's request

## Notes

Captured from Steven's chat on 2026-10-23. Owner: Architecture bot. Not launched or claimed for
implementation.
