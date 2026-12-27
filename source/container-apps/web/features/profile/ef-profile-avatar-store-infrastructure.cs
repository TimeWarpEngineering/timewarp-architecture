#region Purpose
// EF Core IProfileAvatarStore: one avatar row per profile.
#endregion

#region Design
// Scoped, because it takes PostgresDbContext. GetHashAsync selects the hash column only.
// Save inserts, and a unique violation (two uploads racing) updates the row that won the
// insert. Delete of a missing row is a no-op. The unique-violation walk matches EfProfileStore.
#endregion

namespace TimeWarp.Architecture.Features.Profiles.Infrastructure;

public sealed class EfProfileAvatarStore : IProfileAvatarStore
{
  private readonly PostgresDbContext PostgresDbContext;

  public EfProfileAvatarStore(PostgresDbContext postgresDbContext)
  {
    PostgresDbContext = postgresDbContext ?? throw new ArgumentNullException(nameof(postgresDbContext));
  }

  public async Task<string?> GetHashAsync(ProfileId profileId, CancellationToken cancellationToken = default)
  {
    cancellationToken.ThrowIfCancellationRequested();
    return await PostgresDbContext.ProfileAvatarsDbSet.AsNoTracking()
      .Where(profileAvatar => profileAvatar.ProfileId == profileId)
      .Select(profileAvatar => profileAvatar.Hash)
      .FirstOrDefaultAsync(cancellationToken)
      .ConfigureAwait(false);
  }

  public async Task<StoredProfileAvatar?> GetAsync(ProfileId profileId, CancellationToken cancellationToken = default)
  {
    cancellationToken.ThrowIfCancellationRequested();
    ProfileAvatar? profileAvatar = await PostgresDbContext.ProfileAvatarsDbSet.AsNoTracking()
      .FirstOrDefaultAsync(profileAvatar => profileAvatar.ProfileId == profileId, cancellationToken)
      .ConfigureAwait(false);
    return profileAvatar is null
      ? null
      : new StoredProfileAvatar(
        profileAvatar.ProfileId,
        profileAvatar.ContentType,
        profileAvatar.Hash,
        profileAvatar.Bytes,
        profileAvatar.UpdatedAtUtc);
  }

  public async Task SaveAsync(StoredProfileAvatar storedProfileAvatar, CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(storedProfileAvatar);
    await PrincipalWriteGuard.ExecuteAsync(PostgresDbContext, PrincipalId.From(storedProfileAvatar.ProfileId.Value),
      () => SaveUnderLockAsync(storedProfileAvatar, cancellationToken), cancellationToken).ConfigureAwait(false);
  }

  private async Task SaveUnderLockAsync(StoredProfileAvatar storedProfileAvatar, CancellationToken cancellationToken)
  {
    ArgumentNullException.ThrowIfNull(storedProfileAvatar);
    ArgumentNullException.ThrowIfNull(storedProfileAvatar.Bytes);
    cancellationToken.ThrowIfCancellationRequested();

    ProfileAvatar? existingProfileAvatar = await PostgresDbContext.ProfileAvatarsDbSet
      .FirstOrDefaultAsync(profileAvatar => profileAvatar.ProfileId == storedProfileAvatar.ProfileId, cancellationToken)
      .ConfigureAwait(false);
    if (existingProfileAvatar is null)
    {
      var insertedProfileAvatar = ProfileAvatar.Create(
        storedProfileAvatar.ProfileId,
        storedProfileAvatar.ContentType,
        storedProfileAvatar.Hash,
        storedProfileAvatar.Bytes,
        storedProfileAvatar.UpdatedAtUtc);
      PostgresDbContext.ProfileAvatarsDbSet.Add(insertedProfileAvatar);
      try
      {
        await PostgresDbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return;
      }
      catch (DbUpdateException dbUpdateException) when (IsUniqueViolation(dbUpdateException))
      {
        PostgresDbContext.Entry(insertedProfileAvatar).State = EntityState.Detached;
        existingProfileAvatar = await PostgresDbContext.ProfileAvatarsDbSet
          .FirstOrDefaultAsync(profileAvatar => profileAvatar.ProfileId == storedProfileAvatar.ProfileId, cancellationToken)
          .ConfigureAwait(false);
        if (existingProfileAvatar is null)
        {
          throw;
        }
      }
    }

    existingProfileAvatar.Replace(
      storedProfileAvatar.ContentType,
      storedProfileAvatar.Hash,
      storedProfileAvatar.Bytes,
      storedProfileAvatar.UpdatedAtUtc);
    await PostgresDbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
  }

  public async Task DeleteAsync(ProfileId profileId, CancellationToken cancellationToken = default)
  {
    cancellationToken.ThrowIfCancellationRequested();
    ProfileAvatar? existingProfileAvatar = await PostgresDbContext.ProfileAvatarsDbSet
      .FirstOrDefaultAsync(profileAvatar => profileAvatar.ProfileId == profileId, cancellationToken)
      .ConfigureAwait(false);
    if (existingProfileAvatar is null)
    {
      return;
    }

    PostgresDbContext.ProfileAvatarsDbSet.Remove(existingProfileAvatar);
    await PostgresSave.SaveAsync(PostgresDbContext, cancellationToken).ConfigureAwait(false);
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
