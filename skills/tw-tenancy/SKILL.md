---
name: tw-tenancy
description: Opt-in multi-tenancy for a generated TimeWarp.Architecture app. Organizations, workspaces, membership, tenant isolation, request resolution, per-tenant brand composition, and cross-tenant grants. Use when adding a tenant, an organization, a workspace, a membership, a tenant filter, row-level security, a tenant brand, or a cross-tenant grant. Off unless the app is generated with --tenancy true.
---

# Tenancy (opt-in)

**Rule.** Multi-tenancy is off unless the app is generated with `--tenancy true`. A single-tenant app has no organization column, no tenant switcher, and no tenant filter. Do not add a nullable organization id for a later flag.

The symbol is `tenancy`, a `.template.config/template.json` bool, `defaultValue` false. `(!tenancy)` excludes the feature folders and the row-level-security migration. Shared files use `#if (tenancy)` and `#if (tenancy && postgres)`. `DefineConstants` lists `tenancy` only on the monorepo projects that compile those regions. `TemplateSmokeMatrix` has an explicit tenancy-on variant. A flag that defaults to false is never generated on by the flag-off matrix.

why: task 729

## Isolation

Filters and a write stamp run on every host, including the in-memory stores. `PostgresDbModule` does not register a `DbContext` when the connection string is empty, so the same predicate lives in those stores.

On PostgreSQL the filter is named when this EF pin lets a later unnamed filter replace an earlier one. `SaveChanges` rejects a missing context or an `OrganizationId` that does not match it. A normal tenant save does not change `OrganizationId` to a different organization. Reassignment is an explicit move in a context allowed to write the destination.

Row-level security is the second layer. It is not protection on today's logins. `AddPostgres` creates no second login, and the Neon pooled and direct strings use the same role. Add it only with an app role that is not a superuser, does not have `BYPASSRLS`, and does not own the tables. If that role must remain the owner, set `FORCE ROW LEVEL SECURITY`. Superusers and `BYPASSRLS` still bypass.

`set_config('timewarp.organization_id', id, true)` runs after the transaction begins, inside the execution-strategy delegate. `EnableRetryOnFailure` does not open a transaction. `PostgresSave.ExecuteAsync` begins one only for a write when none is current. A read that would otherwise auto-commit enters a transaction first. Session `SET` is forbidden. The pooled string sets `No Reset On Close=true`, and `SET LOCAL` outside a transaction does nothing.

The policy is `FOR ALL` with the same `WITH CHECK` as `USING`, on the ownership column. A missing or blank setting matches nothing. Design-time and the migration role are not the web request path. Foreign-key checks bypass row security, so an existence error can reveal that some other tenant's key exists. Document that limit. The role split still happens.

`IgnoreQueryFilters`, `ExecuteSql`, and `SqlQueryRaw` stay off tenant data. Listing the caller's memberships is a principal-scoped query, not the tenant filter.

## Model

`Organization` is «ApplicationRoot» and the only isolation owner. `Workspace` is a different aggregate, aggregated by `Organization` (`Restrict`, both ends non-navigable). Business roots that opt in are aggregated by `Organization`. The ownership matrix is `tw-aggregate-pattern`.

`WorkspaceId` is an optional plain association. The workspace end is `0..*` and the business end is `0..1`, so the foreign key is not a unique `WithOne`. PostgreSQL `NO ACTION` rejects a workspace delete while any row points at it. The in-memory store refuses that delete too, because it has no foreign key. Location is a kind on `Workspace`, not a third type. The folder protocol is not the isolation key. A later tree does not inherit `OrganizationId` unless that column is stored on its rows.

## Resolution

The HTML document's tenant is `/o/{slug}/...` or a verified hostname that maps to one organization. An unverified `Host` is ignored. Brand document URLs and the base href for that document include the same tenant. `<base href="/"/>` with `href="brand.css"` does not.

`/api/...` and gRPC do not carry the slug. The server authorizes the organization id the caller sends against a membership or a bound grant. It does not compare that id to the URL path and it does not read `Referer`. A cookie and `localStorage` are not the authority.

`AgentTokenGrant` may carry an organization id set at issuance. The handler sets the context from the grant. A grant without one fails tenant endpoints. A request header cannot widen the grant. The optional field may ship in packed `timewarp-identity`. The database column stays in the web feature excluded by `(!tenancy)`.

A background payload carries the organization id. No queue exists yet (task 728). An empty context still fails closed. `FormDraftState` keys include the organization id before a draft is stored for a tenant page. `BrandThemeScript` may keep the shared light/dark mode. It does not persist a tenant seed into `fluentui-blazor:theme-settings`. One origin has one installed manifest. A verified host is the install that belongs to one organization.

## Membership

Membership is its own aggregate, aggregated by `Organization` (`Restrict`), keyed by organization and principal, with `MembershipKind` `Owner` or `Member`. It does not store a `RoleId`. `RoleIds.AdministratorRoleId` includes `admin.access`. Platform roles, `EffectiveRolesResolver`, `PrincipalRoleClaimsTransformation`, and `PermissionEvaluator` stay the deployment catalog. A tenant endpoint reads the membership for the ambient organization from its own session field. `admin.access` does not satisfy it. Custom per-tenant permission bundles are deferred.

View As remains task 730. A view-as context is not a write context. If it sets the tenant setting, that transaction is read only.

## Brand

A tenant mark is composed over the deployment `BrandOptions` section. `BrandOptions` does not read a tenant (`tw-brand`). Empty fields inherit before validation. The allow-list is the product name, asset references, and hex colors. Save uses `IsProductName`, `IsAssetReference`, and `IsHexColor` on the composed value, then rejects it unless these hold, expanding `#RGB` first:

- `OnPrimary` at 4.5:1 on `Primary`
- `Primary` and `Secondary` at 4.5:1 on `#ffffff`
- `Primary` (the light focus ring) and `Highlight` at 3:1 on `#ffffff`
- `PrimaryDark` and `SecondaryDark` at 4.5:1 on `#303030`
- `HighlightDark` at 3:1 on `#303030`

The three anonymous documents render that composition for the document tenant. The ETag is the composed bytes. Assets are URLs until task 731. There is no tenant CSS. Component CSS still reads `--twe-*` role tokens only.

## Grants

The sharing organization owns `CrossTenantGrant` by aggregation. The grantee column is `GranteeOrganizationId`. Scopes are an owned value list. `Revoke` is checked on every request. The use record is aggregated with `Restrict`, or is insert-only with no delete path. It is not a composition.

## What stays deployment-global

Principal, Credential, Role, `principal_roles`, Profile, Feedback, SiteSettings, and the credit ledger stay deployment-global. They are not tenant-safe. Feedback remains a deployment inbox until a later task opts that slice in.
