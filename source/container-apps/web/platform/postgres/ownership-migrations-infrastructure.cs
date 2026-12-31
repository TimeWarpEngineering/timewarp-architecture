#region Purpose
// Decorate the design-time Npgsql differ so EF freezes ownership operations into both migration directions.
#endregion

#region Design
// Each v1 annotation carries the owner column, newline, then installation SQL. EF retains
// the old annotation in its snapshot. The decorator emits ordinary transactional SqlOperations,
// so replay never loads the current model. Repair is an explicit, otherwise empty scaffold.
// Npgsql treats null NewSchema as no transfer. Make a move back to the implicit public
// schema explicit for each table in the ownership dependency graph.
#endregion

namespace TimeWarp.Architecture.Persistence;

public sealed class OwnershipMigrations(IMigrationsModelDiffer migrationsModelDiffer, bool repair = false) : IMigrationsModelDiffer
{
  internal static IServiceProvider ServiceProvider { get; } = CreateServices();

  private static ServiceProvider CreateServices()
  {
    IServiceCollection serviceCollection = new ServiceCollection().AddEntityFrameworkNpgsql();
    Type implementationType = serviceCollection.Last(serviceDescriptor => serviceDescriptor.ServiceType == typeof(IMigrationsModelDiffer)).ImplementationType!;
    serviceCollection.AddScoped(typeof(IMigrationsModelDiffer), serviceProvider => new OwnershipMigrations(
      (IMigrationsModelDiffer)ActivatorUtilities.CreateInstance(serviceProvider, implementationType),
      Environment.GetEnvironmentVariable("TIMEWARP_REPAIR_OWNERSHIP") == "1"));
    return serviceCollection.BuildServiceProvider();
  }

  public bool HasDifferences(IRelationalModel? source, IRelationalModel? target) =>
    migrationsModelDiffer.HasDifferences(source, target) || !Policies(source).SequenceEqual(Policies(target));

  public static string VerificationSql(IRelationalModel relationalModel) =>
    string.Join("\n", Policies(relationalModel).Select(policy => policy.Verify()));

  private static IEnumerable<Policy> Policies(IRelationalModel? relationalModel)
  {
    if (relationalModel is null) yield break;
    foreach (ITable table in relationalModel.Tables.OrderBy(Name, StringComparer.Ordinal))
    {
      foreach (ITableMapping tableMapping in table.EntityTypeMappings)
      {
        if (tableMapping.TypeBase["TimeWarp:Ownership:v1"] is not string annotation) continue;
        string[] fields = annotation.Split('\n', 2);
        string schema = table.Schema ?? "public";
        string install = fields[1].Replace("\"public\".", Quote(schema) + ".", StringComparison.Ordinal);
        yield return new Policy(schema, table.Name, fields[0], install);
      }
    }
  }

  public IReadOnlyList<MigrationOperation> GetDifferences(IRelationalModel? source, IRelationalModel? target)
  {
    List<MigrationOperation> operations = [.. migrationsModelDiffer.GetDifferences(source, target)];
    Policy[] previous = [.. Policies(source)];
    Policy[] next = [.. Policies(target)];
    Policy[] remove = [.. repair ? previous : previous.Except(next)];
    Policy[] install = [.. repair ? next : next.Except(previous)];
    if (remove.Length + install.Length == 0) return operations;

    List<MigrationOperation> before = [];
    List<MigrationOperation> after = [];
    HashSet<string> locks = new(StringComparer.Ordinal);
    foreach (Policy policy in remove)
    {
      ITable table = Find(source!, policy);
      LockDependencies(table, locks);
      if (policy.Install.Length != 0) before.Add(Sql(policy.Drop()));
      if (operations.OfType<DropTableOperation>().Any(dropTableOperation => Matches(dropTableOperation.Schema, dropTableOperation.Name, policy)))
      {
        before.Add(Sql(RequireEmpty(policy, "table removal would lose rows")));
      }

      if (operations.OfType<DropColumnOperation>().Any(dropColumnOperation =>
        dropColumnOperation.Name == policy.Column && Matches(dropColumnOperation.Schema, dropColumnOperation.Table, policy)))
      {
        before.Add(Sql(RequireEmpty(policy, $"retain {policy.Column} to preserve existing owner mappings", $" WHERE {Quote(policy.Column)} IS NOT NULL")));
      }

      if (policy.Tree && operations.OfType<DropColumnOperation>().Any(dropColumnOperation =>
        dropColumnOperation.Name == "ParentId" && Matches(dropColumnOperation.Schema, dropColumnOperation.Table, policy)))
      {
        before.Add(Sql(RequireEmpty(policy, "move nested rows to a container before rollback", " WHERE \"ParentId\" IS NOT NULL")));
      }
    }

    foreach (Policy policy in install)
    {
      ITable table = Find(target!, policy);
      RenameTableOperation? renameTableOperation = operations.OfType<RenameTableOperation>().SingleOrDefault(changeRenameTableOperation =>
        Matches(changeRenameTableOperation.NewSchema, changeRenameTableOperation.NewName ?? changeRenameTableOperation.Name, policy));
      ITable? oldTable = source?.FindTable(renameTableOperation?.Name ?? table.Name, renameTableOperation is null ? table.Schema : renameTableOperation.Schema);
      foreach (IForeignKeyConstraint foreignKeyConstraint in table.ForeignKeyConstraints)
      {
        if (source?.FindTable(foreignKeyConstraint.PrincipalTable.Name, foreignKeyConstraint.PrincipalTable.Schema) is ITable principalTable)
          LockDependencies(principalTable, locks);
      }

      if (oldTable is not null)
      {
        LockDependencies(oldTable, locks);
        StageBackfill(operations, before, after, oldTable, table, policy);
      }

      if (policy.Install.Length != 0) after.Add(Sql(policy.Install));
      after.Add(Sql(policy.Verify()));
      foreach (IForeignKeyConstraint foreignKeyConstraint in table.ForeignKeyConstraints.Where(foreignKeyConstraint =>
        foreignKeyConstraint.Columns.Count == 1 && foreignKeyConstraint.Columns[0].Name == policy.Column))
      {
        string principal = Name(foreignKeyConstraint.PrincipalTable);
        string key = Quote(foreignKeyConstraint.PrincipalColumns[0].Name);
        string column = Quote(policy.Column);
        after.Add(Sql(RequireEmpty(policy, $"repair dangling {policy.Column} references to {principal}",
          $" d WHERE d.{column} IS NOT NULL AND NOT EXISTS (SELECT FROM {principal} p WHERE p.{key}=d.{column})")));
      }
    }

    foreach (RenameTableOperation renameTableOperation in operations.OfType<RenameTableOperation>())
    {
      if (renameTableOperation.Schema is string schema && renameTableOperation.NewSchema is null &&
          locks.Contains($"{Quote(schema)}.{Quote(renameTableOperation.Name)}") &&
          target?.FindTable(renameTableOperation.NewName ?? renameTableOperation.Name, null) is not null)
      {
        renameTableOperation.NewSchema = "public";
      }
    }

    if (locks.Count > 0)
      before.Insert(0, Sql($"LOCK TABLE {string.Join(", ", locks.Order(StringComparer.Ordinal))} IN ACCESS EXCLUSIVE MODE;"));
    return [.. before, .. operations, .. after];
  }

  private static void StageBackfill(List<MigrationOperation> operations, List<MigrationOperation> before,
    List<MigrationOperation> after, ITable oldTable, ITable table, Policy policy)
  {
    string column = Quote(policy.Column);
    string snapshot = Quote("tw_ownership_" + before.Count.ToString(CultureInfo.InvariantCulture));
    string[] keys = [.. oldTable.PrimaryKey!.Columns.Select(keyColumn => keyColumn.Name)];
    string oldKey = Key(keys, keys);
    string[] names = [.. keys.Select(key => operations.OfType<RenameColumnOperation>().SingleOrDefault(changeRenameColumnOperation =>
      changeRenameColumnOperation.Name == key && Matches(changeRenameColumnOperation.Schema, changeRenameColumnOperation.Table, policy))?.NewName ?? key)];
    if (names.Any(name => table.FindColumn(name) is null))
    {
      before.Add(Sql($"DO $guard$ BEGIN IF EXISTS (SELECT FROM {Name(oldTable)}) THEN RAISE EXCEPTION 'preserve the old ownership key before changing identity'; END IF; END $guard$;"));
      return;
    }

    string key = Key(keys, names);
    string priorColumn = operations.OfType<RenameColumnOperation>().SingleOrDefault(changeRenameColumnOperation =>
      changeRenameColumnOperation.NewName == policy.Column && Matches(changeRenameColumnOperation.Schema, changeRenameColumnOperation.Table, policy))?.Name ?? policy.Column;
    string owner = oldTable.FindColumn(priorColumn) is null ? "NULL::uuid" : Quote(priorColumn);
    string parent = policy.Tree && oldTable.FindColumn("ParentId") is not null ? "\"ParentId\"" : "NULL::uuid";
    before.Add(Sql($"CREATE TEMP TABLE {snapshot} ON COMMIT DROP AS SELECT {oldKey} AS identity_key, {owner} AS owner_id, {parent} AS parent_id FROM {Name(oldTable)} d;"));
    int index = operations.FindLastIndex(migrationOperation => migrationOperation switch
    {
      AddColumnOperation addColumnOperation => Matches(addColumnOperation.Schema, addColumnOperation.Table, policy) && (addColumnOperation.Name == policy.Column || (policy.Tree && addColumnOperation.Name == "ParentId")),
      RenameColumnOperation renameColumnOperation => Matches(renameColumnOperation.Schema, renameColumnOperation.Table, policy),
      RenameTableOperation renameTableOperation => Matches(renameTableOperation.NewSchema, renameTableOperation.NewName ?? renameTableOperation.Name, policy),
      _ => false
    }) + 1;
    AddColumnOperation? ownerAddColumnOperation = operations.OfType<AddColumnOperation>().SingleOrDefault(addColumnOperation =>
      addColumnOperation.Name == policy.Column && Matches(addColumnOperation.Schema, addColumnOperation.Table, policy));
    bool required = ownerAddColumnOperation is { IsNullable: false };
    if (ownerAddColumnOperation is not null)
    {
      ownerAddColumnOperation.IsNullable = true;
      ownerAddColumnOperation.DefaultValue = null;
      ownerAddColumnOperation.DefaultValueSql = null;
    }

    string missing = $"d.{column} IS NULL" + (policy.Tree ? " AND d.\"ParentId\" IS NULL" : "");
    string setParent = policy.Tree ? ", \"ParentId\" = m.parent_id" : "";
    string invalid = policy.Tree ? "(m.owner_id IS NULL) = (m.parent_id IS NULL)" : "m.owner_id IS NULL OR m.parent_id IS NOT NULL";
    string checkParent = policy.Tree ? " OR s.parent_id IS NOT NULL AND s.parent_id IS DISTINCT FROM d.\"ParentId\"" : "";
    const string input = "jsonb_to_recordset(COALESCE(NULLIF(current_setting('timewarp.ownership', true), ''), '[]')::jsonb) AS i(schema_name text, table_name text, identity_key jsonb, owner_id uuid, parent_id uuid)";
    operations.Insert(index, Sql($$"""
      DO $guard$ BEGIN
        IF EXISTS (SELECT FROM {{policy.Name}} d WHERE {{missing}}) THEN
          IF EXISTS (
            WITH mapping AS (SELECT * FROM {{input}} WHERE schema_name={{Literal(policy.Schema)}} AND table_name={{Literal(policy.Table)}})
            SELECT FROM (SELECT {{key}} AS identity_key FROM {{policy.Name}} d WHERE {{missing}}) parts
            FULL JOIN mapping m USING (identity_key)
            GROUP BY identity_key HAVING count(*) <> 1 OR bool_or(parts.identity_key IS NULL OR {{invalid}})
          ) THEN RAISE EXCEPTION USING MESSAGE = {{Literal(policy.Name + ": supply exactly one timewarp.ownership mapping for each missing owner using the old primary key")}};
          END IF;
          UPDATE {{policy.Name}} d SET {{column}} = m.owner_id{{setParent}}
          FROM (SELECT * FROM {{input}} WHERE schema_name={{Literal(policy.Schema)}} AND table_name={{Literal(policy.Table)}}) m
          WHERE {{missing}} AND {{key}} = m.identity_key;
        END IF;
      END $guard$;
      {{(required ? $"ALTER TABLE {policy.Name} ALTER COLUMN {column} SET NOT NULL;" : "")}}
      """));
    after.Add(Sql($$"""
      DO $guard$ BEGIN
        IF (SELECT count(*) FROM {{snapshot}}) <> (SELECT count(*) FROM {{policy.Name}})
          OR EXISTS (SELECT FROM {{snapshot}} s FULL JOIN {{policy.Name}} d ON s.identity_key = {{key}}
            WHERE s.identity_key IS NULL OR d.{{Quote(names[0])}} IS NULL
              OR s.owner_id IS NOT NULL AND s.owner_id IS DISTINCT FROM d.{{column}}{{checkParent}})
        THEN RAISE EXCEPTION USING MESSAGE = {{Literal(policy.Name + ": ownership migration changed row identities or existing mappings")}};
        END IF;
      END $guard$;
      DROP TABLE {{snapshot}};
      """));
  }

  private static string Key(string[] keys, string[] names) =>
    "jsonb_build_object(" + string.Join(", ", keys.Select((key, index) => $"{Literal(key)}, d.{Quote(names[index])}")) + ")";

  private static void LockDependencies(ITable table, HashSet<string> locks)
  {
    if (!locks.Add(Name(table))) return;
    foreach (IForeignKeyConstraint foreignKeyConstraint in table.ForeignKeyConstraints) LockDependencies(foreignKeyConstraint.PrincipalTable, locks);
  }

  private static ITable Find(IRelationalModel relationalModel, Policy policy) =>
    relationalModel.Tables.Single(table => Matches(table.Schema, table.Name, policy));

  private static bool Matches(string? schema, string table, Policy policy) =>
    (schema ?? "public") == policy.Schema && table == policy.Table;

  private static string Name(ITable table) => $"{Quote(table.Schema ?? "public")}.{Quote(table.Name)}";

  private static string Quote(string value) => "\"" + value.Replace("\"", "\"\"", StringComparison.Ordinal) + "\"";

  private static string Literal(string value) => "'" + value.Replace("'", "''", StringComparison.Ordinal) + "'";

  private static SqlOperation Sql(string sql) => new() { Sql = sql };

  private static string RequireEmpty(Policy policy, string reason, string where = "") =>
    $"DO $guard$ BEGIN IF EXISTS (SELECT FROM {policy.Name}{where}) THEN RAISE EXCEPTION USING MESSAGE = {Literal(policy.Name + ": " + reason)}; END IF; END $guard$;";

  private sealed record Policy(string Schema, string Table, string Column, string Install)
  {
    internal string Name => $"{Quote(Schema)}.{Quote(Table)}";
    internal bool Tree => Install.Contains("CREATE TRIGGER validate_path", StringComparison.Ordinal);
    private string Function(string suffix) => $"{Quote(Schema)}.{Quote(Table + "_" + suffix)}";
    private string Trigger => Table + "_owner_immutable";

    internal string Drop()
    {
      if (!Tree) return $"DROP TRIGGER IF EXISTS {Quote(Trigger)} ON {Name}; DROP FUNCTION IF EXISTS {Function("reject_owner_reparent")}();";
      return $"""
        DROP TRIGGER IF EXISTS validate_path ON {Name};
        DROP TRIGGER IF EXISTS serialize_ownership ON {Name};
        DROP FUNCTION IF EXISTS {Function("validate_path")}();
        DROP FUNCTION IF EXISTS {Function("serialize_ownership")}();
        DROP TABLE IF EXISTS {Function("ownership_mutex")};
        """;
    }

    internal string Verify()
    {
      string owner = Quote(Column);
      if (!Tree)
      {
        return RequireEmpty(this, $"missing {Column}, supply authoritative ownership input", $" WHERE {owner} IS NULL") +
          (Install.Length == 0 ? "" : Check(Trigger, "reject_owner_reparent", 19, 1));
      }

      string mutex = Function("ownership_mutex");
      string drift = Literal(Name + " " + mutex + ": guard drift, scaffold with TIMEWARP_REPAIR_OWNERSHIP=1");
      return $$"""
        DO $guard$ BEGIN
          IF to_regclass({{Literal(mutex)}}) IS NULL THEN
            RAISE EXCEPTION USING MESSAGE = {{drift}};
          ELSIF NOT EXISTS (SELECT FROM {{mutex}} WHERE singleton) THEN
            RAISE EXCEPTION USING MESSAGE = {{drift}};
          END IF;
          IF EXISTS (
            WITH RECURSIVE rooted AS (
              SELECT "Id" FROM {{Name}} WHERE "ParentId" IS NULL AND {{owner}} IS NOT NULL
              UNION
              SELECT p."Id" FROM {{Name}} p JOIN rooted r ON p."ParentId" = r."Id" WHERE p.{{owner}} IS NULL
            )
            SELECT "Id" FROM {{Name}} EXCEPT SELECT "Id" FROM rooted
          ) THEN RAISE EXCEPTION USING MESSAGE = {{Literal(Name + ": repair missing, multiple or cyclic owners, every path must reach a root")}};
          END IF;
        END $guard$;
        {{Check("serialize_ownership", "serialize_ownership", 30, 1)}}
        {{Check("validate_path", "validate_path", 21, 3)}}
        """;
    }

    private string Check(string trigger, string suffix, int flags, int body)
    {
      string attributes = Tree ? "t.tgattr = ''::int2vector" :
        $"t.tgattr::text = (SELECT attnum::text FROM pg_attribute WHERE attrelid=t.tgrelid AND attname={Literal(Column)} AND NOT attisdropped)";
      string settings = flags == 30 ? "p.proconfig = ARRAY['lock_timeout=5s']" : "p.proconfig IS NULL";
      return $$"""
        DO $guard$ BEGIN
          IF NOT EXISTS (
            SELECT FROM pg_catalog.pg_trigger t JOIN pg_catalog.pg_proc p ON p.oid=t.tgfoid
            JOIN pg_catalog.pg_language l ON l.oid=p.prolang
            WHERE t.tgrelid=to_regclass({{Literal(Name)}}) AND t.tgname={{Literal(trigger)}} AND t.tgenabled='O'
              AND t.tgtype={{flags}} AND t.tgqual IS NULL AND t.tgnargs=0 AND NOT t.tgisinternal AND {{attributes}}
              AND p.oid=to_regprocedure({{Literal(Function(suffix) + "()")}}) AND l.lanname='plpgsql'
              AND p.provolatile='v' AND NOT p.prosecdef AND {{settings}} AND p.prosrc={{Literal(Install.Split("$fn$", StringSplitOptions.None)[body])}}
          ) THEN RAISE EXCEPTION USING MESSAGE = {{Literal(Name + " " + trigger + "/" + suffix + ": guard drift, scaffold with TIMEWARP_REPAIR_OWNERSHIP=1")}};
          END IF;
        END $guard$;
        """;
    }
  }
}
