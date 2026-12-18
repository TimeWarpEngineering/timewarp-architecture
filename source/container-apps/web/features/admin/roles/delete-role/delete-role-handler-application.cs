#region Purpose
// Server-side handler for the DeleteRole command.
#endregion

#region Design
// Task 473: a missing id reuses GetRole's 404-shaped problem details so all roles handlers report
// absence identically. A product role (RoleIds.All) answers 409: the rule is Role.IsProductRole in
// the domain, and IRoleStore.RemoveAsync enforces it again (Role.EnsureRemovable), so this check
// only turns the refusal into a problem value instead of an exception. Removing a custom role
// removes its permission and agent-scope rows with it (owned children).
// Task 634: DelegatedRightsGuard runs first. Deleting a role the acting agent holds changes the
// agent's own rights, so a delegated request on such a role is 403 delegated_self_escalation, ahead
// of the product-role 409. Today only a custom role can be deleted and no custom role is an
// effective role (EffectiveRolesResolver keeps RoleIds.All), so the guard matters once a custom
// role can be held; it is here so that change cannot skip the rule.
#endregion

namespace TimeWarp.Architecture.Features.Admin.Roles.Application;

using static TimeWarp.Architecture.Features.Admin.Roles.DeleteRole;

public sealed partial class DeleteRole
{
  public class Handler : IRequestHandler<Command, OneOf<Response, SharedProblemDetails>>
  {
    private readonly IRoleStore RoleStore;
    private readonly DelegatedRightsGuard DelegatedRightsGuard;

    public Handler(IRoleStore roleStore, DelegatedRightsGuard delegatedRightsGuard)
    {
      RoleStore = roleStore ?? throw new ArgumentNullException(nameof(roleStore));
      DelegatedRightsGuard = delegatedRightsGuard ?? throw new ArgumentNullException(nameof(delegatedRightsGuard));
    }

    public async ValueTask<OneOf<Response, SharedProblemDetails>> Handle(Command command, CancellationToken cancellationToken)
    {
      SharedProblemDetails? selfEscalationSharedProblemDetails = await DelegatedRightsGuard
        .CheckRoleAsync(command.RoleId, cancellationToken)
        .ConfigureAwait(false);
      if (selfEscalationSharedProblemDetails is not null)
      {
        return selfEscalationSharedProblemDetails;
      }

      Role? role = await RoleStore.FindAsync(command.RoleId, cancellationToken).ConfigureAwait(false);
      if (role is null)
      {
        return GetRole.Handler.RoleNotFound(command.RoleId);
      }

      if (role.IsProductRole)
      {
        return ProductRoleNotDeletable(command.RoleId);
      }

      await RoleStore.RemoveAsync(role.Id, cancellationToken).ConfigureAwait(false);
      return new Response();
    }

    internal static SharedProblemDetails ProductRoleNotDeletable(RoleId roleId) => new()
    {
      Title = "Product role cannot be deleted",
      Status = 409,
      Detail = $"Role '{roleId}' is a product role (Member, Operator, Administrator, Developer) and cannot be deleted."
    };
  }
}
