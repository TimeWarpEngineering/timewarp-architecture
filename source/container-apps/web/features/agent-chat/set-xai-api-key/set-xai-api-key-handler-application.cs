#region Purpose
// Stores a new site xAI API key for an admin. The response is the status, not the key.
#endregion

#region Design
// Validation has already rejected an empty or short key. The service trims and repeats the bound
// so the suffix cannot be the secret. Host configuration and missing storage come back as
// problems that do not contain the submitted value. The audit line is written in the service.
#endregion

namespace TimeWarp.Architecture.Features.AgentChats.Application;

using static TimeWarp.Architecture.Features.AgentChats.SetXaiApiKey;

public sealed class SetXaiApiKey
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
      PrincipalId? principalId = await CurrentPrincipalAccessor
        .GetCurrentPrincipalIdAsync(cancellationToken)
        .ConfigureAwait(false);
      if (principalId is null)
      {
        return XaiApiKeyProblems.Unauthenticated();
      }

      OneOf<SiteXaiApiKeyStatus, SharedProblemDetails> result = await KeysSiteXaiApiKey
        .SetAsync(request.ApiKey, principalId.Value.Value, cancellationToken)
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
