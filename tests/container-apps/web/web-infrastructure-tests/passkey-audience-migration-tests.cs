#region Purpose
// The ReplaceAllowNewPasskeyAccountsWithPasskeyAudience migration maps the old switch onto the new audience.
#endregion

#region Design
// Migrate an empty database to the migration before ReplaceAllowNewPasskeyAccountsWithPasskeyAudience
// (the migrator creates the database), insert two site-settings rows with raw SQL in that older
// shape, one open (true) and one closed (false), then migrate to the latest. The open row reads
// back as Anyone and the closed row as ExistingAccounts through the current EF model, and the old
// column is gone. Two rows only because the table key is the id; the app keeps one. The database
// is dropped at the end.
#endregion

namespace PasskeyAudienceMigration_;

internal class Backfill_Given_
{
  private static readonly Lazy<Task<PostgresTestAvailability>> AvailabilityLazy =
    new(() => PostgresTestAvailability.ResolveAsync("timewarp_passkey_audience_migration_tests"), LazyThreadSafetyMode.ExecutionAndPublication);

  private static readonly Guid Open = Guid.Parse("40000000-0000-0000-0000-000000000001");
  private static readonly Guid Closed = Guid.Parse("40000000-0000-0000-0000-000000000002");

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Backfill_Given_>();

  public static async Task Allow_True_Should_Be_Anyone_And_False_ExistingAccounts()
  {
    PostgresTestAvailability postgresTestAvailability = await AvailabilityLazy.Value;
    if (postgresTestAvailability.AdminConnectionString is null)
    {
      if (PostgresTestAvailability.IsCiEnvironment())
      {
        throw new InvalidOperationException(
          "Passkey audience migration tests require a connection string or Docker under CI. " +
          (postgresTestAvailability.SkipReason ?? "no connection"));
      }

      Console.WriteLine($"[SKIP] PasskeyAudienceMigration_: {postgresTestAvailability.SkipReason ?? "no connection"}");
      return;
    }

    string connectionString = new NpgsqlConnectionStringBuilder(postgresTestAvailability.AdminConnectionString)
    {
      Database = "passkey_audience_" + Guid.NewGuid().ToString("N"),
      Pooling = false,
    }.ConnectionString;
    await using PostgresDbContext postgresDbContext = Context(connectionString);
    try
    {
      string[] migrations = [.. postgresDbContext.Database.GetMigrations()];
      string target = migrations.Single(id => id.EndsWith("_ReplaceAllowNewPasskeyAccountsWithPasskeyAudience", StringComparison.Ordinal));
      await postgresDbContext.GetService<IMigrator>().MigrateAsync(migrations[Array.IndexOf(migrations, target) - 1]);

      await postgresDbContext.Database.ExecuteSqlRawAsync(
        """
        INSERT INTO identity.site_settings ("Id", "AllowNewPasskeyAccounts", "AssistantName", "EntraAllowBootstrap", "EntraSignInEnabled", "PasskeyPromptMode", "Version")
        VALUES
          ('40000000-0000-0000-0000-000000000001', TRUE, 'Akili', FALSE, FALSE, 0, 0),
          ('40000000-0000-0000-0000-000000000002', FALSE, 'Akili', FALSE, FALSE, 0, 0);
        """);

      await postgresDbContext.GetService<IMigrator>().MigrateAsync();

      Dictionary<Guid, PasskeyAudience> audiences = await postgresDbContext.SiteSettingsDbSet.AsNoTracking()
        .ToDictionaryAsync(siteSettings => siteSettings.Id.Value, siteSettings => siteSettings.PasskeyAudience);
      audiences[Open].ShouldBe(PasskeyAudience.Anyone);
      audiences[Closed].ShouldBe(PasskeyAudience.ExistingAccounts);

      int oldColumns = await postgresDbContext.Database
        .SqlQueryRaw<int>(
          """
          SELECT COUNT(*)::int AS "Value" FROM information_schema.columns
          WHERE table_schema = 'identity' AND table_name = 'site_settings' AND column_name = 'AllowNewPasskeyAccounts'
          """)
        .SingleAsync();
      oldColumns.ShouldBe(0);
    }
    finally
    {
      await postgresDbContext.Database.EnsureDeletedAsync();
    }
  }

  private static PostgresDbContext Context(string connectionString) =>
    new(new DbContextOptionsBuilder<PostgresDbContext>()
      .UseNpgsql(connectionString, PostgresRetryPolicy.Configure)
      .Options);
}
