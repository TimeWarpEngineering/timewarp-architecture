#region Purpose
// Replace role permissions while preserving Administrator's core grants and human account management.
#endregion

#region Design
// Task 182-004: 404 when the role does not exist (same as GetRole/Update). Protected core runs
// BEFORE the write so Administrator cannot lose RolePermissionSeed.AdminPermissions; it stays an
// application rule (AdminLockoutGuards, 409), not a domain hook (task 461 resolution). Task 473:
// the write is Role.SetPermissions (full replace, duplicates collapse) saved through IRoleStore;
// the response echoes the role's canonical list after the save.
// IRoleStore.ExecuteRoleWriteAsync holds the shared lock from the role read through both checks
// and the save. Removing account management from the last active human returns 409.
// Task 634: DelegatedRightsGuard runs first. A delegated request on a role the acting agent holds
// is 403 delegated_self_escalation before anything is written.
#endregion

namespace TimeWarp.Architecture.Features.Admin.Roles.Application;

using static TimeWarp.Architecture.Features.Admin.Roles.SetRolePermissions;

public sealed partial class SetRolePermissions
{
  public class Handler : IRequestHandler<Command, OneOf<Response, SharedProblemDetails>>
  {
    private readonly IRoleStore RoleStore;
    private readonly DelegatedRightsGuard DelegatedRightsGuard;

    private readonly IPrincipalStore PrincipalStore;
    private readonly IEffectiveRolesResolver EffectiveRolesResolver;
    private readonly IRolePermissionStore RolePermissionStore;

    public Handler(IRoleStore roleStore, DelegatedRightsGuard delegatedRightsGuard,
      IPrincipalStore principalStore, IEffectiveRolesResolver effectiveRolesResolver, IRolePermissionStore rolePermissionStore)
    {
      PrincipalStore = principalStore;
      EffectiveRolesResolver = effectiveRolesResolver;
      RolePermissionStore = rolePermissionStore;
      RoleStore = roleStore ?? throw new ArgumentNullException(nameof(roleStore));
      DelegatedRightsGuard = delegatedRightsGuard ?? throw new ArgumentNullException(nameof(delegatedRightsGuard));
    }

    public async ValueTask<OneOf<Response, SharedProblemDetails>> Handle(
      Command command,
      CancellationToken cancellationToken)
    {
      SharedProblemDetails? selfEscalationSharedProblemDetails = await DelegatedRightsGuard
        .CheckRoleAsync(command.RoleId, cancellationToken)
        .ConfigureAwait(false);
      if (selfEscalationSharedProblemDetails is not null)
      {
        return selfEscalationSharedProblemDetails;
      }

      return await RoleStore.ExecuteRoleWriteAsync<OneOf<Response, SharedProblemDetails>>(async () =>
      {
        Role? role = await RoleStore.FindAsync(command.RoleId, cancellationToken).ConfigureAwait(false);
        if (role is null)
        {
          return GetRole.Handler.RoleNotFound(command.RoleId);
        }

        IReadOnlyList<string> requested = command.PermissionIds ?? [];
        SharedProblemDetails? protectedCoreSharedProblemDetails = AdminLockoutGuards.ProtectedCoreConflict(
          command.RoleId,
          requested);
        if (protectedCoreSharedProblemDetails is not null)
        {
          return protectedCoreSharedProblemDetails;
        }

        if (!await AdminLockoutGuards.CanReplacePermissionsAsync(
          command.RoleId, requested, PrincipalStore, EffectiveRolesResolver, RolePermissionStore, cancellationToken)
          .ConfigureAwait(false))
        {
          return AdminLockoutGuards.LastAdministratorConflict();
        }

        role.SetPermissions(requested);
        await RoleStore.UpdateAsync(role, cancellationToken).ConfigureAwait(false);

        return new Response(permissionIds: [.. role.Permissions.Select(permissionGrant => permissionGrant.PermissionId)]);
      }, cancellationToken).ConfigureAwait(false);
    }
  }
}
