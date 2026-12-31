#region Purpose
// Execute the design-time ownership differ's generated migrations against isolated PostgreSQL databases.
#endregion

namespace Ownership_Delete_Behavior_;

internal sealed class Ownership_Migrations
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Ownership_Migrations>();

  public static async Task Composition_Should_InstallVerifyAndRepair()
  {
    string connectionString = await Restrict_And_NoAction.CreateDatabaseAsync();
    await using TeachingOrdersContext teachingOrdersContext = Restrict_And_NoAction.CreateTeaching(connectionString);
    IRelationalModel relationalModel = Model(teachingOrdersContext);
    string up = Script(teachingOrdersContext, null, relationalModel);
    string down = Script(teachingOrdersContext, relationalModel, null);
    Script(teachingOrdersContext, relationalModel, relationalModel).ShouldBeEmpty();
    up.ShouldContain("OrderLine_owner_immutable");
    up.ShouldContain("\"Line_owner_immutable\"");
    await ExecuteAsync(connectionString, up);
    await ExecuteAsync(connectionString, down);
    await ExecuteAsync(connectionString, up);
    string verify = OwnershipMigrations.VerificationSql(relationalModel);
    string repair = Script(teachingOrdersContext, relationalModel, relationalModel, true);
    foreach (string drift in new[]
    {
      """ALTER TABLE "Line" DISABLE TRIGGER "Line_owner_immutable";""",
      """DROP TRIGGER "Line_owner_immutable" ON "Line";""",
      """CREATE OR REPLACE FUNCTION "Line_reject_owner_reparent"() RETURNS trigger LANGUAGE plpgsql AS $$ BEGIN RETURN NEW; END; $$;""",
      """CREATE OR REPLACE TRIGGER "Line_owner_immutable" BEFORE UPDATE ON "Line" FOR EACH ROW EXECUTE FUNCTION "OrderLine_reject_owner_reparent"();"""
    })
    {
      await ExecuteAsync(connectionString, drift);
      PostgresException postgresException = await Should.ThrowAsync<PostgresException>(() => ExecuteAsync(connectionString, verify));
      postgresException.MessageText.ShouldContain("Line_owner_immutable");
      await ExecuteAsync(connectionString, repair);
      await ExecuteAsync(connectionString, verify);
    }

    TeachingIds.TenantId tenantId = TeachingIds.TenantId.New();
    TeachingIds.CustomerId customerId = TeachingIds.CustomerId.New();
    TeachingIds.OrderId orderId = TeachingIds.OrderId.New();
    teachingOrdersContext.Add(Teaching.Tenant.Create(tenantId, "open"));
    teachingOrdersContext.Add(Teaching.Customer.Create(customerId, tenantId, "ada"));
    teachingOrdersContext.Add(Teaching.Order.Create(orderId, tenantId, customerId, "open", new Teaching.Line("sku")));
    await teachingOrdersContext.SaveChangesAsync();
    await Should.ThrowAsync<PostgresException>(() => ExecuteAsync(connectionString, repair + "\nSELECT 1/0;"));
    await ExecuteAsync(connectionString, verify);
    (await Should.ThrowAsync<PostgresException>(() => ExecuteAsync(connectionString,
      """UPDATE "Line" SET "OrderId" = gen_random_uuid();"""))).SqlState.ShouldBe("23514");
    await Should.ThrowAsync<PostgresException>(() => ExecuteAsync(connectionString, down));
    (await teachingOrdersContext.Set<Teaching.Order>().CountAsync()).ShouldBe(1);
    await ExecuteAsync(connectionString, verify);
  }

  public static async Task Recursive_Should_LockValidateAndReplay()
  {
    string connectionString = await Restrict_And_NoAction.CreateDatabaseAsync();
    await using FolderContext folderContext = new(new DbContextOptionsBuilder<FolderContext>().UseNpgsql(connectionString).Options);
    IRelationalModel relationalModel = Model(folderContext);
    await ExecuteAsync(connectionString, Script(folderContext, null, relationalModel));
    ContainerId containerId = ContainerId.New();
    folderContext.Add(Container.Create(containerId, "root"));
    FolderId firstFolderId = FolderId.New();
    FolderId secondFolderId = FolderId.New();
    folderContext.Add(Folder.Create(firstFolderId, containerId, null));
    folderContext.Add(Folder.Create(secondFolderId, containerId, null));
    await folderContext.SaveChangesAsync();
    await folderContext.Database.ExecuteSqlAsync($"UPDATE \"Folder\" SET \"ParentId\"={firstFolderId.Value}, \"ContainerId\"=NULL WHERE \"Id\"={secondFolderId.Value}");
    await Should.ThrowAsync<PostgresException>(() => folderContext.Database.ExecuteSqlAsync(
      $"UPDATE \"Folder\" SET \"ParentId\"={secondFolderId.Value}, \"ContainerId\"=NULL WHERE \"Id\"={firstFolderId.Value}"));
    string repair = Script(folderContext, relationalModel, relationalModel, true);
    await using OwnershipAdminContext ownershipAdminContext = new(new DbContextOptionsBuilder<OwnershipAdminContext>().UseNpgsql(connectionString).Options);
    await using Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction dbContextTransaction = await ownershipAdminContext.Database.BeginTransactionAsync();
    await ownershipAdminContext.Database.ExecuteSqlRawAsync(repair.Replace("{", "{{", StringComparison.Ordinal).Replace("}", "}}", StringComparison.Ordinal));
    (await Should.ThrowAsync<PostgresException>(() => ExecuteAsync(connectionString,
      """SET LOCAL lock_timeout='200ms'; UPDATE "Folder" SET "ParentId"="ParentId";"""))).SqlState.ShouldBe("55P03");
    await dbContextTransaction.CommitAsync();
    await ExecuteAsync(connectionString, OwnershipMigrations.VerificationSql(relationalModel));
  }

  public static async Task Populated_Should_RequireUnambiguousInput()
  {
    string connectionString = await Restrict_And_NoAction.CreateDatabaseAsync();
    await using LegacyFolderContext legacyFolderContext = new(new DbContextOptionsBuilder<LegacyFolderContext>().UseNpgsql(connectionString).Options);
    await using FolderContext folderContext = new(new DbContextOptionsBuilder<FolderContext>().UseNpgsql(connectionString).Options);
    IRelationalModel previousRelationalModel = Model(legacyFolderContext);
    IRelationalModel relationalModel = Model(folderContext);
    await ExecuteAsync(connectionString, Script(legacyFolderContext, null, previousRelationalModel));
    ContainerId containerId = ContainerId.New();
    legacyFolderContext.Add(Container.Create(containerId, "root"));
    await legacyFolderContext.SaveChangesAsync();
    Guid id = Guid.NewGuid();
    await legacyFolderContext.Database.ExecuteSqlAsync($"INSERT INTO \"Folder\" (\"Id\", \"Version\") VALUES ({id}, 1)");
    string up = Script(folderContext, previousRelationalModel, relationalModel);
    string row = $$$"""{"schema_name":"public","table_name":"Folder","identity_key":{"Id":"{{{id}}}"},"owner_id":"{{{containerId.Value}}}"}""";
    foreach (string input in new[] { "", row + "," + row, row.Replace(containerId.Value.ToString(), Guid.NewGuid().ToString(), StringComparison.Ordinal),
      row.Replace("owner_id", "parent_id", StringComparison.Ordinal).Replace(containerId.Value.ToString(), id.ToString(), StringComparison.Ordinal) })
    {
      await Should.ThrowAsync<PostgresException>(() => ExecuteAsync(connectionString, $"SET LOCAL timewarp.ownership='[{input}]';\n" + up));
      (await legacyFolderContext.Database.SqlQuery<int>($"SELECT count(*)::int AS \"Value\" FROM \"Folder\"").SingleAsync()).ShouldBe(1);
    }

    await ExecuteAsync(connectionString, $"SET LOCAL timewarp.ownership='[{row}]';\n" + up);
    Folder folder = await folderContext.Set<Folder>().SingleAsync();
    folder.Id.Value.ShouldBe(id);
    folder.ContainerId.ShouldBe(containerId);
    await Should.ThrowAsync<PostgresException>(() => ExecuteAsync(connectionString, Script(folderContext, relationalModel, previousRelationalModel)));
    await ExecuteAsync(connectionString, OwnershipMigrations.VerificationSql(relationalModel));
  }

  public static async Task SchemaMove_Should_RestorePreviousGuards()
  {
    string connectionString = await Restrict_And_NoAction.CreateDatabaseAsync();
    await using FolderContext folderContext = new(new DbContextOptionsBuilder<FolderContext>().UseNpgsql(connectionString).Options);
    await using ArchiveContext<Folder> archiveContext = new(new DbContextOptionsBuilder<ArchiveContext<Folder>>().UseNpgsql(connectionString).Options);
    await using ArchiveContext<Container> unguardedArchiveContext = new(new DbContextOptionsBuilder<ArchiveContext<Container>>().UseNpgsql(connectionString).Options);
    IRelationalModel originalRelationalModel = Model(folderContext);
    IRelationalModel archivedRelationalModel = Model(archiveContext);
    IRelationalModel unguardedRelationalModel = Model(unguardedArchiveContext);
    await ExecuteAsync(connectionString, Script(folderContext, null, originalRelationalModel));
    ContainerId containerId = ContainerId.New();
    folderContext.Add(Container.Create(containerId, "root"));
    FolderId folderId = FolderId.New();
    folderContext.Add(Folder.Create(folderId, containerId, null));
    await folderContext.SaveChangesAsync();
    await ExecuteAsync(connectionString, Script(folderContext, originalRelationalModel, archivedRelationalModel));
    string verify = OwnershipMigrations.VerificationSql(archivedRelationalModel);
    verify.ShouldContain("\"archive\".\"Folder\"");
    await ExecuteAsync(connectionString, verify);
    await ExecuteAsync(connectionString, Script(folderContext, archivedRelationalModel, unguardedRelationalModel));
    await Should.ThrowAsync<PostgresException>(() => ExecuteAsync(connectionString, verify));
    await ExecuteAsync(connectionString, Script(folderContext, unguardedRelationalModel, archivedRelationalModel));
    await ExecuteAsync(connectionString, verify);
    await ExecuteAsync(connectionString, Script(folderContext, archivedRelationalModel, originalRelationalModel));
    await ExecuteAsync(connectionString, OwnershipMigrations.VerificationSql(originalRelationalModel));
    (await folderContext.Set<Folder>().AsNoTracking().SingleAsync()).Id.ShouldBe(folderId);
  }

  public static async Task Deployment_Should_RoundTripSnapshotAndRepairIdempotently()
  {
    string connectionString = await Restrict_And_NoAction.CreateDatabaseAsync();
    await using DeploymentContext deploymentContext = new(new DbContextOptionsBuilder<DeploymentContext>().UseNpgsql(connectionString).Options);
    IRelationalModel relationalModel = Model(deploymentContext);
    await using ServiceProvider serviceProvider = DesignServices(deploymentContext);
    Assembly assembly = CompileMigrations(serviceProvider, deploymentContext, relationalModel);
    await using PostgresDbContext postgresDbContext = new(new DbContextOptionsBuilder<PostgresDbContext>()
      .UseNpgsql(connectionString, npgsqlDbContextOptionsBuilder => npgsqlDbContextOptionsBuilder.MigrationsAssembly(assembly)).Options);
    ModelSnapshot modelSnapshot = postgresDbContext.GetService<IMigrationsAssembly>().ModelSnapshot!;
    IRelationalModel snapshotRelationalModel = serviceProvider.GetRequiredService<ISnapshotModelProcessor>().Process(modelSnapshot.Model)!.GetRelationalModel();
    string verify = OwnershipMigrations.VerificationSql(relationalModel);
    OwnershipMigrations.VerificationSql(snapshotRelationalModel).ShouldBe(verify);
    Script(deploymentContext, snapshotRelationalModel, relationalModel).ShouldBeEmpty();

    IMigrator migrator = postgresDbContext.GetService<IMigrator>();
    string install = migrator.GenerateScript(toMigration: "Initial", options: MigrationsSqlGenerationOptions.Idempotent);
    string upgrade = migrator.GenerateScript(options: MigrationsSqlGenerationOptions.Idempotent);
    await ExecuteScriptAsync(postgresDbContext, install);
    await ExecuteAsync(connectionString, verify);
    await ExecuteAsync(connectionString, """DROP TABLE "Folder_ownership_mutex";""");
    await AssertMutexDriftAsync(connectionString, verify);
    await ExecuteScriptAsync(postgresDbContext, upgrade);
    await ExecuteScriptAsync(postgresDbContext, upgrade);
    await ExecuteAsync(connectionString, verify);
    await ExecuteAsync(connectionString, """TRUNCATE "Folder_ownership_mutex";""");
    await AssertMutexDriftAsync(connectionString, verify);
    await ExecuteAsync(connectionString, Script(deploymentContext, relationalModel, relationalModel, true));
    await ExecuteAsync(connectionString, verify);
  }

  private static async Task AssertMutexDriftAsync(string connectionString, string verify)
  {
    PostgresException postgresException = await Should.ThrowAsync<PostgresException>(() => ExecuteAsync(connectionString, verify));
    postgresException.MessageText.ShouldContain("Folder_ownership_mutex");
    postgresException.MessageText.ShouldContain("TIMEWARP_REPAIR_OWNERSHIP=1");
  }

  private static ServiceProvider DesignServices(DeploymentContext deploymentContext)
  {
    IServiceCollection serviceCollection = new ServiceCollection().AddDbContextDesignTimeServices(deploymentContext);
    Assembly providerAssembly = Assembly.Load(deploymentContext.Database.ProviderName!);
    string typeName = providerAssembly.GetCustomAttribute<DesignTimeProviderServicesAttribute>()!.TypeName;
    IDesignTimeServices designTimeServices = (IDesignTimeServices)Activator.CreateInstance(providerAssembly.GetType(typeName, true)!)!;
    designTimeServices.ConfigureDesignTimeServices(serviceCollection);
    return serviceCollection.AddEntityFrameworkDesignTimeServices().BuildServiceProvider();
  }

  private static Assembly CompileMigrations(IServiceProvider serviceProvider, DeploymentContext deploymentContext, IRelationalModel relationalModel)
  {
    IMigrationsCodeGenerator migrationsCodeGenerator = serviceProvider.GetRequiredService<IMigrationsCodeGeneratorSelector>().Select("C#");
    IMigrationsModelDiffer migrationsModelDiffer = deploymentContext.GetService<IMigrationsModelDiffer>();
    OwnershipMigrations ownershipMigrations = new(migrationsModelDiffer);
    OwnershipMigrations repairOwnershipMigrations = new(migrationsModelDiffer, true);
    const string scope = "Deployment";
    const string initial = "20261231000000_Initial";
    const string repair = "20261231000001_Repair";
    string[] sources =
    [
      migrationsCodeGenerator.GenerateMigration(scope, "Initial", ownershipMigrations.GetDifferences(null, relationalModel), ownershipMigrations.GetDifferences(relationalModel, null)),
      migrationsCodeGenerator.GenerateMetadata(scope, typeof(PostgresDbContext), "Initial", initial, relationalModel.Model),
      migrationsCodeGenerator.GenerateMigration(scope, "Repair", repairOwnershipMigrations.GetDifferences(relationalModel, relationalModel), []),
      migrationsCodeGenerator.GenerateMetadata(scope, typeof(PostgresDbContext), "Repair", repair, relationalModel.Model),
      migrationsCodeGenerator.GenerateSnapshot(scope, typeof(PostgresDbContext), "DeploymentSnapshot", relationalModel.Model, repair)
    ];
    string[] paths = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator);
    CSharpCompilation cSharpCompilation = CSharpCompilation.Create("DeploymentMigrations",
      sources.Select(source => CSharpSyntaxTree.ParseText(source)),
      paths.Select(path => Microsoft.CodeAnalysis.MetadataReference.CreateFromFile(path)),
      new CSharpCompilationOptions(Microsoft.CodeAnalysis.OutputKind.DynamicallyLinkedLibrary));
    using MemoryStream memoryStream = new();
    Microsoft.CodeAnalysis.Emit.EmitResult emitResult = cSharpCompilation.Emit(memoryStream);
    emitResult.Success.ShouldBeTrue(string.Join(Environment.NewLine, emitResult.Diagnostics));
    return Assembly.Load(memoryStream.ToArray());
  }

  public static async Task Rename_Should_PreserveKeysOwnersAndGuardsBothWays()
  {
    string connectionString = await Restrict_And_NoAction.CreateDatabaseAsync();
    await using TeachingOrdersContext teachingOrdersContext = Restrict_And_NoAction.CreateTeaching(connectionString);
    await using RenamedContext renamedContext = new(new DbContextOptionsBuilder<RenamedContext>().UseNpgsql(connectionString).Options);
    IRelationalModel originalRelationalModel = Model(teachingOrdersContext);
    IRelationalModel renamedRelationalModel = Model(renamedContext);
    await ExecuteAsync(connectionString, Script(teachingOrdersContext, null, originalRelationalModel));
    TeachingIds.TenantId tenantId = TeachingIds.TenantId.New();
    TeachingIds.CustomerId customerId = TeachingIds.CustomerId.New();
    TeachingIds.OrderId orderId = TeachingIds.OrderId.New();
    TeachingIds.OrderLineId orderLineId = TeachingIds.OrderLineId.New();
    teachingOrdersContext.Add(Teaching.Tenant.Create(tenantId, "open"));
    teachingOrdersContext.Add(Teaching.Customer.Create(customerId, tenantId, "ada"));
    Teaching.Order order = Teaching.Order.Create(orderId, tenantId, customerId, "open", new Teaching.Line("sku"));
    order.AddOrderLine(orderLineId, "sku", 1);
    teachingOrdersContext.Add(order);
    await teachingOrdersContext.SaveChangesAsync();
    await ExecuteAsync(connectionString, Script(renamedContext, originalRelationalModel, renamedRelationalModel));
    await ExecuteAsync(connectionString, OwnershipMigrations.VerificationSql(renamedRelationalModel));
    (await renamedContext.Database.SqlQuery<Guid>($"SELECT \"OwnerId\" AS \"Value\" FROM \"Item\" WHERE \"ItemId\"={orderLineId.Value}").SingleAsync()).ShouldBe(orderId.Value);
    (await Should.ThrowAsync<PostgresException>(() => ExecuteAsync(connectionString,
      """UPDATE "Item" SET "OwnerId" = gen_random_uuid();"""))).SqlState.ShouldBe("23514");
    await ExecuteAsync(connectionString, Script(teachingOrdersContext, renamedRelationalModel, originalRelationalModel));
    await ExecuteAsync(connectionString, OwnershipMigrations.VerificationSql(originalRelationalModel));
    (await teachingOrdersContext.Database.SqlQuery<Guid>($"SELECT \"OrderId\" AS \"Value\" FROM \"OrderLine\" WHERE \"Id\"={orderLineId.Value}").SingleAsync()).ShouldBe(orderId.Value);
  }

  private static IRelationalModel Model(DbContext dbContext) => dbContext.GetService<IDesignTimeModel>().Model.GetRelationalModel();

  private static string Script(DbContext dbContext, IRelationalModel? sourceRelationalModel, IRelationalModel? targetRelationalModel, bool repair = false)
  {
    using PostgresDbContext postgresDbContext = new PostgresDbContextDesignTimeFactory().CreateDbContext([]);
    IMigrationsModelDiffer migrationsModelDiffer = repair
      ? new OwnershipMigrations(dbContext.GetService<IMigrationsModelDiffer>(), true)
      : postgresDbContext.GetService<IMigrationsModelDiffer>();
    return string.Join("\n", dbContext.GetService<IMigrationsSqlGenerator>()
      .Generate(migrationsModelDiffer.GetDifferences(sourceRelationalModel, targetRelationalModel), targetRelationalModel?.Model)
      .Select(migrationCommand => migrationCommand.CommandText));
  }

  private static Task ExecuteScriptAsync(DbContext dbContext, string sql) =>
    dbContext.Database.ExecuteSqlRawAsync(sql.Replace("{", "{{", StringComparison.Ordinal).Replace("}", "}}", StringComparison.Ordinal));

  private static async Task ExecuteAsync(string connectionString, string sql)
  {
    await using OwnershipAdminContext ownershipAdminContext = new(new DbContextOptionsBuilder<OwnershipAdminContext>().UseNpgsql(connectionString).Options);
    await using Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction dbContextTransaction = await ownershipAdminContext.Database.BeginTransactionAsync();
    await ExecuteScriptAsync(ownershipAdminContext, sql);
    await dbContextTransaction.CommitAsync();
  }
}

internal sealed class LegacyFolderContext(DbContextOptions<LegacyFolderContext> dbContextOptions)
  : TimeWarp.Foundation.Persistence.AggregateDbContext(dbContextOptions)
{
  protected override void OnModelCreating(ModelBuilder modelBuilder)
  {
    ArgumentNullException.ThrowIfNull(modelBuilder);
    base.OnModelCreating(modelBuilder);
    modelBuilder.ApplyConfiguration(new ContainerEntityTypeConfiguration());
    modelBuilder.Entity("LegacyFolder", entityTypeBuilder =>
    {
      entityTypeBuilder.ToTable("Folder");
      entityTypeBuilder.Property<Guid>("Id");
      entityTypeBuilder.Property<long>("Version");
      entityTypeBuilder.HasKey("Id");
    });
  }
}

internal sealed class ArchiveContext<T>(DbContextOptions<ArchiveContext<T>> dbContextOptions)
  : TimeWarp.Foundation.Persistence.AggregateDbContext(dbContextOptions)
{
  protected override void OnModelCreating(ModelBuilder modelBuilder)
  {
    ArgumentNullException.ThrowIfNull(modelBuilder);
    base.OnModelCreating(modelBuilder);
    modelBuilder.HasDefaultSchema("archive");
    modelBuilder.ApplyConfiguration(new ContainerEntityTypeConfiguration());
    modelBuilder.ApplyConfiguration(new FolderEntityTypeConfiguration());
    if (typeof(T) == typeof(Container)) modelBuilder.Entity<Folder>().Metadata.RemoveAnnotation("TimeWarp:Ownership:v1");
  }
}

internal sealed class DeploymentContext(DbContextOptions<DeploymentContext> dbContextOptions)
  : TimeWarp.Foundation.Persistence.AggregateDbContext(dbContextOptions)
{
  protected override void OnModelCreating(ModelBuilder modelBuilder)
  {
    ArgumentNullException.ThrowIfNull(modelBuilder);
    base.OnModelCreating(modelBuilder);
    ConfigureOrders(modelBuilder);
    modelBuilder.ApplyConfiguration(new ContainerEntityTypeConfiguration());
    modelBuilder.ApplyConfiguration(new FolderEntityTypeConfiguration());
  }

  internal static void ConfigureOrders(ModelBuilder modelBuilder)
  {
    modelBuilder.ApplyConfiguration(new TeachingInfrastructure.TenantEntityTypeConfiguration());
    modelBuilder.ApplyConfiguration(new TeachingInfrastructure.CustomerEntityTypeConfiguration());
    modelBuilder.ApplyConfiguration(new TeachingInfrastructure.OrderEntityTypeConfiguration());
    modelBuilder.ApplyConfiguration(new TeachingInfrastructure.OrderLineEntityTypeConfiguration());
  }
}

internal sealed class RenamedContext(DbContextOptions<RenamedContext> dbContextOptions)
  : TimeWarp.Foundation.Persistence.AggregateDbContext(dbContextOptions)
{
  protected override void OnModelCreating(ModelBuilder modelBuilder)
  {
    ArgumentNullException.ThrowIfNull(modelBuilder);
    base.OnModelCreating(modelBuilder);
    DeploymentContext.ConfigureOrders(modelBuilder);
    Microsoft.EntityFrameworkCore.Metadata.Builders.EntityTypeBuilder<Teaching.OrderLine> entityTypeBuilder = modelBuilder.Entity<Teaching.OrderLine>();
    entityTypeBuilder.ToTable("Item");
    entityTypeBuilder.Property("OrderId").HasColumnName("OwnerId");
    entityTypeBuilder.Property("Id").HasColumnName("ItemId");
    string annotation = (string)entityTypeBuilder.Metadata["TimeWarp:Ownership:v1"]!;
    entityTypeBuilder.HasAnnotation("TimeWarp:Ownership:v1", annotation
      .Replace("OrderLine", "Item", StringComparison.Ordinal)
      .Replace("OrderId", "OwnerId", StringComparison.Ordinal));
  }
}
