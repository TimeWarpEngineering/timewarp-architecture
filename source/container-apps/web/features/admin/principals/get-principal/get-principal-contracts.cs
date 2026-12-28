#region Purpose
// Endpoint-centric contract for opening one principal in the admin Principals area.
#endregion

#region Design
// Task 328: GET api/admin/principals/{PrincipalId} returns status, effective roles, and the
// profile. admin.principals.read gates the endpoint (same as ListPrincipals); the profile is
// gated inside on admin.profiles.read and is null without it, and also null when the principal
// has no profile row (agents; a human who never opened Settings). Opening a principal never
// creates a profile. A missing principal is 404. PrincipalId is the route segment, generated on
// the partial Query like GetFeedbackForAdmin's id. AgentScopeGrants are the principal's own
// grants. ApprovedAgentScopes is the effective set (identity:read, role scopes, and those
// grants), each source marked default, role, or principal (task 466). GetMockResponseFactory
// serves the SPA offline.
// AuthenticationSchemes (task 158, task 409): SessionOrAgentToken, so a linked agent acting for
// an administrator reaches it.
// Clone: Immutable (get-only members), so a State clone can share the instance.
// AgentScopeSourceKinds: wire values for ApprovedAgentScopeSourceDto.Kind.
#endregion

namespace TimeWarp.Architecture.Features.Admin.Principals;

[ApiEndpoint]
[EndpointAuthorize
(
  Policy = PermissionIds.AdminPrincipalsRead,
  AuthenticationSchemes = AuthenticationSchemeNames.SessionOrAgentToken
)]
public static partial class GetPrincipal
{
  [ApiRoute("api/admin/principals/{PrincipalId:PrincipalId}", HttpVerb.Get)]
  [Operation
  (
    "principals.get",
    Description = "Open one principal with its roles, agent scopes, and profile.",
    Details = "Open one principal with its roles and (permission-gated) profile.",
    Group = "admin.principals"
  )]
  public sealed partial class Query : IApiRequest, IQuery<OneOf<Response, SharedProblemDetails>>;

  public sealed class Validator : AbstractValidator<Query>
  {
    public Validator()
    {
      RuleFor(query => query.PrincipalId).NotEmpty();
    }
  }

  public sealed class Response : BaseResponse
  {
    [Description("The principal with its roles and profile.")]
    public PrincipalDetailDto PrincipalDetailDto { get; }

    public Response(PrincipalDetailDto principalDetailDto)
    {
      PrincipalDetailDto = Guard.Against.Null(principalDetailDto);
    }
  }

  public sealed record LockChangeDto(
    bool IsLocked, PrincipalId? ActorPrincipalId, PrincipalId? SubjectPrincipalId, string? SyncName, DateTimeOffset ChangedAt);

  public sealed class PrincipalDetailDto : ICloneable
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
    public bool IsLocked { get; }
    [Description("Account lock changes, newest first.")]
    public List<LockChangeDto> LockHistory { get; }
    [Description("Final surviving account when this principal was merged.")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public SurvivingAccount? SurvivingAccount { get; }
    [Description("Ids of the roles assigned to the principal.")]
    public List<RoleId> RoleIds { get; }
    [Description("Profile fields, present when the caller may read them.")]
    public PrincipalProfileDto? PrincipalProfileDto { get; }

    [Description("Agent scopes granted on this principal, apart from its roles.")]
    public List<string> AgentScopeGrants { get; }

    [Description("Scopes the principal may request at issuance, with each source.")]
    public List<ApprovedAgentScopeDto> ApprovedAgentScopes { get; }

    public PrincipalDetailDto(
      PrincipalId principalId,
      PrincipalKind principalKind,
      TrustTier trustTier,
      bool isActive,
      bool isLocked,
      List<RoleId> roleIds,
      PrincipalProfileDto? principalProfileDto = null,
      List<string>? agentScopeGrants = null,
      List<ApprovedAgentScopeDto>? approvedAgentScopes = null,
      SurvivingAccount? survivingAccount = null,
      List<LockChangeDto>? lockHistory = null)
    {
      PrincipalId = principalId;
      PrincipalKind = principalKind;
      TrustTier = trustTier;
      IsActive = isActive;
      IsLocked = isLocked;
      LockHistory = lockHistory ?? [];
      RoleIds = roleIds ?? [];
      PrincipalProfileDto = principalProfileDto;
      AgentScopeGrants = agentScopeGrants ?? [];
      ApprovedAgentScopes = approvedAgentScopes ?? [];
      SurvivingAccount = survivingAccount;
    }
  }

  public static class AgentScopeSourceKinds
  {
    public const string Default = "default";
    public const string Role = "role";
    public const string Principal = "principal";
  }

  public sealed class ApprovedAgentScopeSourceDto
  {
    [Description("Where the scope comes from: default, role, or principal.")]
    public string Kind { get; }
    [Description("Id of the granting role, when the source is a role.")]
    public RoleId? RoleId { get; }

    public ApprovedAgentScopeSourceDto(string kind, RoleId? roleId = null)
    {
      Kind = kind;
      RoleId = roleId;
    }
  }

  public sealed class ApprovedAgentScopeDto
  {
    [Description("The agent scope.")]
    public string Scope { get; }
    [Description("Where this scope is granted from.")]
    public List<ApprovedAgentScopeSourceDto> Sources { get; }

    public ApprovedAgentScopeDto(string scope, List<ApprovedAgentScopeSourceDto> sources)
    {
      Scope = scope;
      Sources = sources ?? [];
    }
  }

  public sealed class PrincipalProfileDto : ICloneable
  {
    public object Clone() => this;

    [Description("Name shown for the principal.")]
    public string DisplayName { get; }
    [Description("Email address, when known.")]
    public string? Email { get; }
    [Description("Preferred language.")]
    public string Language { get; }
    [Description("Preferred region.")]
    public string Region { get; }
    [Description("Preferred theme.")]
    public string Theme { get; }
    [Description("Whether notifications are on.")]
    public bool Notifications { get; }

    public PrincipalProfileDto(
      string displayName,
      string? email,
      string language,
      string region,
      string theme,
      bool notifications)
    {
      DisplayName = displayName;
      Email = email;
      Language = language;
      Region = region;
      Theme = theme;
      Notifications = notifications;
    }
  }

  public static MockResponseFactory<Response> GetMockResponseFactory() =>
    apiRequest => new Response(new PrincipalDetailDto(
      apiRequest is Query { PrincipalId: var principalId } && !principalId.IsEmpty
        ? principalId
        : PrincipalId.From(Guid.Parse("11111111-1111-1111-1111-111111111111")),
      PrincipalKind.Human,
      TrustTier.Keyed,
      isActive: true,
      isLocked: false,
      roleIds: [RoleIds.MemberRoleId],
      principalProfileDto: new PrincipalProfileDto("Ada Lovelace", "ada@example.com", "en-US", "US", "system", notifications: true),
      agentScopeGrants: [],
      approvedAgentScopes:
      [
        new ApprovedAgentScopeDto(
          AgentScopes.IdentityRead,
          [new ApprovedAgentScopeSourceDto(AgentScopeSourceKinds.Default)])
      ]));
}
