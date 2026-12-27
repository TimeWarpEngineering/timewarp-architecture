# Prevent role permission edits from removing the last active human administrator

Lands-with: 698

## Description

Task 698 found that SetRolePermissions can leave nobody able to manage accounts. Grant Operator both admin.roles.manage and admin.principals.manage, move the sole administrator to Operator, then remove admin.principals.manage from Operator. ProtectedCoreConflict protects only Administrator.

## Depends on

- 698

## Checklist

- [ ] Reproduce this sequence in a handler test and expect 409 with the previous grants intact.
- [ ] Use AdminLockoutGuards to check the proposed grants against active humans and effective roles, including bootstrap administrators.
- [ ] Serialize the check and role-permission write with role assignments and competing permission edits in memory and PostgreSQL.
- [ ] Test concurrent assignment and grant removal on both stores and verify a safe edit still succeeds.
