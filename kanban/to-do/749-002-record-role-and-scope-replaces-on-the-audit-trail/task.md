# Record role and scope replaces on the audit trail

Lands-with: 749

## Description

Record `principals.set-roles`, `roles.set-permissions`, `roles.set-agent-scopes`, and `principals.set-agent-scopes` on `audit.events`, using the port from 749-001. Each replace overwrites a set the domain does not keep. The audit row stores the previous ids and the new ids. Actor and subject come from the resolved caller pair.

## Checklist

- [ ] The store stages the audit intent after `ChangeTracker.Clear()`, inside the write `PostgresSave` already commits. The handler does not `Add` a tracked audit entity before that clear
- [ ] A delegated `principals.set-roles` stores the agent as actor, the human as subject, and the delegation id. When `DelegationId` is null, the subject equals the actor. The previous and new role ids are the before/after. `target_version` is omitted, because `PrincipalRoleAssignment` has no version. The write stays on `TrySetRoleIdsAsync`, which holds `LOCK TABLE identity.principal_roles IN SHARE ROW EXCLUSIVE MODE` until commit, checks `canWrite`, and reads the current assignments under that lock. The before ids are that read. A read taken before the lock is not the before image. As-of that principal is the latest committed replace. `SetRoleIdsAsync` does not take that lock and is not the audited path
- [ ] Two `TrySetRoleIdsAsync` calls for one principal both commit. The second waits, takes the lock after the first commits, and stores before ids equal to the first row's after ids. As-of that principal is the second replace
- [ ] `roles.set-permissions` and `roles.set-agent-scopes` store the previous and new ids, and `target_version` is the role version after the bump. `principals.set-agent-scopes` stores the previous and new scope ids the same way its target version works: omitted when the target is not an aggregate root
- [ ] Delegated self-escalation (`delegated_self_escalation`) commits `outcome = refused` on a context that is not holding the refused assignments, and the assignments do not change
- [ ] The four handlers do not copy `identity.account_locks`, merges, feedback activity, or the credit ledger into `audit.events`

## Depends on

- 749-001

## Notes

The rule is `skills/tw-audit-trail/SKILL.md`. The action strings are the `[Operation]` names on the contracts. The refused path returns the guard result before a write (`set-principal-roles-handler-application.cs`).

`organization_id` stays null. Identity and roles are deployment-global.
