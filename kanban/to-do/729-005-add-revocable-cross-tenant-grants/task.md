# Add revocable cross-tenant grants

Lands-with: 729

## Description

Add a revocable, audited grant from one organization to another, isolated with the tenant rows from task 729-003. The shape is `skills/tw-tenancy/SKILL.md`. A grant is not a role and not a second owner.

## Checklist

- [ ] The sharing organization owns `CrossTenantGrant` by aggregation. The grantee column is `GranteeOrganizationId`. An optional principal restriction names one principal. Scopes are an owned value list. `ExpiresAt` empty does not expire
- [ ] `timewarp.grants_for_caller()` lists the caller's grants before the sharing organization is selected, with the same owner, `search_path`, and `EXECUTE` grant as `memberships_for_caller()`. The in-memory store applies the same filter. The sequence in `tw-tenancy` sets `timewarp.organization_id` to the sharing organization only after the current-state checks pass, and it inserts the use record in that same transaction
- [ ] A request is denied, and the sharing organization is not set, when the grant is expired, the caller is not in `GranteeOrganizationId`, the principal restriction names someone else, the operation is outside the grant's scopes, or the grant is revoked. A successful use inserts the use record
- [ ] The use record is aggregated with `Restrict`, or is insert-only with no delete path. It is not a composition of the grant
- [ ] The grant rows carry the sharing organization's id and take the filter, the write stamp, and the row-level-security policy from task 729-003
- [ ] The `AgentTokenGrant` organization column lives in the web feature excluded by `(!tenancy)`. The handler sets context from the grant issued in task 729-001. A request header cannot widen it
- [ ] The feature folder is excluded by `(!tenancy)`. A single-tenant generation has no grant table and no grant switcher

## Depends on

- 729-002
- 729-003

## Notes

View As stays task 730. A grant is a write the grantee is allowed, not a read-only impersonation.
