#region Purpose
// Role persistence and last-administrator protection in memory and on ephemeral Postgres.
#endregion

#region Design
// Pause each demotion after its second role read so an unprotected pair sees both administrators.
// A serialized writer must proceed without the second reader, so the first wait is bounded.
#endregion

namespace PrincipalRoleStore_.Ef;

using SetPrincipalRolesHandler = TimeWarp.Architecture.Features.Admin.Principals.Application.SetPrincipalRoles.Handler;

file sealed class EfPrincipalRoleStoreFactory
{
  private static readonly Lazy<Task<PostgresTestAvailability>> AvailabilityLazy =
    new(() => PostgresTestAvailability.ResolveAsync("timewarp_role_store_tests"), LazyThreadSafetyMode.ExecutionAndPublication);

  public static IPrincipalRoleStore CreateStore()
  {
    PostgresTestAvailability postgresTestAvailability = AvailabilityLazy.Value.GetAwaiter().GetResult();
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

  public static Task Agent_cannot_replace_the_last_human() =>
    CheckLastHumanAsync(Principal.Create(PrincipalKind.Agent));

  public static Task Quarantined_human_cannot_replace_the_last_human()
  {
    Principal principal = Principal.Create(PrincipalKind.Human);
    principal.Quarantine();
    return CheckLastHumanAsync(principal);
  }

  private static async Task CheckLastHumanAsync(Principal otherPrincipal)
  {
    IPrincipalStore principalStore = new InMemoryPrincipalStore();
    IPrincipalRoleStore principalRoleStore = new InMemoryPrincipalRoleStore();
    Principal humanPrincipal = Principal.Create(PrincipalKind.Human);
    await principalStore.AddPrincipalAsync(humanPrincipal);
    await principalStore.AddPrincipalAsync(otherPrincipal);
    await principalRoleStore.SetRoleIdsAsync(humanPrincipal.Id, [RoleIds.AdministratorRoleId]);
    await principalRoleStore.SetRoleIdsAsync(otherPrincipal.Id, [RoleIds.AdministratorRoleId]);

    (await DemoteAsync(principalStore, principalRoleStore, humanPrincipal.Id, humanPrincipal.Id)).ShouldBe(409);
    (await principalRoleStore.GetRoleIdsAsync(humanPrincipal.Id)).ShouldContain(RoleIds.AdministratorRoleId);
  }

  public static async Task Bootstrap_human_without_stored_roles_allows_demotion()
  {
    Principal bootstrapPrincipal = Principal.Create(PrincipalKind.Human);
    IPrincipalStore principalStore = new InMemoryPrincipalStore();
    await principalStore.AddPrincipalAsync(bootstrapPrincipal);
    await CheckAllowedDemotionAsync(principalStore, new InMemoryPrincipalRoleStore(), bootstrapPrincipal.Id);
  }

  public static async Task Sole_bootstrap_administrator_can_clear_stored_roles()
  {
    Principal principal = Principal.Create(PrincipalKind.Human);
    IPrincipalStore principalStore = new InMemoryPrincipalStore();
    IPrincipalRoleStore principalRoleStore = new InMemoryPrincipalRoleStore();
    await principalStore.AddPrincipalAsync(principal);
    await principalRoleStore.SetRoleIdsAsync(principal.Id, [RoleIds.AdministratorRoleId]);

    (await DemoteAsync(principalStore, principalRoleStore, principal.Id, principal.Id,
      bootstrapPrincipalId: principal.Id)).ShouldBe(200);
    (await principalRoleStore.GetRoleIdsAsync(principal.Id)).ShouldBeEmpty();
  }

  public static async Task Operator_with_principal_management_permission_allows_demotion()
  {
    InMemoryRoleStore inMemoryRoleStore = new();
    Role role = (await inMemoryRoleStore.FindAsync(RoleIds.OperatorRoleId)).ShouldNotBeNull();
    role.SetPermissions([PermissionIds.AdminPrincipalsManage]);
    await inMemoryRoleStore.UpdateAsync(role);
    Principal principal = Principal.Create(PrincipalKind.Human);
    IPrincipalStore principalStore = new InMemoryPrincipalStore();
    IPrincipalRoleStore principalRoleStore = new InMemoryPrincipalRoleStore();
    await principalStore.AddPrincipalAsync(principal);
    await principalRoleStore.SetRoleIdsAsync(principal.Id, [RoleIds.OperatorRoleId]);
    await CheckAllowedDemotionAsync(principalStore, principalRoleStore, inMemoryRoleStore: inMemoryRoleStore);
  }

  private static async Task CheckAllowedDemotionAsync(
    IPrincipalStore principalStore, IPrincipalRoleStore principalRoleStore,
    PrincipalId? bootstrapPrincipalId = null, InMemoryRoleStore? inMemoryRoleStore = null)
  {
    Principal principal = Principal.Create(PrincipalKind.Human);
    await principalStore.AddPrincipalAsync(principal);
    await principalRoleStore.SetRoleIdsAsync(principal.Id, [RoleIds.AdministratorRoleId]);

    (await DemoteAsync(principalStore, principalRoleStore, principal.Id, principal.Id,
      bootstrapPrincipalId: bootstrapPrincipalId, inMemoryRoleStore: inMemoryRoleStore)).ShouldBe(200);
    (await principalRoleStore.GetRoleIdsAsync(principal.Id)).ShouldBeEmpty();
  }

  public static Task Concurrent_memory_demotions_leave_one_administrator()
  {
    IPrincipalRoleStore principalRoleStore = new InMemoryPrincipalRoleStore();
    IPrincipalStore principalStore = new InMemoryPrincipalStore();
    return RaceAsync(principalStore, principalStore, principalRoleStore, principalRoleStore);
  }

  public static async Task Concurrent_postgres_demotions_leave_one_administrator()
  {
    await using PostgresDbContext postgresDbContext = EfPrincipalRoleStoreFactory.CreateDbContext();
    await using PostgresDbContext secondPostgresDbContext = new(
      new DbContextOptionsBuilder<PostgresDbContext>()
        .UseNpgsql(postgresDbContext.Database.GetConnectionString(), PostgresRetryPolicy.Configure).Options);
    await RaceAsync(new EfPrincipalStore(postgresDbContext), new EfPrincipalStore(secondPostgresDbContext), new EfPrincipalRoleStore(postgresDbContext),
      new EfPrincipalRoleStore(secondPostgresDbContext));
  }

  private static async Task RaceAsync(
    IPrincipalStore principalStore, IPrincipalStore secondPrincipalStore,
    IPrincipalRoleStore firstPrincipalRoleStore, IPrincipalRoleStore secondPrincipalRoleStore)
  {
    Principal firstPrincipal = Principal.Create(PrincipalKind.Human);
    Principal secondPrincipal = Principal.Create(PrincipalKind.Human);
    await principalStore.AddPrincipalAsync(firstPrincipal);
    await principalStore.AddPrincipalAsync(secondPrincipal);
    await firstPrincipalRoleStore.SetRoleIdsAsync(firstPrincipal.Id, [RoleIds.AdministratorRoleId]);
    await secondPrincipalRoleStore.SetRoleIdsAsync(secondPrincipal.Id, [RoleIds.AdministratorRoleId]);

    TaskCompletionSource bothReadTaskCompletionSource = new(TaskCreationOptions.RunContinuationsAsynchronously);
    int readers = 0;
    async Task AfterReadAsync()
    {
      if (Interlocked.Increment(ref readers) == 2) bothReadTaskCompletionSource.TrySetResult();
      using CancellationTokenSource timeoutCancellationTokenSource = new(1000);
      await using CancellationTokenRegistration cancellationTokenRegistration = timeoutCancellationTokenSource.Token.Register(() => bothReadTaskCompletionSource.TrySetResult());
      await bothReadTaskCompletionSource.Task;
    }

    int[] statuses = await Task.WhenAll(
      DemoteAsync(principalStore, firstPrincipalRoleStore, firstPrincipal.Id, secondPrincipal.Id, AfterReadAsync),
      DemoteAsync(secondPrincipalStore, secondPrincipalRoleStore, secondPrincipal.Id, firstPrincipal.Id, AfterReadAsync));
    statuses.Order().ShouldBe([200, 409]);
    IReadOnlyList<RoleId> firstRoles = await firstPrincipalRoleStore.GetRoleIdsAsync(firstPrincipal.Id);
    IReadOnlyList<RoleId> secondRoles = await secondPrincipalRoleStore.GetRoleIdsAsync(secondPrincipal.Id);
    firstRoles.Concat(secondRoles).ShouldBe([RoleIds.AdministratorRoleId]);
  }

  private static async Task<int> DemoteAsync(
    IPrincipalStore principalStore, IPrincipalRoleStore principalRoleStore, PrincipalId callerPrincipalId,
    PrincipalId targetPrincipalId, Func<Task>? afterRead = null,
    PrincipalId? bootstrapPrincipalId = null, InMemoryRoleStore? inMemoryRoleStore = null)
  {
    IOptions<BootstrapAdministratorOptions> options = Options.Create(new BootstrapAdministratorOptions
    {
      BootstrapAdministratorPrincipalIds = bootstrapPrincipalId is PrincipalId principalId ? [principalId.Value.ToString()] : []
    });
    IEffectiveRolesResolver effectiveRolesResolver = new EffectiveRolesResolver(principalRoleStore, options, principalStore);
    if (afterRead is not null) effectiveRolesResolver = new PausingResolver(effectiveRolesResolver, afterRead);
    SetPrincipalRolesHandler handler = new(principalStore, principalRoleStore, effectiveRolesResolver,
      new InMemoryRolePermissionStore(inMemoryRoleStore ?? new InMemoryRoleStore()), options,
      new DelegatedRightsGuard(new Caller(callerPrincipalId), effectiveRolesResolver));
    return (await handler.Handle(new() { PrincipalId = targetPrincipalId }, CancellationToken.None))
      .Match(_ => 200, sharedProblemDetails => sharedProblemDetails.Status ?? 0);
  }

  private sealed class Caller(PrincipalId principalId) : ICurrentPrincipalAccessor
  {
    public Task<PrincipalId?> GetCurrentPrincipalIdAsync(CancellationToken cancellationToken) =>
      Task.FromResult<PrincipalId?>(principalId);
  }

  private sealed class PausingResolver(IEffectiveRolesResolver innerEffectiveRolesResolver, Func<Task> afterRead) : IEffectiveRolesResolver
  {
    private int Reads;

    public async Task<IReadOnlyList<RoleId>> GetEffectiveRoleIdsAsync(
      PrincipalId principalId, CancellationToken cancellationToken = default)
    {
      IReadOnlyList<RoleId> roles = await innerEffectiveRolesResolver.GetEffectiveRoleIdsAsync(principalId, cancellationToken);
      if (++Reads == 2) await afterRead();
      return roles;
    }
  }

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
    IPrincipalRoleStore principalRoleStore = EfPrincipalRoleStoreFactory.CreateStore();
    PrincipalId principalId = PrincipalId.New();

    await principalRoleStore.SetRoleIdsAsync(principalId, [RoleIds.MemberRoleId, RoleIds.OperatorRoleId]);
    await principalRoleStore.SetRoleIdsAsync(principalId, []);

    IReadOnlyList<RoleId> roles = await principalRoleStore.GetRoleIdsAsync(principalId);
    roles.ShouldBeEmpty();
  }

  public static async Task TryClaimFirstAdministrator_first_wins_second_stays_unassigned()
  {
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
    IPrincipalRoleStore principalRoleStore = EfPrincipalRoleStoreFactory.CreateStore();
    IReadOnlyList<RoleId> roles = await principalRoleStore.GetRoleIdsAsync(PrincipalId.New());
    roles.ShouldBeEmpty();
  }

  public static async Task Set_dedupes_role_ids()
  {
    IPrincipalRoleStore principalRoleStore = EfPrincipalRoleStoreFactory.CreateStore();
    PrincipalId principalId = PrincipalId.New();

    await principalRoleStore.SetRoleIdsAsync(principalId, [RoleIds.DeveloperRoleId, RoleIds.DeveloperRoleId, RoleIds.MemberRoleId]);
    IReadOnlyList<RoleId> roles = await principalRoleStore.GetRoleIdsAsync(principalId);
    roles.Count.ShouldBe(2);
    roles.ShouldContain(RoleIds.DeveloperRoleId);
    roles.ShouldContain(RoleIds.MemberRoleId);
  }
}
