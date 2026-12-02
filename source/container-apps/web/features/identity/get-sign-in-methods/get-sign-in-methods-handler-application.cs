#region Purpose
// Server-side handler for GetSignInMethods: the methods the browser should render.
#endregion

#region Design
// Passkey is included when it is listed. Microsoft365 uses EntraSignInOffer, the same rule
// GetCredentials uses for CanLinkMicrosoft365 (task 282). The list is enum order: Passkey, then
// Microsoft365. AllowNewPasskeyAccounts is copied from the site-settings row. A null row
// (table not migrated) reports true so the first account can still be created.
#endregion

namespace TimeWarp.Architecture.Features.Identity.Application;

using Microsoft.Extensions.Options;
using TimeWarp.Identity;
using static TimeWarp.Architecture.Features.Identity.GetSignInMethods;

public sealed class GetSignInMethods
{
  public sealed class Handler : IRequestHandler<Query, OneOf<Response, SharedProblemDetails>>
  {
    private readonly IOptions<SignInOptions> SignInOptions;
    private readonly ISiteSettingsStore SiteSettingsStore;

    public Handler(
      IOptions<SignInOptions> signInOptions,
      ISiteSettingsStore siteSettingsStore)
    {
      SignInOptions = signInOptions;
      SiteSettingsStore = siteSettingsStore;
    }

    public async ValueTask<OneOf<Response, SharedProblemDetails>> Handle(
      Query request,
      CancellationToken cancellationToken)
    {
      _ = request;
      List<SignInMethod> methods = [];
      if (SignInOptions.Value.Lists(SignInMethod.Passkey))
      {
        methods.Add(SignInMethod.Passkey);
      }

      if (await EntraSignInOffer.IsOfferedAsync(SignInOptions.Value, SiteSettingsStore, cancellationToken).ConfigureAwait(false))
      {
        methods.Add(SignInMethod.Microsoft365);
      }

      SiteSettings? settings = await SiteSettingsStore.GetAsync(cancellationToken).ConfigureAwait(false);
      return new Response(methods, settings?.AllowNewPasskeyAccounts ?? true);
    }
  }
}
