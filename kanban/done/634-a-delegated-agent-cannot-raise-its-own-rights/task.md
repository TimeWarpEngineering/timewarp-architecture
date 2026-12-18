# A delegated agent cannot raise its own rights

## Description

Task 409 lets a linked agent act for its human, so an agent acting for an administrator with
"everything I can do" can call the admin endpoints. Most of that is the administrator's choice, and
it ends when the grant expires or the link is revoked.

There is one exception. An agent acting for someone can change **its own** standing rights: the
scopes or roles on its own principal, or the scopes and permissions of a role its principal holds.
Those changes don't expire, and they apply to the agent's own tokens with no link involved. So they
outlast the grant and survive a revoke, and they don't show on the link page where the human
reviews the agent.

A second case: an agent acting for an administrator can change that administrator's own roles,
for example remove their Administrator role when another admin exists (the last-admin guard only
protects the last one). The human cannot undo that alone: it needs another admin or the
`Authentication:BootstrapAdministratorPrincipalIds` break-glass.

Decision (Steven 2026-12-17): the administrator still chooses whether an agent may manage other
principals, agents and roles. Blocked: changes to the rights of either principal in the delegation,
the actor (self-escalation) and the subject (the human's own roles).

## Requirements

1. On a delegated request (the actor is an agent acting for a subject), refuse a change that targets
   the actor's own rights:
   - `set-principal-agent-scopes` where the target principal is the actor
   - `set-principal-roles` where the target principal is the actor **or the subject** (any change,
     adding or removing: the human changes their own roles from their own session)
   - `set-role-agent-scopes` and `set-role-permissions` where the actor's principal holds that
     role (directly or through any assignment `IEffectiveRolesResolver` counts)
   - any other admin write the walk finds that changes what the actor's own principal may do (check
     `create-role`, `update-role`, `delete-role` and the principal features)
2. The refusal is 403 with a named problem (for example `delegated_self_escalation`), returned
   before anything is written. The same request from the human's own session, or one that targets
   another principal or a role the actor doesn't hold, is unchanged.
3. The rule lives beside `DelegationRules` (`features/authorization/delegation-rules-contracts.cs`)
   and its Design region names it with the never-delegable set. It is enforced in one place that
   every affected handler uses, not copied into each one.
4. Add a recurrence check like 409's `AgentLinkDelegationReach_Given_`: a new admin write
   that changes a principal's or role's rights and doesn't apply the rule fails a test.

## Checklist

- [x] Self-escalation rule beside `DelegationRules`; Design region updated
- [x] Applied to principal scopes, principal roles, role scopes, role permissions, and any other self-affecting admin write found
- [x] Tests: delegated agent on itself (403), on the subject's roles (403), on another principal (allowed), on a role it holds (403), on a role it doesn't hold (allowed), human session on the same targets (allowed)
- [x] Recurrence check for new admin rights writes
- [x] `dev build` 0/0; affected tests; `dev template-smoke --matrix`; `ganda repo audit`

## Session

- Created: 8617ceed-affd-42a4-9e40-3771671ae1d6 (2026-12-17), from Steven after the 409 report: block a delegated agent from changing its own principal's scopes.
- Updated: same session (2026-12-18), Steven: also block a delegated agent from changing the roles of the human it acts for.
