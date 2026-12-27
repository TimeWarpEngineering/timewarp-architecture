#region Purpose
// EF Core ISiteSettingsStore: durable singleton site-settings behind the postgres flag.
#endregion

#region Design
// Host-owned; TimeWarp.Identity stays EF-free. Semantics match InMemorySiteSettingsStore:
// snapshot-on-get, Add persists Version as-is, Update CAS via Version then Snapshot(Next).
// DbUpdateConcurrencyException translates to ConcurrencyConflictException. Reads AsNoTracking.
// Scoped lifetime (PostgresDbContext). InMemoryIdentityStoresModule still registers the
// in-memory singleton; PostgresDbModule replaces this type when a connection string is present.
#endregion

namespace TimeWarp.Architecture.Features.Settings.Infrastructure;

public sealed class EfSiteSettingsStore : ISiteSettingsStore
{
  private readonly PostgresDbContext PostgresDbContext;

  public EfSiteSettingsStore(PostgresDbContext postgresDbContext)
  {
    PostgresDbContext = postgresDbContext ?? throw new ArgumentNullException(nameof(postgresDbContext));
  }

  public async Task<SiteSettings?> GetAsync(CancellationToken cancellationToken = default)
  {
    cancellationToken.ThrowIfCancellationRequested();
    SiteSettings? storedSiteSettings = await PostgresDbContext.SiteSettingsDbSet.AsNoTracking()
      .FirstOrDefaultAsync(siteSettings => siteSettings.Id == SiteSettings.SingletonSiteSettingsId, cancellationToken)
      .ConfigureAwait(false);
    return storedSiteSettings?.Snapshot(storedSiteSettings.Version);
  }

  public async Task AddAsync(SiteSettings siteSettings, CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(siteSettings);
    cancellationToken.ThrowIfCancellationRequested();
    EnsureSingleton(siteSettings);

    SiteSettings storedSiteSettings = siteSettings.Snapshot(siteSettings.Version);
    bool exists = await PostgresDbContext.SiteSettingsDbSet.AsNoTracking()
      .AnyAsync(rowSiteSettings => rowSiteSettings.Id == siteSettings.Id, cancellationToken)
      .ConfigureAwait(false);
    if (exists)
    {
      throw new InvalidOperationException("Site settings already exist.");
    }

    PostgresDbContext.SiteSettingsDbSet.Add(storedSiteSettings);
    try
    {
      await PostgresSave.SaveAsync(PostgresDbContext, cancellationToken).ConfigureAwait(false);
    }
    catch (DbUpdateException dbUpdateException) when (IsUniqueViolation(dbUpdateException))
    {
      PostgresDbContext.Entry(storedSiteSettings).State = EntityState.Detached;
      throw new InvalidOperationException("Site settings already exist.", dbUpdateException);
    }
  }

  public async Task UpdateAsync(SiteSettings siteSettings, CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(siteSettings);
    cancellationToken.ThrowIfCancellationRequested();
    EnsureSingleton(siteSettings);

    SiteSettings? storedSiteSettings = await PostgresDbContext.SiteSettingsDbSet
      .FirstOrDefaultAsync(rowSiteSettings => rowSiteSettings.Id == siteSettings.Id, cancellationToken)
      .ConfigureAwait(false);
    if (storedSiteSettings is null)
    {
      throw new InvalidOperationException("Site settings do not exist.");
    }

    if (siteSettings.Version != storedSiteSettings.Version)
    {
      PostgresDbContext.Entry(storedSiteSettings).State = EntityState.Detached;
      throw new ConcurrencyConflictException(
        typeof(SiteSettings),
        siteSettings.Id.ToString(),
        siteSettings.Version,
        storedSiteSettings.Version);
    }

    long storedVersion = storedSiteSettings.Version;
    SiteSettings nextSiteSettings = siteSettings.Snapshot(EntityVersion.Next(storedVersion));
    PostgresDbContext.Entry(storedSiteSettings).State = EntityState.Detached;
    PostgresDbContext.SiteSettingsDbSet.Attach(nextSiteSettings);
    EntityEntry<SiteSettings> entityEntry = PostgresDbContext.Entry(nextSiteSettings);
    entityEntry.State = EntityState.Modified;
    entityEntry.Property(siteSettings => siteSettings.Version).OriginalValue = storedVersion;
    try
    {
      await PostgresSave.SaveAsync(PostgresDbContext, cancellationToken).ConfigureAwait(false);
    }
    catch (DbUpdateConcurrencyException dbUpdateConcurrencyException)
    {
      EntityEntry trackedEntityEntry = PostgresDbContext.Entry(nextSiteSettings);
      if (trackedEntityEntry.State != EntityState.Detached)
      {
        trackedEntityEntry.State = EntityState.Detached;
      }

      _ = dbUpdateConcurrencyException;
      throw new ConcurrencyConflictException(
        typeof(SiteSettings),
        siteSettings.Id.ToString(),
        storedVersion,
        EntityVersion.Next(storedVersion));
    }
  }

  private static void EnsureSingleton(SiteSettings siteSettings)
  {
    if (siteSettings.Id != SiteSettings.SingletonSiteSettingsId)
    {
      throw new InvalidOperationException(
        $"Site settings id must be the singleton '{SiteSettings.SingletonSiteSettingsId}'.");
    }
  }

  private static bool IsUniqueViolation(DbUpdateException dbUpdateException)
  {
    Exception? currentException = dbUpdateException;
    while (currentException is not null)
    {
      string text = currentException.GetType().FullName + " " + currentException.Message;
      if (text.Contains("23505", StringComparison.Ordinal)
        || text.Contains("unique", StringComparison.OrdinalIgnoreCase))
      {
        return true;
      }

      currentException = currentException.InnerException;
    }

    return false;
  }
}
