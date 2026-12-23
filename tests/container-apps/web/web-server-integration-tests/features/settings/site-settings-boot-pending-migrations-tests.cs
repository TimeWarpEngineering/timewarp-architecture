#region Purpose
// Regression: web-server booting against a database one migration behind waits, logs no Error, then serves once the migration lands.
#endregion

#region Design
// (2026-10-14 incident: web-server crashed with 42703 on SiteSettings.AssistantName
// because the AppHost has no wait edge on web-migrations and probe only checked that
// identity.site_settings existed). The database is migrated to the second-to-last compiled
// migration, then a real Web.Server host boots against it on a background task. The boot must
// still be blocked a few seconds later ( it started at once, because the table
// existed), log the pending-migrations wait, and finish only after this test applies the latest
// migration. No Error-or-above entry may be logged by any category, EF included. The host is
// created and disposed inside the test (not SetupOnce) because its boot is what is under test.
// Template-excluded when postgres is off. Postgres comes from PostgresTestAvailability (env
// connection string or Testcontainers); a fresh database is minted per run.
#endregion

namespace SiteSettingsBootPendingMigrations_;

[TestTag("Settings")]
internal class Boot_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Boot_Given_>();

  public static async Task Database_One_Migration_Behind_Should_Wait_Then_Serve()
  {
    PostgresTestAvailability postgresTestAvailability = await PostgresTestAvailability.ResolveAsync("timewarp_boot_pending_migrations_tests");
    if (postgresTestAvailability.AdminConnectionString is not { } adminConnectionString)
    {
      if (PostgresTestAvailability.IsCiEnvironment())
      {
        throw new InvalidOperationException("Boot pending-migrations regression requires Postgres under CI. " + postgresTestAvailability.SkipReason);
      }

      Console.WriteLine($"[SKIP] SiteSettingsBootPendingMigrations_: {postgresTestAvailability.SkipReason ?? "no connection"}");
      return;
    }

    string connectionString = await CreateDatabaseAsync(adminConnectionString);
    string latestMigration;
    await using (PostgresDbContext postgresDbContext = CreateContext(connectionString))
    {
      string[] migrations = [.. postgresDbContext.Database.GetMigrations()];
      latestMigration = migrations[^1];
      await postgresDbContext.GetService<IMigrator>().MigrateAsync(migrations.Length == 1 ? "0" : migrations[^2]);
    }

    CapturingLoggerProvider logsCapturingLoggerProvider = new();
    Dictionary<string, string?> configuration = new(WebTestServerApplication.HttpsServiceEndpoints)
    {
      ["PostgresDbOptions:ConnectionString"] = connectionString,
    };
    Task<HostGraph> boot = Task.Run(() => HostGraphFactory.CreateWebAsync(
      configureWeb: serviceCollection => serviceCollection.AddSingleton<ILoggerProvider>(logsCapturingLoggerProvider),
      serviceEndpoints: configuration));

    DateTime deadline = DateTime.UtcNow + TimeSpan.FromSeconds(30);
    while (!boot.IsCompleted && !HasPendingLog(logsCapturingLoggerProvider.Messages, latestMigration) && DateTime.UtcNow < deadline)
    {
      await Task.Delay(TimeSpan.FromMilliseconds(100));
    }

    await Task.Delay(TimeSpan.FromSeconds(2));
    if (boot.IsCompleted)
    {
      await using HostGraph earlyHostGraph = await boot;
      throw new ShouldAssertException($"web-server started while {latestMigration} was still pending.");
    }

    HasPendingLog(logsCapturingLoggerProvider.Messages, latestMigration).ShouldBeTrue($"no pending-migration wait log naming {latestMigration}");

    await using (PostgresDbContext dbPostgresDbContext = CreateContext(connectionString))
    {
      await dbPostgresDbContext.Database.MigrateAsync();
    }

    await using HostGraph hostGraph = await boot.WaitAsync(TimeSpan.FromSeconds(30));
    HttpResponseMessage httpResponseMessage = await hostGraph.WebTestServerApplication!.HttpClient.GetAsync("api/settings/assistant");

    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    logsCapturingLoggerProvider.ErrorsAndAbove.ShouldBeEmpty(string.Join(Environment.NewLine, logsCapturingLoggerProvider.ErrorsAndAbove));
  }

  private static bool HasPendingLog(IReadOnlyList<string> messages, string latestMigration) =>
    messages.Any(message => message.Contains("pending migration", StringComparison.Ordinal)
      && message.Contains(latestMigration, StringComparison.Ordinal));

  private static async Task<string> CreateDatabaseAsync(string adminConnectionString)
  {
    string databaseName = "boot_" + Guid.NewGuid().ToString("N");
    await using NpgsqlConnection npgsqlConnection = new(adminConnectionString);
    await npgsqlConnection.OpenAsync();
    await using NpgsqlCommand npgsqlCommand = npgsqlConnection.CreateCommand();
#pragma warning disable CA2100 // databaseName is minted above from a Guid, never caller input.
    npgsqlCommand.CommandText = $"CREATE DATABASE \"{databaseName}\"";
#pragma warning restore CA2100
    await npgsqlCommand.ExecuteNonQueryAsync();
    return new NpgsqlConnectionStringBuilder(adminConnectionString) { Database = databaseName }.ConnectionString;
  }

  private static PostgresDbContext CreateContext(string connectionString) =>
    new(new DbContextOptionsBuilder<PostgresDbContext>().UseNpgsql(connectionString).Options);
}

file sealed class CapturingLoggerProvider : ILoggerProvider
{
  private readonly ConcurrentQueue<(LogLevel Level, string Category, string Message)> EntriesConcurrentQueue = new();

  public IReadOnlyList<string> Messages => [.. EntriesConcurrentQueue.Select(entry => entry.Message)];

  public IReadOnlyList<string> ErrorsAndAbove =>
    [.. EntriesConcurrentQueue.Where(entry => entry.Level >= LogLevel.Error).Select(entry => $"{entry.Category}: {entry.Message}")];

  public ILogger CreateLogger(string categoryName) => new CapturingLogger(this, categoryName);

  public void Dispose() { }

  private sealed class CapturingLogger(CapturingLoggerProvider capturingLoggerProvider, string category) : ILogger
  {
    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

    public bool IsEnabled(LogLevel logLevel) => true;

    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
      capturingLoggerProvider.EntriesConcurrentQueue.Enqueue((logLevel, category, formatter(state, exception)));
  }
}
