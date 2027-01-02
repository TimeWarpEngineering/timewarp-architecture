---
name: tw-tenancy
description: Opt-in multi-tenancy for a generated TimeWarp.Architecture app. Organizations, workspaces, membership, tenant isolation, request resolution, per-tenant brand composition, and cross-tenant grants. Use when adding a tenant, an organization, a workspace, a membership, a tenant filter, row-level security, a tenant brand, or a cross-tenant grant. Accepted design from task 729. The template has no tenancy symbol until task 729-001.
---

# Tenancy (opt-in)

**Status.** Accepted design from task 729, pending implementation in `729-001` through `729-005`. The template symbols today are `grpc`, `api`, `web`, `yarp`, and `postgres`. There is no `tenancy` symbol, and `TemplateSmokeMatrix` has no tenancy variant. Task 729-001 adds the symbol and the variant, then replaces this status with the availability those files actually have, and checks the generated copy of this skill against `.template.config/template.json`.

why: task 729 review M7

**Rule.** When the flag exists, multi-tenancy is off unless the app is generated with `--tenancy true`. A single-tenant app has no organization column, no tenant switcher, and no tenant filter. Do not add a nullable organization id for a later flag.

The symbol is `tenancy`, a `.template.config/template.json` bool, `defaultValue` false. `(!tenancy)` excludes the feature folders and the row-level-security migration. Shared files use `#if (tenancy)` and `#if (tenancy && postgres)`. `DefineConstants` lists `tenancy` only on the monorepo projects that compile those regions. `TemplateSmokeMatrix` has an explicit tenancy-on variant. A flag that defaults to false is never generated on by the flag-off matrix.

why: task 729

## Isolation

Filters and a write stamp run on every host, including the in-memory stores. `PostgresDbModule` does not register a `DbContext` when the connection string is empty, so the same predicate lives in those stores.

On PostgreSQL the filter is named when this EF pin lets a later unnamed filter replace an earlier one. `SaveChanges` rejects a missing context or an `OrganizationId` that does not match it. A normal tenant save does not change `OrganizationId` to a different organization. Reassignment is an explicit move in a context allowed to write the destination.

Row-level security is the second layer. It is not protection on today's logins. `AddPostgres` creates no second login, and the Neon pooled and direct strings use the same role. Add it only with an app role that is not a superuser, does not have `BYPASSRLS`, and does not own the tables. If that role must remain the owner, set `FORCE ROW LEVEL SECURITY`. Superusers and `BYPASSRLS` still bypass.

`set_config('timewarp.organization_id', id, true)` runs after the transaction begins, inside the execution-strategy delegate. `EnableRetryOnFailure` does not open a transaction. `PostgresSave.ExecuteAsync` begins one only for a write when none is current. A read that would otherwise auto-commit enters a transaction first. Session `SET` is forbidden. The pooled string sets `No Reset On Close=true`, and `SET LOCAL` outside a transaction does nothing.

The policy is `FOR ALL` with the same `WITH CHECK` as `USING`, on the ownership column. A missing or blank setting matches nothing. Design-time and the migration role are not the web request path. Foreign-key checks bypass row security, so an existence error can reveal that some other tenant's key exists. Document that limit. The role split still happens. A second permissive policy is not the discovery path: permissive policies for one command are combined with OR, and a `FOR SELECT` principal policy would expose the caller's rows through ordinary queries.

`IgnoreQueryFilters`, `ExecuteSql`, and `SqlQueryRaw` stay off tenant data.

Membership discovery runs before an organization is selected. The `FOR ALL` policy then matches no row, and a principal predicate in the application cannot override it. The read is `timewarp.memberships_for_caller()`. It takes no principal id and no organization id. It reads `current_setting('timewarp.principal_id', true)` and returns no rows when that setting is missing or blank. The host sets the setting from the authenticated session, inside the transaction, never from a request argument. The function returns only that principal's membership id, organization id, and membership kind, plus the organization slug and name the switcher shows. It does not join business tables. The function is `SECURITY DEFINER`. Its owner bypasses row security: the table owner when the app role does not own the tables, otherwise a migration role that has `BYPASSRLS` and is not the app role. `search_path` is pinned. The app role is granted `EXECUTE` only. A direct `SELECT`, `INSERT`, `UPDATE`, or `DELETE` still uses the `FOR ALL` policy, so a missing organization setting matches nothing and a tenant write stays fail-closed. The function does not set `timewarp.organization_id`. On the in-memory host the same read is a store method with the same filter.

why: task 729 review M1

## Model

`Organization` is «ApplicationRoot» and the only isolation owner. `Workspace` is a different aggregate, aggregated by `Organization` (`Restrict`, both ends non-navigable). Business roots that opt in are aggregated by `Organization`. The ownership matrix is `tw-aggregate-pattern`.

`WorkspaceId` is an optional plain association. The workspace end is `0..*` and the business end is `0..1`, so the foreign key is not a unique `WithOne`. PostgreSQL `NO ACTION` rejects a workspace delete while any row points at it. The in-memory store refuses that delete too, because it has no foreign key. Location is a kind on `Workspace`, not a third type. The folder protocol is not the isolation key. A later tree does not inherit `OrganizationId` unless that column is stored on its rows.

A business row may name only a workspace in its own organization. The emitter writes a single-column `HasForeignKey` on `WorkspaceId` (`entity-type-configuration-emitter.cs`), and foreign-key checks bypass row security, so that key accepts another organization's workspace. The same-organization constraint is a composite foreign key `(OrganizationId, WorkspaceId)` referencing `Workspace (OrganizationId, Id)`, with a unique index on `Workspace (OrganizationId, Id)`. A null `WorkspaceId` skips the key (`MATCH SIMPLE`). The constraint is `DEFERRABLE INITIALLY DEFERRED`: one transaction may move a workspace and the rows that point at it, and a commit that still pairs a row with another organization's workspace is rejected. The in-memory store rejects that same save. Task 729-002 adds this key in the entity configuration. Extending the emitter is not required for it. The generated single-column key may remain; it does not prove the organizations match.

why: task 729 review M2

## Resolution

The HTML document's tenant is `/o/{slug}/...` or a verified hostname that maps to one organization. An unverified `Host` is ignored. When the path contains `/o/{slug}` and the `Host` is verified, both must name the same organization, and that organization is the document tenant. When they name different organizations, or the slug names no organization, the server rejects the request before it renders HTML or loads tenant data. A verified host with no slug is that organization's document. An unverified host with no slug is the platform shell. Brand document URLs and the base href for that document include the same tenant. `<base href="/"/>` with `href="brand.css"` does not.

why: task 729 review M4

`/api/...` and gRPC do not carry the slug. The server authorizes the organization id the caller sends against a membership or a bound grant. It does not compare that id to the URL path and it does not read `Referer`. A cookie and `localStorage` are not the authority.

`AgentTokenGrant` may carry an organization id set at issuance. The handler sets the context from the grant. A grant without one fails tenant endpoints. A request header cannot widen the grant. The optional field may ship in packed `timewarp-identity`. The database column stays in the web feature excluded by `(!tenancy)`.

A background payload carries the organization id. The queue shipped in task 728. The copy made at enqueue is where that id lives (`tw-audit-trail`). An empty context still fails closed. `FormDraftState` keys include the organization id before a draft is stored for a tenant page. `BrandThemeScript` may keep the shared light/dark mode. It does not persist a tenant seed into `fluentui-blazor:theme-settings`. One origin has one installed manifest. A verified host is the install that belongs to one organization.

## Membership

Membership is its own aggregate, aggregated by `Organization` (`Restrict`), with `MembershipKind` `Owner` or `Member`. It does not store a `RoleId`. `RoleIds.AdministratorRoleId` includes `admin.access`. Platform roles, `EffectiveRolesResolver`, `PrincipalRoleClaimsTransformation`, and `PermissionEvaluator` stay the deployment catalog. A tenant endpoint reads the membership for the ambient organization from its own session field. `admin.access` does not satisfy it. Custom per-tenant permission bundles are deferred.

The aggregate has one typed `MembershipId`. The model reader requires exactly one «Id» on an aggregate root (`domain-class-reader.cs`), and the emitter maps that `Id` as the primary key (`entity-type-configuration-emitter.cs`). A composite-key «Row» cannot be the aggregated part (`ownership-graph.cs` requires an «AggregateRoot»). This design does not widen the generator.

`OrganizationId` is that aggregation's foreign key. The graph names it from the whole (`ownership-graph.cs`). An «Index» may name only a declared stored attribute or `Id` (`domain-class-reader-storage.cs`). An attribute with the generated foreign key's name is rejected (`ownership-graph-checks.cs`). The unique pair is not an «Index». A second `IEntityTypeConfiguration<Membership>`, discovered with the generated configuration, calls `HasIndex` on `(OrganizationId, PrincipalId)` with `IsUnique()`. The generated configuration stays `HasKey` on `MembershipId` and does not emit that index. The model test builds the EF model and asserts the unique index. The in-memory store rejects a second membership for the same pair. Extending the index reader is not required.

why: task 729 review round 2 M3

View As remains task 730. A view-as context is not a write context. If it sets the tenant setting, that transaction is read only.

## Brand

A tenant mark is composed over the deployment `BrandOptions` section. `BrandOptions` does not read a tenant (`tw-brand`). Empty fields inherit before validation. The allow-list is the product name, asset references, and hex colors. Save uses `IsProductName`, `IsAssetReference`, and `IsHexColor` on the composed value, then rejects it unless these hold, expanding `#RGB` first:

- `OnPrimary` at 4.5:1 on `Primary`
- `Primary` and `Secondary` at 4.5:1 on `#ffffff`
- `Primary` (the light focus ring) and `Highlight` at 3:1 on `#ffffff`
- `PrimaryDark` and `SecondaryDark` at 4.5:1 on `#303030`
- `HighlightDark` at 3:1 on `#303030`

The shipped `Tokens.Secondary` is `#0085b2`. Its sRGB contrast on `#ffffff` is 4.2018:1. The other shipped colors in the list above pass. A tenancy-enabled composition does not lower those ratios. Before tenant overrides apply, an empty role color that fails its pair is replaced by the tenancy default for that role. Those defaults are the shipped values except `Secondary`, which is `#006f96` (sRGB contrast 5.654:1 on `#ffffff`: the shipped blue, red channel still zero, darkened until the pair clears 4.5:1 with margin). A value the tenant set is kept, and a composed result that fails a pair is still rejected. A name-only override against the shipped section therefore inherits `#006f96` and can save. A generation without `tenancy` still serves `#0085b2`.

why: task 729 review M6

The three anonymous documents render that composition for the document tenant. The ETag is the composed bytes. Assets are URLs until task 731. There is no tenant CSS. Component CSS still reads `--twe-*` role tokens only.

## Grants

The sharing organization owns `CrossTenantGrant` by aggregation. The grantee column is `GranteeOrganizationId`. An optional principal restriction names one principal. Scopes are an owned value list. `ExpiresAt` empty does not expire. A set `ExpiresAt` is expired at that instant and after.

The grant row is filtered by the sharing organization, so the grantee cannot read it through the tenant policy. `timewarp.grants_for_caller()` is the read that lists the caller's grants before the sharing organization is selected. It uses the same owner, `search_path`, and `EXECUTE` grant as `memberships_for_caller()`. It takes no arguments. It returns grants whose `GranteeOrganizationId` is an organization that principal belongs to, and whose principal restriction is empty or equals the principal setting. A blank principal setting returns no rows. It does not set `timewarp.organization_id`. On the in-memory host the same read is a store method.

Every use checks current state. There is no allow cache. The sequence is:

1. The host sets `timewarp.principal_id` from the authenticated session and leaves `timewarp.organization_id` unset.
2. `grants_for_caller()` returns the candidate. A missing row fails closed and does not set the sharing organization.
3. The server checks that the grant is not revoked, that `ExpiresAt` is empty or still in the future, that `GranteeOrganizationId` is an organization the caller belongs to, that the principal restriction is empty or equals the authenticated principal, and that the operation is one of the grant's scopes.
4. A failed check does not set `timewarp.organization_id` and does not insert a use record.
5. When every check passes, the server sets the context to the sharing organization for that transaction only, limited to the grant's scopes. The use record is inserted in that same transaction.

`Revoke` is a mutation by the sharing organization. The use record is aggregated with `Restrict`, or is insert-only with no delete path. It is not a composition.

why: task 729 review M5

## What stays deployment-global

Principal, Credential, Role, `principal_roles`, Profile, Feedback, SiteSettings, and the credit ledger stay deployment-global. They are not tenant-safe. Feedback remains a deployment inbox until a later task opts that slice in.
