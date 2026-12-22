#region Purpose
// The AgentHumanLink open-link unique index: its filter names the mapped status column, and on a
// database built by EnsureCreated or by the migrations it rejects a second open link for a pair.
#endregion

#region Design
// Task 606: the filter said "Status" after the column became AgentHumanLinkStatus (migration
// 20261204125937_RenameTypeStemColumns). Postgres rewrote the predicate on migrated databases, but
// a database built from the model got a filter on a missing column, so EnsureCreated failed. The
// model case compares the filter with the column name EF maps, with no connection. The live cases
// build one fresh database per case (index_<guid>) on the PostgresTestAvailability server, once
// through EnsureCreated (the model path) and once through MigrateAsync (the migration path), and
// prove the same three things on each: the index is unique and filters on AgentHumanLinkStatus, a
// second Pending link for the same agent and human fails with a unique violation on that index,
// and a Denied link frees the pair for a new request. Under CI a missing Postgres throws (a soft
// skip would green a broken Docker host); an interactive host without Docker prints and returns.
// The CREATE DATABASE text is built in a local because the database name is an identifier and
// cannot be a parameter; the name is minted from a Guid here, never caller input. Clone
// connection strings turn pooling off so each case leaves no idle pooled connection behind.
#endregion

namespace Agent_Human_Link_Open_Index_;

internal class Model
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Model>();

  public static async Task Filter_names_the_mapped_status_column()
  {
    DbContextOptions<PostgresDbContext> dbContextOptions = new DbContextOptionsBuilder<PostgresDbContext>()
      .UseNpgsql("Host=127.0.0.1;Database=model-only;Username=unused;Password=unused")
      .Options;
    await using PostgresDbContext postgresDbContext = new(dbContextOptions);

    IEntityType entityType = postgresDbContext.Model.FindEntityType(typeof(AgentHumanLink)).ShouldNotBeNull();
    StoreObjectIdentifier storeObjectIdentifier = StoreObjectIdentifier.Table(
      AgentHumanLinkEntityTypeConfiguration.TableName,
      AgentHumanLinkEntityTypeConfiguration.SchemaName);
    string statusColumnName = entityType.FindProperty(nameof(AgentHumanLink.AgentHumanLinkStatus)).ShouldNotBeNull()
      .GetColumnName(storeObjectIdentifier).ShouldNotBeNull();

    IIndex index = entityType.GetIndexes().ShouldHaveSingleItem();
    index.IsUnique.ShouldBeTrue();
    index.Properties.Select(propertyBase => propertyBase.Name)
      .ShouldBe([nameof(AgentHumanLink.AgentPrincipalId), nameof(AgentHumanLink.HumanPrincipalId)]);
    string filter = index.GetFilter().ShouldNotBeNull();
    filter.ShouldBe(AgentHumanLinkEntityTypeConfiguration.OpenLinkIndexFilter);
    filter.ShouldStartWith($"\"{statusColumnName}\" IN (", Case.Sensitive, "the filter must name the mapped status column");
  }
}

internal class Live
{
  private const string IndexName = "IX_agent_links_AgentPrincipalId_HumanPrincipalId";

  private static readonly Lazy<Task<PostgresTestAvailability>> AvailabilityLazy =
    new(() => PostgresTestAvailability.ResolveAsync("timewarp_agent_link_index_tests"), LazyThreadSafetyMode.ExecutionAndPublication);

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Live>();

  public static async Task Approved_link_creation_values_and_permission_ids_round_trip()
  {
    string? connectionString = await CreateDatabaseAsync();
    if (connectionString is null) return;

    PrincipalId agentPrincipalId = PrincipalId.New();
    PrincipalId humanPrincipalId = PrincipalId.New();
    DateTimeOffset beforeCreation = DateTimeOffset.UtcNow;
    AgentHumanLink agentHumanLink = AgentHumanLink.Create(agentPrincipalId, humanPrincipalId);
    agentHumanLink.AgentPrincipalId.ShouldBe(agentPrincipalId);
    agentHumanLink.HumanPrincipalId.ShouldBe(humanPrincipalId);
    DateTimeOffset createdAt = agentHumanLink.CreatedAt;
    createdAt.ShouldBeInRange(beforeCreation, DateTimeOffset.UtcNow);
    agentHumanLink.Approve();
    agentHumanLink.SetGrant(false, ["profile.read", "profile.write"], null, DateTimeOffset.UtcNow);
    await using (PostgresDbContext postgresDbContext = CreateContext(connectionString))
    {
      (await postgresDbContext.Database.EnsureCreatedAsync()).ShouldBeTrue();
      postgresDbContext.AgentHumanLinksDbSet.Add(agentHumanLink);
      await postgresDbContext.SaveChangesAsync();
    }

    await using PostgresDbContext readPostgresDbContext = CreateContext(connectionString);
    AgentHumanLink storedAgentHumanLink = await readPostgresDbContext.AgentHumanLinksDbSet.SingleAsync();
    storedAgentHumanLink.AgentPrincipalId.ShouldBe(agentPrincipalId);
    storedAgentHumanLink.HumanPrincipalId.ShouldBe(humanPrincipalId);
    storedAgentHumanLink.CreatedAt.ShouldBe(createdAt.AddTicks(-(createdAt.Ticks % TimeSpan.TicksPerMicrosecond)));
    storedAgentHumanLink.GrantedPermissionIds.ShouldBe(agentHumanLink.GrantedPermissionIds);
  }

  public static async Task EnsureCreated_database_rejects_a_second_open_link()
  {
    string? connectionString = await CreateDatabaseAsync();
    if (connectionString is null) return;

    await using (PostgresDbContext postgresDbContext = CreateContext(connectionString))
    {
      (await postgresDbContext.Database.EnsureCreatedAsync()).ShouldBeTrue();
    }

    await AssertOpenLinkIndexAsync(connectionString);
  }

  public static async Task Migrated_database_rejects_a_second_open_link()
  {
    string? connectionString = await CreateDatabaseAsync();
    if (connectionString is null) return;

    await using (PostgresDbContext postgresDbContext = CreateContext(connectionString))
    {
      await postgresDbContext.Database.MigrateAsync();
    }

    await AssertOpenLinkIndexAsync(connectionString);
  }

  private static async Task AssertOpenLinkIndexAsync(string connectionString)
  {
    await using (NpgsqlConnection npgsqlConnection = new(connectionString))
    {
      await npgsqlConnection.OpenAsync();
      await using NpgsqlCommand npgsqlCommand = npgsqlConnection.CreateCommand();
      npgsqlCommand.CommandText = "SELECT indexdef FROM pg_indexes WHERE schemaname = @schema AND indexname = @index";
      npgsqlCommand.Parameters.AddWithValue("schema", AgentHumanLinkEntityTypeConfiguration.SchemaName);
      npgsqlCommand.Parameters.AddWithValue("index", IndexName);
      string indexDefinition = ((string?)await npgsqlCommand.ExecuteScalarAsync()).ShouldNotBeNull($"{IndexName} must exist");
      indexDefinition.ShouldStartWith("CREATE UNIQUE INDEX", Case.Sensitive);
      indexDefinition.ShouldContain($"WHERE (\"{nameof(AgentHumanLink.AgentHumanLinkStatus)}\" = ANY", Case.Sensitive);
    }

    PrincipalId agentPrincipalId = PrincipalId.New();
    PrincipalId humanPrincipalId = PrincipalId.New();
    AgentHumanLink firstAgentHumanLink = AgentHumanLink.Create(agentPrincipalId, humanPrincipalId);
    await using (PostgresDbContext postgresDbContext = CreateContext(connectionString))
    {
      postgresDbContext.AgentHumanLinksDbSet.Add(firstAgentHumanLink);
      await postgresDbContext.SaveChangesAsync();
    }

    await using (PostgresDbContext postgresDbContext = CreateContext(connectionString))
    {
      postgresDbContext.AgentHumanLinksDbSet.Add(AgentHumanLink.Create(agentPrincipalId, humanPrincipalId));
      DbUpdateException dbUpdateException = await Should.ThrowAsync<DbUpdateException>(() => postgresDbContext.SaveChangesAsync());
      PostgresException postgresException = dbUpdateException.InnerException.ShouldBeOfType<PostgresException>();
      postgresException.SqlState.ShouldBe(PostgresErrorCodes.UniqueViolation);
      postgresException.ConstraintName.ShouldBe(IndexName);
    }

    await using (PostgresDbContext postgresDbContext = CreateContext(connectionString))
    {
      AgentHumanLink pendingAgentHumanLink = await postgresDbContext.AgentHumanLinksDbSet
        .SingleAsync(agentHumanLink => agentHumanLink.Id == firstAgentHumanLink.Id);
      pendingAgentHumanLink.Deny();
      await postgresDbContext.SaveChangesAsync();
    }

    await using (PostgresDbContext postgresDbContext = CreateContext(connectionString))
    {
      postgresDbContext.AgentHumanLinksDbSet.Add(AgentHumanLink.Create(agentPrincipalId, humanPrincipalId));
      await postgresDbContext.SaveChangesAsync();
      (await postgresDbContext.AgentHumanLinksDbSet
        .CountAsync(agentHumanLink => agentHumanLink.AgentPrincipalId == agentPrincipalId && agentHumanLink.HumanPrincipalId == humanPrincipalId))
        .ShouldBe(2);
    }
  }

  private static async Task<string?> CreateDatabaseAsync()
  {
    PostgresTestAvailability postgresTestAvailability = await AvailabilityLazy.Value;
    if (postgresTestAvailability.AdminConnectionString is null)
    {
      if (PostgresTestAvailability.IsCiEnvironment())
      {
        throw new InvalidOperationException(
          "AgentHumanLink open-index tests require a connection string or Docker under CI. " +
          (postgresTestAvailability.SkipReason ?? "no connection"));
      }

      Console.WriteLine($"[SKIP] Agent_Human_Link_Open_Index_: {postgresTestAvailability.SkipReason ?? "no connection"}");
      return null;
    }

    string databaseName = "index_" + Guid.NewGuid().ToString("N");
    string createDatabaseSql = $"CREATE DATABASE \"{databaseName}\"";
    await using (PostgresDbContext adminPostgresDbContext = CreateContext(postgresTestAvailability.AdminConnectionString))
    {
      await adminPostgresDbContext.Database.ExecuteSqlRawAsync(createDatabaseSql);
    }

    return new NpgsqlConnectionStringBuilder(postgresTestAvailability.AdminConnectionString)
    {
      Database = databaseName,
      Pooling = false,
    }.ConnectionString;
  }

  private static PostgresDbContext CreateContext(string connectionString) =>
    new(new DbContextOptionsBuilder<PostgresDbContext>()
      .UseNpgsql(connectionString, PostgresRetryPolicy.Configure)
      .Options);
}
