#region Purpose
// Creates the site settings row from defaults when the store is empty.
#endregion

#region Design
// Nothing is copied from configuration. A missing row is SiteSettings.Create() with its defaults
// (Microsoft 365 offered, bootstrap off, Restricted with no extra tenants, passkey audience
// Anyone), and from then on only administrator saves change it. Configuration answers the
// wiring questions each time it is asked (EntraAuthenticationOptions.IsWired, HomeTenantId), so
// the two cannot disagree and there is nothing to warn about or reseed.
// Concurrent first-seed Add races re-Get (boot, or concurrent reads through
// SeedOnReadSiteSettingsStore); the loser reads the winner's row.
// IsUndefinedTable (Postgres 42P01) lives here so the boot retry and the read path share one
// string-based check (same convention as EfSiteSettingsStore.IsUniqueViolation) without an
// Npgsql package reference in application or server layers.
#endregion

namespace TimeWarp.Architecture.Features.Identity.Application;

public sealed class SiteSettingsSeeder
{
  private readonly ISiteSettingsStore SiteSettingsStore;

  public SiteSettingsSeeder(ISiteSettingsStore siteSettingsStore)
  {
    SiteSettingsStore = siteSettingsStore;
  }

  public async Task<SiteSettings> GetOrSeedAsync(CancellationToken cancellationToken = default)
  {
    SiteSettings? existingSiteSettings = await SiteSettingsStore.GetAsync(cancellationToken).ConfigureAwait(false);
    if (existingSiteSettings is not null)
    {
      return existingSiteSettings;
    }

    var createdSiteSettings = SiteSettings.Create();
    try
    {
      await SiteSettingsStore.AddAsync(createdSiteSettings, cancellationToken).ConfigureAwait(false);
      return createdSiteSettings;
    }
    catch (InvalidOperationException)
    {
      return await SiteSettingsStore.GetAsync(cancellationToken).ConfigureAwait(false)
        ?? throw new InvalidOperationException("Site settings seed raced but re-get returned null.");
    }
  }

  public static bool IsUndefinedTable(Exception exception)
  {
    Exception? currentException = exception;
    while (currentException is not null)
    {
      string text = currentException.GetType().FullName + " " + currentException.Message;
      if (text.Contains("42P01", StringComparison.Ordinal))
      {
        return true;
      }

      currentException = currentException.InnerException;
    }

    return false;
  }
}
