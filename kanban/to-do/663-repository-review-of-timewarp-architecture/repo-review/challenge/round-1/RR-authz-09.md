# RR-authz-09 by grok-4.7 (reviewer-grok)

I'll judge only RR-authz-09 against the review standard, the finding's evidence, and the cited code.

The finding says the effective-roles rule is duplicated. I'll read both copies and how callers use them.

RR-authz-09 Uphold

Trigger (produced). `SetPrincipalRoles` on the only principal whose effective roles grant `admin.principals.manage`. The handler counts current administrators with `EffectiveRolesResolver.GetEffectiveRoleIdsAsync` (`set-principal-roles-handler-application.cs:114-116`) and judges the proposed stored list with `AdminLockoutGuards.SimulateEffectiveRoles` (`:140-144`) after `ParseBootstrapPrincipalIds` (`:137-138`). Both copies ship in the web app.

On every input that check can pass, the two copies return the same roles. For stored roles, the loaded principal's kind, and the same bootstrap strings: an empty stored list yields `{Member}` for `Human` and `{}` for `Agent` or `Service` (`effective-roles-resolver-application.cs:101-106`, `admin-lockout-guards-application.cs:99-104`); a non-empty list is taken as a set; a bootstrap id unions `Administrator` and `Member` for any kind; the result is filtered and ordered by `RoleIds.All` (`role-ids-contracts.cs:47-53`, resolver `:59-65`, simulate `:110-116`). A missing row becomes `Member` only in the resolver (`:101-103`). The check never simulates a missing row: the handler returns 404 first (`set-principal-roles-handler-application.cs:74-77`) and passes `targetPrincipal.PrincipalKind`. Both parsers keep a non-empty `Guid` and drop every other string (resolver `:68-79`, guard `:119-130`).

`IEffectiveRolesResolver`'s Purpose calls this the single source of truth (`i-effective-roles-resolver-application.cs:2`, Design `:6-15`). The guard's Design says `SimulateEffectiveRoles` mirrors it so a proposed outcome matches post-write resolution (`admin-lockout-guards-application.cs:13-16`). No test calls both with the same stored roles, kind, and bootstrap ids. The resolver tests and `SimulateEffective_Empty_Should_Be_Member` / `SimulateEffective_RolelessAgent_Should_BeEmpty` stand apart.

Impact. The 409 and the roles that take effect after the write stay aligned only while the copies stay in step. A one-sided edit of the Member default, the non-human case, the bootstrap union, the `RoleIds.All` filter, or the Guid parse makes the lockout decision differ from `GetEffectiveRoleIdsAsync`. Session, claims, permission evaluation, agent-scope approval, and list/get principal all read the resolver, so they follow the edited copy and the check does not.

Checked and left standing. The SPA empty-`RoleIds` fallback (`identity-session-authentication-state-provider.cs:70-72`) is a client default for a payload that already left the server. It has no kind and no bootstrap. Every other server caller uses `GetEffectiveRoleIdsAsync`. Agreement on today's check is what this Opportunity claims: the Design requires one algorithm, and the code keeps it by hand.

Remedy. One pure function of stored roles, kind, and bootstrap ids is the smaller fix. The check cannot call `GetEffectiveRoleIdsAsync`, because the proposed roles are not stored yet (handler Design `:8-10`). `SimulateEffectiveRoles` already has that shape. The resolver should call it after its reads, mapping a missing row to `Human` before the call, and both parsers should be that one Guid filter. Removing the simulator without the pure function would make the check write in order to read. A comparison test would leave both copies in place.

Status: complete
