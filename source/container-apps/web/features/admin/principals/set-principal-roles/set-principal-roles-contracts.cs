#region Purpose
// Endpoint-centric contract for replacing a principal's stored product roles.
#endregion

#region Design
// Task 147-004: PUT api/admin/principals/{PrincipalId}/roles — full replace (D10 empty allowed).
// The resolver then applies Member for a human and no role for an agent or a service. Validator
// requires each RoleId ∈ RoleIds.All. Handler returns 404
// when the principal is missing. [EndpointAuthorize] (task 182-002): admin.principals.manage
// (PermissionIds); ListPrincipals uses admin.principals.read.
// PrincipalId comes from the route segment (source-generated on partial Command).
// AuthenticationSchemes (task 158, task 409): SessionOrAgentToken (both human sessions and a
// linked agent acting for its human) — see
// AuthenticationSchemeNames' Design region.
// constructor: Fully qualify product RoleIds — Command.RoleIds property would otherwise shadow the type.
#endregion

namespace TimeWarp.Architecture.Features.Admin.Principals;

[ApiEndpoint]
[EndpointAuthorize
(
  Policy = PermissionIds.AdminPrincipalsManage,
  AuthenticationSchemes = AuthenticationSchemeNames.SessionOrAgentToken
)]
public static partial class SetPrincipalRoles
{
  [ApiRoute("api/admin/principals/{PrincipalId:PrincipalId}/roles", HttpVerb.Put)]
  [Operation
  (
    "principals.set-roles",
    Description = "Replace the stored roles of a principal.",
    Details = "Replace stored roles for a principal.",
    Group = "admin.principals"
  )]
  public sealed partial class Command : IAuthApiRequest, ICommand<OneOf<Response, SharedProblemDetails>>
  {
    [Description("Ids of the product roles the principal holds after the change.")]
    public List<RoleId> RoleIds { get; set; } = [];
  }

  public sealed class Validator : AbstractValidator<Command>
  {
    public Validator()
    {
      RuleFor(command => command.PrincipalId).NotEmpty();
      RuleFor(command => command.RoleIds).NotNull();
      RuleForEach(command => command.RoleIds)
        .Must(static roleId => global::TimeWarp.Architecture.Features.RoleIds.All.Contains(roleId))
        .WithMessage("Each RoleId must be a product role (RoleIds.All).");
    }
  }

  public sealed class Response
  {
    [Description("Ids of the roles assigned to the principal.")]
    public List<RoleId> RoleIds { get; }

    public Response(List<RoleId> roleIds)
    {
      RoleIds = roleIds ?? [];
    }
  }

  public static MockResponseFactory<Response> GetMockResponseFactory()
  {
    return _ => new Response([RoleIds.MemberRoleId, RoleIds.AdministratorRoleId]);
  }
}
