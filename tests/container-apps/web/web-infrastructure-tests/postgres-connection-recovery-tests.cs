#region Purpose
// PostgresRetryPolicy recovers from backends killed under a live context — pool and mid-transaction.
#endregion

#region Design
// Reproduces `dev db reset` while web-server runs: pg_terminate_backend kills the context's pooled
// connection between two queries (Postgres sends 57P01). Each test mints its own database so the
// terminate only reaches this test's backends and its pool key is private. A control context
// WITHOUT the policy proves the kill really reaches the second query (otherwise the recovery
// assertion would be vacuous). The claim test terminates its own backend from inside the
// serializable transaction via a command interceptor, proving the execution strategy replays the
// whole unit and still commits.
// Concurrent_claims_under_retry_policy_elect_exactly_one_administrator: Serialization failures 40001 are transient: losers replay, re-read, and return false instead of throwing.
#endregion

namespace PostgresConnectionRecovery_;

file static class RecoveryDatabase
{
  private static readonly Lazy<Task<PostgresTestAvailability>> AvailabilityLazy =
    new(() => PostgresTestAvailability.ResolveAsync("timewarp_connection_recovery_tests"), LazyThreadSafetyMode.ExecutionAndPublication);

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
          "Postgres connection recovery tests require a connection string or Docker under CI. " +
          (postgresTestAvailability.SkipReason ?? "no connection"));
      }

      Console.WriteLine($"[SKIP] PostgresConnectionRecovery_: {postgresTestAvailability.SkipReason ?? "no connection"}");
      return false;
    }
  }

  public static string AdminConnectionString =>
    AvailabilityLazy.Value.GetAwaiter().GetResult().AdminConnectionString
    ?? throw new InvalidOperationException("Postgres is not available for connection recovery tests.");

  public static string CreateMigratedDatabase()
  {
    string databaseName = "ef_recovery_" + Guid.NewGuid().ToString("N");
    using (NpgsqlConnection npgsqlConnection = new(AdminConnectionString))
    {
      npgsqlConnection.Open();
      using NpgsqlCommand npgsqlCommand = npgsqlConnection.CreateCommand();
#pragma warning disable CA2100 // databaseName is minted above from a Guid — no user input.
      npgsqlCommand.CommandText = $"CREATE DATABASE \"{databaseName}\"";
#pragma warning restore CA2100
      npgsqlCommand.ExecuteNonQuery();
    }

    string connectionString = new NpgsqlConnectionStringBuilder(AdminConnectionString)
    {
      Database = databaseName
    }.ConnectionString;

    using PostgresDbContext postgresDbContext = CreateContext(connectionString, withRetry: true);
    postgresDbContext.Database.Migrate();
    return connectionString;
  }

  public static PostgresDbContext CreateContext(string connectionString, bool withRetry, params IInterceptor[] interceptors)
  {
    DbContextOptionsBuilder<PostgresDbContext> dbContextOptionsBuilder = new();
    if (withRetry)
    {
      dbContextOptionsBuilder.UseNpgsql(connectionString, PostgresRetryPolicy.Configure);
    }
    else
    {
      dbContextOptionsBuilder.UseNpgsql(connectionString);
    }

    if (interceptors.Length > 0)
    {
      dbContextOptionsBuilder.AddInterceptors(interceptors);
    }

    return new PostgresDbContext(dbContextOptionsBuilder.Options);
  }

  public static async Task<int> TerminateBackendsAsync(string connectionString)
  {
    string databaseName = new NpgsqlConnectionStringBuilder(connectionString).Database
      ?? throw new InvalidOperationException("Connection string has no database.");
    await using NpgsqlConnection npgsqlConnection = new(AdminConnectionString);
    await npgsqlConnection.OpenAsync();
    await using NpgsqlCommand npgsqlCommand = npgsqlConnection.CreateCommand();
    npgsqlCommand.CommandText =
      "SELECT count(pg_terminate_backend(pid)) FROM pg_stat_activity " +
      "WHERE datname = @databaseName AND pid <> pg_backend_pid()";
    npgsqlCommand.Parameters.AddWithValue("databaseName", databaseName);
    object? terminated = await npgsqlCommand.ExecuteScalarAsync();
    return Convert.ToInt32(terminated, System.Globalization.CultureInfo.InvariantCulture);
  }

  public static async Task TerminateBackendAsync(int processId)
  {
    await using NpgsqlConnection npgsqlConnection = new(AdminConnectionString);
    await npgsqlConnection.OpenAsync();
    await using NpgsqlCommand npgsqlCommand = npgsqlConnection.CreateCommand();
    npgsqlCommand.CommandText = "SELECT pg_terminate_backend(@processId)";
    npgsqlCommand.Parameters.AddWithValue("processId", processId);
    await npgsqlCommand.ExecuteScalarAsync();
  }
}

file sealed class TerminateOnceInterceptor : DbCommandInterceptor
{
  public int Terminations { get; private set; }

  public override async ValueTask<InterceptionResult<object>> ScalarExecutingAsync(
    DbCommand command,
    CommandEventData eventData,
    InterceptionResult<object> result,
    CancellationToken cancellationToken = default)
  {
    await TerminateFirstAsync(command).ConfigureAwait(false);
    return result;
  }

  public override async ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
    DbCommand command,
    CommandEventData eventData,
    InterceptionResult<DbDataReader> result,
    CancellationToken cancellationToken = default)
  {
    await TerminateFirstAsync(command).ConfigureAwait(false);
    return result;
  }

  private async Task TerminateFirstAsync(DbCommand dbCommand)
  {
    if (Terminations > 0
        || dbCommand.Transaction is null
        || !dbCommand.CommandText.Contains("principal_roles", StringComparison.Ordinal)
        || dbCommand.Connection is not NpgsqlConnection npgsqlConnection)
    {
      return;
    }

    Terminations++;
    await RecoveryDatabase.TerminateBackendAsync(npgsqlConnection.ProcessID).ConfigureAwait(false);
    await Task.Delay(200).ConfigureAwait(false);
  }
}

internal class Connection_recovery
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Connection_recovery>();

  public static async Task Terminated_pooled_connection_without_retry_fails_second_query()
  {
    if (!RecoveryDatabase.IsAvailable) return;

    string connectionString = RecoveryDatabase.CreateMigratedDatabase();
    await using PostgresDbContext postgresDbContext = RecoveryDatabase.CreateContext(connectionString, withRetry: false);

    (await postgresDbContext.PrincipalRoleAssignmentsDbSet.CountAsync()).ShouldBe(0);
    (await RecoveryDatabase.TerminateBackendsAsync(connectionString)).ShouldBeGreaterThan(0);

    await Should.ThrowAsync<Exception>(async () => await postgresDbContext.PrincipalRoleAssignmentsDbSet.CountAsync());
  }

  public static async Task Terminated_pooled_connection_with_retry_policy_recovers_second_query()
  {
    if (!RecoveryDatabase.IsAvailable) return;

    string connectionString = RecoveryDatabase.CreateMigratedDatabase();
    await using PostgresDbContext postgresDbContext = RecoveryDatabase.CreateContext(connectionString, withRetry: true);
    IPrincipalRoleStore principalRoleStore = new EfPrincipalRoleStore(postgresDbContext);
    PrincipalId principalId = PrincipalId.New();
    await principalRoleStore.SetRoleIdsAsync(principalId, [RoleIds.MemberRoleId]);

    (await principalRoleStore.GetRoleIdsAsync(principalId)).ShouldBe([RoleIds.MemberRoleId]);
    (await RecoveryDatabase.TerminateBackendsAsync(connectionString)).ShouldBeGreaterThan(0);

    (await principalRoleStore.GetRoleIdsAsync(principalId)).ShouldBe([RoleIds.MemberRoleId]);
  }

  public static async Task Claim_transaction_replays_after_backend_terminated_mid_transaction()
  {
    if (!RecoveryDatabase.IsAvailable) return;

    string connectionString = RecoveryDatabase.CreateMigratedDatabase();
    TerminateOnceInterceptor terminateOnceInterceptor = new();
    await using PostgresDbContext postgresDbContext = RecoveryDatabase.CreateContext(connectionString, withRetry: true, terminateOnceInterceptor);
    IPrincipalRoleStore principalRoleStore = new EfPrincipalRoleStore(postgresDbContext);
    PrincipalId principalId = PrincipalId.New();

    (await principalRoleStore.TryClaimFirstAdministratorAsync(principalId)).ShouldBeTrue();
    terminateOnceInterceptor.Terminations.ShouldBe(1);

    await using PostgresDbContext verifyPostgresDbContext = RecoveryDatabase.CreateContext(connectionString, withRetry: true);
    IReadOnlyList<RoleId> roles = await new EfPrincipalRoleStore(verifyPostgresDbContext).GetRoleIdsAsync(principalId);
    roles.Order().ShouldBe(new[] { RoleIds.AdministratorRoleId, RoleIds.MemberRoleId }.Order());
  }

  public static async Task Concurrent_claims_under_retry_policy_elect_exactly_one_administrator()
  {
    if (!RecoveryDatabase.IsAvailable) return;

    string connectionString = RecoveryDatabase.CreateMigratedDatabase();
    const int claimants = 4;
    PostgresDbContext[] contexts = Enumerable.Range(0, claimants)
      .Select(_ => RecoveryDatabase.CreateContext(connectionString, withRetry: true))
      .ToArray();
    try
    {
      PrincipalId[] principals = Enumerable.Range(0, claimants).Select(_ => PrincipalId.New()).ToArray();

      bool[] results = await Task.WhenAll(
        contexts.Select((postgresDbContext, index) =>
          new EfPrincipalRoleStore(postgresDbContext).TryClaimFirstAdministratorAsync(principals[index])));

      results.Count(static won => won).ShouldBe(1);

      await using PostgresDbContext verifyPostgresDbContext = RecoveryDatabase.CreateContext(connectionString, withRetry: true);
      int administrators = await verifyPostgresDbContext.PrincipalRoleAssignmentsDbSet
        .CountAsync(principalRoleAssignment => principalRoleAssignment.RoleId == RoleIds.AdministratorRoleId);
      administrators.ShouldBe(1);
    }
    finally
    {
      foreach (PostgresDbContext postgresDbContext in contexts)
      {
        await postgresDbContext.DisposeAsync();
      }
    }
  }
}
