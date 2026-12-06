#region Purpose
// Endpoint-centric contract for replacing a role's permission membership (role as bundle).
#endregion

#region Design
// Task 182-004: PUT api/admin/roles/{RoleId}/permissions — full replace of one role's permission ids
// (Role.SetPermissions, task 473). RoleId from route (source-generated on partial Command). Validator
// requires every PermissionId ∈ PermissionIds.All (catalog only — no free-form strings).
// [EndpointAuthorize] admin.roles.manage; AuthenticationSchemes identity-session +
// mock-identity-session (same as Create/Update/Delete). Handler enforces protected-core on
// Administrator (RolePermissionSeed.AdminPermissions cannot be stripped); that rule is not in the
// Role aggregate.
// Response echoes stored permission ids after write.
// [Operation] names it roles.set-permissions for every transport. IIdempotentCommand: the PUT is
// a full replace, so a retry leaves the same grants.
// constructor: Fully qualify product PermissionIds — Command.PermissionIds property would otherwise shadow.
#endregion

namespace TimeWarp.Architecture.Features.Admin.Roles;

[ApiEndpoint]
[EndpointAuthorize
(
  Policy = PermissionIds.AdminRolesManage,
  AuthenticationSchemes = AuthenticationSchemeNames.IdentitySession + "," + AuthenticationSchemeNames.MockIdentitySession
)]
public static partial class SetRolePermissions
{
  [ApiRoute("api/admin/roles/{RoleId:RoleId}/permissions", HttpVerb.Put)]
  [Operation
  (
    "roles.set-permissions",
    Description = "Replace a role's permission ids.",
    Details = "Replace stored permission ids for a role.",
    Group = "admin.roles"
  )]
  public sealed partial class Command : IAuthApiRequest, IIdempotentCommand<OneOf<Response, SharedProblemDetails>>
  {
    [Description("The complete list of permission ids the role is granted. Each must be a product permission id.")]
    public List<string> PermissionIds { get; set; } = [];
  }

  public sealed class Validator : AbstractValidator<Command>
  {
    public Validator()
    {
      RuleFor(x => x.RoleId).NotEmpty();
      RuleFor(x => x.PermissionIds).NotNull();
      RuleForEach(x => x.PermissionIds)
        .Must(static id => global::TimeWarp.Architecture.Features.PermissionIds.All.Contains(id))
        .WithMessage("Each PermissionId must be a product permission (PermissionIds.All).");
    }
  }

  public sealed class Response
  {
    [Description("The permission ids stored for the role after the write.")]
    public List<string> PermissionIds { get; }

    public Response(List<string> permissionIds)
    {
      PermissionIds = permissionIds ?? [];
    }
  }

  public static MockResponseFactory<Response> GetMockResponseFactory()
  {
    return _ => new Response(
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
    ]);
  }
}
