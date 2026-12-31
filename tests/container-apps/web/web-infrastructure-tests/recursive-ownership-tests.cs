#region Purpose
// Exercise generated recursive folder ownership across tracked saves and competing SQL writers.
#endregion

#region Design
// Start both transactions before the first move. Observe the second backend blocked by the
// first before committing, so a scheduler cannot accidentally turn a race into sequential saves.
#endregion

namespace Ownership_Delete_Behavior_;

internal sealed class Recursive_Ownership
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Recursive_Ownership>();

  public static async Task Moves_Should_KeepExactlyOneOwner()
  {
    string connectionString = await SeedAsync();
    await using FolderContext folderContext = Open(connectionString);
    Folder[] folders = await folderContext.Set<Folder>().OrderBy(folder => folder.Id).ToArrayAsync();
    Folder childFolder = folders[0];
    Folder parentFolder = folders[1];
    ContainerId? containerId = childFolder.ContainerId;
    Should.Throw<ArgumentException>(() => childFolder.MoveTo(null, null));
    Should.Throw<ArgumentException>(() => childFolder.MoveTo(containerId, parentFolder.Id));
    Should.Throw<ArgumentException>(() => childFolder.MoveTo(null, childFolder.Id));
    childFolder.ContainerId.ShouldBe(containerId);
    childFolder.MoveTo(null, parentFolder.Id);
    await folderContext.SaveChangesAsync();
    childFolder.MoveTo(null, folders[2].Id);
    await folderContext.SaveChangesAsync();
    Guid id = childFolder.Id.Value;
    Guid owner = folders[2].Id.Value;
    await Should.ThrowAsync<PostgresException>(() => folderContext.Database.ExecuteSqlAsync(
      $"DELETE FROM \"Folder\" WHERE \"Id\" = {owner}"));
    await Should.ThrowAsync<PostgresException>(() => folderContext.Database.ExecuteSqlAsync(
      $"UPDATE \"Folder\" SET \"ParentId\" = NULL WHERE \"Id\" = {id}"));
    await Should.ThrowAsync<PostgresException>(() => folderContext.Database.ExecuteSqlAsync(
      $"UPDATE \"Folder\" SET \"ContainerId\" = {containerId!.Value.Value} WHERE \"Id\" = {id}"));
    await Should.ThrowAsync<PostgresException>(() => folderContext.Database.ExecuteSqlAsync(
      $"UPDATE \"Folder\" SET \"ParentId\" = {Guid.NewGuid()} WHERE \"Id\" = {id}"));
    await Should.ThrowAsync<PostgresException>(() => folderContext.Database.ExecuteSqlAsync(
      $"UPDATE \"Folder\" SET \"ParentId\" = {id} WHERE \"Id\" = {id}"));
    childFolder.MoveTo(containerId, null);
    await folderContext.SaveChangesAsync();
    folderContext.Remove(folders[2]);
    await folderContext.SaveChangesAsync();
    await using FolderContext reloadFolderContext = Open(connectionString);
    Folder savedFolder = await reloadFolderContext.Set<Folder>().SingleAsync(folder => folder.Id == childFolder.Id);
    savedFolder.ContainerId.ShouldBe(containerId);
    savedFolder.ParentId.ShouldBeNull();
    savedFolder.Version.ShouldBe(3);
  }

  public static Task Inversion_Should_CommitWithLowerParentId() => InvertAsync(parentIndex: 0);

  public static Task Inversion_Should_CommitWithHigherParentId() => InvertAsync(parentIndex: 1);

  private static async Task InvertAsync(int parentIndex)
  {
    string connectionString = await SeedAsync();
    await using FolderContext folderContext = Open(connectionString);
    Folder[] folders = await folderContext.Set<Folder>().OrderBy(folder => folder.Id).Take(2).ToArrayAsync();
    Folder parentFolder = folders[parentIndex];
    Folder childFolder = folders[1 - parentIndex];
    ContainerId? containerId = parentFolder.ContainerId;
    childFolder.MoveTo(null, parentFolder.Id);
    await folderContext.SaveChangesAsync();

    await using Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction dbContextTransaction = await folderContext.Database.BeginTransactionAsync();
    childFolder.MoveTo(containerId, null);
    await folderContext.SaveChangesAsync();
    parentFolder.MoveTo(null, childFolder.Id);
    await folderContext.SaveChangesAsync();
    await dbContextTransaction.CommitAsync();

    await using FolderContext reloadFolderContext = Open(connectionString);
    Folder savedChildFolder = await reloadFolderContext.Set<Folder>().SingleAsync(folder => folder.Id == childFolder.Id);
    Folder savedParentFolder = await reloadFolderContext.Set<Folder>().SingleAsync(folder => folder.Id == parentFolder.Id);
    savedChildFolder.ContainerId.ShouldBe(containerId);
    savedChildFolder.ParentId.ShouldBeNull();
    savedChildFolder.Version.ShouldBe(2);
    savedParentFolder.ContainerId.ShouldBeNull();
    savedParentFolder.ParentId.ShouldBe(childFolder.Id);
    savedParentFolder.Version.ShouldBe(1);
  }

  public static async Task DeepPaths_Should_RejectDescendantsAndCyclicInserts()
  {
    string connectionString = await SeedAsync();
    await using FolderContext folderContext = Open(connectionString);
    Folder rootFolder = await folderContext.Set<Folder>().FirstAsync();
    Folder parentFolder = rootFolder;
    for (int depth = 0; depth < 48; depth++)
    {
      parentFolder = Folder.Create(FolderId.New(), null, parentFolder.Id);
      folderContext.Add(parentFolder);
    }

    await folderContext.SaveChangesAsync();
    Guid firstId = Guid.NewGuid();
    Guid secondId = Guid.NewGuid();
    PostgresException cyclePostgresException = await Should.ThrowAsync<PostgresException>(() => folderContext.Database.ExecuteSqlAsync(
      $"INSERT INTO \"Folder\" (\"Id\", \"ParentId\", \"Version\") VALUES ({firstId}, {secondId}, 0), ({secondId}, {firstId}, 0)"));
    cyclePostgresException.SqlState.ShouldBe(PostgresErrorCodes.CheckViolation);
    rootFolder.MoveTo(null, parentFolder.Id);
    await Should.ThrowAsync<DbUpdateException>(() => folderContext.SaveChangesAsync());
    await using FolderContext reloadFolderContext = Open(connectionString);
    (await reloadFolderContext.Set<Folder>().CountAsync()).ShouldBe(52);
    Folder savedFolder = await reloadFolderContext.Set<Folder>().SingleAsync(folder => folder.Id == rootFolder.Id);
    savedFolder.ContainerId.ShouldNotBeNull();
    savedFolder.ParentId.ShouldBeNull();
    savedFolder.Version.ShouldBe(0);
  }

  public static Task OpposingMoves_Should_RejectTheSecondCommit() => RaceAsync("opposite");

  public static Task Delete_Should_RejectTheNewParentDeletion() => RaceAsync("delete");

  public static Task IndependentMoves_Should_BothCommit() => RaceAsync("independent");

  private static async Task RaceAsync(string scenario)
  {
    string connectionString = await SeedAsync();
    await using FolderContext writerFolderContext = Open(connectionString);
    await using FolderContext competitorFolderContext = Open(connectionString);
    await using Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction firstDbContextTransaction = await writerFolderContext.Database.BeginTransactionAsync();
    await using Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction secondDbContextTransaction = await competitorFolderContext.Database.BeginTransactionAsync();
    Folder[] folders = await writerFolderContext.Set<Folder>().OrderBy(folder => folder.Id).ToArrayAsync();
    Folder firstFolder = folders[0];
    Folder secondFolder = folders[1];
    firstFolder.MoveTo(null, secondFolder.Id);
    await writerFolderContext.SaveChangesAsync();
    int backend = ((NpgsqlConnection)competitorFolderContext.Database.GetDbConnection()).ProcessID;
    Guid target = scenario == "independent" ? folders[2].Id.Value : secondFolder.Id.Value;
    Guid destination = scenario == "independent" ? folders[3].Id.Value : firstFolder.Id.Value;
    Task<int> pending = scenario == "delete"
      ? competitorFolderContext.Database.ExecuteSqlAsync($"DELETE FROM \"Folder\" WHERE \"Id\" = {target}")
      : competitorFolderContext.Database.ExecuteSqlAsync($"UPDATE \"Folder\" SET \"ParentId\" = {destination}, \"ContainerId\" = NULL, \"Version\" = \"Version\" + 1 WHERE \"Id\" = {target}");
    using CancellationTokenSource timeoutCancellationTokenSource = new(TimeSpan.FromSeconds(4));
    while (!await writerFolderContext.Database.SqlQuery<bool>(
      $"SELECT pg_backend_pid() = ANY(pg_blocking_pids({backend})) AS \"Value\"").SingleAsync(timeoutCancellationTokenSource.Token))
    {
      await Task.Delay(10, timeoutCancellationTokenSource.Token);
    }

    await firstDbContextTransaction.CommitAsync();
    if (scenario == "independent")
    {
      (await pending.WaitAsync(TimeSpan.FromSeconds(10))).ShouldBe(1);
      await secondDbContextTransaction.CommitAsync();
    }
    else
    {
      PostgresException failurePostgresException = await Should.ThrowAsync<PostgresException>(() => pending.WaitAsync(TimeSpan.FromSeconds(10)));
      failurePostgresException.SqlState.ShouldBe(scenario == "delete" ? PostgresErrorCodes.ForeignKeyViolation : PostgresErrorCodes.CheckViolation);
      await secondDbContextTransaction.RollbackAsync();
    }

    await using FolderContext reloadFolderContext = Open(connectionString);
    Folder[] savedFolders = await reloadFolderContext.Set<Folder>().OrderBy(folder => folder.Id).ToArrayAsync();
    savedFolders.Length.ShouldBe(4);
    savedFolders[0].ParentId.ShouldBe(secondFolder.Id);
    savedFolders[0].ContainerId.ShouldBeNull();
    savedFolders[0].Version.ShouldBe(1);
    savedFolders[1].ContainerId.ShouldBe(secondFolder.ContainerId);
    savedFolders[1].ParentId.ShouldBeNull();
    savedFolders[1].Version.ShouldBe(0);
    savedFolders[2].ParentId.ShouldBe(scenario == "independent" ? folders[3].Id : (FolderId?)null);
    savedFolders[2].Version.ShouldBe(scenario == "independent" ? 1 : 0);
    savedFolders[3].ContainerId.ShouldBe(secondFolder.ContainerId);
  }

  private static async Task<string> SeedAsync()
  {
    string connectionString = await Restrict_And_NoAction.CreateDatabaseAsync();
    await using FolderContext folderContext = Open(connectionString);
    await folderContext.Database.EnsureCreatedAsync();
    FoldersOwnershipGuards.Apply(folderContext.Database);
    ContainerId containerId = ContainerId.New();
    folderContext.Add(Container.Create(containerId, "root"));
    for (int index = 0; index < 4; index++)
    {
      folderContext.Add(Folder.Create(FolderId.New(), containerId, null));
    }

    await folderContext.SaveChangesAsync();
    return connectionString;
  }

  private static FolderContext Open(string connectionString) =>
    new(new DbContextOptionsBuilder<FolderContext>().UseNpgsql(connectionString).Options);
}

internal sealed class FolderContext(DbContextOptions<FolderContext> dbContextOptions)
  : TimeWarp.Foundation.Persistence.AggregateDbContext(dbContextOptions)
{
  protected override void OnModelCreating(ModelBuilder modelBuilder)
  {
    ArgumentNullException.ThrowIfNull(modelBuilder);
    base.OnModelCreating(modelBuilder);
    modelBuilder.ApplyConfiguration(new ContainerEntityTypeConfiguration());
    modelBuilder.ApplyConfiguration(new FolderEntityTypeConfiguration());
  }
}
