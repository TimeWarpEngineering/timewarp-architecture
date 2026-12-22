#region Purpose
// Stores a new chat target for the signed-in user. The response is the status, not the key.
#endregion

#region Design
// Validation has already checked the endpoint, model, and key. The service trims, refuses Off,
// and probes the submitted endpoint before it writes. A probe problem is returned unchanged and does not contain the
// submitted value. The audit line is written in the service.
#endregion

namespace TimeWarp.Architecture.Features.AgentChats.Application;

using static TimeWarp.Architecture.Features.AgentChats.SetUserChatTarget;

public sealed class SetUserChatTarget
{
  public sealed class Handler : IRequestHandler<Command, OneOf<Response, SharedProblemDetails>>
  {
    private readonly ICurrentPrincipalAccessor CurrentPrincipalAccessor;
    private readonly IUserChatTarget KeysUserChatTarget;

    public Handler(ICurrentPrincipalAccessor currentPrincipalAccessor, IUserChatTarget userChatTarget)
    {
      CurrentPrincipalAccessor = currentPrincipalAccessor;
      KeysUserChatTarget = userChatTarget;
    }

    public async ValueTask<OneOf<Response, SharedProblemDetails>> Handle(
      Command request,
      CancellationToken cancellationToken)
    {
      PrincipalId? principalId = await CurrentPrincipalAccessor
        .GetCurrentPrincipalIdAsync(cancellationToken)
        .ConfigureAwait(false);
      if (principalId is null)
      {
        return ChatTargetProblems.Unauthenticated();
      }

      OneOf<UserChatTargetStatus, SharedProblemDetails> result = await KeysUserChatTarget
        .SetAsync(principalId.Value, request.Endpoint, request.Model, request.ApiKey, cancellationToken)
        .ConfigureAwait(false);
      return result.Match<OneOf<Response, SharedProblemDetails>>(
        userChatTargetStatus => Copy(GetUserChatTarget.ToResponse(userChatTargetStatus)),
        sharedProblemDetails => sharedProblemDetails);
    }

    private static Response Copy(TimeWarp.Architecture.Features.AgentChats.GetUserChatTarget.Response statusResponse) =>
      new(
        visible: statusResponse.Visible,
        aiByokMode: statusResponse.AiByokMode,
        configured: statusResponse.Configured,
        needsReplacement: statusResponse.NeedsReplacement,
        canChange: statusResponse.CanChange,
        storageAvailable: statusResponse.StorageAvailable,
        supersededByHost: statusResponse.SupersededByHost,
        suffix: statusResponse.Suffix,
        endpoint: statusResponse.Endpoint,
        model: statusResponse.Model,
        hostEndpoint: statusResponse.HostEndpoint,
        hostModel: statusResponse.HostModel);
  }
}
