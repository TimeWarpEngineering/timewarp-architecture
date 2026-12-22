#region Purpose
// Endpoint-centric contract for updating a role.
#endregion

#region Design
// The RoleId the Validator references is not declared here: the {RoleId:RoleId} segment in
// [ApiRoute] makes the source generator emit it on the partial Command, keeping route and
// body in one type. IRoleDetails lets the Validator compose the shared RoleDetailsValidator
// so update enforces the same field rules as create. GetMockResponseFactory lets the SPA's
// MockWebApiService serve this endpoint offline; the empty Response preserves OneOf typing.
// [EndpointAuthorize] (task 182-002): admin.roles.manage (PermissionIds); read is GetRoles/GetRole.
// AuthenticationSchemes (task 158, task 409): SessionOrAgentToken (both human sessions and a
// linked agent acting for its human) — see
// AuthenticationSchemeNames' Design region.
// [Operation] names it roles.update for every transport. IIdempotentCommand: the PUT replaces
// name and description, so a retry leaves the same state.
// CopyBeyondDetails copies RoleId from GetRole.Response. RoleId is a route id, not an
// IRoleDetails field, so From would otherwise leave it empty.
#endregion

namespace TimeWarp.Architecture.Features.Admin.Roles;

[ApiEndpoint]
[EndpointAuthorize
(
  Policy = PermissionIds.AdminRolesManage,
  AuthenticationSchemes = AuthenticationSchemeNames.SessionOrAgentToken
)]
public static partial class UpdateRole
{
  [ApiRoute("api/admin/roles/{RoleId:RoleId}", HttpVerb.Put)]
  [Operation("roles.update", Description = "Replace a role's name and description.", Group = "admin.roles")]
  public sealed partial class Command : IAuthApiRequest, IRoleDetails, IIdempotentCommand<OneOf<Response, SharedProblemDetails>>
  {
    public string Name { get; set; } = null!;
    public string Description { get; set; } = null!;

    static partial void CopyBeyondDetails(Command command, IRoleDetails sourceRoleDetails)
    {
      if (sourceRoleDetails is GetRole.Response roleResponse)
      {
        command.RoleId = roleResponse.RoleId;
      }
    }
  }

  public sealed class Validator : AbstractValidator<Command>
  {
    public Validator()
    {
      RuleFor(command => command.RoleId).NotEmpty();
      RuleFor(command => command).SetValidator(new RoleDetailsValidator());
    }
  }

  public sealed class Response;

  public static MockResponseFactory<Response> GetMockResponseFactory()
  {
    return _ => new Response();
  }
}
