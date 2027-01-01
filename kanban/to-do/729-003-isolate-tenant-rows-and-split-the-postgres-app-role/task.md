# Isolate tenant rows and split the Postgres app role

Lands-with: 729

## Description

Enforce fail-closed isolation for tenant-owned rows on every host, then add PostgreSQL row-level security behind an app role that is not today's login. The binding rules are `skills/tw-tenancy/SKILL.md`. Today's `AddPostgres` login and the Neon role shared by the pooled and direct strings are not that protection.

## Checklist

- [ ] A named EF query filter and a write stamp run when PostgreSQL is on. `SaveChanges` rejects a missing context or an `OrganizationId` that does not match it. A normal tenant save does not change `OrganizationId` to a different organization
- [ ] The same predicate runs in the in-memory stores. `PostgresDbModule` registers no `DbContext` when the connection string is empty
- [ ] `IgnoreQueryFilters`, `ExecuteSql`, and `SqlQueryRaw` stay off tenant data. Membership discovery is `timewarp.memberships_for_caller()` from `tw-tenancy`, not a predicate on the tenant policy. A direct read or write with `timewarp.organization_id` unset still matches nothing, and the write fails
- [ ] PostgreSQL: `memberships_for_caller()` with `timewarp.principal_id` set and `timewarp.organization_id` unset returns only that principal's memberships. Both unset returns no rows. Another principal's memberships are absent. A direct read of a tenant table with the organization setting unset returns no rows, and a write fails
- [ ] PostgreSQL: a business row in organization A that references a workspace of organization B is rejected by the composite foreign key from task 729-002. A transaction that moves the workspace and the row together commits. A commit that leaves the pair crossed is rejected. Row-level security does not provide this check, because foreign-key checks bypass it
- [ ] Row-level security ships only with an app role that is not a superuser, does not have `BYPASSRLS`, and does not own the tables. If that role must remain the owner, set `FORCE ROW LEVEL SECURITY`. The migration that creates it is excluded by `(!tenancy)`
- [ ] `set_config('timewarp.organization_id', id, true)` runs after the transaction begins, inside the execution-strategy delegate, for reads and writes. A read that would auto-commit enters a transaction first. Session `SET` is forbidden
- [ ] The policy is `FOR ALL` with the same `WITH CHECK` as `USING`. A missing or blank setting matches nothing. Design-time and the migration role are not the web request path
- [ ] Foreign-key checks still bypass row security. The limit is documented beside the policy. A document-tenant read for the organization in context still returns that organization's public brand fields

## Depends on

- 729-002

## Notes

A view-as path that sets the same setting is task 730, and that transaction is read only. Do not open writes by setting the tenant GUC alone.
