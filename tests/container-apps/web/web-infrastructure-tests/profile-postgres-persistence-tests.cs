#region Purpose
// Live Postgres round-trips for the Profile teaching aggregate. Prefers an explicit connection
// string, else an ephemeral Testcontainers Postgres, never a shared volume.
#endregion

#region Design
// SkipIfUnavailableAsync: CI throws when Postgres is unavailable, because a soft-skip would
// green a broken Docker host. An interactive host without Docker still soft-skips. Jaribu has
// no public conditional-skip exception, so that path prints and returns. Model-mapping tests
// run without Postgres.
#endregion

namespace Profile_Postgres_Persistence_;

internal class Round_Trip
{
  private static readonly Lazy<Task<PostgresTestAvailability>> AvailabilityLazy =
    new(() => PostgresTestAvailability.ResolveAsync("timewarp_profile_tests"), LazyThreadSafetyMode.ExecutionAndPublication);

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Round_Trip>();

  public static async Task Migrate_creates_profile_table_and_round_trips()
  {
    if (await SkipIfUnavailableAsync()) return;

    await using PostgresDbContext writePostgresDbContext = await CreateContextAsync();
    await writePostgresDbContext.Database.MigrateAsync();

    Profile profile = Profile.Create("Ada Lovelace", "en-US", "US", "dark");
    profile.SetEmail("ada@example.com");
    ProfileId profileId = profile.Id;
    writePostgresDbContext.ProfilesDbSet.Add(profile);
    await writePostgresDbContext.SaveChangesAsync();
    profile.Version.ShouldBe(0);

    await using PostgresDbContext readPostgresDbContext = await CreateContextAsync();
    Profile reloadedProfile = await readPostgresDbContext.ProfilesDbSet.SingleAsync(profile => profile.Id == profileId);

    reloadedProfile.DisplayName.ShouldBe("Ada Lovelace");
    reloadedProfile.Email.ShouldBe("ada@example.com");
    reloadedProfile.Language.ShouldBe("en-US");
    reloadedProfile.Region.ShouldBe("US");
    reloadedProfile.Theme.ShouldBe("dark");
    reloadedProfile.Notifications.ShouldBeFalse();
    reloadedProfile.Version.ShouldBe(0);
  }

  public static async Task Concurrent_update_throws_db_update_concurrency_exception()
  {
    if (await SkipIfUnavailableAsync()) return;

    await using PostgresDbContext seedPostgresDbContext = await CreateContextAsync();
    await seedPostgresDbContext.Database.MigrateAsync();

    Profile profile = Profile.Create("Grace Hopper", "en-US", "US", "light");
    ProfileId profileId = profile.Id;
    seedPostgresDbContext.ProfilesDbSet.Add(profile);
    await seedPostgresDbContext.SaveChangesAsync();

    await using PostgresDbContext firstPostgresDbContext = await CreateContextAsync();
    await using PostgresDbContext secondPostgresDbContext = await CreateContextAsync();
    Profile aProfile = await firstPostgresDbContext.ProfilesDbSet.SingleAsync(profile => profile.Id == profileId);
    Profile bProfile = await secondPostgresDbContext.ProfilesDbSet.SingleAsync(profile => profile.Id == profileId);

    aProfile.Rename("Grace M. Hopper");
    await firstPostgresDbContext.SaveChangesAsync();
    aProfile.Version.ShouldBe(1);

    bProfile.Rename("Amazing Grace");
    DbUpdateConcurrencyException dbUpdateConcurrencyException =
      await Should.ThrowAsync<DbUpdateConcurrencyException>(() => secondPostgresDbContext.SaveChangesAsync());
    dbUpdateConcurrencyException.Entries.ShouldNotBeEmpty();
  }

  public static async Task Modified_save_increments_version_through_aggregate_savechanges_hook()
  {
    if (await SkipIfUnavailableAsync()) return;

    await using PostgresDbContext postgresDbContext = await CreateContextAsync();
    await postgresDbContext.Database.MigrateAsync();

    Profile profile = Profile.Create("Katherine Johnson", "en-US", "US", "dark");
    ProfileId profileId = profile.Id;
    postgresDbContext.ProfilesDbSet.Add(profile);
    await postgresDbContext.SaveChangesAsync();
    profile.Version.ShouldBe(0);

    profile.EnableNotifications();
    await postgresDbContext.SaveChangesAsync();
    profile.Version.ShouldBe(1);

    await using PostgresDbContext readPostgresDbContext = await CreateContextAsync();
    Profile reloadedProfile = await readPostgresDbContext.ProfilesDbSet.SingleAsync(profile => profile.Id == profileId);
    reloadedProfile.Notifications.ShouldBeTrue();
    reloadedProfile.Version.ShouldBe(1);
  }

  public static async Task Store_FindMany_returns_only_existing_ids()
  {
    if (await SkipIfUnavailableAsync()) return;

    await using PostgresDbContext writePostgresDbContext = await CreateContextAsync();
    await writePostgresDbContext.Database.MigrateAsync();
    Profile adaProfile = Profile.Create("Ada FindMany", "en-US", "US", "dark");
    Profile graceProfile = Profile.Create("Grace FindMany", "en-US", "US", "dark");
    Profile unrelatedProfile = Profile.Create("Unrelated FindMany", "en-US", "US", "dark");
    writePostgresDbContext.ProfilesDbSet.AddRange(adaProfile, graceProfile, unrelatedProfile);
    await writePostgresDbContext.SaveChangesAsync();

    await using PostgresDbContext readPostgresDbContext = await CreateContextAsync();
    EfProfileStore efProfileStore = new(readPostgresDbContext);
    IReadOnlyList<Profile> found = await efProfileStore.FindManyAsync([adaProfile.Id, graceProfile.Id, ProfileId.New(), adaProfile.Id]);

    found.Select(profile => profile.Id).OrderBy(profileId => profileId.Value).ShouldBe(new[] { adaProfile.Id, graceProfile.Id }.OrderBy(profileId => profileId.Value));
    (await efProfileStore.FindManyAsync([])).ShouldBeEmpty();
  }

  public static async Task Store_Search_matches_name_or_email_ignoring_case_and_treats_wildcards_literally()
  {
    if (await SkipIfUnavailableAsync()) return;

    string token = Guid.NewGuid().ToString("N");
    await using PostgresDbContext writePostgresDbContext = await CreateContextAsync();
    await writePostgresDbContext.Database.MigrateAsync();
    Profile byNameProfile = Profile.Create($"Searchable {token} Name", "en-US", "US", "dark");
    Profile byEmailProfile = Profile.Create("Plain Person", "en-US", "US", "dark");
    byEmailProfile.SetEmail($"Mail.{token}@Example.com");
    Profile otherProfile = Profile.Create("Somebody Else", "en-US", "US", "dark");
    otherProfile.SetEmail("else@example.com");
    writePostgresDbContext.ProfilesDbSet.AddRange(byNameProfile, byEmailProfile, otherProfile);
    await writePostgresDbContext.SaveChangesAsync();

    await using PostgresDbContext readPostgresDbContext = await CreateContextAsync();
    EfProfileStore efProfileStore = new(readPostgresDbContext);

    (await efProfileStore.SearchAsync(token.ToUpperInvariant())).Select(profile => profile.Id).OrderBy(profileId => profileId.Value)
      .ShouldBe(new[] { byNameProfile.Id, byEmailProfile.Id }.OrderBy(profileId => profileId.Value));
    (await efProfileStore.SearchAsync($"mail.{token}@")).Select(profile => profile.Id).ShouldBe([byEmailProfile.Id]);
    (await efProfileStore.SearchAsync("%")).ShouldBeEmpty("a percent sign is a literal, not a LIKE wildcard");
    await Should.ThrowAsync<ArgumentException>(() => efProfileStore.SearchAsync("  "));
  }

  public static async Task AvatarStore_round_trips_and_profile_delete_cascades()
  {
    if (await SkipIfUnavailableAsync()) return;

    await using PostgresDbContext writePostgresDbContext = await CreateContextAsync();
    await writePostgresDbContext.Database.MigrateAsync();
    Profile profile = Profile.Create("Avatar Ada", "en-US", "US", "dark");
    writePostgresDbContext.ProfilesDbSet.Add(profile);
    await writePostgresDbContext.SaveChangesAsync();

    byte[] bytes = [0x89, 0x50, 0x4E, 0x47, 1, 2, 3];
    DateTimeOffset updatedAt = DateTimeOffset.UnixEpoch.AddSeconds(1_700_000_000);
    EfProfileAvatarStore writeEfProfileAvatarStore = new(writePostgresDbContext);
    await writeEfProfileAvatarStore.SaveAsync(new StoredProfileAvatar(profile.Id, "image/png", "abcdef0123456789", bytes, updatedAt));

    await using PostgresDbContext readPostgresDbContext = await CreateContextAsync();
    EfProfileAvatarStore readEfProfileAvatarStore = new(readPostgresDbContext);
    (await readEfProfileAvatarStore.GetHashAsync(profile.Id)).ShouldBe("abcdef0123456789");
    StoredProfileAvatar storedProfileAvatar = (await readEfProfileAvatarStore.GetAsync(profile.Id)).ShouldNotBeNull();
    storedProfileAvatar.ContentType.ShouldBe("image/png");
    storedProfileAvatar.Hash.ShouldBe("abcdef0123456789");
    storedProfileAvatar.Bytes.SequenceEqual(bytes).ShouldBeTrue();
    storedProfileAvatar.UpdatedAtUtc.ShouldBe(updatedAt);

    byte[] replaced = [9, 8, 7];
    await writeEfProfileAvatarStore.SaveAsync(new StoredProfileAvatar(profile.Id, "image/webp", "fedcba9876543210", replaced, updatedAt.AddMinutes(1)));
    await using PostgresDbContext replacedPostgresDbContext = await CreateContextAsync();
    StoredProfileAvatar replacedStoredProfileAvatar = (await new EfProfileAvatarStore(replacedPostgresDbContext).GetAsync(profile.Id)).ShouldNotBeNull();
    replacedStoredProfileAvatar.ContentType.ShouldBe("image/webp");
    replacedStoredProfileAvatar.Bytes.SequenceEqual(replaced).ShouldBeTrue();

    await writeEfProfileAvatarStore.DeleteAsync(profile.Id);
    (await new EfProfileAvatarStore(writePostgresDbContext).GetAsync(profile.Id)).ShouldBeNull();

    await writeEfProfileAvatarStore.SaveAsync(new StoredProfileAvatar(profile.Id, "image/png", "abcdef0123456789", bytes, updatedAt));
    writePostgresDbContext.ProfilesDbSet.Remove(profile);
    await writePostgresDbContext.SaveChangesAsync();
    await using PostgresDbContext afterDeletePostgresDbContext = await CreateContextAsync();
    (await new EfProfileAvatarStore(afterDeletePostgresDbContext).GetHashAsync(profile.Id)).ShouldBeNull();
  }

  private static async Task<bool> SkipIfUnavailableAsync()
  {
    PostgresTestAvailability postgresTestAvailability = await AvailabilityLazy.Value;
    if (postgresTestAvailability.ConnectionString is not null)
    {
      return false;
    }

    if (PostgresTestAvailability.IsCiEnvironment())
    {
      throw new InvalidOperationException(
        "Profile Postgres live tests require a connection string or Docker under CI. " +
        (postgresTestAvailability.SkipReason ?? "no connection"));
    }

    Console.WriteLine($"[SKIP] Profile_Postgres_Persistence: {postgresTestAvailability.SkipReason ?? "no connection"}");
    return true;
  }

  private static async Task<PostgresDbContext> CreateContextAsync()
  {
    PostgresTestAvailability postgresTestAvailability = await AvailabilityLazy.Value;
    DbContextOptions<PostgresDbContext> dbContextOptions = new DbContextOptionsBuilder<PostgresDbContext>()
      .UseNpgsql(postgresTestAvailability.ConnectionString, PostgresRetryPolicy.Configure)
      .Options;
    return new PostgresDbContext(dbContextOptions);
  }
}
