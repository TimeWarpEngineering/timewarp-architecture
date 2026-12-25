# RR-authz-01 by grok-4.7 (reviewer-grok)

I'll judge RR-authz-01 against the review standard, the finding, and the cited code. Reading those sources first.

The finding claims the last-administrator check counts accounts that cannot administer and is not atomic. I'll read the lockout path, principal states, and the merge behavior it depends on.

RR-authz-01 Revise

Corrected claim: Violation. `CheckLastAdministratorAsync` counts every principal whose effective roles grant `admin.principals.manage`, with no `IsActive` or kind test, and that count is not in the same critical section as the write. A human who can still sign in can be removed, or two humans can remove each other, until nobody can manage principals.

The count is the loop at `set-principal-roles-handler-application.cs:107-129`. `ListPrincipalsAsync` returns every row (`ef-principal-store-infrastructure.cs:81-90`, `in-memory-principal-store.cs:132-142`). `RolesGrantPermissionAsync` expands roles with no authentication scheme (`admin-lockout-guards-application.cs:65-86`). Any count other than one, or one principal who is not the target, allows the write (`set-principal-roles-handler-application.cs:132-134`). The write is a later `SetRoleIdsAsync` (`:91-93`).

Trigger, produced, agent. The principal page offers `RoleIds.All` for every principal (`PrincipalDetailPage.razor:323-328`), and the validator accepts any product role (`set-principal-roles-contracts.cs:48-50`). Saving Administrator on an agent is allowed because the sole human is not the target. On the human's later demotion the count is 2. An agent token never expands role permissions (`permission-evaluator-application.cs:69-72`); `AgentScopePermissionSeed` grants no `admin.*`. Cookie, passkey, and agent-token authentication all reject `IsActive != true`, and passkey and Entra principals are human. The agent cannot call the endpoint. The clause "roles are how agent scopes are approved" does not belong: `AgentScopeApproval` unions role scopes, direct principal grants, and `identity:read`. Assigning Administrator is a separate save.

Trigger, produced, retired row — narrower than written. The cited RR-identity-01 merge does not show two administrators and does not demote a working one. The first passkey holds Administrator; the later Microsoft account stays a Member because `TryClaimFirstAdministratorAsync` sees the existing row (`ef-principal-role-store-infrastructure.cs:105-113`). The merge leaves those role rows in place, so the only counted administrator is the retired source, who can no longer sign in (`principal.cs:54`, `web-server-authentication.cs:149`). The lockout is already complete, and this handler never runs. The demotion this check allows is a second produced sequence: both humans hold a manage-granting role (the two-admin case the test at `principals-authorization-list-set-roles-tests.cs:147` already sets up), then one is merged into the other. The retired row still counts, the survivor is demoted, and only the retired row remains.

Trigger, produced, race. Two humans who can both administer send the demotion together. Each request sees a count of 2 and both `SaveChanges` calls commit. EF `SetRoleIdsAsync` (`ef-principal-role-store-infrastructure.cs:58-82`) is its own save. The in-memory store replaces the dictionary entry with no lock (`in-memory-principal-role-store-application.cs:37-55`); `FirstAdminGateLock` covers only the first-admin claim. This drops the count to zero. It is a separate failure from counting an account that cannot sign in.

Impact. With empty `BootstrapAdministratorPrincipalIds`, nobody can manage principals. Recovery is a bootstrap id or a database edit. The Design region at `set-principal-roles-handler-application.cs:12-19` says this check prevents that. The tests at `:115` and `:147` cover one human and two active humans only.

Remedy. Count a principal only when `IsActive` and `PrincipalKind.Human`, then keep the permission test so bootstrap humans and a non-Administrator role that grants `admin.principals.manage` still count. `IsActive` is already `!IsQuarantined && MergedIntoPrincipalId is null`; `Quarantine()` has no product caller. Put that count and the write in one critical section on both stores: a serializable transaction on EF, and the in-memory gate lock around the same pair. Leave `TryClaimFirstAdministratorAsync` out of this fix. Its retired Administrator row is the upheld RR-identity-01 result; ignoring that row would make the next passkey registration the administrator (`complete-passkey-registration-handler-application.cs:147`).

Recurrence. One handler test with an agent holding Administrator beside one human, one with an inactive human holding it beside one active human, and a two-writer test on both role stores.

Status: complete
