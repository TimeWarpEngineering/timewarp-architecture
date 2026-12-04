#region Purpose
// Clears the stored site xAI API key for an admin.
#endregion

#region Design
// Does not clear a host-configured key. A missing row still succeeds and is audited. The response
// is the status after the clear.
#endregion

namespace TimeWarp.Architecture.Features.AgentChats.Application;

using static TimeWarp.Architecture.Features.AgentChats.ClearXaiApiKey;

public sealed class ClearXaiApiKey
{
  public sealed class Handler : IRequestHandler<Command, OneOf<Response, SharedProblemDetails>>
  {
    private readonly ICurrentPrincipalAccessor CurrentPrincipalAccessor;
    private readonly ISiteXaiApiKey KeysSiteXaiApiKey;
    private readonly IHostEnvironment HostEnvironment;

    public Handler(
      ICurrentPrincipalAccessor currentPrincipalAccessor,
      ISiteXaiApiKey siteXaiApiKey,
      IHostEnvironment hostEnvironment)
    {
      CurrentPrincipalAccessor = currentPrincipalAccessor;
      KeysSiteXaiApiKey = siteXaiApiKey;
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
        return XaiApiKeyProblems.Unauthenticated();
      }

      OneOf<SiteXaiApiKeyStatus, SharedProblemDetails> result = await KeysSiteXaiApiKey
        .ClearAsync(principalId.Value.Value, cancellationToken)
        .ConfigureAwait(false);
      return result.Match<OneOf<Response, SharedProblemDetails>>(
        status => Copy(GetXaiApiKeyStatus.ToResponse(status, HostEnvironment.IsDevelopment())),
        problem => problem);
    }

    private static Response Copy(TimeWarp.Architecture.Features.AgentChats.GetXaiApiKeyStatus.Response statusResponse) =>
      new(
        managedByHost: statusResponse.ManagedByHost,
        configured: statusResponse.Configured,
        storageAvailable: statusResponse.StorageAvailable,
        canChange: statusResponse.CanChange,
        needsReplacement: statusResponse.NeedsReplacement,
        suffix: statusResponse.Suffix,
        setAt: statusResponse.SetAt,
        setByPrincipalId: statusResponse.SetByPrincipalId,
        setupHint: statusResponse.SetupHint);
  }
}
