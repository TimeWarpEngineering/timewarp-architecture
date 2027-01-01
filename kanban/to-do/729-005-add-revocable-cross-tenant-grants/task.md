# Add revocable cross-tenant grants

Lands-with: 729

## Description

Add a revocable, audited grant from one organization to another, isolated with the tenant rows from task 729-003. The shape is `skills/tw-tenancy/SKILL.md`. A grant is not a role and not a second owner.

## Checklist

- [ ] The sharing organization owns `CrossTenantGrant` by aggregation. The grantee column is `GranteeOrganizationId`. Scopes are an owned value list
- [ ] `Revoke` is checked on every request that uses the grant. A revoked grant fails closed
- [ ] The use record is aggregated with `Restrict`, or is insert-only with no delete path. It is not a composition of the grant
- [ ] The grant rows carry the sharing organization's id and take the filter, the write stamp, and the row-level-security policy from task 729-003
- [ ] The `AgentTokenGrant` organization column lives in the web feature excluded by `(!tenancy)`. The handler sets context from the grant issued in task 729-001. A request header cannot widen it
- [ ] The feature folder is excluded by `(!tenancy)`. A single-tenant generation has no grant table and no grant switcher

## Depends on

- 729-002
- 729-003

## Notes

View As stays task 730. A grant is a write the grantee is allowed, not a read-only impersonation.
