#region Purpose
// Endpoint-centric contract for listing roles, optionally filtered by a name search.
#endregion

#region Design
// Search is the only query parameter, because it is the only member the handler reads (task
// 458-008 removed the unread UserId and the OData Top/Skip/Filter/OrderBy/ReturnTotalCount: the
// role catalog is small and the handler returns every match ordered by name). RoleDto is a flat
// read model separate from IRoleDetails because list rows are display-only, and Response derives
// from ListResponse to carry TotalCount (the match count). Permissions on RoleDto (task 182-004 / 206) feed list summary chips and
// RoleDetailPage drafts — fine for the small product role catalog (RoleIds.All + demo creates).
// AgentScopes on RoleDto (task 466) is the separate agent-scope list the same page edits.
// GetMockResponseFactory serves the SPA's MockWebApiService offline.
// [EndpointAuthorize] (task 182-002): admin.roles.read via PermissionIds — read half of the
// roles split (manage is Create/Update/Delete/SetRolePermissions). Server
// PermissionRequirementHandler evaluates via IPermissionEvaluator; SPA pages use
// PermissionIds.AdminRolesRead (182-003 claim policies).
// AuthenticationSchemes (task 158 / 161): identity-session + mock-identity-session so the
// generated FastEndpoint's AuthSchemes(...) invokes the mock handler under closed-box ingress
// tests. PermissionIds policies have no AddAuthenticationSchemes; Policies(...) alone would
// authenticate only the default identity-session scheme and non-admin mock principals would
// fall through as 401 instead of 403. See AuthenticationSchemeNames' Design region.
// Task 345: Search keeps roles whose name contains the term (case-insensitive), and
// [ReferenceableResource] makes this the "role" @ type in Ask, labelled by name.
// [Operation] names it roles.list for every transport; IQuery is its kind (tw-web-api-contracts).
// Clone: Immutable (get-only members), so a State clone can share the instance.
#endregion

namespace TimeWarp.Architecture.Features.Admin.Roles;

[ApiEndpoint]
[EndpointAuthorize
(
  Policy = PermissionIds.AdminRolesRead,
  AuthenticationSchemes = AuthenticationSchemeNames.IdentitySession + "," + AuthenticationSchemeNames.MockIdentitySession
)]
[ReferenceableResource("role", "Roles", IdProperty = nameof(GetRoles.RoleDto.RoleId), LabelProperty = nameof(GetRoles.RoleDto.Name))]
public static partial class GetRoles
{
  public const int MaxSearchLength = 200;

  [ApiRoute("api/admin/roles", HttpVerb.Get)]
  [Operation
  (
    "roles.list",
    Description = "List roles, optionally filtered by a name search.",
    Details = "Get a list of roles for display only.",
    Group = "admin.roles"
  )]
  public sealed partial class Query : IAuthApiRequest, IQueryStringRouteProvider, IQuery<OneOf<Response, SharedProblemDetails>>
  {
    [Description("Optional text; keeps roles whose name contains it, ignoring case. Omit to list every role.")]
    public string? Search { get; set; }

    public string GetRouteWithQueryString()
    {
      var nameValueCollection = new NameValueCollection
      {
        { nameof(Search), string.IsNullOrWhiteSpace(Search) ? null : Search.Trim() },
      };
      return $"{GetRoute()}?{this.GetQueryString(nameValueCollection)}";
    }
  }

  public sealed class Validator : AbstractValidator<Query>
  {
    public Validator()
    {
      RuleFor(x => x.Search).MaximumLength(MaxSearchLength);
    }
  }

  public sealed class Response : ListResponse<RoleDto>
  {
    public Response(int totalCount, RoleDto[] items) : base(totalCount, items) { }
  }

  public sealed class RoleDto : ICloneable
  {
    public object Clone() => this;

    [Description("The role's unique identifier.")]
    public RoleId RoleId { get; }
    [Description("The role's display name.")]
    public string Name { get; }
    [Description("What the role is for.")]
    public string Description { get; }

    [Description("Stored permission ids for this role (empty when none granted).")]
    public List<string> Permissions { get; }

    [Description("Stored agent scopes for this role (empty when the role approves none).")]
    public List<string> AgentScopes { get; }

    public RoleDto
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
    RoleDto[] items =
    [
      new(
        RoleId.From(RoleIds.Member),
        nameof(RoleIds.Member),
        "Default human principal after passkey login.",
        [PermissionIds.ProfileRead, PermissionIds.SettingsRead]),
      new(
        RoleId.From(RoleIds.Operator),
        nameof(RoleIds.Operator),
        "Marketplace and job oversight.",
        [PermissionIds.ProfileRead, PermissionIds.SettingsRead]),
      new(
        RoleId.From(RoleIds.Administrator),
        nameof(RoleIds.Administrator),
        "Tenant admin: principals, roles, settings.",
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
        ]),
      new(
        RoleId.From(RoleIds.Developer),
        nameof(RoleIds.Developer),
        "Template dogfood: demos and diagnostics.",
        [
          PermissionIds.DeveloperAccess,
          PermissionIds.DeveloperClaimsRead,
          PermissionIds.ProfileRead,
          PermissionIds.SettingsRead,
        ]),
    ];

    return request =>
    {
      string? search = (request as Query)?.Search?.Trim();
      RoleDto[] matches = string.IsNullOrEmpty(search)
        ? items
        : [.. items.Where(role => role.Name.Contains(search, StringComparison.OrdinalIgnoreCase))];
      return new Response(totalCount: matches.Length, matches);
    };
  }
}
