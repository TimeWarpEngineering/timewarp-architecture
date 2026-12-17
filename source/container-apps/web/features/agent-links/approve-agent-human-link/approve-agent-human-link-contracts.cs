#region Purpose
// Endpoint-centric contract for a human to approve a pending agent link.
#endregion

#region Design
// Human session only. Handler requires the caller to be the link's HumanPrincipalId.
// Optional grant (task 409): the same fields and rules as SetAgentHumanLinkGrant, so the human can
// choose what the agent may do for them while approving. Omitted fields approve with no grant.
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
  public sealed partial class Command : IApiRequest, ICommand<OneOf<Response, SharedProblemDetails>>
  {
    [Description("Optional. Let the agent use everything you can do (except managing your credentials and links).")]
    public bool GrantsAllPermissions { get; set; }
    [Description("Optional. The permission ids the agent may use for you when GrantsAllPermissions is false.")]
    public List<string> GrantedPermissionIds { get; set; } = [];
    [Description("Optional. When the grant ends. Must be in the future.")]
    public DateTimeOffset? GrantExpiresAt { get; set; }
  }

  public sealed class Validator : AbstractValidator<Command>
  {
    public Validator()
    {
      RuleFor(command => command.GrantedPermissionIds)
        .Must(SetAgentHumanLinkGrantRules.AreGrantable)
        .WithMessage(SetAgentHumanLinkGrantRules.NotGrantableMessage);
      RuleFor(command => command.GrantedPermissionIds)
        .Empty()
        .When(command => command.GrantsAllPermissions)
        .WithMessage("Leave GrantedPermissionIds empty when GrantsAllPermissions is true.");
      RuleFor(command => command.GrantExpiresAt)
        .Must(SetAgentHumanLinkGrantRules.IsFutureOrNull)
        .WithMessage("GrantExpiresAt must be in the future.");
    }
  }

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
