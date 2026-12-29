#region Purpose
// Whether Microsoft 365 (Entra) sign-in is offered right now: wired in configuration AND switched on in site settings.
#endregion

#region Design
// One copy of the "offered" rule, read by GetSignInMethods and GetCredentials (whose
// CanLinkMicrosoft365 flag uses it, task 282). Microsoft 365 must be wired
// (EntraAuthenticationOptions.IsWired: Authentication:Entra:ClientId is set, which is also what
// registers the entra scheme), and settings.EntraSignInEnabled must be on. Both must be true or
// the challenge would 404 (no scheme) or 403 (policy). The registered store creates the default
// row on first read (SeedOnReadSiteSettingsStore, task 254); a null read (table not migrated) is
// not offered. The store is read even when Microsoft 365 is not wired, so an emptied table gets
// its default row back on this read too.
#endregion

namespace TimeWarp.Architecture.Features.Identity.Application;

public static class EntraSignInOffer
{
  public static async Task<bool> IsOfferedAsync
  (
    EntraAuthenticationOptions entraAuthenticationOptions,
    ISiteSettingsStore siteSettingsStore,
    CancellationToken cancellationToken
  )
  {
    ArgumentNullException.ThrowIfNull(entraAuthenticationOptions);
    ArgumentNullException.ThrowIfNull(siteSettingsStore);
    SiteSettings? siteSettings = await siteSettingsStore.GetAsync(cancellationToken).ConfigureAwait(false);
    return IsOffered(entraAuthenticationOptions, siteSettings);
  }

  internal static bool IsOffered(EntraAuthenticationOptions entraAuthenticationOptions, SiteSettings? siteSettings) =>
    entraAuthenticationOptions.IsWired && siteSettings is { EntraSignInEnabled: true };
}
