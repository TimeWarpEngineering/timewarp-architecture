#region Purpose
// Live Postgres round-trips for the Profile teaching aggregate. Prefers an explicit connection
// string, else an ephemeral Testcontainers Postgres, never a shared volume.
#endregion

namespace Profile_Postgres_Persistence_;

internal class Round_Trip
{
  private static readonly Lazy<Task<PostgresTestAvailability>> AvailabilityLazy =
    new(() => PostgresTestAvailability.ResolveAsync("timewarp_profile_tests"), LazyThreadSafetyMode.ExecutionAndPublication);

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Round_Trip>();

  public static async Task Backfill_Should_RepairLegacyAndMissingRowsOnce()
  {
    await using PostgresDbContext postgresDbContext = await CreateContextAsync();
    await postgresDbContext.Database.MigrateAsync();
    EfPrincipalStore efPrincipalStore = new(postgresDbContext);
    var legacyPrincipal = Principal.Create(PrincipalKind.Human);
    var registeredPrincipal = Principal.Create(PrincipalKind.Human);
    registeredPrincipal.SetDisplayName("Mira Lane");
    var agentPrincipal = Principal.Create(PrincipalKind.Agent);
    var missingPrincipal = Principal.Create(PrincipalKind.Human);
    foreach (Principal principal in new[] { legacyPrincipal, registeredPrincipal, agentPrincipal, missingPrincipal })
      await efPrincipalStore.AddPrincipalAsync(principal);
    await efPrincipalStore.AddCredentialAsync(Credential.Create(agentPrincipal.Id, CredentialType.AgentKey,
      Guid.NewGuid().ToByteArray(), [1], nickname: "Build bot"));
    await postgresDbContext.Database.ExecuteSqlAsync(
      $"""
      INSERT INTO profiles.profiles ("Id", "DisplayName", "ProfileNameSource", "Language", "Region", "Theme", "Notifications", "Version")
      VALUES ({legacyPrincipal.Id.Value}, 'Member', 0, 'fr-FR', 'FR', 'dark', true, 0)
      """);

    EfProfileNameBackfill efProfileNameBackfill = new(postgresDbContext);
    await efProfileNameBackfill.ApplyAsync(default);
    EfProfileStore efProfileStore = new(postgresDbContext);
    Profile legacyProfile = (await efProfileStore.FindAsync(ProfileId.From(legacyPrincipal.Id.Value))).ShouldNotBeNull();
    legacyProfile.DisplayName.ShouldBe(ProfilePreferenceDefaults.Generate(legacyPrincipal.Id));
    legacyProfile.Theme.ShouldBe("dark");
    legacyProfile.Notifications.ShouldBeTrue();
    (await efProfileStore.FindAsync(ProfileId.From(registeredPrincipal.Id.Value))).ShouldNotBeNull().DisplayName.ShouldBe("Mira Lane");
    (await efProfileStore.FindAsync(ProfileId.From(agentPrincipal.Id.Value))).ShouldNotBeNull().DisplayName.ShouldBe("Build bot");
    (await efProfileStore.FindAsync(ProfileId.From(missingPrincipal.Id.Value))).ShouldNotBeNull()
      .DisplayName.ShouldBe(ProfilePreferenceDefaults.Generate(missingPrincipal.Id));

    legacyProfile.Rename("Member");
    await efProfileStore.UpdateAsync(legacyProfile);
    await efProfileNameBackfill.ApplyAsync(default);
    (await efProfileStore.FindAsync(legacyProfile.Id)).ShouldNotBeNull().DisplayName.ShouldBe("Member");
  }

  public static async Task Backfill_Should_FollowDirectoryNamesAcrossMergesAndPreservePersonalNames()
  {
    await using PostgresDbContext postgresDbContext = await CreateContextAsync();
    await postgresDbContext.Database.MigrateAsync();
    EfPrincipalStore efPrincipalStore = new(postgresDbContext);
    Principal retiredPrincipal = Principal.Create(PrincipalKind.Human);
    retiredPrincipal.SetDisplayName("Mira Lane");
    Principal middlePrincipal = Principal.Create(PrincipalKind.Human);
    Principal survivorPrincipal = Principal.Create(PrincipalKind.Human);
    Principal chosenPrincipal = Principal.Create(PrincipalKind.Human);
    Principal syncedPrincipal = Principal.Create(PrincipalKind.Human);
    foreach (Principal principal in new[] { retiredPrincipal, middlePrincipal, survivorPrincipal, chosenPrincipal, syncedPrincipal })
      await efPrincipalStore.AddPrincipalAsync(principal);
    await efPrincipalStore.MergePrincipalAsync(retiredPrincipal.Id, middlePrincipal.Id);
    await efPrincipalStore.MergePrincipalAsync(middlePrincipal.Id, survivorPrincipal.Id);
    string snapshot = System.Text.Json.JsonSerializer.Serialize(new
    {
      Profiles = new[] { retiredPrincipal, chosenPrincipal, syncedPrincipal }.ToDictionary(
        _ => Guid.NewGuid(), principal => new { PrincipalId = principal.Id, DisplayName = "Mira Lane" })
    });
    await postgresDbContext.RunDirectoryAsync(Guid.NewGuid().ToString(), _ => Task.FromResult<string?>(snapshot), default);
    await postgresDbContext.Database.ExecuteSqlAsync(
      $"""
      INSERT INTO profiles.profiles ("Id", "DisplayName", "ProfileNameSource", "Language", "Region", "Theme", "Notifications", "Version")
      VALUES ({survivorPrincipal.Id.Value}, 'Mira Lane', 0, 'en-US', 'US', 'dark', false, 0),
             ({syncedPrincipal.Id.Value}, 'Mira Lane', 0, 'en-US', 'US', 'dark', false, 0),
             ({chosenPrincipal.Id.Value}, 'Personal', 0, 'en-US', 'US', 'dark', false, 0)
      """);

    await new EfProfileNameBackfill(postgresDbContext).ApplyAsync(default);
    EfProfileStore efProfileStore = new(postgresDbContext);
    async Task<Profile> ReadAsync(Principal principal) =>
      (await efProfileStore.FindAsync(ProfileId.From(principal.Id.Value))).ShouldNotBeNull();
    (await ReadAsync(survivorPrincipal)).ProfileNameSource.ShouldBe(ProfileNameSource.Registered);
    (await ReadAsync(syncedPrincipal)).ProfileNameSource.ShouldBe(ProfileNameSource.Registered);
    (await ReadAsync(chosenPrincipal)).ProfileNameSource.ShouldBe(ProfileNameSource.Chosen);
    (await ReadAsync(chosenPrincipal)).DisplayName.ShouldBe("Personal");
    (await ReadAsync(retiredPrincipal)).DisplayName.ShouldBe(ProfilePreferenceDefaults.Generate(retiredPrincipal.Id));
  }

  public static async Task Migrate_creates_profile_table_and_round_trips()
  {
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

  public static async Task AvatarStore_round_trips_and_profile_delete_cascades()
  {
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

  private static async Task<PostgresDbContext> CreateContextAsync()
  {
    PostgresTestAvailability postgresTestAvailability = await AvailabilityLazy.Value;
    DbContextOptions<PostgresDbContext> dbContextOptions = new DbContextOptionsBuilder<PostgresDbContext>()
      .UseNpgsql(postgresTestAvailability.ConnectionString, PostgresRetryPolicy.Configure)
      .Options;
    return new PostgresDbContext(dbContextOptions);
  }
}
