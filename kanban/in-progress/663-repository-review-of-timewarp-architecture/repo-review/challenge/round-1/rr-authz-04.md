# RR-authz-04 by grok-4.7 (reviewer-grok)

I'll judge only RR-authz-04 against the review standard, the finding's evidence, and the cited code. Reading those sources first.

RR-authz-04 Revise

The assignment gap is real. The impact and the removal fix are not.

`CreateRole` mints `RoleId.New()` and saves it (`create-role-handler-application.cs:29-32`). `SetRolePermissions` and `SetRoleAgentScopes` load any stored role and replace its grants (`set-role-permissions-handler-application.cs:44-60`, `set-role-agent-scopes-handler-application.cs:49-58`). The Roles list shows that grant count. `RolesListPage.razor:31-33` tells an administrator to "Create custom roles via New Role", and `/Admin/Roles/New` is that page.

No product path assigns that role. The principal page renders only `RoleIds.All` (`PrincipalDetailPage.razor:323`). `SetPrincipalRoles.Validator` rejects every other id (`set-principal-roles-contracts.cs:48-50`), and `FluentValidationBehavior` runs before the handler (`web-application/mediator-behaviors.cs:11`). `EffectiveRolesResolver` returns only `RoleIds.All` (`effective-roles-resolver-application.cs:65`). `AdminLockoutGuards.SimulateEffectiveRoles` does the same (`admin-lockout-guards-application.cs:116`). Human permission expansion and `AgentScopeApproval` both read the resolver, and the approval Design says a dropped custom role id approves nothing. `DeleteRole` lines 13-15 record that a custom role is not effective. The only product writers of `SetRoleIdsAsync` are `SetPrincipalRoles` and `TryClaimFirstAdministrator`, which writes Administrator and Member. A direct store write of a custom id is still dropped by both filters. `UnknownRoleId_Should_FailValidation` locks the validator.

The grants are not a no-op. They are stored, listed, and editable. They never change a principal's rights. This is the web app, included by the default template. A generation with `web` false does not contain it.

Deleting `EnsureRemovable` is the wrong removal. `IRoleStore.RemoveAsync` calls it so a product role cannot be deleted whatever the caller checked (`i-role-store-application.cs:13-14`, `role-domain.cs:122-127`). `DeleteRole` is the only product caller. Keep the guard unless `RemoveAsync` goes with it.

Corrected claim:

Opportunity. An administrator can create a custom role and store permissions and agent scopes on it. The role and those grants are saved and shown. No product path assigns the role, and both effective-role filters drop every id outside the four product roles, so the grants never become a principal's permissions or approved agent scopes. `DeleteRole` deletes only those unheld roles.

Trigger (produced): New Role, then set permissions or agent scopes on that id, then try to give the role to someone.

Impact: the Roles page invites a catalog whose grants never authorize anyone. `DeleteRole`'s delegation guard does not fire for these roles, as its Design says.

Fix: remove the creation surface: `CreateRole`, `RolePage`, `OpenNewRole`, the Roles list invitation, and `DeleteRole`. Keep `EnsureRemovable` with `RemoveAsync`. The four product roles stay editable. To finish instead, the principal page and the validator must accept ids from `IRoleStore`, and both `EffectiveRolesResolver` and `SimulateEffectiveRoles` must keep stored ids that exist as roles. Deleting a held role must clear its assignment rows. `RoleIds.GetRoleName` returns "Unknown Role" for a custom id, so the principal page needs the role's name. The delegation guard already uses effective roles, so it applies once those ids are returned.

Recurrence: one test that creates a role, assigns it, and checks the permission, or the create surface is gone.

Status: complete
