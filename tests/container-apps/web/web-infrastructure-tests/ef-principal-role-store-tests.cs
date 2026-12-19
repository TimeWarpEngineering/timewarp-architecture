#region Purpose
// EF durability for principal roles and agent scopes over ephemeral Postgres.
#endregion

#region Design
// EfPrincipalRoleStoreFactory.IsAvailable: an interactive host soft-skips when Docker and a
// connection string are both missing; CI fails closed.
#endregion

namespace PrincipalRoleStore_.Ef;

file sealed class EfPrincipalRoleStoreFactory
{
  private static readonly Lazy<Task<PostgresTestAvailability>> AvailabilityLazy =
    new(() => PostgresTestAvailability.ResolveAsync("timewarp_role_store_tests"), LazyThreadSafetyMode.ExecutionAndPublication);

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
          "EfPrincipalRoleStore tests require a connection string or Docker under CI. " +
          (postgresTestAvailability.SkipReason ?? "no connection"));
      }

      Console.WriteLine($"[SKIP] PrincipalRoleStore_.Ef: {postgresTestAvailability.SkipReason ?? "no connection"}");
      return false;
    }
  }

  public static IPrincipalRoleStore CreateStore()
  {
    PostgresTestAvailability postgresTestAvailability = AvailabilityLazy.Value.GetAwaiter().GetResult();
    if (postgresTestAvailability.AdminConnectionString is null)
    {
      throw new InvalidOperationException(
        postgresTestAvailability.SkipReason ?? "Postgres is not available for EfPrincipalRoleStore tests.");
    }

    string databaseName = "ef_principal_roles_" + Guid.NewGuid().ToString("N");
    CreateDatabase(postgresTestAvailability.AdminConnectionString, databaseName);
    string connectionString = new NpgsqlConnectionStringBuilder(postgresTestAvailability.AdminConnectionString)
    {
      Database = databaseName
    }.ConnectionString;

    DbContextOptions<PostgresDbContext> dbContextOptions = new DbContextOptionsBuilder<PostgresDbContext>()
      .UseNpgsql(connectionString, PostgresRetryPolicy.Configure)
      .Options;
    PostgresDbContext postgresDbContext = new(dbContextOptions);
    postgresDbContext.Database.Migrate();
    return new EfPrincipalRoleStore(postgresDbContext);
  }

  public static IPrincipalRoleStore CreateStoreOnSameDatabase(PostgresDbContext templatePostgresDbContext)
  {
    string connectionString = templatePostgresDbContext.Database.GetConnectionString()
      ?? throw new InvalidOperationException("Template context has no connection string.");
    DbContextOptions<PostgresDbContext> dbContextOptions = new DbContextOptionsBuilder<PostgresDbContext>()
      .UseNpgsql(connectionString, PostgresRetryPolicy.Configure)
      .Options;
    return new EfPrincipalRoleStore(new PostgresDbContext(dbContextOptions));
  }

  public static PostgresDbContext CreateDbContext()
  {
    PostgresTestAvailability postgresTestAvailability = AvailabilityLazy.Value.GetAwaiter().GetResult();
    if (postgresTestAvailability.AdminConnectionString is null)
    {
      throw new InvalidOperationException(postgresTestAvailability.SkipReason ?? "no connection");
    }

    string databaseName = "ef_principal_roles_" + Guid.NewGuid().ToString("N");
    CreateDatabase(postgresTestAvailability.AdminConnectionString, databaseName);
    string connectionString = new NpgsqlConnectionStringBuilder(postgresTestAvailability.AdminConnectionString)
    {
      Database = databaseName
    }.ConnectionString;

    DbContextOptions<PostgresDbContext> dbContextOptions = new DbContextOptionsBuilder<PostgresDbContext>()
      .UseNpgsql(connectionString, PostgresRetryPolicy.Configure)
      .Options;
    PostgresDbContext postgresDbContext = new(dbContextOptions);
    postgresDbContext.Database.Migrate();
    return postgresDbContext;
  }

  private static void CreateDatabase(string adminConnectionString, string databaseName)
  {
    if (databaseName.Length != 51
        || !databaseName.StartsWith("ef_principal_roles_", StringComparison.Ordinal)
        || !databaseName.AsSpan(19).ToString().All(static c => char.IsAsciiHexDigitLower(c)))
    {
      throw new ArgumentException("Database name must be the CreateStore-minted form.", nameof(databaseName));
    }

    using NpgsqlConnection npgsqlConnection = new(adminConnectionString);
    npgsqlConnection.Open();
    using NpgsqlCommand npgsqlCommand = npgsqlConnection.CreateCommand();
#pragma warning disable CA2100
    npgsqlCommand.CommandText = $"CREATE DATABASE \"{databaseName}\"";
#pragma warning restore CA2100
    npgsqlCommand.ExecuteNonQuery();
  }
}

internal class Principal_role_store
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Principal_role_store>();

  public static Task Generated_rows_and_configurations_share_their_holder_namespaces()
  {
    typeof(PrincipalRoleAssignment).FullName.ShouldBe("TimeWarp.Architecture.Features.PrincipalRoleAssignment");
    typeof(PrincipalRoleAssignmentEntityTypeConfiguration).FullName.ShouldBe(
      "TimeWarp.Architecture.Features.PrincipalRoleAssignmentEntityTypeConfiguration");
    typeof(PrincipalAgentScopeGrant).FullName.ShouldBe("TimeWarp.Architecture.Authorization.PrincipalAgentScopeGrant");
    typeof(PrincipalAgentScopeGrantEntityTypeConfiguration).FullName.ShouldBe(
      "TimeWarp.Architecture.Authorization.PrincipalAgentScopeGrantEntityTypeConfiguration");
    return Task.CompletedTask;
  }

  public static async Task Set_and_get_round_trips_across_contexts()
  {
    if (!EfPrincipalRoleStoreFactory.IsAvailable) return;

    await using PostgresDbContext postgresDbContext = EfPrincipalRoleStoreFactory.CreateDbContext();
    IPrincipalRoleStore writePrincipalRoleStore = new EfPrincipalRoleStore(postgresDbContext);
    PrincipalId principalId = PrincipalId.New();

    await writePrincipalRoleStore.SetRoleIdsAsync(principalId, [RoleIds.AdministratorRoleId, RoleIds.DeveloperRoleId]);

    await new EfPrincipalAgentScopeStore(postgresDbContext).SetScopesAsync(principalId, ["read", "write"]);

    string cs = postgresDbContext.Database.GetConnectionString()!;
    await using PostgresDbContext db2PostgresDbContext = new(
      new DbContextOptionsBuilder<PostgresDbContext>().UseNpgsql(cs, PostgresRetryPolicy.Configure).Options);
    IPrincipalRoleStore readPrincipalRoleStore = new EfPrincipalRoleStore(db2PostgresDbContext);

    IReadOnlyList<string> scopes = await new EfPrincipalAgentScopeStore(db2PostgresDbContext).GetScopesAsync(principalId);
    scopes.Order(StringComparer.Ordinal).ShouldBe(["read", "write"]);
    IReadOnlyList<RoleId> roles = await readPrincipalRoleStore.GetRoleIdsAsync(principalId);
    roles.Order().ShouldBe(
      new[] { RoleIds.AdministratorRoleId, RoleIds.DeveloperRoleId }.Order());
  }

  public static async Task Empty_set_clears_stored_roles()
  {
    if (!EfPrincipalRoleStoreFactory.IsAvailable) return;

    IPrincipalRoleStore principalRoleStore = EfPrincipalRoleStoreFactory.CreateStore();
    PrincipalId principalId = PrincipalId.New();

    await principalRoleStore.SetRoleIdsAsync(principalId, [RoleIds.MemberRoleId, RoleIds.OperatorRoleId]);
    await principalRoleStore.SetRoleIdsAsync(principalId, []);

    IReadOnlyList<RoleId> roles = await principalRoleStore.GetRoleIdsAsync(principalId);
    roles.ShouldBeEmpty();
  }

  public static async Task TryClaimFirstAdministrator_first_wins_second_stays_unassigned()
  {
    if (!EfPrincipalRoleStoreFactory.IsAvailable) return;

    await using PostgresDbContext postgresDbContext = EfPrincipalRoleStoreFactory.CreateDbContext();
    IPrincipalRoleStore firstPrincipalRoleStore = new EfPrincipalRoleStore(postgresDbContext);
    PrincipalId firstPrincipalId = PrincipalId.New();
    PrincipalId secondPrincipalId = PrincipalId.New();

    (await firstPrincipalRoleStore.TryClaimFirstAdministratorAsync(firstPrincipalId)).ShouldBeTrue();

    string cs = postgresDbContext.Database.GetConnectionString()!;
    await using PostgresDbContext db2PostgresDbContext = new(
      new DbContextOptionsBuilder<PostgresDbContext>().UseNpgsql(cs, PostgresRetryPolicy.Configure).Options);
    IPrincipalRoleStore secondPrincipalRoleStore = new EfPrincipalRoleStore(db2PostgresDbContext);

    (await secondPrincipalRoleStore.TryClaimFirstAdministratorAsync(secondPrincipalId)).ShouldBeFalse();
    (await secondPrincipalRoleStore.GetRoleIdsAsync(secondPrincipalId)).ShouldBeEmpty();
    IReadOnlyList<RoleId> firstRoles = await secondPrincipalRoleStore.GetRoleIdsAsync(firstPrincipalId);
    firstRoles.Order().ShouldBe(
      new[] { RoleIds.AdministratorRoleId, RoleIds.MemberRoleId }.Order());
  }

  public static async Task Missing_principal_returns_empty()
  {
    if (!EfPrincipalRoleStoreFactory.IsAvailable) return;

    IPrincipalRoleStore principalRoleStore = EfPrincipalRoleStoreFactory.CreateStore();
    IReadOnlyList<RoleId> roles = await principalRoleStore.GetRoleIdsAsync(PrincipalId.New());
    roles.ShouldBeEmpty();
  }

  public static async Task Set_dedupes_role_ids()
  {
    if (!EfPrincipalRoleStoreFactory.IsAvailable) return;

    IPrincipalRoleStore principalRoleStore = EfPrincipalRoleStoreFactory.CreateStore();
    PrincipalId principalId = PrincipalId.New();

    await principalRoleStore.SetRoleIdsAsync(principalId, [RoleIds.DeveloperRoleId, RoleIds.DeveloperRoleId, RoleIds.MemberRoleId]);
    IReadOnlyList<RoleId> roles = await principalRoleStore.GetRoleIdsAsync(principalId);
    roles.Count.ShouldBe(2);
    roles.ShouldContain(RoleIds.DeveloperRoleId);
    roles.ShouldContain(RoleIds.MemberRoleId);
  }
}
