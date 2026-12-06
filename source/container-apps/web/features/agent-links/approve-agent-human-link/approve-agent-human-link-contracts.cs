#region Purpose
// Endpoint-centric contract for a human to approve a pending agent link.
#endregion

#region Design
// Human session only. Handler requires the caller to be the link's HumanPrincipalId.
#endregion

namespace TimeWarp.Architecture.Features.AgentLinks;

[ApiEndpoint]
[EndpointAuthorize
(
  Policy = PermissionIds.AgentLinkManageSelf,
  AuthenticationSchemes = AuthenticationSchemeNames.IdentitySession + "," + AuthenticationSchemeNames.MockIdentitySession
)]
public static partial class ApproveAgentHumanLink
{
  [ApiRoute("api/agent-links/{AgentHumanLinkId:AgentHumanLinkId}/approve", HttpVerb.Post)]
  [Operation("agent-human-links.approve", Description = "Approve a pending agent-to-human link.")]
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
    return _ => new Response(AgentHumanLinkId.From(Guid.Parse("11111111-2222-3333-4444-555555555555")), "Approved");
  }
}
