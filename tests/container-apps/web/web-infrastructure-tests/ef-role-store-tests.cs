#region Purpose
// EF IRoleStore and the two role grant read ports over the aggregate's rows.
#endregion

#region Design
// RoleDatabase.SkipIfUnavailableAsync: each test gets ephemeral Postgres. An interactive host
// soft-skips when Docker and a connection string are both missing; CI fails closed.
#endregion

namespace RoleStore_.Ef;

file static class RoleDatabase
{
  private const string Prefix = "ef_roles_";

  private static readonly Lazy<Task<PostgresTestAvailability>> AvailabilityLazy =
    new(() => PostgresTestAvailability.ResolveAsync("timewarp_role_tests"), LazyThreadSafetyMode.ExecutionAndPublication);

  public static async Task<bool> SkipIfUnavailableAsync()
  {
    PostgresTestAvailability postgresTestAvailability = await AvailabilityLazy.Value;
    if (postgresTestAvailability.AdminConnectionString is not null)
    {
      return false;
    }

    if (PostgresTestAvailability.IsCiEnvironment())
    {
      throw new InvalidOperationException(
        "EfRoleStore tests require a connection string or Docker under CI. " + (postgresTestAvailability.SkipReason ?? "no connection"));
    }

    Console.WriteLine($"[SKIP] RoleStore_.Ef: {postgresTestAvailability.SkipReason ?? "no connection"}");
    return true;
  }

  public static async Task<string> CreateAsync(string? targetMigration = null)
  {
    PostgresTestAvailability postgresTestAvailability = await AvailabilityLazy.Value;
    string admin = postgresTestAvailability.AdminConnectionString ?? throw new InvalidOperationException("no connection");
    string databaseName = Prefix + Guid.NewGuid().ToString("N");

    await using (NpgsqlConnection npgsqlConnection = new(admin))
    {
      await npgsqlConnection.OpenAsync();
      await using NpgsqlCommand npgsqlCommand = npgsqlConnection.CreateCommand();
#pragma warning disable CA2100 // name is minted above from a Guid, not input
      npgsqlCommand.CommandText = $"CREATE DATABASE \"{databaseName}\"";
#pragma warning restore CA2100
      await npgsqlCommand.ExecuteNonQueryAsync();
    }

    string connectionString = new NpgsqlConnectionStringBuilder(admin) { Database = databaseName }.ConnectionString;
    await using PostgresDbContext postgresDbContext = Context(connectionString);
    await postgresDbContext.GetService<IMigrator>().MigrateAsync(targetMigration);
    return connectionString;
  }

  public static PostgresDbContext Context(string connectionString) =>
    new(new DbContextOptionsBuilder<PostgresDbContext>()
      .UseNpgsql(connectionString, PostgresRetryPolicy.Configure)
      .Options);
}

internal class Role_store
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Role_store>();

  public static async Task Migration_seeds_the_product_roles_with_their_permissions()
  {
    if (await RoleDatabase.SkipIfUnavailableAsync()) return;
    string connection = await RoleDatabase.CreateAsync();

    await using PostgresDbContext postgresDbContext = RoleDatabase.Context(connection);
    IReadOnlyList<Role> roles = await new EfRoleStore(postgresDbContext).ListAsync();

    roles.Select(role => role.Id).Order().ShouldBe(RoleIds.All.Order());
    roles.Single(role => role.Id == RoleIds.MemberRoleId).Name.ShouldBe("Member");
    Role administratorRole = roles.Single(role => role.Id == RoleIds.AdministratorRoleId);
    administratorRole.Permissions.Select(permissionGrant => permissionGrant.PermissionId).Order(StringComparer.Ordinal)
      .ShouldBe(RolePermissionSeed.DefaultGrants[RoleIds.AdministratorRoleId].Order(StringComparer.Ordinal));
    roles.ShouldAllBe(role => role.AgentScopes.Count == 0);
  }

  public static async Task Add_then_find_round_trips_details_and_children()
  {
    if (await RoleDatabase.SkipIfUnavailableAsync()) return;
    string connection = await RoleDatabase.CreateAsync();

    var role = Role.Create("Auditor", "Read-only access.");
    role.SetPermissions(["profile.read", "admin.access"]);
    role.SetAgentScopes(["identity:read"]);
    await using (PostgresDbContext writePostgresDbContext = RoleDatabase.Context(connection))
    {
      await new EfRoleStore(writePostgresDbContext).AddAsync(role);
      await Should.ThrowAsync<InvalidOperationException>(() => new EfRoleStore(writePostgresDbContext).AddAsync(Role.Create(role.Id, "Again", "Duplicate.")));
    }

    await using PostgresDbContext readPostgresDbContext = RoleDatabase.Context(connection);
    Role foundRole = (await new EfRoleStore(readPostgresDbContext).FindAsync(role.Id)).ShouldNotBeNull();
    foundRole.Name.ShouldBe("Auditor");
    foundRole.Description.ShouldBe("Read-only access.");
    foundRole.Permissions.Select(permissionGrant => permissionGrant.PermissionId).Order(StringComparer.Ordinal).ShouldBe(["admin.access", "profile.read"]);
    foundRole.AgentScopes.Select(agentScopeGrant => agentScopeGrant.Scope).ShouldBe(["identity:read"]);
    (await new EfRoleStore(readPostgresDbContext).FindAsync(RoleId.New())).ShouldBeNull();
    (await new EfRoleStore(readPostgresDbContext).FindManyAsync([role.Id, RoleId.New()])).Select(role => role.Id).ShouldBe([role.Id]);
  }

  public static async Task Update_replaces_children_and_bumps_version()
  {
    if (await RoleDatabase.SkipIfUnavailableAsync()) return;
    string connection = await RoleDatabase.CreateAsync();

    var role = Role.Create("Auditor", "Read-only access.");
    role.SetPermissions(["profile.read", "settings.read"]);
    role.SetAgentScopes(["identity:read"]);
    await using (PostgresDbContext writePostgresDbContext = RoleDatabase.Context(connection))
    {
      await new EfRoleStore(writePostgresDbContext).AddAsync(role);
    }

    await using (PostgresDbContext updatePostgresDbContext = RoleDatabase.Context(connection))
    {
      EfRoleStore efRoleStore = new(updatePostgresDbContext);
      Role loadedRole = (await efRoleStore.FindAsync(role.Id)).ShouldNotBeNull();
      loadedRole.UpdateDetails("Reviewer", "Reviews things.");
      loadedRole.SetPermissions(["settings.read", "admin.access"]);
      loadedRole.SetAgentScopes([]);
      await efRoleStore.UpdateAsync(loadedRole);
    }

    await using PostgresDbContext readPostgresDbContext = RoleDatabase.Context(connection);
    Role foundRole = (await new EfRoleStore(readPostgresDbContext).FindAsync(role.Id)).ShouldNotBeNull();
    foundRole.Name.ShouldBe("Reviewer");
    foundRole.Permissions.Select(permissionGrant => permissionGrant.PermissionId).Order(StringComparer.Ordinal).ShouldBe(["admin.access", "settings.read"]);
    foundRole.AgentScopes.ShouldBeEmpty();
    foundRole.Version.ShouldBe(1);
    await Should.ThrowAsync<InvalidOperationException>(() => new EfRoleStore(readPostgresDbContext).UpdateAsync(Role.Create("Ghost", "Not stored.")));
  }

  public static async Task Remove_deletes_a_custom_role_and_its_rows_but_refuses_a_product_role()
  {
    if (await RoleDatabase.SkipIfUnavailableAsync()) return;
    string connection = await RoleDatabase.CreateAsync();

    var role = Role.Create("Auditor", "Read-only access.");
    role.SetPermissions(["profile.read"]);
    role.SetAgentScopes(["identity:read"]);
    await using (PostgresDbContext writePostgresDbContext = RoleDatabase.Context(connection))
    {
      await new EfRoleStore(writePostgresDbContext).AddAsync(role);
    }

    await using (PostgresDbContext removePostgresDbContext = RoleDatabase.Context(connection))
    {
      await new EfRoleStore(removePostgresDbContext).RemoveAsync(role.Id);
    }

    await using (PostgresDbContext guardPostgresDbContext = RoleDatabase.Context(connection))
    {
      await Should.ThrowAsync<InvalidOperationException>(() => new EfRoleStore(guardPostgresDbContext).RemoveAsync(RoleIds.AdministratorRoleId));
    }

    await using PostgresDbContext readPostgresDbContext = RoleDatabase.Context(connection);
    (await new EfRoleStore(readPostgresDbContext).FindAsync(role.Id)).ShouldBeNull();
    (await new EfRolePermissionStore(readPostgresDbContext).GetPermissionIdsForRoleAsync(role.Id)).ShouldBeEmpty();
    (await new EfRoleAgentScopeStore(readPostgresDbContext).GetScopesForRoleAsync(role.Id)).ShouldBeEmpty();
    (await new EfRoleStore(readPostgresDbContext).FindAsync(RoleIds.AdministratorRoleId)).ShouldNotBeNull();
  }

  public static async Task Save_runs_the_role_invariants()
  {
    if (await RoleDatabase.SkipIfUnavailableAsync()) return;
    string connection = await RoleDatabase.CreateAsync();

    await using PostgresDbContext postgresDbContext = RoleDatabase.Context(connection);
    Role memberRole = await postgresDbContext.RolesDbSet.SingleAsync(role => role.Id == RoleIds.MemberRoleId);
    var permissions = (List<PermissionGrant>)typeof(Role)
      .GetField("PermissionList", BindingFlags.NonPublic | BindingFlags.Instance)!
      .GetValue(memberRole)!;
    permissions.Add(new PermissionGrant("retired.permission"));

    await Should.ThrowAsync<DomainInvariantViolationException>(() => postgresDbContext.SaveChangesAsync());
  }
}

internal class Role_grant_read_ports
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Role_grant_read_ports>();

  public static async Task Read_the_aggregate_rows_and_omit_roles_without_scopes()
  {
    if (await RoleDatabase.SkipIfUnavailableAsync()) return;
    string connection = await RoleDatabase.CreateAsync();

    await using (PostgresDbContext writePostgresDbContext = RoleDatabase.Context(connection))
    {
      EfRoleStore efRoleStore = new(writePostgresDbContext);
      Role developerRole = (await efRoleStore.FindAsync(RoleIds.DeveloperRoleId)).ShouldNotBeNull();
      developerRole.SetAgentScopes(["feedback:read", "identity:read"]);
      await efRoleStore.UpdateAsync(developerRole);
    }

    await using PostgresDbContext readPostgresDbContext = RoleDatabase.Context(connection);
    (await new EfRolePermissionStore(readPostgresDbContext).GetPermissionIdsForRoleAsync(RoleIds.MemberRoleId)).Order(StringComparer.Ordinal)
      .ShouldBe(RolePermissionSeed.DefaultGrants[RoleIds.MemberRoleId].Order(StringComparer.Ordinal));
    (await new EfRolePermissionStore(readPostgresDbContext).GetPermissionIdsForRoleAsync(RoleId.New())).ShouldBeEmpty();

    EfRoleAgentScopeStore efRoleAgentScopeStore = new(readPostgresDbContext);
    (await efRoleAgentScopeStore.GetScopesForRoleAsync(RoleIds.DeveloperRoleId)).Order(StringComparer.Ordinal).ShouldBe(["feedback:read", "identity:read"]);
    IReadOnlyDictionary<RoleId, IReadOnlyList<string>> batch = await efRoleAgentScopeStore.GetScopesForRolesAsync([RoleIds.DeveloperRoleId, RoleIds.MemberRoleId]);
    batch.Keys.ShouldBe([RoleIds.DeveloperRoleId]);
    (await efRoleAgentScopeStore.GetScopesForRolesAsync([])).ShouldBeEmpty();
  }
}

internal class Add_roles_migration
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Add_roles_migration>();

  public static async Task Gives_stray_grant_role_ids_a_parent_before_adding_the_foreign_keys()
  {
    if (await RoleDatabase.SkipIfUnavailableAsync()) return;
    string connection = await RoleDatabase.CreateAsync("20261102105501_AddAgentScopeGrants");
    Guid stray = Guid.NewGuid();
    Guid strayScopeOnly = Guid.NewGuid();

    await using (PostgresDbContext beforePostgresDbContext = RoleDatabase.Context(connection))
    {
      await beforePostgresDbContext.Database.ExecuteSqlAsync(
        $"""INSERT INTO identity.role_permissions ("RoleId", "PermissionId") VALUES ({stray}, 'profile.read')""");
      await beforePostgresDbContext.Database.ExecuteSqlAsync(
        $"""INSERT INTO identity.role_agent_scopes ("RoleId", "Scope") VALUES ({stray}, 'identity:read'), ({strayScopeOnly}, 'demo:invoke')""");
      await beforePostgresDbContext.GetService<IMigrator>().MigrateAsync();
    }

    await using PostgresDbContext afterPostgresDbContext = RoleDatabase.Context(connection);
    EfRoleStore efRoleStore = new(afterPostgresDbContext);
    Role restoredRole = (await efRoleStore.FindAsync(RoleId.From(stray))).ShouldNotBeNull();
    restoredRole.Permissions.Select(permissionGrant => permissionGrant.PermissionId).ShouldBe(["profile.read"]);
    restoredRole.AgentScopes.Select(agentScopeGrant => agentScopeGrant.Scope).ShouldBe(["identity:read"]);
    (await efRoleStore.FindAsync(RoleId.From(strayScopeOnly))).ShouldNotBeNull().AgentScopes.Select(agentScopeGrant => agentScopeGrant.Scope).ShouldBe(["demo:invoke"]);
    (await efRoleStore.ListAsync()).Count.ShouldBe(RoleIds.All.Count + 2);
  }
}
