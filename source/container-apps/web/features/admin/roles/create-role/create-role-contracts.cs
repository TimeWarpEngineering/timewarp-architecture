#region Purpose
// Endpoint-centric contract for creating a role.
#endregion

#region Design
// [ApiRoute] drives source generation of the FastEndpoint and the Command's route members
// (hence partial). Implementing IRoleDetails lets the Validator compose the shared
// RoleDetailsValidator, so create and update forms enforce identical rules.
// GetMockResponseFactory lets the SPA's MockWebApiService serve this endpoint with no
// backend running; the response echoes a well-known RoleIds constant for determinism.
// [EndpointAuthorize] (task 182-002): admin.roles.manage (PermissionIds) — write half of the
// roles split; list/get use admin.roles.read. This attribute gates the server.
// AuthenticationSchemes (task 158, task 409): SessionOrAgentToken (both human sessions and a
// linked agent acting for its human) — see
// AuthenticationSchemeNames' Design region.
// [Operation] names it roles.create for every transport. ICommand, not IIdempotentCommand:
// a retried create makes a second role.
#endregion

namespace TimeWarp.Architecture.Features.Admin.Roles;

[ApiEndpoint]
[EndpointAuthorize
(
  Policy = PermissionIds.AdminRolesManage,
  AuthenticationSchemes = AuthenticationSchemeNames.SessionOrAgentToken
)]
public static partial class CreateRole
{
  [ApiRoute("api/admin/roles", HttpVerb.Post)]
  [Operation("roles.create", Description = "Create a role.", Group = "admin.roles")]
  public sealed partial class Command : IAuthApiRequest, IRoleDetails, ICommand<OneOf<Response, SharedProblemDetails>>
  {
    [Description("The role's display name.")]
    public string Name { get; set; } = null!;
    [Description("What the role is for.")]
    public string Description { get; set; } = null!;
  }

  public sealed class Validator : AbstractValidator<Command>
  {
    public Validator()
    {
      RuleFor(command => command).SetValidator(new RoleDetailsValidator());
    }
  }

  public sealed class Response
  {
    [Description("The identifier of the newly created role.")]
    public RoleId RoleId { get; }

    public Response(RoleId roleId)
    {
      if (roleId.IsEmpty)
      {
        throw new ArgumentException("RoleId cannot be empty.", nameof(roleId));
      }

      RoleId = roleId;
    }
  }

  public static MockResponseFactory<Response> GetMockResponseFactory()
  {
    return _ => new Response(RoleIds.AdministratorRoleId);
  }
}
