#region Purpose
// Endpoint-centric contract for a human to set, change, or clear what a linked agent may do for
// them (the delegation grant on an approved link).
#endregion

#region Design
// Task 409. Session schemes only, like Approve and Revoke: changing a grant is never delegable,
// so an agent token (delegated or not) never reaches this route, and the handler also requires
// the caller to be the link's human acting directly. GrantsAllPermissions is "everything I can
// do"; otherwise GrantedPermissionIds is the chosen set; both empty clears the grant. Ids must be
// in PermissionIds.All and not in DelegationRules.NeverDelegable (400 from the validator).
// GrantExpiresAt is optional and must be in the future. The grant takes effect on the agent's
// next request; a token already issued cannot outlive the new expiry because every request
// re-reads the grant.
// SetAgentHumanLinkGrantRules is shared with ApproveAgentHumanLink, which accepts the same
// optional grant fields so a human can choose the grant while approving.
#endregion

namespace TimeWarp.Architecture.Features.AgentLinks;

[ApiEndpoint]
[EndpointAuthorize
(
  Policy = PermissionIds.AgentLinkManageSelf,
  AuthenticationSchemes = AuthenticationSchemeNames.IdentitySession + "," + AuthenticationSchemeNames.MockIdentitySession
)]
public static partial class SetAgentHumanLinkGrant
{
  [ApiRoute("api/agent-links/{AgentHumanLinkId:AgentHumanLinkId}/grant", HttpVerb.Put)]
  [Operation("agent-human-links.set-grant", Description = "Set, change, or clear what a linked agent may do for you.")]
  public sealed partial class Command : IApiRequest, ICommand<OneOf<Response, SharedProblemDetails>>
  {
    [Description("Let the agent use everything you can do (except managing your credentials and links).")]
    public bool GrantsAllPermissions { get; set; }
    [Description("The permission ids the agent may use for you when GrantsAllPermissions is false. Empty with GrantsAllPermissions false clears the grant.")]
    public List<string> GrantedPermissionIds { get; set; } = [];
    [Description("Optional. When the grant ends. Must be in the future.")]
    public DateTimeOffset? GrantExpiresAt { get; set; }
  }

  public sealed class Validator : AbstractValidator<Command>
  {
    public Validator()
    {
      RuleFor(command => command.GrantedPermissionIds)
        .Cascade(CascadeMode.Stop)
        .NotNull()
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
    [Description("True when the agent may use everything you can do.")]
    public bool GrantsAllPermissions { get; }
    [Description("The chosen permission ids.")]
    public IReadOnlyList<string> GrantedPermissionIds { get; }
    [Description("When the grant ends, if it does.")]
    public DateTimeOffset? GrantExpiresAt { get; }

    public Response(
      AgentHumanLinkId agentHumanLinkId,
      bool grantsAllPermissions,
      IReadOnlyList<string> grantedPermissionIds,
      DateTimeOffset? grantExpiresAt)
    {
      AgentHumanLinkId = Guard.Against.Default(agentHumanLinkId);
      GrantsAllPermissions = grantsAllPermissions;
      GrantedPermissionIds = Guard.Against.Null(grantedPermissionIds);
      GrantExpiresAt = grantExpiresAt;
    }
  }

  public static MockResponseFactory<Response> GetMockResponseFactory()
  {
    return _ => new Response(
      AgentHumanLinkId.From(Guid.Parse("11111111-2222-3333-4444-555555555555")),
      grantsAllPermissions: false,
      [PermissionIds.ProfileWrite],
      grantExpiresAt: null);
  }
}

public static class SetAgentHumanLinkGrantRules
{
  public const string NotGrantableMessage =
    "GrantedPermissionIds may name only known permissions that can be delegated (not credential or link management).";

  public static bool AreGrantable(IReadOnlyCollection<string>? permissionIds) =>
    permissionIds?.All(IsGrantable) != false;

  public static bool IsGrantable(string permissionId) =>
    !string.IsNullOrWhiteSpace(permissionId)
    && PermissionIds.All.Contains(permissionId, StringComparer.Ordinal)
    && DelegationRules.IsDelegable(permissionId);

  public static bool IsFutureOrNull(DateTimeOffset? grantExpiresAt) =>
    grantExpiresAt is null || grantExpiresAt > DateTimeOffset.UtcNow;
}
