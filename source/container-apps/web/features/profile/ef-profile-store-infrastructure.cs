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

    storedProfile.Rename(profile.DisplayName, profile.ProfileNameSource);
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

#region Design
// Generated applications own their migration history. After the schema gate, repair only
// missing or legacy rows. Legacy "Member" has no provenance. A directory snapshot identifies
// names previously managed by sync. Conflict guards protect edits during concurrent boots.
// Compute names in the profile feature so a database never needs its own copy of either list.
#endregion

public sealed class EfProfileNameBackfill(PostgresDbContext postgresDbContext) : IProfileNameBackfill
{
  public async Task ApplyAsync(CancellationToken cancellationToken)
  {
    await postgresDbContext.Database.ExecuteSqlAsync(
      $"""
      UPDATE profiles.profiles AS profile
      SET "ProfileNameSource" = CASE WHEN EXISTS (
        SELECT FROM identity.directory_sync AS sync,
          LATERAL jsonb_each(sync.snapshot::jsonb -> 'Profiles') AS entry
        WHERE entry.value ->> 'PrincipalId' = profile."Id"::text
          AND entry.value ->> 'DisplayName' = profile."DisplayName")
        THEN {(int)ProfileNameSource.Registered} ELSE {(int)ProfileNameSource.Chosen} END
      WHERE profile."ProfileNameSource" = 0 AND profile."DisplayName" <> 'Member'
      """, cancellationToken).ConfigureAwait(false);

    List<Guid> missing = await postgresDbContext.Database.SqlQueryRaw<Guid>(
      """
      SELECT p."Id" AS "Value" FROM identity.principals p
      LEFT JOIN profiles.profiles profile ON p."Id" = profile."Id"
      WHERE profile."Id" IS NULL OR profile."ProfileNameSource" = 0
      """).ToListAsync(cancellationToken).ConfigureAwait(false);

    foreach (Guid[] batch in missing.Chunk(500))
    {
      string[] generated = [.. batch.Select(value => ProfilePreferenceDefaults.Generate(PrincipalId.From(value)))];
      await postgresDbContext.Database.ExecuteSqlAsync(
        $"""
        WITH names AS (
          SELECT p."Id", defaults.generated,
            CASE WHEN p."MergedIntoPrincipalId" IS NULL THEN
              CASE WHEN length(btrim(p."DisplayName")) BETWEEN 1 AND {Profile.DisplayNameMaxLength} THEN btrim(p."DisplayName")
                   WHEN p."PrincipalKind" = {(int)PrincipalKind.Agent} THEN (
                     SELECT nullif(btrim(c."Nickname"), '') FROM identity.credentials c
                     WHERE c."PrincipalId" = p."Id" AND c."CredentialType" = {(int)CredentialType.AgentKey}
                     ORDER BY c."CreatedAt", c."Id" LIMIT 1)
              END
            END AS registered
          FROM identity.principals p JOIN unnest({batch}, {generated}) AS defaults(id, generated) ON defaults.id = p."Id"
        )
        INSERT INTO profiles.profiles AS existing
          ("Id", "DisplayName", "ProfileNameSource", "Language", "Region", "Theme", "Notifications", "Version")
        SELECT "Id", coalesce(registered, generated),
          CASE WHEN registered IS NULL THEN {(int)ProfileNameSource.Generated} ELSE {(int)ProfileNameSource.Registered} END,
          {ProfilePreferenceDefaults.Language}, {ProfilePreferenceDefaults.Region}, {ProfilePreferenceDefaults.Theme}, false, 0
        FROM names
        ON CONFLICT ("Id") DO UPDATE SET "DisplayName" = excluded."DisplayName",
          "ProfileNameSource" = excluded."ProfileNameSource", "Version" = existing."Version" + 1
        WHERE existing."ProfileNameSource" = 0 AND existing."DisplayName" = 'Member'
        """, cancellationToken).ConfigureAwait(false);
    }
  }
}
