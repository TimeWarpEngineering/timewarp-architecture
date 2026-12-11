#region Purpose
// Endpoint-centric contract for a human to revoke an approved agent link, and optionally the
// agent's keys with it.
#endregion

#region Design
// Task 603. Same auth posture as ApproveAgentHumanLink: human session only, and the handler
// requires the caller to be the link's HumanPrincipalId. RevokeAgentKeys is the page's second,
// explicit button. When true the handler also revokes every active agent-key credential of the
// agent, which ends its outstanding bearer tokens; the rule for when that is allowed lives in
// the handler's Design region. Default false, so a bare POST only revokes the link.
#endregion

namespace TimeWarp.Architecture.Features.AgentLinks;

[ApiEndpoint]
[EndpointAuthorize
(
  Policy = PermissionIds.AgentLinkManageSelf,
  AuthenticationSchemes = AuthenticationSchemeNames.IdentitySession + "," + AuthenticationSchemeNames.MockIdentitySession
)]
public static partial class RevokeAgentHumanLink
{
  [ApiRoute("api/agent-links/{AgentHumanLinkId:AgentHumanLinkId}/revoke", HttpVerb.Post)]
  [Operation("agent-human-links.revoke", Description = "Revoke an approved agent-to-human link, and optionally the agent's keys.")]
  public sealed partial class Command : IApiRequest, ICommand<OneOf<Response, SharedProblemDetails>>
  {
    [Description("Also revoke every active key of the agent, so its current bearer tokens stop working. Allowed only when no other person has an approved link to the agent.")]
    public bool RevokeAgentKeys { get; set; }
  }

  public sealed class Validator : AbstractValidator<Command>;

  public sealed class Response
  {
    [Description("Id of the agent-human link.")]
    public AgentHumanLinkId AgentHumanLinkId { get; }
    [Description("Link status.")]
    public string Status { get; }
    [Description("How many agent keys this call revoked. Zero when RevokeAgentKeys was false.")]
    public int RevokedAgentKeyCount { get; }

    public Response(AgentHumanLinkId agentHumanLinkId, string status, int revokedAgentKeyCount)
    {
      AgentHumanLinkId = Guard.Against.Default(agentHumanLinkId);
      Status = Guard.Against.NullOrEmpty(status);
      RevokedAgentKeyCount = Guard.Against.Negative(revokedAgentKeyCount);
    }
  }

  public static MockResponseFactory<Response> GetMockResponseFactory()
  {
    return _ => new Response(AgentHumanLinkId.From(Guid.Parse("11111111-2222-3333-4444-555555555555")), "Revoked", 0);
  }
}
