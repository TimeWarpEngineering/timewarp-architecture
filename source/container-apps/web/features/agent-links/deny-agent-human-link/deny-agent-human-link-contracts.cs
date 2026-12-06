#region Purpose
// Endpoint-centric contract for a human to deny a pending agent link.
#endregion

#region Design
// Same auth posture as ApproveAgentHumanLink. Denied pairs may be requested again.
#endregion

namespace TimeWarp.Architecture.Features.AgentLinks;

[ApiEndpoint]
[EndpointAuthorize
(
  Policy = PermissionIds.AgentLinkManageSelf,
  AuthenticationSchemes = AuthenticationSchemeNames.IdentitySession + "," + AuthenticationSchemeNames.MockIdentitySession
)]
public static partial class DenyAgentHumanLink
{
  [ApiRoute("api/agent-links/{AgentHumanLinkId:AgentHumanLinkId}/deny", HttpVerb.Post)]
  [Operation("agent-human-links.deny", Description = "Deny a pending agent-to-human link.")]
  public sealed partial class Command : IApiRequest, ICommand<OneOf<Response, SharedProblemDetails>>;

  public sealed class Validator : AbstractValidator<Command>;

  public sealed class Response
  {
    [Description("Id of the agent-human link.")]
    public AgentHumanLinkId AgentHumanLinkId { get; }
    [Description("Link status.")]
    public string Status { get; }

    public Response(AgentHumanLinkId agentHumanLinkId, string status)
    {
      AgentHumanLinkId = Guard.Against.Default(agentHumanLinkId);
      Status = Guard.Against.NullOrEmpty(status);
    }
  }

  public static MockResponseFactory<Response> GetMockResponseFactory()
  {
    return _ => new Response(AgentHumanLinkId.From(Guid.Parse("11111111-2222-3333-4444-555555555555")), "Denied");
  }
}
