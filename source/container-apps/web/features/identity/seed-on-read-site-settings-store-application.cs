#region Purpose
// ISiteSettingsStore decorator: a read that finds the store empty seeds it, so every reader gets a row.
#endregion

#region Design
// Task 254: the single seed seam is the store's own read, not a helper each reader must remember —
// a new reader that takes ISiteSettingsStore cannot bypass it, and the Settings handlers keep their
// ISiteSettingsStore dependency (no TWA0009 edge into Identity.Application). An empty store is
// treated exactly like a first boot: SiteSettingsSeeder.GetOrSeedAsync(IsDevelopment) with the
// same IsDevelopment the hosted service passes (IHostEnvironment.IsDevelopment(), read when the
// scoped decorator is built). That recovers any path that empties the table while the host runs (`dev db reset`
// re-migrates, a manual DELETE) without a restart. Concurrent empty reads race on AddAsync; the
// seeder's re-Get on InvalidOperationException leaves one row. Postgres 42P01 (identity.site_settings
// not migrated yet) is not retried per request — the read returns null and logs a warning, so
// readers take their fail-closed path (Settings 503 "unavailable", sign-in not offered/refused)
// instead of a 500; the boot-time hosted service keeps its bounded retry. Add/Update pass through.
// No table probe here (task 270): the boot seed probes and waits for the table before Kestrel
// starts, so on a first run no request reaches this read before migrations have applied. The
// 42P01 catch only covers a table removed while the host runs, and there EF's Error is fair.
// Registered by SiteSettingsSeedRegistration over the keyed InnerStoreKey store.
#endregion

namespace TimeWarp.Architecture.Features.Identity.Application;

public sealed class SeedOnReadSiteSettingsStore : ISiteSettingsStore
{
  public const string InnerStoreKey = "site-settings-inner-store";

  private static readonly Action<ILogger, Exception?> LogUndefinedTable =
    LoggerMessage.Define
    (
      LogLevel.Warning,
      new EventId(1, nameof(LogUndefinedTable)),
      "Site settings read found identity.site_settings undefined; web-migrations has not applied yet. Readers see site settings as unavailable until it does."
    );

  private readonly ISiteSettingsStore InnerSiteSettingsStore;
  private readonly SiteSettingsSeeder SiteSettingsSeeder;
  private readonly bool IsDevelopment;
  private readonly ILogger<SeedOnReadSiteSettingsStore> Logger;

  public SeedOnReadSiteSettingsStore(
    ISiteSettingsStore innerSiteSettingsStore,
    SiteSettingsSeeder siteSettingsSeeder,
    bool isDevelopment,
    ILogger<SeedOnReadSiteSettingsStore> logger)
  {
    InnerSiteSettingsStore = innerSiteSettingsStore;
    SiteSettingsSeeder = siteSettingsSeeder;
    IsDevelopment = isDevelopment;
    Logger = logger;
  }

  public async Task<SiteSettings?> GetAsync(CancellationToken cancellationToken = default)
  {
    try
    {
      SiteSettings? existingSiteSettings = await InnerSiteSettingsStore.GetAsync(cancellationToken).ConfigureAwait(false);
      if (existingSiteSettings is not null)
      {
        return existingSiteSettings;
      }

      return await SiteSettingsSeeder.GetOrSeedAsync(IsDevelopment, cancellationToken).ConfigureAwait(false);
    }
    catch (Exception exception) when (SiteSettingsSeeder.IsUndefinedTable(exception))
    {
      LogUndefinedTable(Logger, exception);
      return null;
    }
  }

  public Task AddAsync(SiteSettings siteSettings, CancellationToken cancellationToken = default) =>
    InnerSiteSettingsStore.AddAsync(siteSettings, cancellationToken);

  public Task UpdateAsync(SiteSettings siteSettings, CancellationToken cancellationToken = default) =>
    InnerSiteSettingsStore.UpdateAsync(siteSettings, cancellationToken);
}
