# RR-authz-06 by grok-4.7 (reviewer-grok)

I'll judge only RR-authz-06 against the review standard, the finding's evidence, and the cited code. Reading those sources first.

The finding claims an N+1 query on the principal list and role save. I'll read those handlers and the role resolver they call.

RR-authz-06 Uphold

Both handlers walk every principal and await one store call before the next. `ListPrincipals.Handler` loads the full set at `list-principals-handler-application.cs:60-62`, then at lines 84-89 calls `GetEffectiveRoleIdsAsync` once per row. `CheckLastAdministratorAsync` does the same at `set-principal-roles-handler-application.cs:107-125`, then calls `RolesGrantPermissionAsync` on that principal's effective roles.

`EfPrincipalRoleStore.GetRoleIdsAsync` (`ef-principal-role-store-infrastructure.cs:48-53`) is one `AsNoTracking` query per id. `EffectiveRolesResolver` (`effective-roles-resolver-application.cs:44-57` and `:82-107`) issues `GetPrincipalAsync` only when that list is empty. `EfPrincipalStore.GetPrincipalAsync` (`ef-principal-store-infrastructure.cs:75-77`) is also `AsNoTracking`, so the principals already loaded are not reused. Passkey registration stores roles only through `TryClaimFirstAdministratorAsync` (`complete-passkey-registration-handler-application.cs:147`); later humans keep an empty assignment, and the resolver's Design region makes Member their effective role. A roleless member on a role save is therefore three round-trips: role rows, the principal, and Member's permissions.

`RolesGrantPermissionAsync` (`admin-lockout-guards-application.cs:74-84`) stops at the first role that grants `admin.principals.manage`. `RoleIds.All` is Member, Operator, Administrator, Developer, and only the Administrator seed grants that permission (`role-permission-seed-application.cs:40-46`). A roleless member holds only Member, so the check is one permission query. A principal who also holds Administrator stops there, and any role later in `All` is not read. `EfRolePermissionStore` (`ef-role-permission-store-infrastructure.cs:31-37`) has no cache, so the same Member read is repeated for every roleless account.

`ListPrincipals` returns `items.Length` and the whole array (`list-principals-handler-application.cs:103`). Its Design region says sorting is in memory and there is no paging yet. Profiles are already one `FindManyAsync` (lines 67-69). Passkey and agent registration are anonymous (`complete-passkey-registration-contracts.cs:30`, `complete-agent-key-registration-contracts.cs:34`). The abuse window allows 10 registrations per minute per IP (`abuse-rate-limit-options-application.cs:49-53`). Postgres is the template default (`template.json` `postgres.defaultValue`), and `PostgresDbModule` swaps in the EF stores when a connection string is present. With no connection string the same loops hit the in-memory dictionaries. The finding leaves the latency of 1,000 and 10,000 principals as a hypothesis, which matches the code: the query count is visible, the timing is not.

A batch on `IEffectiveRolesResolver` that takes the principals already loaded can read every assignment in one query and use `PrincipalKind` from that list, which removes the extra principal reads. For the check, resolve the roles that grant `admin.principals.manage`, then take stored holders of those roles, every bootstrap id when Administrator is among them (`effective-roles-resolver-application.cs:59-63`), and every roleless human when Member is among them. That is the set `GetEffectiveRoleIdsAsync` counts today. A command-count test for N principals would lock the batch in.

Status: complete
