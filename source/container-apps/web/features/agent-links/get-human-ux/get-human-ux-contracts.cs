#region Purpose
// Endpoint-centric contract for an agent to fetch the portable humanUx handoff document.
#endregion

#region Design
// Agent-token only. Response IS the humanUx document (spec timewarp.humanUx/v1) — see
// human-ux-contracts.cs Design region and human-ux.sample.json. Handler requires an Approved
// link owned by the calling agent. Not required for paid service.
#endregion

namespace TimeWarp.Architecture.Features.AgentLinks;

[ApiEndpoint]
[EndpointAuthorize
(
  Policy = PermissionIds.AgentLinkManageSelf,
  AuthenticationSchemes = AuthenticationSchemeNames.AgentToken
)]
public static partial class GetHumanUx
{
  [ApiRoute("api/agent-links/{AgentHumanLinkId:AgentHumanLinkId}/human-ux", HttpVerb.Get)]
  [Operation("agent-human-links.get-human-ux", Description = "Fetch the portable human handoff document for an approved link.")]
  public sealed partial class Query : IApiRequest, IQuery<OneOf<Response, SharedProblemDetails>>;

  public sealed class Validator : AbstractValidator<Query>;

  public sealed class Response
  {
    public const string SpecId = "timewarp.humanUx/v1";
    public const string KindId = "handoff";

    [Description("Identifier of the humanUx specification.")]
    public string Spec { get; }
    [Description("Whether the principal is a human or an agent.")]
    public string Kind { get; }
    [Description("Short title of the handoff.")]
    public string Title { get; }
    [Description("One-line description of the handoff.")]
    public string Summary { get; }
    [Description("The link the handoff is about.")]
    public HumanUxLink HumanUxLink { get; }
    [Description("The human, when known.")]
    public HumanUxHuman? HumanUxHuman { get; }
    [Description("Relative UI links the human can open.")]
    public IReadOnlyList<HumanUxAction> Actions { get; }

    public Response(
      string title,
      string summary,
      HumanUxLink humanUxLink,
      HumanUxHuman? humanUxHuman,
      IReadOnlyList<HumanUxAction> actions)
    {
      Spec = SpecId;
      Kind = KindId;
      Title = Guard.Against.NullOrEmpty(title);
      Summary = Guard.Against.NullOrEmpty(summary);
      HumanUxLink = Guard.Against.Null(humanUxLink);
      HumanUxHuman = humanUxHuman;
      Actions = Guard.Against.Null(actions);
    }
  }

  public static MockResponseFactory<Response> GetMockResponseFactory()
  {
    return _ => new Response(
      title: "Linked human",
      summary: "Present this to your operator. Paid service does not require a linked human — this payload is optional chrome for agents that have one.",
      humanUxLink: new HumanUxLink(
        AgentHumanLinkId.From(Guid.Parse("11111111-2222-3333-4444-555555555555")),
        "Approved",
        PrincipalId.From(Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee")),
        PrincipalId.From(Guid.Parse("bbbbbbbb-cccc-dddd-eeee-ffffffffffff"))),
      humanUxHuman: new HumanUxHuman("Ada", "ada@example.com"),
      actions:
      [
        new HumanUxAction("open-profile", "Open profile", "/Profile"),
        new HumanUxAction("open-links", "Manage agent links", "/AgentLinks")
      ]);
  }
}
