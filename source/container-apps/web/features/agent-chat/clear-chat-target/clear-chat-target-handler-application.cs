#region Purpose
// Clears the stored site chat target for an admin.
#endregion

#region Design
// Does not clear a host-configured key. A missing row still succeeds and is audited. The response
// is the status after the clear.
#endregion

namespace TimeWarp.Architecture.Features.AgentChats.Application;

using static TimeWarp.Architecture.Features.AgentChats.ClearChatTarget;

public sealed class ClearChatTarget
{
  public sealed class Handler : IRequestHandler<Command, OneOf<Response, SharedProblemDetails>>
  {
    private readonly ICurrentPrincipalAccessor CurrentPrincipalAccessor;
    private readonly ISiteChatTarget KeysSiteChatTarget;
    private readonly IHostEnvironment HostEnvironment;

    public Handler(
      ICurrentPrincipalAccessor currentPrincipalAccessor,
      ISiteChatTarget siteChatTarget,
      IHostEnvironment hostEnvironment)
    {
      CurrentPrincipalAccessor = currentPrincipalAccessor;
      KeysSiteChatTarget = siteChatTarget;
      HostEnvironment = hostEnvironment;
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

      OneOf<SiteChatTargetStatus, SharedProblemDetails> result = await KeysSiteChatTarget
        .ClearAsync(principalId.Value, cancellationToken)
        .ConfigureAwait(false);
      return result.Match<OneOf<Response, SharedProblemDetails>>(
        siteChatTargetStatus => Copy(GetChatTarget.ToResponse(siteChatTargetStatus, HostEnvironment.IsDevelopment())),
        sharedProblemDetails => sharedProblemDetails);
    }

    private static Response Copy(TimeWarp.Architecture.Features.AgentChats.GetChatTarget.Response statusResponse) =>
      new(
        managedByHost: statusResponse.ManagedByHost,
        configured: statusResponse.Configured,
        storageAvailable: statusResponse.StorageAvailable,
        canChange: statusResponse.CanChange,
        needsReplacement: statusResponse.NeedsReplacement,
        suffix: statusResponse.Suffix,
        endpoint: statusResponse.Endpoint,
        model: statusResponse.Model,
        setAt: statusResponse.SetAt,
        setByPrincipalId: statusResponse.SetByPrincipalId,
        setupHint: statusResponse.SetupHint);
  }
}
