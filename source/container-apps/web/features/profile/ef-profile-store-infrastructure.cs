#region Purpose
// EF Core IProfileStore: durable Profile persistence behind the postgres flag.
#endregion

#region Design
// Task 148 D4: mirrors EfPrincipalStore dual-mode — host-owned, application stays free of
// PostgresDbContext. Semantics match InMemoryProfileStore:
//   - Find: AsNoTracking row or null
//   - Add: insert; unique PK, SQLSTATE 23505, becomes InvalidOperationException so create-if-missing re-finds
//   - Update: load tracked row, copy named-mutation state, SaveChanges (aggregate Version bump)
// Scoped lifetime: depends on scoped PostgresDbContext. InMemoryProfileStoresModule registers
// singleton InMemoryProfileStore; PostgresDbModule replaces when connected.
// Task 328: FindMany is AsNoTracking WHERE Id IN (...). Search is a lower-cased contains on
// DisplayName or Email (term via ToLowerInvariant, columns via Postgres lower, which follows the
// database LC_CTYPE; equal to InMemoryProfileStore's OrdinalIgnoreCase for ASCII). No index: a leading-wildcard LIKE cannot use a btree index, the admin
// list is small, and a pg_trgm GIN index is the upgrade path if it grows.
// Profile is IAggregateRoot — AggregateDbContext owns Version + DomainInvariantsGuard on SaveChanges.
// SearchAsync: CA1862 wants a StringComparison overload, which EF cannot translate to SQL;
// lower-cased contains is the translatable form (lower(x) LIKE '%term%').
#endregion

namespace TimeWarp.Architecture.Features.Profiles.Infrastructure;

public sealed class EfProfileStore : IProfileStore
{
  private readonly PostgresDbContext PostgresDbContext;

  public EfProfileStore(PostgresDbContext postgresDbContext)
  {
    PostgresDbContext = postgresDbContext ?? throw new ArgumentNullException(nameof(postgresDbContext));
  }

  public async Task<Profile?> FindAsync(ProfileId profileId, CancellationToken cancellationToken = default)
  {
    cancellationToken.ThrowIfCancellationRequested();
    return await PostgresDbContext.ProfilesDbSet.AsNoTracking()
      .FirstOrDefaultAsync(profile => profile.Id == profileId, cancellationToken)
      .ConfigureAwait(false);
  }

  public async Task<IReadOnlyList<Profile>> FindManyAsync(
    IReadOnlyCollection<ProfileId> ids,
    CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(ids);
    cancellationToken.ThrowIfCancellationRequested();
    ProfileId[] wanted = [.. ids.Distinct()];
    if (wanted.Length == 0)
    {
      return [];
    }

    return await PostgresDbContext.ProfilesDbSet.AsNoTracking()
      .Where(profile => wanted.Contains(profile.Id))
      .ToListAsync(cancellationToken)
      .ConfigureAwait(false);
  }

  public async Task<IReadOnlyList<Profile>> SearchAsync(string term, CancellationToken cancellationToken = default)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(term);
    cancellationToken.ThrowIfCancellationRequested();
    string lowered = term.ToLowerInvariant();
#pragma warning disable CA1862
    return await PostgresDbContext.ProfilesDbSet.AsNoTracking()
      .Where(profile => profile.DisplayName.ToLower().Contains(lowered)
        || (profile.Email != null && profile.Email.ToLower().Contains(lowered)))
      .ToListAsync(cancellationToken)
      .ConfigureAwait(false);
#pragma warning restore CA1862
  }

  public async Task RemoveAsync(ProfileId profileId, CancellationToken cancellationToken)
  {
    await PostgresDbContext.ProfilesDbSet.Where(profile => profile.Id == profileId)
      .ExecuteDeleteAsync(cancellationToken).ConfigureAwait(false);
  }

  public async Task AddAsync(Profile profile, CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(profile);
    await PrincipalWriteGuard.ExecuteAsync(PostgresDbContext, PrincipalId.From(profile.Id.Value),
      () => AddUnderLockAsync(profile, cancellationToken), cancellationToken).ConfigureAwait(false);
  }

  private async Task AddUnderLockAsync(Profile profile, CancellationToken cancellationToken)
  {
    ArgumentNullException.ThrowIfNull(profile);
    cancellationToken.ThrowIfCancellationRequested();

    bool exists = await PostgresDbContext.ProfilesDbSet.AsNoTracking()
      .AnyAsync(rowProfile => rowProfile.Id == profile.Id, cancellationToken)
      .ConfigureAwait(false);
    if (exists)
    {
      throw new InvalidOperationException($"Profile '{profile.Id}' already exists.");
    }

    PostgresDbContext.ProfilesDbSet.Add(profile);
    try
    {
      await PostgresDbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }
    catch (DbUpdateException dbUpdateException) when (IsUniqueViolation(dbUpdateException))
    {
      PostgresDbContext.Entry(profile).State = EntityState.Detached;
      throw new InvalidOperationException($"Profile '{profile.Id}' already exists.", dbUpdateException);
    }
  }

  public async Task UpdateAsync(Profile profile, CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(profile);
    await PrincipalWriteGuard.ExecuteAsync(PostgresDbContext, PrincipalId.From(profile.Id.Value),
      () => UpdateUnderLockAsync(profile, cancellationToken), cancellationToken).ConfigureAwait(false);
  }

  private async Task UpdateUnderLockAsync(Profile profile, CancellationToken cancellationToken)
  {
    ArgumentNullException.ThrowIfNull(profile);
    cancellationToken.ThrowIfCancellationRequested();

    Profile? storedProfile = await PostgresDbContext.ProfilesDbSet
      .FirstOrDefaultAsync(rowProfile => rowProfile.Id == profile.Id, cancellationToken)
      .ConfigureAwait(false);
    if (storedProfile is null)
    {
      throw new InvalidOperationException($"Profile '{profile.Id}' does not exist.");
    }

    storedProfile.Rename(profile.DisplayName);
    storedProfile.SetEmail(profile.Email);
    storedProfile.SetLanguage(profile.Language);
    storedProfile.SetRegion(profile.Region);
    storedProfile.SetTheme(profile.Theme);
    if (profile.Notifications)
    {
      storedProfile.EnableNotifications();
    }
    else
    {
      storedProfile.DisableNotifications();
    }

    await PostgresDbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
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
