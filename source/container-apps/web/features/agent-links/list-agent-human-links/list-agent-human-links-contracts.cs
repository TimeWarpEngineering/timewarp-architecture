#region Purpose
// Endpoint-centric contract for listing the caller's agent-human links.
#endregion

#region Design
// Dual-scheme: a human session lists links they must approve; an agent token lists links it
// requested. Handler scopes by ICurrentPrincipalAccessor — never a client-supplied id.
// Clone: Immutable (get-only members), so a State clone can share the instance.
// Task 409: each summary carries the delegation grant (all, chosen ids, expiry) and when the
// agent last acted for the human, for the human's link page.
#endregion

namespace TimeWarp.Architecture.Features.AgentLinks;

[ApiEndpoint]
[EndpointAuthorize
(
  Policy = PermissionIds.AgentLinkManageSelf,
  AuthenticationSchemes = AuthenticationSchemeNames.IdentitySession + "," + AuthenticationSchemeNames.MockIdentitySession + "," + AuthenticationSchemeNames.AgentToken
)]
public static partial class ListAgentHumanLinks
{
  [ApiRoute("api/agent-links", HttpVerb.Get)]
  [Operation("agent-human-links.list", Description = "List the caller's agent-to-human links.")]
  public sealed partial class Query : IApiRequest, IQuery<OneOf<Response, SharedProblemDetails>>;

  public sealed class Validator : AbstractValidator<Query>;

  public sealed class LinkSummary : ICloneable
  {
    public object Clone() => this;

    [Description("Id of the agent-human link.")]
    public AgentHumanLinkId AgentHumanLinkId { get; }
    [Description("Principal id of the agent.")]
    public PrincipalId AgentPrincipalId { get; }
    [Description("Principal id of the human.")]
    public PrincipalId HumanPrincipalId { get; }
    [Description("Link status.")]
    public string Status { get; }
    [Description("True when the agent may use everything the human can do.")]
    public bool GrantsAllPermissions { get; }
    [Description("The permission ids the agent may use for the human. Empty when there is no grant or the grant is everything.")]
    public IReadOnlyList<string> GrantedPermissionIds { get; }
    [Description("When the grant ends, if it does.")]
    public DateTimeOffset? GrantExpiresAt { get; }
    [Description("When the agent last acted for the human, if ever.")]
    public DateTimeOffset? LastDelegatedUseAt { get; }

    public LinkSummary(
      AgentHumanLinkId agentHumanLinkId,
      PrincipalId agentPrincipalId,
      PrincipalId humanPrincipalId,
      string status,
      bool grantsAllPermissions = false,
      IReadOnlyList<string>? grantedPermissionIds = null,
      DateTimeOffset? grantExpiresAt = null,
      DateTimeOffset? lastDelegatedUseAt = null)
    {
      AgentHumanLinkId = Guard.Against.Default(agentHumanLinkId);
      AgentPrincipalId = Guard.Against.Default(agentPrincipalId);
      HumanPrincipalId = Guard.Against.Default(humanPrincipalId);
      Status = Guard.Against.NullOrEmpty(status);
      GrantsAllPermissions = grantsAllPermissions;
      GrantedPermissionIds = grantedPermissionIds ?? [];
      GrantExpiresAt = grantExpiresAt;
      LastDelegatedUseAt = lastDelegatedUseAt;
    }
  }

  public sealed class Response
  {
    [Description("The links on this page.")]
    public IReadOnlyList<LinkSummary> Items { get; }

    public Response(IReadOnlyList<LinkSummary> items)
    {
      Items = Guard.Against.Null(items);
    }
  }

  public static MockResponseFactory<Response> GetMockResponseFactory()
  {
    return _ => new Response(
    [
      new LinkSummary(
        AgentHumanLinkId.From(Guid.Parse("11111111-2222-3333-4444-555555555555")),
        PrincipalId.From(Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee")),
        PrincipalId.From(Guid.Parse("bbbbbbbb-cccc-dddd-eeee-ffffffffffff")),
        "Pending")
    ]);
  }
}
