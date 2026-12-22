#region Purpose
// Returns the signed-in user's chat target status. Does not return the key.
#endregion

#region Design
// The endpoint policy already requires profile.read. A missing principal is still 401. The
// service decides Off, storage, and the suffix. The plaintext is not copied onto the response.
#endregion

namespace TimeWarp.Architecture.Features.AgentChats.Application;

using static TimeWarp.Architecture.Features.AgentChats.GetUserChatTarget;

public sealed class GetUserChatTarget
{
  public sealed class Handler : IRequestHandler<Query, OneOf<Response, SharedProblemDetails>>
  {
    private readonly ICurrentPrincipalAccessor CurrentPrincipalAccessor;
    private readonly IUserChatTarget KeysUserChatTarget;

    public Handler(ICurrentPrincipalAccessor currentPrincipalAccessor, IUserChatTarget userChatTarget)
    {
      CurrentPrincipalAccessor = currentPrincipalAccessor;
      KeysUserChatTarget = userChatTarget;
    }

    public async ValueTask<OneOf<Response, SharedProblemDetails>> Handle(
      Query request,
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

      OneOf<UserChatTargetStatus, SharedProblemDetails> status =
        await KeysUserChatTarget.GetStatusAsync(principalId.Value, cancellationToken).ConfigureAwait(false);
      return status.Match<OneOf<Response, SharedProblemDetails>>(
        userChatTargetStatus => ToResponse(userChatTargetStatus),
        sharedProblemDetails => sharedProblemDetails);
    }
  }

  internal static Response ToResponse(UserChatTargetStatus userChatTargetStatus) =>
    new(
      visible: userChatTargetStatus.Visible,
      aiByokMode: userChatTargetStatus.AiByokMode,
      configured: userChatTargetStatus.Configured,
      needsReplacement: userChatTargetStatus.NeedsReplacement,
      canChange: userChatTargetStatus.CanChange,
      storageAvailable: userChatTargetStatus.StorageAvailable,
      supersededByHost: userChatTargetStatus.SupersededByHost,
      suffix: userChatTargetStatus.Suffix,
      endpoint: userChatTargetStatus.Endpoint,
      model: userChatTargetStatus.Model,
      hostEndpoint: userChatTargetStatus.HostEndpoint,
      hostModel: userChatTargetStatus.HostModel);
}
