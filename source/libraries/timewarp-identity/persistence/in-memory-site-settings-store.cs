#region Purpose
// Thread-safe in-memory ISiteSettingsStore for zero-infra hosts and store-contract tests.
#endregion

#region Design
// Same CAS mechanics as InMemoryPrincipalStore: WriteLock around Add/Update because Entity equality
// is type+Id and would make ConcurrentDictionary.TryUpdate always succeed. Get is lock-free and
// returns Snapshot. Add rejects a second singleton and a non-SingletonId. Update rejects missing
// row, non-singleton id, and version mismatch (store untouched). Host EF (EfSiteSettingsStore)
// must match these semantics.
#endregion

namespace TimeWarp.Identity;

public sealed class InMemorySiteSettingsStore : ISiteSettingsStore
{
  private readonly Lock WriteLock = new();
  private SiteSettings? StoredSiteSettings;

  public Task<SiteSettings?> GetAsync(CancellationToken cancellationToken = default)
  {
    cancellationToken.ThrowIfCancellationRequested();
    SiteSettings? storedSiteSettings = StoredSiteSettings;
    return Task.FromResult(storedSiteSettings?.Snapshot(storedSiteSettings.Version));
  }

  public Task AddAsync(SiteSettings siteSettings, CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(siteSettings);
    cancellationToken.ThrowIfCancellationRequested();
    EnsureSingleton(siteSettings);

    lock (WriteLock)
    {
      if (StoredSiteSettings is not null)
      {
        throw new InvalidOperationException("Site settings already exist.");
      }

      StoredSiteSettings = siteSettings.Snapshot(siteSettings.Version);
    }

    return Task.CompletedTask;
  }

  public Task UpdateAsync(SiteSettings siteSettings, CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(siteSettings);
    cancellationToken.ThrowIfCancellationRequested();
    EnsureSingleton(siteSettings);

    lock (WriteLock)
    {
      if (StoredSiteSettings is null)
      {
        throw new InvalidOperationException("Site settings do not exist.");
      }

      if (siteSettings.Version != StoredSiteSettings.Version)
      {
        throw new ConcurrencyConflictException(
          typeof(SiteSettings),
          siteSettings.Id.ToString(),
          siteSettings.Version,
          StoredSiteSettings.Version);
      }

      StoredSiteSettings = siteSettings.Snapshot(EntityVersion.Next(StoredSiteSettings.Version));
    }

    return Task.CompletedTask;
  }

  private static void EnsureSingleton(SiteSettings siteSettings)
  {
    if (siteSettings.Id != SiteSettings.SingletonSiteSettingsId)
    {
      throw new InvalidOperationException(
        $"Site settings id must be the singleton '{SiteSettings.SingletonSiteSettingsId}'.");
    }
  }
}
