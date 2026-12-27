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
// The store serializes the decision and replacement across targets. AdminLockoutGuards checks
// active human administrators and simulates defaults and bootstrap roles before a demotion.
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

      bool written = await PrincipalRoleStore.TrySetRoleIdsAsync(
        principalId, roleIds,
        () => AdminLockoutGuards.CanReplaceRolesAsync(
          principal, roleIds, PrincipalStore, EffectiveRolesResolver, RolePermissionStore,
          BootstrapOptions.Value, cancellationToken),
        cancellationToken).ConfigureAwait(false);
      if (!written)
      {
        return AdminLockoutGuards.LastAdministratorConflict();
      }

      IReadOnlyList<RoleId> stored = await PrincipalRoleStore
        .GetRoleIdsAsync(principalId, cancellationToken)
        .ConfigureAwait(false);

      return new Response([.. stored]);
    }

    internal static SharedProblemDetails PrincipalNotFound(PrincipalId principalId) => new()
    {
      Title = "Principal not found",
      Status = 404,
      Detail = $"No principal exists with id '{principalId}'."
    };
  }
}
