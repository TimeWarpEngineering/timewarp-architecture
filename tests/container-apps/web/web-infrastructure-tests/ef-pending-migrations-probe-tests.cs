#region Purpose
// EfPendingMigrationsProbe against real Postgres: fresh, partially migrated, and fully migrated databases, with no EF Error.
#endregion

#region Design
// Partially_Migrated_Database_Should_Report_Only_The_Latest_Migration and
// Fully_Migrated_Database_Should_Report_None clear the logger after MigrateAsync, because that
// history read is not the probe's.
// The probe exists so a boot racing web-migrations logs no
// Error. The proof is the EF logger itself — every log entry the context emits is captured, and
// the probe must produce none at Error or above on a fresh database (no __EFMigrationsHistory). A
// plain EfSiteSettingsStore read on a fresh database produces Error entries, which the control
// case pins so the capture cannot pass vacuously. Partial migration uses IMigrator with the
// second-to-last compiled migration as target. Database names are minted per test
// (probe_<guid>) on the shared PostgresTestAvailability server.
#endregion

namespace PendingMigrationsProbe_.Ef;

file sealed class ProbeDatabase
{
  private static readonly Lazy<Task<PostgresTestAvailability>> AvailabilityLazy =
    new(() => PostgresTestAvailability.ResolveAsync("timewarp_site_settings_probe_tests"), LazyThreadSafetyMode.ExecutionAndPublication);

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
          "EfPendingMigrationsProbe tests require a connection string or Docker under CI. " +
          (postgresTestAvailability.SkipReason ?? "no connection"));
      }

      Console.WriteLine($"[SKIP] PendingMigrationsProbe_.Ef: {postgresTestAvailability.SkipReason ?? "no connection"}");
      return false;
    }
  }

  public static PostgresDbContext CreateEmpty(CapturingLoggerProvider logsCapturingLoggerProvider)
  {
    PostgresTestAvailability postgresTestAvailability = AvailabilityLazy.Value.GetAwaiter().GetResult();
    string adminConnectionString = postgresTestAvailability.AdminConnectionString
      ?? throw new InvalidOperationException(postgresTestAvailability.SkipReason ?? "Postgres is not available.");

    string databaseName = "probe_" + Guid.NewGuid().ToString("N");
    using (NpgsqlConnection npgsqlConnection = new(adminConnectionString))
    {
      npgsqlConnection.Open();
      using NpgsqlCommand npgsqlCommand = npgsqlConnection.CreateCommand();
#pragma warning disable CA2100 // databaseName is minted above from a Guid, never caller input.
      npgsqlCommand.CommandText = $"CREATE DATABASE \"{databaseName}\"";
#pragma warning restore CA2100
      npgsqlCommand.ExecuteNonQuery();
    }

    string connectionString = new NpgsqlConnectionStringBuilder(adminConnectionString) { Database = databaseName }.ConnectionString;
    DbContextOptions<PostgresDbContext> dbContextOptions = new DbContextOptionsBuilder<PostgresDbContext>()
      .UseNpgsql(connectionString, PostgresRetryPolicy.Configure)
      .UseLoggerFactory(LoggerFactory.Create(loggingBuilder => loggingBuilder.AddProvider(logsCapturingLoggerProvider).SetMinimumLevel(LogLevel.Trace)))
      .Options;
    return new PostgresDbContext(dbContextOptions);
  }
}

file sealed class CapturingLoggerProvider : ILoggerProvider
{
  public ConcurrentQueue<(LogLevel Level, string Category, string Message)> EntriesConcurrentQueue { get; } = new();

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

internal class Probe_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Probe_Given_>();

  public static async Task Deployment_script_should_create_a_fresh_database_and_replay_without_changes()
  {
    if (!ProbeDatabase.IsAvailable) return;

    await using PostgresDbContext postgresDbContext = ProbeDatabase.CreateEmpty(new CapturingLoggerProvider());
    postgresDbContext.Database.HasPendingModelChanges().ShouldBeFalse();
    string script = postgresDbContext.GetService<IMigrator>().GenerateScript(options: MigrationsSqlGenerationOptions.Idempotent);
    await postgresDbContext.Database.ExecuteSqlRawAsync(script);
    (await postgresDbContext.Database.GetAppliedMigrationsAsync()).ShouldBe(postgresDbContext.Database.GetMigrations());
    int roles = await postgresDbContext.RolesDbSet.CountAsync();
    roles.ShouldBeGreaterThan(0);
    await postgresDbContext.Database.ExecuteSqlRawAsync(script);
    (await postgresDbContext.RolesDbSet.CountAsync()).ShouldBe(roles);
    (await postgresDbContext.Database.GetPendingMigrationsAsync()).ShouldBeEmpty();
  }

  public static async Task Fresh_Database_Should_Report_Every_Migration_Without_Error()
  {
    if (!ProbeDatabase.IsAvailable)
    {
      return;
    }

    CapturingLoggerProvider logsCapturingLoggerProvider = new();
    await using PostgresDbContext postgresDbContext = ProbeDatabase.CreateEmpty(logsCapturingLoggerProvider);
    EfPendingMigrationsProbe efPendingMigrationsProbe = new(postgresDbContext);

    IReadOnlyList<string> pending = await efPendingMigrationsProbe.GetPendingMigrationsAsync();

    pending.ShouldBe([.. postgresDbContext.Database.GetMigrations()]);
    pending.ShouldNotBeEmpty();
    logsCapturingLoggerProvider.ErrorsAndAbove.ShouldBeEmpty(string.Join(Environment.NewLine, logsCapturingLoggerProvider.ErrorsAndAbove));
  }

  public static async Task Partially_Migrated_Database_Should_Report_Only_The_Latest_Migration()
  {
    if (!ProbeDatabase.IsAvailable)
    {
      return;
    }

    CapturingLoggerProvider logsCapturingLoggerProvider = new();
    await using PostgresDbContext postgresDbContext = ProbeDatabase.CreateEmpty(logsCapturingLoggerProvider);
    string[] migrations = [.. postgresDbContext.Database.GetMigrations()];
    await postgresDbContext.GetService<IMigrator>().MigrateAsync(migrations.Length == 1 ? "0" : migrations[^2]);
    logsCapturingLoggerProvider.EntriesConcurrentQueue.Clear();
    EfPendingMigrationsProbe efPendingMigrationsProbe = new(postgresDbContext);

    IReadOnlyList<string> pending = await efPendingMigrationsProbe.GetPendingMigrationsAsync();

    pending.ShouldBe([migrations[^1]]);
    logsCapturingLoggerProvider.ErrorsAndAbove.ShouldBeEmpty(string.Join(Environment.NewLine, logsCapturingLoggerProvider.ErrorsAndAbove));
  }

  public static async Task Fully_Migrated_Database_Should_Report_None()
  {
    if (!ProbeDatabase.IsAvailable)
    {
      return;
    }

    CapturingLoggerProvider logsCapturingLoggerProvider = new();
    await using PostgresDbContext postgresDbContext = ProbeDatabase.CreateEmpty(logsCapturingLoggerProvider);
    await postgresDbContext.Database.MigrateAsync();
    logsCapturingLoggerProvider.EntriesConcurrentQueue.Clear();
    EfPendingMigrationsProbe efPendingMigrationsProbe = new(postgresDbContext);

    (await efPendingMigrationsProbe.GetPendingMigrationsAsync()).ShouldBeEmpty();
    logsCapturingLoggerProvider.ErrorsAndAbove.ShouldBeEmpty(string.Join(Environment.NewLine, logsCapturingLoggerProvider.ErrorsAndAbove));
  }
}

internal class Store_Read_Control
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Store_Read_Control>();

  public static async Task Fresh_Database_Read_Should_Log_Error()
  {
    if (!ProbeDatabase.IsAvailable)
    {
      return;
    }

    CapturingLoggerProvider logsCapturingLoggerProvider = new();
    await using PostgresDbContext postgresDbContext = ProbeDatabase.CreateEmpty(logsCapturingLoggerProvider);
    EfSiteSettingsStore efSiteSettingsStore = new(postgresDbContext);

    await Should.ThrowAsync<Exception>(() => efSiteSettingsStore.GetAsync());

    logsCapturingLoggerProvider.ErrorsAndAbove.ShouldNotBeEmpty();
  }
}
