# Add organization, workspace, and membership aggregates

Lands-with: 729

## Description

Add `Organization`, `Workspace`, and `Membership` under the `tenancy` flag, using the ownership rules in `skills/tw-tenancy/SKILL.md` and `tw-aggregate-pattern`. Platform roles stay the deployment catalog. This task does not add query filters, row-level security, brand composition, or grants.

## Checklist

- [ ] `Organization` is «ApplicationRoot» and the only isolation owner. `Workspace` is a different aggregate, aggregated by `Organization` (`Restrict`, both ends non-navigable). Location is a kind on `Workspace`
- [ ] A business root that opts in is aggregated by `Organization`. `WorkspaceId` is an optional plain association whose workspace end is `0..*` and whose business end is `0..1`, so the foreign key is not a unique `WithOne`
- [ ] PostgreSQL `NO ACTION` rejects a workspace delete while any row points at it. The in-memory store refuses that same delete
- [ ] A composite foreign key `(OrganizationId, WorkspaceId)` references `Workspace (OrganizationId, Id)`, with a unique index on that pair, `DEFERRABLE INITIALLY DEFERRED`. The in-memory store rejects a save whose non-null `WorkspaceId` belongs to another organization, rejects a save that leaves that pair crossed after a move, and accepts a save that moves the workspace and the row into the same organization. The generated single-column `WorkspaceId` key is not this check
- [ ] `Membership` is aggregated by `Organization` (`Restrict`), with one typed `MembershipId` and `MembershipKind` `Owner` or `Member`. A unique index on `(OrganizationId, PrincipalId)` rejects a second membership for that pair. It does not store a `RoleId`. It does not point at `RoleIds.AdministratorRoleId`. The generator stays one «Id» per aggregate root. The model does not declare an «Index» on `OrganizationId`
- [ ] The generated mapping maps `MembershipId` as the primary key and does not emit `HasIndex` for `(OrganizationId, PrincipalId)`. A second `IEntityTypeConfiguration<Membership>` adds that unique index. The built EF model has the unique index. A second membership for the same pair is rejected
- [ ] `Role`, `principal_roles`, `EffectiveRolesResolver`, `PrincipalRoleClaimsTransformation`, and `PermissionEvaluator` stay the deployment catalog. A tenant endpoint reads membership for the ambient organization from its own session field. `admin.access` does not satisfy it
- [ ] The in-memory membership list takes the authenticated principal and returns only that principal's memberships. It does not use the tenant filter and it does not call `IgnoreQueryFilters`. The PostgreSQL function that can see those rows under row-level security is task 729-003
- [ ] The feature folders are excluded by `(!tenancy)`. Principal, Credential, Role, `principal_roles`, Profile, Feedback, SiteSettings, and the credit ledger gain no organization column

## Depends on

- 729-001

## Notes

The folder protocol is not the isolation key. A later tree does not inherit `OrganizationId` unless that column is stored on its rows. Custom per-tenant permission bundles stay deferred.
