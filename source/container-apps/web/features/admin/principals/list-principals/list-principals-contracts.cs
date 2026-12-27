#region Purpose
// Endpoint-centric contract for listing principals with effective roles for the admin UI.
#endregion

#region Design
// Task 147-004: admin Principals list (D9) — flat PrincipalSummaryDto rows, no detail page.
// RoleIds on each row are *effective* roles (IEffectiveRolesResolver), not raw store rows.
// [EndpointAuthorize] (task 182-002): admin.principals.read (PermissionIds); SetPrincipalRoles
// uses admin.principals.manage. GetMockResponseFactory serves SPA MockWebApiService offline.
// AuthenticationSchemes (task 158, task 409): SessionOrAgentToken (both human sessions and a
// linked agent acting for its human) — see
// AuthenticationSchemeNames' Design region.
// Task 328: rows gain DisplayName and Email from the profile, populated only when the caller
// holds admin.profiles.read (null otherwise; agents and principals without a profile are null).
// Search (contains, case-insensitive, on display name or email), SortBy, and SortDescending
// order the whole list server-side; search and profile-field sorts need admin.profiles.read
// (403 without it). Search MaximumLength 254 is Profile.EmailMaxLength; contracts cannot
// reference the domain, so the literal is duplicated here. Defaults are CreatedAt ascending,
// the store order.
// Task 345: [ReferenceableResource] makes this the "principal" @ type in Ask, labelled by
// DisplayName (the id when the caller cannot read profiles). Typing a search term needs
// admin.profiles.read like any other search here.
// constructor: 254 = Profile.EmailMaxLength (contracts cannot reference the domain).
// Clone: Immutable (get-only members), so a State clone can share the instance.
#endregion

namespace TimeWarp.Architecture.Features.Admin.Principals;

[ApiEndpoint]
[EndpointAuthorize
(
  Policy = PermissionIds.AdminPrincipalsRead,
  AuthenticationSchemes = AuthenticationSchemeNames.SessionOrAgentToken
)]
[ReferenceableResource("principal", "Principals", IdProperty = nameof(ListPrincipals.PrincipalSummaryDto.PrincipalId), LabelProperty = nameof(ListPrincipals.PrincipalSummaryDto.DisplayName))]
public static partial class ListPrincipals
{
  [ApiRoute("api/admin/principals", HttpVerb.Get)]
  [Operation
  (
    "principals.list",
    Description = "List principals, optionally filtered by a search term and sorted.",
    Details = "List principals for admin role assignment.",
    Group = "admin.principals"
  )]
  public sealed partial class Query : IAuthApiRequest, IQueryStringRouteProvider, IQuery<OneOf<Response, SharedProblemDetails>>
  {
    [Description("Text matched against principal names and emails.")]
    public string? Search { get; set; }
    [Description("Column to sort by.")]
    public PrincipalListSortColumn SortByPrincipalListSortColumn { get; set; } = PrincipalListSortColumn.CreatedAt;
    [Description("Whether to sort in descending order.")]
    public bool SortDescending { get; set; }

    public string GetRouteWithQueryString()
    {
      var nameValueCollection = new NameValueCollection
      {
        { nameof(Search), string.IsNullOrWhiteSpace(Search) ? null : Search.Trim() },
        { nameof(SortByPrincipalListSortColumn), SortByPrincipalListSortColumn.ToString() },
        { nameof(SortDescending), SortDescending ? "true" : "false" },
      };
      return $"{GetRoute()}?{this.GetQueryString(nameValueCollection)}";
    }
  }

  public sealed class Validator : AbstractValidator<Query>
  {
    public Validator()
    {
      RuleFor(query => query.SortByPrincipalListSortColumn).IsInEnum();
      RuleFor(query => query.Search).MaximumLength(254);
    }
  }

  public sealed class Response : ListResponse<PrincipalSummaryDto>
  {
    public Response(int totalCount, PrincipalSummaryDto[] items) : base(totalCount, items) { }
  }

  public sealed class PrincipalSummaryDto : ICloneable
  {
    public object Clone() => this;

    [Description("Id of the principal.")]
    public PrincipalId PrincipalId { get; }
    [Description("Whether the principal is a human or an agent.")]
    public PrincipalKind PrincipalKind { get; }
    [Description("How the principal proved its identity.")]
    public TrustTier TrustTier { get; }
    [Description("Whether the principal can sign in.")]
    public bool IsActive { get; }
    [Description("Whether the principal is held back from acting.")]
    public bool IsQuarantined { get; }
    [Description("Final surviving account when this principal was merged.")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public SurvivingAccount? SurvivingAccount { get; }
    [Description("Ids of the roles assigned to the principal.")]
    public List<RoleId> RoleIds { get; }
    [Description("Name shown for the principal.")]
    public string? DisplayName { get; }
    [Description("Email address, when known.")]
    public string? Email { get; }

    public PrincipalSummaryDto(
      PrincipalId principalId,
      PrincipalKind principalKind,
      TrustTier trustTier,
      bool isActive,
      bool isQuarantined,
      List<RoleId> roleIds,
      string? displayName = null,
      string? email = null,
      SurvivingAccount? survivingAccount = null)
    {
      PrincipalId = principalId;
      PrincipalKind = principalKind;
      TrustTier = trustTier;
      IsActive = isActive;
      IsQuarantined = isQuarantined;
      RoleIds = roleIds ?? [];
      DisplayName = displayName;
      Email = email;
      SurvivingAccount = survivingAccount;
    }
  }

  public static MockResponseFactory<Response> GetMockResponseFactory()
  {
    PrincipalSummaryDto[] items =
    [
      new(
        PrincipalId.From(Guid.Parse("11111111-1111-1111-1111-111111111111")),
        PrincipalKind.Human,
        TrustTier.Keyed,
        isActive: true,
        isQuarantined: false,
        roleIds: [RoleIds.MemberRoleId, RoleIds.AdministratorRoleId],
        displayName: "Ada Lovelace",
        email: "ada@example.com"),
      new(
        PrincipalId.From(Guid.Parse("22222222-2222-2222-2222-222222222222")),
        PrincipalKind.Human,
        TrustTier.Keyed,
        isActive: true,
        isQuarantined: false,
        roleIds: [RoleIds.MemberRoleId],
        displayName: "Grace Hopper",
        email: "grace@example.com"),
    ];

    return _ => new Response(totalCount: items.Length, items);
  }
}
