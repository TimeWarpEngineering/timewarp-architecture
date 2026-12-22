#region Purpose
// Client-only contract for the signed-in user's role and permission grants (SPA mock / Entra demos).
#endregion

#region Design
// Not the identity "who am I" read — that is GetCurrentSession (cookie session / PrincipalId +
// server-expanded Permissions). This shape is application grants for SPA mock demos and the
// SPA mock path (projects Role + permission claims). Entra sessions use identity-session +
// GetCurrentSession (RFC 219 D10); there is no WASM MSAL claims factory.
// Roles are Guids from RoleIds; Permissions are PermissionIds strings (task 182-003 — Modules /
// ModuleIds deleted). The mock factory returns per-user responses keyed by MockUserIds; unknown
// users get full access because the mock optimizes for demo friction, not security.
// [ClientOnlyContract]: no server endpoint and no YARP ingress prefix (task 107/ingress tests).
// Rehomed under Features.Identity (task 104-021) so web/features no longer carries a near-empty
// authentication/ peer of identity/.
#endregion

namespace TimeWarp.Architecture.Features.Identity;

public static partial class GetCurrentUser
{
  [ApiRoute(RouteTemplate: "api/users/current", HttpVerb.Get)]
  [ClientOnlyContract("Served by SPA mock mode; no server grants endpoint in the template.")]
  public sealed partial class Query : IAuthApiRequest, IQuery<OneOf<Response, SharedProblemDetails>>
  {
    public PrincipalId PrincipalId { get; set; }
  }

  public sealed class Validator : AbstractValidator<Query>
  {
    public Validator()
    {
      RuleFor(query => query.PrincipalId).NotEmpty();
    }
  }

  public sealed class Response
  {
    public Response
    (
      List<RoleId> roles,
      List<string> permissions
    )
    {
      Roles = roles;
      Permissions = permissions;
    }

    [Description("Roles to which the current user belongs (from RoleIds).")]
    public List<RoleId> Roles { get; init; }

    [Description("Permission ids the current user holds (from PermissionIds). SPA projects these as ClaimType claims.")]
    public List<string> Permissions { get; init; }
  }

  public static MockResponseFactory<Response> GetMockResponseFactory()
  {
    return CreateMockResponse;
  }

  private static Response CreateMockResponse(IApiRequest apiRequest)
  {
    var query = (Query)apiRequest;

    var responseCreators = new Dictionary<PrincipalId, Func<Response>>
    {
      { MockUserIds.SystemAdminPrincipalId, CreateMockResponseForAdministrator },
      { MockUserIds.DeveloperPrincipalId, CreateMockResponseForDeveloper },
    };

    Response response =
      responseCreators.TryGetValue
      (
        query.PrincipalId,
        out Func<Response>? responseCreator
      ) ? responseCreator() : CreateMockResponseForUnknown();

    return response;
  }

  private static Response CreateMockResponseForUnknown()
  {
    return new Response
    (
      roles:
      [
        RoleIds.MemberRoleId,
        RoleIds.AdministratorRoleId,
        RoleIds.DeveloperRoleId
      ],
      permissions: [.. PermissionIds.All]
    );
  }

  private static Response CreateMockResponseForAdministrator()
  {
    return new Response
    (
      roles:
      [
        RoleIds.MemberRoleId,
        RoleIds.AdministratorRoleId,
        RoleIds.DeveloperRoleId
      ],
      permissions: [.. PermissionIds.All]
    );
  }

  private static Response CreateMockResponseForDeveloper()
  {
    return new Response
    (
      roles: [RoleIds.MemberRoleId, RoleIds.DeveloperRoleId],
      permissions:
      [
        PermissionIds.DeveloperAccess,
        PermissionIds.DeveloperClaimsRead,
        PermissionIds.ProfileRead,
        PermissionIds.SettingsRead,
      ]
    );
  }
}

