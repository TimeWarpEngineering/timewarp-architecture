#region Purpose
// The Initial migration seeds the four product roles with Guid literals.
#endregion

#region Design
// Initial: the tests read the migration's own Up operations, so they pin that seed without a database.
#endregion

namespace Role_Migration_Seed_;

internal class Initial
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Initial>();

  public static Task Seeded_ids_equal_RoleIds_All()
  {
    SeededRows().Select(row => RoleId.From(row.Id)).ShouldBe(RoleIds.All, ignoreOrder: true);
    return Task.CompletedTask;
  }

  public static Task Seeded_names_and_descriptions_equal_ProductRoleSeed()
  {
    SeededRows().ShouldBe(ProductRoleSeed.Roles.Select(entry => (entry.RoleId.Value, entry.Name, entry.Description)), ignoreOrder: true);
    return Task.CompletedTask;
  }

  private static List<(Guid Id, string Name, string Description)> SeededRows()
  {
    InsertDataOperation insertDataOperation = UpOperations().OfType<InsertDataOperation>().Single(insertDataOperation => insertDataOperation.Table == "roles");
    int id = Array.IndexOf(insertDataOperation.Columns, "Id");
    int name = Array.IndexOf(insertDataOperation.Columns, "Name");
    int description = Array.IndexOf(insertDataOperation.Columns, "Description");
    return
    [
      .. Enumerable.Range(0, insertDataOperation.Values.GetLength(0))
        .Select(row => ((Guid)insertDataOperation.Values[row, id]!, (string)insertDataOperation.Values[row, name]!, (string)insertDataOperation.Values[row, description]!))
    ];
  }

  private static IReadOnlyList<MigrationOperation> UpOperations()
  {
    using PostgresDbContext postgresDbContext = new(new DbContextOptionsBuilder<PostgresDbContext>().UseNpgsql().Options);
    IMigrationsAssembly migrationsAssembly = postgresDbContext.GetService<IMigrationsAssembly>();
    return migrationsAssembly.CreateMigration(migrationsAssembly.Migrations.First().Value, postgresDbContext.Database.ProviderName!).UpOperations;
  }
}
