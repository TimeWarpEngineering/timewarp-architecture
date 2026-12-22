#region Purpose
// The AddRoles migration seeds the four product roles with Guid literals.
#endregion

#region Design
// AddRoles: the tests read the migration's own Up operations, so they pin that seed without a database.
#endregion

namespace Role_Migration_Seed_;

internal class AddRoles
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<AddRoles>();

  public static Task Seeded_ids_equal_RoleIds_All()
  {
    SeededRows().Select(row => RoleId.From(row.Id)).ShouldBe(RoleIds.All);
    return Task.CompletedTask;
  }

  public static Task Seeded_names_and_descriptions_equal_ProductRoleSeed()
  {
    SeededRows().ShouldBe(ProductRoleSeed.Roles.Select(entry => (entry.RoleId.Value, entry.Name, entry.Description)));
    return Task.CompletedTask;
  }

  public static Task Parents_exist_before_the_foreign_keys_are_added()
  {
    IReadOnlyList<MigrationOperation> operations = UpOperations();
    int seed = IndexOf(operations, migrationOperation => migrationOperation is InsertDataOperation { Table: "roles" });
    int strayParents = IndexOf(operations, migrationOperation => migrationOperation is SqlOperation);
    int firstForeignKey = IndexOf(operations, migrationOperation => migrationOperation is AddForeignKeyOperation);

    seed.ShouldBeGreaterThanOrEqualTo(0);
    strayParents.ShouldBeGreaterThan(seed);
    firstForeignKey.ShouldBeGreaterThan(strayParents);
    operations.OfType<AddForeignKeyOperation>().Select(addForeignKeyOperation => addForeignKeyOperation.Table).Order()
      .ShouldBe(["role_agent_scopes", "role_permissions"]);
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

  private static IReadOnlyList<MigrationOperation> UpOperations() =>
    new _20261104193441_AddRoles { ActiveProvider = "Npgsql.EntityFrameworkCore.PostgreSQL" }.UpOperations;

  private static int IndexOf(IReadOnlyList<MigrationOperation> operations, Func<MigrationOperation, bool> match)
  {
    for (int index = 0; index < operations.Count; index++)
    {
      if (match(operations[index]))
      {
        return index;
      }
    }

    return -1;
  }
}
