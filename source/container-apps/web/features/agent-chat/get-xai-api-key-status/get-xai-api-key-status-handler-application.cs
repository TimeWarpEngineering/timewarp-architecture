#region Purpose
// Returns the site xAI API key status for an admin. Does not unprotect the key.
#endregion

#region Design
// The endpoint policy already requires settings.write. A missing principal is still 401. The
// setup hint attached here is the host text only: it does not tell the admin to open this page.
// A store failure is the 503 from ISiteXaiApiKey. The plaintext is not copied onto the response.
#endregion

namespace TimeWarp.Architecture.Features.AgentChats.Application;

using static TimeWarp.Architecture.Features.AgentChats.GetXaiApiKeyStatus;

public sealed class GetXaiApiKeyStatus
{
  public sealed class Handler : IRequestHandler<Query, OneOf<Response, SharedProblemDetails>>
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
      Query request,
      CancellationToken cancellationToken)
    {
      _ = request;
      if (await CurrentPrincipalAccessor.GetCurrentPrincipalIdAsync(cancellationToken).ConfigureAwait(false) is null)
      {
        return XaiApiKeyProblems.Unauthenticated();
      }

      OneOf<SiteXaiApiKeyStatus, SharedProblemDetails> status =
        await KeysSiteXaiApiKey.GetStatusAsync(cancellationToken).ConfigureAwait(false);
      return status.Match<OneOf<Response, SharedProblemDetails>>(
        value => ToResponse(value, HostEnvironment.IsDevelopment()),
        problem => problem);
    }
  }

  internal static Response ToResponse(SiteXaiApiKeyStatus siteXaiApiKeyStatus, bool development) =>
    new(
      managedByHost: siteXaiApiKeyStatus.ManagedByHost,
      configured: siteXaiApiKeyStatus.Configured,
      storageAvailable: siteXaiApiKeyStatus.StorageAvailable,
      canChange: siteXaiApiKeyStatus.CanChange,
      needsReplacement: siteXaiApiKeyStatus.NeedsReplacement,
      suffix: siteXaiApiKeyStatus.Suffix,
      setAt: siteXaiApiKeyStatus.SetAt,
      setByPrincipalId: siteXaiApiKeyStatus.SetByPrincipalId,
      setupHint: XaiChatDefaults.HostSetupText(development));
}
