#region Purpose
// Server-side handler for SetPrincipalRoles: validates principal exists, last-admin, then write.
#endregion

#region Design
// 404 when IPrincipalStore has no principal — admin UI should only offer known rows, but race
// with concurrent delete/quarantine is still possible. Empty RoleIds is allowed (D10): store
// clears the assignment. A human's effective roles become {Member}; an agent's become empty.
// Response echoes the stored list
// (not effective) so clients can confirm the write; ListPrincipals re-reads effective roles.
// Route PrincipalId is PrincipalId typed id generated from {PrincipalId:PrincipalId}.
// Last-admin (task 182-004): before write, count principals whose *effective* roles grant
// admin.principals.manage. If exactly one such principal is the target and the proposed stored
// roles would leave them without that permission (after the kind-aware Member default and the
// bootstrap union),
// return 409 — prevents lockout of principal management. Uses AdminLockoutGuards +
// IEffectiveRolesResolver + IRolePermissionStore; store stays dumb.
// CheckLastAdministratorAsync: 409 when this write would remove admin.principals.manage from the
// only principal who currently has it (via effective roles + role permission expansion).
// Task 634: DelegatedRightsGuard runs first. A delegated request whose target is the acting agent
// or the human it acts for is 403 delegated_self_escalation before any read or write, whether it
// adds or removes roles; the human changes their own roles from their own session.
#endregion

namespace TimeWarp.Architecture.Features.Admin.Principals.Application;

using static TimeWarp.Architecture.Features.Admin.Principals.SetPrincipalRoles;

public sealed partial class SetPrincipalRoles
{
  public class Handler : IRequestHandler<Command, OneOf<Response, SharedProblemDetails>>
  {
    private readonly IPrincipalStore PrincipalStore;
    private readonly IPrincipalRoleStore PrincipalRoleStore;
    private readonly IEffectiveRolesResolver EffectiveRolesResolver;
    private readonly IRolePermissionStore RolePermissionStore;
    private readonly IOptions<BootstrapAdministratorOptions> BootstrapOptions;
    private readonly DelegatedRightsGuard DelegatedRightsGuard;

    public Handler(
      IPrincipalStore principalStore,
      IPrincipalRoleStore principalRoleStore,
      IEffectiveRolesResolver effectiveRolesResolver,
      IRolePermissionStore rolePermissionStore,
      IOptions<BootstrapAdministratorOptions> bootstrapOptions,
      DelegatedRightsGuard delegatedRightsGuard)
    {
      DelegatedRightsGuard = delegatedRightsGuard ?? throw new ArgumentNullException(nameof(delegatedRightsGuard));
      PrincipalStore = principalStore;
      PrincipalRoleStore = principalRoleStore;
      EffectiveRolesResolver = effectiveRolesResolver;
      RolePermissionStore = rolePermissionStore;
      BootstrapOptions = bootstrapOptions;
    }

    public async ValueTask<OneOf<Response, SharedProblemDetails>> Handle(
      Command command,
      CancellationToken cancellationToken)
    {
      PrincipalId principalId = command.PrincipalId;

      SharedProblemDetails? selfEscalationSharedProblemDetails = await DelegatedRightsGuard
        .CheckPrincipalAsync(principalId, cancellationToken)
        .ConfigureAwait(false);
      if (selfEscalationSharedProblemDetails is not null)
      {
        return selfEscalationSharedProblemDetails;
      }

      Principal? principal = await PrincipalStore
        .GetPrincipalAsync(principalId, cancellationToken)
        .ConfigureAwait(false);

      if (principal is null)
      {
        return PrincipalNotFound(principalId);
      }

      IReadOnlyList<RoleId> roleIds = command.RoleIds ?? [];

      SharedProblemDetails? lastAdminSharedProblemDetails = await CheckLastAdministratorAsync(
          principal,
          roleIds,
          cancellationToken)
        .ConfigureAwait(false);
      if (lastAdminSharedProblemDetails is not null)
      {
        return lastAdminSharedProblemDetails;
      }

      await PrincipalRoleStore
        .SetRoleIdsAsync(principalId, roleIds, cancellationToken)
        .ConfigureAwait(false);

      IReadOnlyList<RoleId> stored = await PrincipalRoleStore
        .GetRoleIdsAsync(principalId, cancellationToken)
        .ConfigureAwait(false);

      return new Response([.. stored]);
    }

    private async Task<SharedProblemDetails?> CheckLastAdministratorAsync(
      Principal targetPrincipal,
      IReadOnlyList<RoleId> proposedStoredRoleIds,
      CancellationToken cancellationToken)
    {
      IReadOnlyList<Principal> principals = await PrincipalStore
        .ListPrincipalsAsync(cancellationToken)
        .ConfigureAwait(false);

      List<PrincipalId> currentAdmins = [];
      foreach (Principal candidatePrincipal in principals.Where(principal => principal.MergedIntoPrincipalId is null))
      {
        IReadOnlyList<RoleId> effective = await EffectiveRolesResolver
          .GetEffectiveRoleIdsAsync(candidatePrincipal.Id, cancellationToken)
          .ConfigureAwait(false);

        bool hasManage = await AdminLockoutGuards
          .RolesGrantPermissionAsync(
            effective,
            PermissionIds.AdminPrincipalsManage,
            RolePermissionStore,
            cancellationToken)
          .ConfigureAwait(false);

        if (hasManage)
        {
          currentAdmins.Add(candidatePrincipal.Id);
        }
      }

      if (currentAdmins.Count != 1 || currentAdmins[0] != targetPrincipal.Id)
      {
        return null;
      }

      HashSet<PrincipalId> bootstrapIds = AdminLockoutGuards.ParseBootstrapPrincipalIds(
        BootstrapOptions.Value.BootstrapAdministratorPrincipalIds);

      IReadOnlyList<RoleId> proposedEffective = AdminLockoutGuards.SimulateEffectiveRoles(
        targetPrincipal.Id,
        proposedStoredRoleIds,
        (await PrincipalStore.ResolveSuccessorsAsync(bootstrapIds, cancellationToken).ConfigureAwait(false)).Values.ToHashSet(),
        targetPrincipal.PrincipalKind);

      bool stillHasManage = await AdminLockoutGuards
        .RolesGrantPermissionAsync(
          proposedEffective,
          PermissionIds.AdminPrincipalsManage,
          RolePermissionStore,
          cancellationToken)
        .ConfigureAwait(false);

      return stillHasManage ? null : AdminLockoutGuards.LastAdministratorConflict();
    }

    internal static SharedProblemDetails PrincipalNotFound(PrincipalId principalId) => new()
    {
      Title = "Principal not found",
      Status = 404,
      Detail = $"No principal exists with id '{principalId}'."
    };
  }
}
