#region Purpose
// Server-side handler for GetSignInMethods: the methods the browser should render.
#endregion

#region Design
// Passkey is always included: it is how the first administrator gets in and how an administrator
// recovers when Microsoft 365 is broken. Who may use it is PasskeyAudience, copied from the
// site-settings row; a null row (table not migrated) reports Anyone so the first account can still
// be created. Microsoft365 uses EntraSignInOffer (wired and EntraSignInEnabled), the same rule
// GetCredentials uses for CanLinkMicrosoft365 (task 282). The list is enum order: Passkey, then
// Microsoft365.
#endregion

namespace TimeWarp.Architecture.Features.Identity.Application;

using static TimeWarp.Architecture.Features.Identity.GetSignInMethods;

public sealed class GetSignInMethods
{
  public sealed class Handler : IRequestHandler<Query, OneOf<Response, SharedProblemDetails>>
  {
    private readonly IOptions<EntraAuthenticationOptions> EntraAuthenticationOptions;
    private readonly ISiteSettingsStore SiteSettingsStore;

    public Handler(
      IOptions<EntraAuthenticationOptions> entraAuthenticationOptions,
      ISiteSettingsStore siteSettingsStore)
    {
      EntraAuthenticationOptions = entraAuthenticationOptions;
      SiteSettingsStore = siteSettingsStore;
    }

    public async ValueTask<OneOf<Response, SharedProblemDetails>> Handle(
      Query request,
      CancellationToken cancellationToken)
    {
      _ = request;
      List<SignInMethod> methods = [SignInMethod.Passkey];
      if (await EntraSignInOffer.IsOfferedAsync(EntraAuthenticationOptions.Value, SiteSettingsStore, cancellationToken).ConfigureAwait(false))
      {
        methods.Add(SignInMethod.Microsoft365);
      }

      SiteSettings? siteSettings = await SiteSettingsStore.GetAsync(cancellationToken).ConfigureAwait(false);
      return new Response(methods, siteSettings?.PasskeyAudience ?? PasskeyAudience.Anyone,
        methods.Contains(SignInMethod.Microsoft365) && EntraAuthenticationOptions.Value.DirectorySyncConfigured);
    }
  }
}
