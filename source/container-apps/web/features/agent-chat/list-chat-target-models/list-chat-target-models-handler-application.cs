#region Purpose
// Lists models for an admin-chosen site chat-target endpoint without returning the API key.
#endregion

#region Design
// A pasted key is used as-is. Otherwise ReadStoredAsync supplies the site key only when the
// normalized endpoints match. Host-managed deployments refuse the list so a host key is never
// sent to a chosen URL. Probe problems pass through; 404/501 and a malformed body are a success
// with a message so the form still accepts a typed model id.
#endregion

namespace TimeWarp.Architecture.Features.AgentChats.Application;

using static TimeWarp.Architecture.Features.AgentChats.ListChatTargetModels;

public sealed class ListChatTargetModels
{
  public sealed class Handler : IRequestHandler<Command, OneOf<Response, SharedProblemDetails>>
  {
    private readonly ICurrentPrincipalAccessor CurrentPrincipalAccessor;
    private readonly ISiteChatTarget KeysSiteChatTarget;
    private readonly IChatTargetProbe ChatTargetProbe;

    public Handler(
      ICurrentPrincipalAccessor currentPrincipalAccessor,
      ISiteChatTarget siteChatTarget,
      IChatTargetProbe chatTargetProbe)
    {
      CurrentPrincipalAccessor = currentPrincipalAccessor;
      KeysSiteChatTarget = siteChatTarget;
      ChatTargetProbe = chatTargetProbe;
    }

    public async ValueTask<OneOf<Response, SharedProblemDetails>> Handle(
      Command request,
      CancellationToken cancellationToken)
    {
      if (await CurrentPrincipalAccessor.GetCurrentPrincipalIdAsync(cancellationToken).ConfigureAwait(false) is null)
      {
        return ChatTargetProblems.Unauthenticated();
      }

      OneOf<SiteChatTargetStatus, SharedProblemDetails> status =
        await KeysSiteChatTarget.GetStatusAsync(cancellationToken).ConfigureAwait(false);
      if (status.TryPickT1(out SharedProblemDetails statusSharedProblemDetails, out SiteChatTargetStatus siteChatTargetStatus))
      {
        return statusSharedProblemDetails;
      }

      if (siteChatTargetStatus.ManagedByHost)
      {
        return ChatTargetProblems.HostManaged();
      }

      ChatTarget? storedChatTarget = await KeysSiteChatTarget.ReadStoredAsync(cancellationToken).ConfigureAwait(false);
      OneOf<string, SharedProblemDetails> resolved = ChatTargetModelDiscovery.ResolveApiKey(
        request.Endpoint,
        request.ApiKey,
        storedChatTarget);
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
