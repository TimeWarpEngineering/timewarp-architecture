#region Purpose
// The accepted-tenant migration turns a stored GUID array into entries with no domain.
#endregion

#region Design
// Migrate to the migration before ConvertEntraAcceptedTenants, insert the old jsonb shape
// with raw SQL, then migrate to the latest migration. The current model maps every later
// column too, so it is queried only after the whole chain has run. Sign-in acceptance still matches the tid. No live Microsoft call.
#endregion

namespace EntraAcceptedTenantsMigration_.Ef;

file sealed class MigrationDatabase
{
  private static readonly Lazy<Task<PostgresTestAvailability>> AvailabilityLazy =
    new(() => PostgresTestAvailability.ResolveAsync("timewarp_entra_tenant_migration_tests"), LazyThreadSafetyMode.ExecutionAndPublication);

  public static bool IsAvailable
  {
    get
    {
      PostgresTestAvailability postgresTestAvailability = AvailabilityLazy.Value.GetAwaiter().GetResult();
      if (postgresTestAvailability.AdminConnectionString is not null)
      {
        return true;
      }

      if (PostgresTestAvailability.IsCiEnvironment())
      {
        throw new InvalidOperationException(
          "Entra accepted-tenant migration tests require a connection string or Docker under CI. " +
          (postgresTestAvailability.SkipReason ?? "no connection"));
      }

      Console.WriteLine($"[SKIP] EntraAcceptedTenantsMigration_.Ef: {postgresTestAvailability.SkipReason ?? "no connection"}");
      return false;
    }
  }

  public static PostgresDbContext CreateEmpty()
  {
    PostgresTestAvailability postgresTestAvailability = AvailabilityLazy.Value.GetAwaiter().GetResult();
    string adminConnectionString = postgresTestAvailability.AdminConnectionString
      ?? throw new InvalidOperationException(postgresTestAvailability.SkipReason ?? "Postgres is not available.");

    string databaseName = "ef_entra_" + Guid.NewGuid().ToString("N");
    if (databaseName.Length != 41
        || !databaseName.StartsWith("ef_entra_", StringComparison.Ordinal)
        || !databaseName.AsSpan(9).ToString().All(static c => char.IsAsciiHexDigitLower(c)))
    {
      throw new ArgumentException("Database name must be the minted form.", nameof(databaseName));
    }

    using (NpgsqlConnection npgsqlConnection = new(adminConnectionString))
    {
      npgsqlConnection.Open();
      using NpgsqlCommand npgsqlCommand = npgsqlConnection.CreateCommand();
#pragma warning disable CA2100 // databaseName is minted above from a Guid, never caller input.
      npgsqlCommand.CommandText = $"CREATE DATABASE \"{databaseName}\"";
#pragma warning restore CA2100
      npgsqlCommand.ExecuteNonQuery();
    }

    string connectionString = new NpgsqlConnectionStringBuilder(adminConnectionString)
    {
      Database = databaseName
    }.ConnectionString;
    DbContextOptions<PostgresDbContext> dbContextOptions = new DbContextOptionsBuilder<PostgresDbContext>()
      .UseNpgsql(connectionString, PostgresRetryPolicy.Configure)
      .Options;
    return new PostgresDbContext(dbContextOptions);
  }
}

internal class Convert_Given_
{
  private static readonly Guid First = Guid.Parse("00000000-0000-0000-0000-000000000001");
  private static readonly Guid Second = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee");

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Convert_Given_>();

  public static async Task Guid_Array_Should_Become_Entries_With_No_Domain()
  {
    if (!MigrationDatabase.IsAvailable)
    {
      return;
    }

    await using PostgresDbContext postgresDbContext = MigrationDatabase.CreateEmpty();
    string[] migrations = [.. postgresDbContext.Database.GetMigrations()];
    string target = migrations.Single(id => id.EndsWith("_ConvertEntraAcceptedTenants", StringComparison.Ordinal));
    int index = Array.IndexOf(migrations, target);
    string previous = migrations[index - 1];
    await postgresDbContext.GetService<IMigrator>().MigrateAsync(previous);

    await postgresDbContext.Database.ExecuteSqlRawAsync(
      """
      INSERT INTO identity.site_settings (
        "Id",
        "AssistantName",
        "EntraAcceptedTenantIds",
        "EntraAllowBootstrap",
        "EntraSignInEnabled",
        "EntraTenantAcceptanceInitialized",
        "EntraTenantAcceptanceMode",
        "PasskeyPromptMode",
        "Version")
      VALUES (
        '6f1c2e90-2190-4006-8000-51ee77000001',
        'Zawadi',
        '["00000000-0000-0000-0000-000000000001","aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee"]'::jsonb,
        false,
        true,
        true,
        0,
        0,
        0);
      """);

    await postgresDbContext.GetService<IMigrator>().MigrateAsync();

    SiteSettings siteSettings = await postgresDbContext.Set<SiteSettings>().SingleAsync();
    siteSettings.EntraAcceptedTenants.Count.ShouldBe(2);
    siteSettings.EntraAcceptedTenants.ShouldAllBe(entraAcceptedTenant => entraAcceptedTenant.Domain == null);
    siteSettings.EntraAcceptedTenants.Select(entraAcceptedTenant => entraAcceptedTenant.TenantId).ShouldBe([First, Second], ignoreOrder: true);
    siteSettings.AcceptsEntraTenant(First, homeTenantId: null).ShouldBeTrue();
    siteSettings.AcceptsEntraTenant(Second, homeTenantId: null).ShouldBeTrue();
    siteSettings.AcceptsEntraTenant(Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc"), homeTenantId: null).ShouldBeFalse();
  }
}
