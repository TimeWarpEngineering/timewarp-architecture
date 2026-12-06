#region Purpose
// Endpoint-centric contract for fetching a single role to populate an edit form.
#endregion

#region Design
// RoleId is not declared on the Query: the {RoleId:RoleId} segment in [ApiRoute] makes the
// source generator emit it on the partial, and the min(1) route constraint replaces a
// FluentValidation rule for it. Response implements IRoleDetails so the edit form binds the
// same shape it submits via UpdateRole. Permissions (task 182-004 / 206) is the role's stored
// permission membership from IRolePermissionStore — RoleDetailPage edits the bundle, not IRoleDetails.
// AgentScopes (task 466) is the role's stored agent-scope list, separate from Permissions.
// GetMockResponseFactory lets the SPA's MockWebApiService serve this endpoint offline with
// deterministic RoleIds data.
// [EndpointAuthorize] (task 182-002): admin.roles.read (PermissionIds); manage is separate.
// AuthenticationSchemes (task 158): identity-session + mock-identity-session — see
// AuthenticationSchemeNames' Design region.
// [Operation] names it roles.get for every transport; IQuery is its kind (tw-web-api-contracts).
// The route id is the whole request: no query string (task 458-008 removed the unread UserId).
#endregion

namespace TimeWarp.Architecture.Features.Admin.Roles;

[ApiEndpoint]
[EndpointAuthorize
(
  Policy = PermissionIds.AdminRolesRead,
  AuthenticationSchemes = AuthenticationSchemeNames.IdentitySession + "," + AuthenticationSchemeNames.MockIdentitySession
)]
public static partial class GetRole
{
  [ApiRoute("api/admin/roles/{RoleId:RoleId}", HttpVerb.Get)]
  [Operation
  (
    "roles.get",
    Description = "Get one role with its stored permission ids.",
    Details = "Get a role by its unique identifier for possible editing.",
    Group = "admin.roles"
  )]
  public sealed partial class Query : IAuthApiRequest, IQuery<OneOf<Response, SharedProblemDetails>>;

  public sealed class Validator : AbstractValidator<Query>
  {
    public Validator()
    {
      RuleFor(x => x.RoleId).NotEmpty();
    }
  }

  public sealed partial class Response : IRoleDetails
  {
    [Description("The role's unique identifier.")]
    public RoleId RoleId { get; }
    public string Name { get; set; }
    public string Description { get; set; }

    [Description("Stored permission ids for this role (empty when none granted).")]
    public List<string> Permissions { get; }

    [Description("Stored agent scopes for this role (empty when the role approves none).")]
    public List<string> AgentScopes { get; }

    public Response
    (
      RoleId roleId,
      string name,
      string description,
      List<string>? permissions = null,
      List<string>? agentScopes = null
    )
    {
      if (roleId.IsEmpty)
      {
        throw new ArgumentException("RoleId cannot be empty.", nameof(roleId));
      }

      RoleId = roleId;
      Name = Guard.Against.NullOrEmpty(name);
      Description = Guard.Against.NullOrEmpty(description);
      Permissions = permissions ?? [];
      AgentScopes = agentScopes ?? [];
    }
  }

  public static MockResponseFactory<Response> GetMockResponseFactory()
  {
    return _ =>
      new Response
      (
        roleId: RoleId.From(RoleIds.Administrator),
        name: nameof(RoleIds.Administrator),
        description: "The Administrator role is for administrators. And has access to all modules.",
        permissions:
        [
          PermissionIds.AdminAccess,
          PermissionIds.AdminRolesRead,
          PermissionIds.AdminRolesManage,
          PermissionIds.AdminPrincipalsRead,
          PermissionIds.AdminPrincipalsManage,
          PermissionIds.AdminProfilesRead,
          PermissionIds.AdminFeedbackRead,
          PermissionIds.AdminFeedbackManage,
          PermissionIds.ProfileRead,
          PermissionIds.SettingsRead,
        ]
      );
  }
}
