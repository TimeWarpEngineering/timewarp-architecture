#region Purpose
// Lists models for the signed-in user's chat-target endpoint without returning the API key.
#endregion

#region Design
// A pasted key is used as-is. Otherwise ReadAsync supplies the user key only when the normalized
// endpoints match. Off refuses the list. The site and host keys are never used here. Probe
// problems pass through; 404/501 and a malformed body are a success with a message so the form
// still accepts a typed model id.
#endregion

namespace TimeWarp.Architecture.Features.AgentChats.Application;

using static TimeWarp.Architecture.Features.AgentChats.ListUserChatTargetModels;

public sealed class ListUserChatTargetModels
{
  public sealed class Handler : IRequestHandler<Command, OneOf<Response, SharedProblemDetails>>
  {
    private readonly ICurrentPrincipalAccessor CurrentPrincipalAccessor;
    private readonly IUserChatTarget KeysUserChatTarget;
    private readonly IChatTargetProbe ChatTargetProbe;

    public Handler(
      ICurrentPrincipalAccessor currentPrincipalAccessor,
      IUserChatTarget userChatTarget,
      IChatTargetProbe chatTargetProbe)
    {
      CurrentPrincipalAccessor = currentPrincipalAccessor;
      KeysUserChatTarget = userChatTarget;
      ChatTargetProbe = chatTargetProbe;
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

      OneOf<UserChatTargetStatus, SharedProblemDetails> status =
        await KeysUserChatTarget.GetStatusAsync(principalId.Value, cancellationToken).ConfigureAwait(false);
      if (status.TryPickT1(out SharedProblemDetails statusSharedProblemDetails, out UserChatTargetStatus userChatTargetStatus))
      {
        return statusSharedProblemDetails;
      }

      if (!userChatTargetStatus.Visible || userChatTargetStatus.AiByokMode == AiByokMode.Off)
      {
        return UserChatTargetProblems.ByokOff();
      }

      OneOf<UserChatTargetRead, SharedProblemDetails> read = await KeysUserChatTarget
        .ReadAsync(principalId.Value, cancellationToken)
        .ConfigureAwait(false);
      if (read.TryPickT1(out SharedProblemDetails storageSharedProblemDetails, out UserChatTargetRead userChatTargetRead))
      {
        return storageSharedProblemDetails;
      }

      OneOf<string, SharedProblemDetails> resolved = ChatTargetModelDiscovery.ResolveApiKey(
        request.Endpoint,
        request.ApiKey,
        userChatTargetRead.ChatTarget);
      if (resolved.TryPickT1(out SharedProblemDetails keySharedProblemDetails, out string apiKey))
      {
        return keySharedProblemDetails;
      }

      OneOf<ChatTargetModelList, SharedProblemDetails> listed = await ChatTargetProbe
        .ListModelsAsync(request.Endpoint, apiKey, cancellationToken)
        .ConfigureAwait(false);
      return listed.Match<OneOf<Response, SharedProblemDetails>>(
        chatTargetModelList => new Response(chatTargetModelList.Models, chatTargetModelList.Message),
        sharedProblemDetails => sharedProblemDetails);
    }
  }
}
