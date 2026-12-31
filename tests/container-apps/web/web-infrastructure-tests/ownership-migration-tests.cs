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

  private static async Task ExecuteAsync(string connectionString, string sql)
  {
    await using OwnershipAdminContext ownershipAdminContext = new(new DbContextOptionsBuilder<OwnershipAdminContext>().UseNpgsql(connectionString).Options);
    await using Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction dbContextTransaction = await ownershipAdminContext.Database.BeginTransactionAsync();
    await ownershipAdminContext.Database.ExecuteSqlRawAsync(sql.Replace("{", "{{", StringComparison.Ordinal).Replace("}", "}}", StringComparison.Ordinal));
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
