#region Purpose
// Design-time factory for PostgresDbContext so `dotnet ef` and Aspire RunDatabaseUpdateOnStart resolve a provider + connection.
#endregion

#region Design
// Contract (task 147-007): prefer a real connection string so `dotnet ef database update` (used by
// Aspire AddEFMigrations RunDatabaseUpdateOnStart) can reach Postgres. Resolution order:
//   1. ConnectionStrings:postgres-db — literal matches Constants.PostgresDatabaseResourceName /
//      AppHost database resource name (ConnectionStrings__postgres-db). Keep the literal here so
//      web-infrastructure does not reference AppHost constants.
//   2. PostgresDbOptions:ConnectionString — non-Aspire hand-wiring path (same key as PostgresDbModule).
//   3. Dummy Npgsql string — offline `migrations add` scaffolding only (no live DB required).
// Factory is discovered by EF design-time by type name convention; no DI registration.
// No retrying execution strategy here (task 255): tooling runs are one-shot with no stale pool to
// recover from, so failures surface immediately — rationale on PostgresRetryPolicy.
//
// Compile-only Ramani: CreateDbContext never names a Ramani type, so a factory-only path cannot
// fix design-time. MigrationsScaffolder.ContainsForeignMigrations reads Type.Namespace on every
// TypeInfo in web-infrastructure, which loads nested DomainProfile stereotypes and then
// TimeWarp.Ramani.Classes. Omitting *-model.cs from the EF compilation, or compiling those files
// as AdditionalFiles only, would hide the chains from the mapping generator and scaffold a wrong
// model. web-infrastructure copies the compile DLL next to output and marks it never-publish;
// the package stays ExcludeAssets=runtime so the published server does not get it.
#endregion

namespace TimeWarp.Architecture.Persistence;

public sealed class PostgresDbContextDesignTimeFactory : IDesignTimeDbContextFactory<PostgresDbContext>
{
  private const string PostgresDatabaseConnectionName = "postgres-db";

  private const string OfflineScaffoldConnectionString =
    "Host=127.0.0.1;Port=5432;Database=timewarp_design_time;Username=timewarp;Password=timewarp";

  public PostgresDbContext CreateDbContext(string[] args)
  {
    string connectionString = ResolveConnectionString() ?? OfflineScaffoldConnectionString;

    DbContextOptionsBuilder<PostgresDbContext> dbContextOptionsBuilder = new();
    dbContextOptionsBuilder.UseNpgsql(connectionString);
    dbContextOptionsBuilder.UseInternalServiceProvider(OwnershipMigrations.ServiceProvider);
    return new PostgresDbContext(dbContextOptionsBuilder.Options);
  }

  private static string? ResolveConnectionString()
  {
    IConfigurationRoot configurationRoot = new ConfigurationBuilder()
      .AddEnvironmentVariables()
      .AddJsonFile("appsettings.json", optional: true)
      .AddJsonFile("appsettings.Development.json", optional: true)
      .Build();

    string? fromConnectionStrings = configurationRoot.GetConnectionString(PostgresDatabaseConnectionName);
    if (!string.IsNullOrWhiteSpace(fromConnectionStrings))
    {
      return fromConnectionStrings;
    }

    string? fromOptions = configurationRoot["PostgresDbOptions:ConnectionString"];
    if (!string.IsNullOrWhiteSpace(fromOptions))
    {
      return fromOptions;
    }

    return null;
  }
}
