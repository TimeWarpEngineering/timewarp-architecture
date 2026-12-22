#region Purpose
// Clears the signed-in user's stored chat target.
#endregion

#region Design
// A missing row still succeeds and is audited. The response is the status after the clear.
// Off is 409 from the service and does not touch the row.
#endregion

namespace TimeWarp.Architecture.Features.AgentChats.Application;

using static TimeWarp.Architecture.Features.AgentChats.ClearUserChatTarget;

public sealed class ClearUserChatTarget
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
      _ = request;
      PrincipalId? principalId = await CurrentPrincipalAccessor
        .GetCurrentPrincipalIdAsync(cancellationToken)
        .ConfigureAwait(false);
      if (principalId is null)
      {
        return ChatTargetProblems.Unauthenticated();
      }

      OneOf<UserChatTargetStatus, SharedProblemDetails> result = await KeysUserChatTarget
        .ClearAsync(principalId.Value, cancellationToken)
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
