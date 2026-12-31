#region Purpose
// Renders EF Core configurations for roots, composed entities and rows, and <Entity>References
// helpers for separately mapped entities with a cross-model cascade.
#endregion

#region Design
// One public sealed <Class>EntityTypeConfiguration per «AggregateRoot», composed «Entity» or «Row», in the root's
// Infrastructure namespace or the row's namespace. It is partial when a jsonb list or an index FilterMember needs
// static members supplied by the infrastructure project.
// ApplyConfigurationsFromAssembly discovers each mapping. The root maps the FK to each composed entity.
// Constants are public, as Role's are, so tests and stores can name the tables: TableName («Entity»
// Table, else the class name), SchemaName (when Schema is set unless shared) and <Role>TableName per owned
// collection («Owned» Table, else the part class name). The owner key column is <Owner>Id, the
// name 473 used, private.
// Row: HasKey selects marked columns in declaration order. Only a single key gets ValueGeneratedNever.
// Typed ids use Value / From. A row has no inherited Id or Version.
// With RowForeignKey.UsePrincipalMapping the row and mapping share the principal configuration's
// Infrastructure namespace. ToTable reads <Principal>EntityTypeConfiguration.SchemaName without
// declaring another SchemaName. HasMaxLength takes a literal because the row has no length constants.
//
// Root: ToTable, HasKey on Id, the id converter (Value / From, the [TypedId] surface the reader
// checked) with ValueGeneratedNever. Each stored attribute: HasColumnName, HasMaxLength (reading the
// class's MaxLength constant, named by DomainModelEmitter.MaxLengthConstant), HasPrecision,
// HasColumnType("jsonb") and HasConversion(converter, comparer) for string lists, HasDefaultValue
// or HasDefaultValueSql, and IsRequired for required reference types. Omit empty statements.
// For byte[] attributes, HasColumnType("bytea") selects binary storage and CopyOnGetField adds
// HasField(<field>).UsePropertyAccessMode(PropertyAccessMode.Field) so EF bypasses the copying getter.
// HasIndex preserves key order with optional IsUnique and HasFilter (SQL literal or member).
// EnumAsString adds HasConversion<string>() on root and owned properties. Both mappings call
// Ignore for derived attributes. OwnsMany maps each value collection to its table. WithOwner uses the
// owner id column and its converter. HasKey combines that id with the marked columns or, by
// default, all required stored attributes. The aggregate supplies the owned key values.
// ValueGeneratedNever prevents Npgsql from inferring an identity for an integer key member.
// A one-to-one association, both ends single-valued, calls WithOne and names the dependent on
// HasForeignKey, so a self-reference compiles and EF's unique index rejects a second dependent
// that points at the same principal. Every other association calls WithMany.
// A strict model with an owned collection or recursive aggregation emits OwnershipGuards.
// Apply installs a BEFORE UPDATE trigger per composition owner column to prevent reparenting.
// Each recursive table gets a mutex table, a BEFORE STATEMENT trigger to serialize writes
// and an AFTER ROW trigger to check rooted paths after each insert or update.
// Explicit Property calls also map non-key members even without facets. Navigation uses
// HasField on the backing list and field access. Last, the Profile exemplar's Version pin
// (IsConcurrencyToken stays with AggregateVersionConvention).
// Types are fully qualified, but ToTable and HasColumnName are EF Core Relational extension methods,
// so the file imports Microsoft.EntityFrameworkCore (inside the namespace) to reach them.
// Lambda parameters are the camelCase class name for the root, <role>Builder for an owned builder,
// and `entry` for an owned property, so no name can clash with a member.
//
// For a non-composed entity with CascadeWhileLinked, emits <Entity>References.Configure
// for its handwritten configuration to call. Logical references add no FK.
#endregion

namespace TimeWarp.Architecture.Analyzers;

internal static partial class EntityTypeConfigurationEmitter
{
  private const string EntityFrameworkCore = "global::Microsoft.EntityFrameworkCore";

  public static void Emit(SourceProductionContext sourceProductionContext, DomainModel domainModel)
  {
    foreach (DomainClass domainClass in domainModel.ClassesEquatableArray)
    {
      if (domainClass.DomainClassKind is not (DomainClassKind.AggregateRoot or DomainClassKind.Row)
          && !(domainModel.Strict && domainClass.DomainClassKind == DomainClassKind.Entity))
      {
        if (domainClass.ReferencesEquatableArray.Any(static domainReference => domainReference.CascadeTarget is not null))
        {
          string name = domainClass.Name + "References";
          StringBuilder stringBuilder = new(DomainModelEmitter.Header(domainModel, name));
          stringBuilder.Append("namespace ").Append(domainModel.ConfigurationNamespace(domainClass)).Append(";\n\n")
            .Append("using Microsoft.EntityFrameworkCore;\n\ninternal static class ").Append(name).Append("\n{\n")
            .Append("  internal static void Configure(global::Microsoft.EntityFrameworkCore.Metadata.Builders.EntityTypeBuilder<global::")
            .Append(domainModel.DomainNamespace).Append('.').Append(domainClass.Name).Append("> builder)\n  {\n");
          foreach (DomainReference domainReference in domainClass.ReferencesEquatableArray)
          {
            if (domainReference.CascadeTarget is string target)
            {
              stringBuilder.Append("    builder.HasOne<global::").Append(target).Append(">().WithMany()\n")
                .Append("      .HasForeignKey(entity => entity.").Append(domainReference.Property).Append(")\n")
                .Append("      .IsRequired(false).OnDelete(DeleteBehavior.Cascade);\n");
            }
          }

          stringBuilder.Append("  }\n}\n");
          sourceProductionContext.AddSource(domainModel.ConfigurationNamespace(domainClass) + "." + name + ".g.cs", SourceText.From(stringBuilder.ToString(), Encoding.UTF8));
        }

        continue;
      }

      string source = EmitConfiguration(domainModel, domainClass);
      sourceProductionContext.AddSource
      (
        domainModel.ConfigurationNamespace(domainClass) + "." + domainClass.Name + "EntityTypeConfiguration.g.cs",
        SourceText.From(source, Encoding.UTF8)
      );
    }

    if (!domainModel.Strict || (domainModel.OwnedCollectionsEquatableArray.Count == 0 &&
        !domainModel.RelationshipsEquatableArray.Any(static edgeDomainRelationship => edgeDomainRelationship.IsRecursiveParent)))
    {
      return;
    }

    string guardTypeName = GuardTypeName(domainModel.ModelName);
    sourceProductionContext.AddSource
    (
      domainModel.HolderNamespace + ".Infrastructure." + guardTypeName + ".g.cs",
      SourceText.From(EmitGuards(domainModel, guardTypeName), Encoding.UTF8)
    );
  }

  private static string GuardTypeName(string modelName) =>
    (modelName.Length == 0 ? "Model" : char.ToUpperInvariant(modelName[0]) + modelName[1..]) + "OwnershipGuards";

  private static string EmitGuards(DomainModel domainModel, string guardTypeName)
  {
    StringBuilder stringBuilder = new();
    stringBuilder.Append(DomainModelEmitter.Header(domainModel, "ownership guards"));
    stringBuilder.Append("namespace ").Append(domainModel.HolderNamespace).Append(".Infrastructure;\n\n");
    stringBuilder.Append("using Microsoft.EntityFrameworkCore;\n\n");
    stringBuilder.Append("public static class ").Append(guardTypeName).Append("\n{\n");
    stringBuilder.Append("  internal const string Sql = ").Append(Literal(GuardSql(domainModel))).Append(";\n\n");
    stringBuilder.Append("  public static void Apply(global::Microsoft.EntityFrameworkCore.Infrastructure.DatabaseFacade databaseFacade)\n");
    stringBuilder.Append("  {\n");
    stringBuilder.Append("    global::System.ArgumentNullException.ThrowIfNull(databaseFacade);\n");
    stringBuilder.Append("    databaseFacade.ExecuteSqlRaw(Sql);\n");
    stringBuilder.Append("  }\n}\n");
    return stringBuilder.ToString();
  }

  private static string GuardSql(DomainModel domainModel)
  {
    StringBuilder guardSqlStringBuilder = new();
    foreach (DomainOwnedCollection domainOwnedCollection in domainModel.OwnedCollectionsEquatableArray)
    {
      DomainClass ownerDomainClass = domainModel.ClassesEquatableArray.First(domainClass => domainClass.Name == domainOwnedCollection.Owner);
      string table = Qualify(ownerDomainClass.Schema, domainOwnedCollection.Table);
      string function = Qualify(ownerDomainClass.Schema, domainOwnedCollection.Table + "_reject_owner_reparent");
      string trigger = Quote(domainOwnedCollection.Table + "_owner_immutable");
      string column = Quote(domainOwnedCollection.Owner + "Id");
      if (guardSqlStringBuilder.Length > 0)
      {
        guardSqlStringBuilder.Append(' ');
      }

      guardSqlStringBuilder.Append("CREATE OR REPLACE FUNCTION ").Append(function)
        .Append("() RETURNS trigger LANGUAGE plpgsql AS $fn$ BEGIN IF NEW.").Append(column)
        .Append(" IS DISTINCT FROM OLD.").Append(column)
        .Append(" THEN RAISE EXCEPTION 'composition owner is immutable' USING ERRCODE = '23514'; END IF; RETURN NEW; END; $fn$; ");
      guardSqlStringBuilder.Append("DROP TRIGGER IF EXISTS ").Append(trigger).Append(" ON ").Append(table).Append("; ");
      guardSqlStringBuilder.Append("CREATE TRIGGER ").Append(trigger)
        .Append(" BEFORE UPDATE OF ").Append(column).Append(" ON ").Append(table)
        .Append(" FOR EACH ROW EXECUTE FUNCTION ").Append(function).Append("();");
    }

    foreach (DomainRelationship parentDomainRelationship in domainModel.RelationshipsEquatableArray.Where(static edgeDomainRelationship => edgeDomainRelationship.IsRecursiveParent))
    {
      DomainClass folderDomainClass = domainModel.ClassesEquatableArray.Single(candidateDomainClass => candidateDomainClass.Name == parentDomainRelationship.Part);
      guardSqlStringBuilder.Append(' ').Append(TreeGuardSql(folderDomainClass));
    }

    return guardSqlStringBuilder.ToString();
  }

  private static string Qualify(string? schema, string name) =>
    schema is null ? Quote(name) : Quote(schema) + "." + Quote(name);

  private static string Quote(string name) => "\"" + name.Replace("\"", "\"\"", StringComparison.Ordinal) + "\"";

  private static string EmitConfiguration(DomainModel domainModel, DomainClass domainClass)
  {
    string entityType = "global::" + domainModel.TypeNamespace(domainClass) + "." + domainClass.Name;
    string? idType = domainClass.IdTypeName;
    string root = DomainModelEmitter.Identifier(domainClass.Name);
    string ownerIdColumn = domainClass.Name + "IdColumn";
    string tableArguments = domainClass.Schema is null ? "" : ", SchemaName";
    List<DomainOwnedCollection> ownedCollections = [.. domainModel.OwnedCollectionsEquatableArray.Where(domainOwnedCollection => domainOwnedCollection.Owner == domainClass.Name)];

    StringBuilder stringBuilder = new();
    stringBuilder.Append(DomainModelEmitter.Header(domainModel, "«" + domainClass.DomainClassKind + "» " + domainClass.Name + " EF Core mapping"));
    stringBuilder.Append("namespace ").Append(domainModel.ConfigurationNamespace(domainClass)).Append(";\n\n");
    stringBuilder.Append("using Microsoft.EntityFrameworkCore;\n\n");
    bool needsPartial = domainClass.AttributesEquatableArray.Any(static domainAttribute => domainAttribute.DomainJsonbStringList is not null) ||
      domainClass.IndexesEquatableArray.Any(static domainIndex => domainIndex.FilterMember is not null);
    stringBuilder.Append(needsPartial ? "public sealed partial class " : "public sealed class ").Append(domainClass.Name).Append("EntityTypeConfiguration : ")
      .Append(EntityFrameworkCore).Append(".IEntityTypeConfiguration<").Append(entityType).Append(">\n{\n");
    if (domainClass.DomainRowForeignKey is { UsePrincipalMapping: true } principalDomainRowForeignKey)
    {
      tableArguments = ", " + principalDomainRowForeignKey.Principal + "EntityTypeConfiguration.SchemaName";
    }
    else if (domainClass.Schema is string schema)
    {
      stringBuilder.Append("  public const string SchemaName = ").Append(Literal(schema)).Append(";\n");
    }

    stringBuilder.Append("  public const string TableName = ").Append(Literal(domainClass.Table ?? domainClass.Name)).Append(";\n");
    foreach (DomainOwnedCollection domainOwnedCollection in ownedCollections)
    {
      stringBuilder.Append("  public const string ").Append(domainOwnedCollection.Role).Append("TableName = ")
        .Append(Literal(domainOwnedCollection.Table)).Append(";\n");
    }

    if (ownedCollections.Count > 0)
    {
      stringBuilder.Append("  private const string ").Append(ownerIdColumn).Append(" = ").Append(Literal(domainClass.Name + "Id")).Append(";\n");
    }

    stringBuilder.Append("\n  public void Configure(").Append(EntityFrameworkCore).Append(".Metadata.Builders.EntityTypeBuilder<")
      .Append(entityType).Append("> builder)\n  {\n");
    stringBuilder.Append("    builder.ToTable(TableName").Append(tableArguments);
    DomainRelationship? containerDomainRelationship = domainModel.RelationshipsEquatableArray.FirstOrDefault(edgeDomainRelationship =>
      edgeDomainRelationship.Part == domainClass.Name && edgeDomainRelationship.IsOwnerAlternative && !edgeDomainRelationship.IsRecursiveParent);
    if (domainClass.DomainCheckConstraint is DomainCheckConstraint domainCheckConstraint)
    {
      stringBuilder.Append(", table => table.HasCheckConstraint(").Append(Literal(domainCheckConstraint.Name)).Append(", ").Append(Literal(domainCheckConstraint.Sql)).Append(')');
    }

    if (containerDomainRelationship is not null)
    {
      string check = "(" + Quote(containerDomainRelationship.ForeignKeyName) + " IS NULL) <> (" + Quote("ParentId") + " IS NULL)";
      stringBuilder.Append(domainClass.DomainCheckConstraint is null ? ", table => table.HasCheckConstraint(" : ");\n    builder.ToTable(TableName" + tableArguments + ", table => table.HasCheckConstraint(").Append(Literal("CK_" + domainClass.Name + "_owner"))
        .Append(", ").Append(Literal(check)).Append(')');
    }

    stringBuilder.Append(");\n");
    bool singleRowKey = false;
    if (domainClass.DomainClassKind == DomainClassKind.Row)
    {
      string[] members = [.. domainClass.AttributesEquatableArray.Where(static domainAttribute => domainAttribute.Key).Select(domainAttribute => root + "." + domainAttribute.Name)];
      singleRowKey = members.Length == 1;
      string key = singleRowKey ? members[0] : "new { " + string.Join(", ", members) + " }";
      stringBuilder.Append("    builder.HasKey(").Append(root).Append(" => ").Append(key).Append(");\n");
      if (domainClass.DomainRowForeignKey is DomainRowForeignKey domainRowForeignKey)
      {
        DomainClass principalDomainClass = domainModel.ClassesEquatableArray.First(domainClass => domainClass.Name == domainRowForeignKey.Principal);
        stringBuilder.Append("    builder.HasOne<global::").Append(domainModel.TypeNamespace(principalDomainClass)).Append('.').Append(principalDomainClass.Name).Append(">()\n")
          .Append("      .WithOne()\n")
          .Append("      .HasForeignKey<").Append(entityType).Append(">(").Append(root).Append(" => ").Append(key).Append(")\n")
          .Append("      .IsRequired()\n")
          .Append("      .OnDelete(").Append(EntityFrameworkCore).Append(".DeleteBehavior.").Append(domainRowForeignKey.OnDelete).Append(");\n");
      }
    }
    else
    {
      stringBuilder.Append("    builder.HasKey(").Append(root).Append(" => ").Append(root).Append(".Id);\n");
      stringBuilder.Append("    builder.Property(").Append(root).Append(" => ").Append(root).Append(".Id)\n");
      stringBuilder.Append("      .HasConversion(id => id.Value, value => ").Append(idType).Append(".From(value))\n");
      stringBuilder.Append("      .ValueGeneratedNever();\n");
    }

    foreach (DomainAttribute domainAttribute in domainClass.AttributesEquatableArray)
    {
      if (domainAttribute.IsDerived)
      {
        stringBuilder.Append("    builder.Ignore(").Append(root).Append(" => ").Append(root).Append('.').Append(domainAttribute.Name).Append(");\n");
        continue;
      }

      string facets = Facets(entityType, domainClass, domainAttribute);
      if (singleRowKey && domainAttribute.Key)
      {
        facets += ".ValueGeneratedNever()";
      }

      if (domainAttribute.IsReadOnly || facets.Length > 0)
      {
        stringBuilder.Append("    builder.Property(").Append(root).Append(" => ").Append(root).Append('.').Append(domainAttribute.Name).Append(')')
          .Append(facets).Append(";\n");
      }
    }

    if (domainClass.DomainClassKind is DomainClassKind.AggregateRoot or DomainClassKind.Entity)
    {
      EmitForeignKeys(stringBuilder, domainModel, domainClass, entityType, root);
    }

    foreach (DomainOwnedCollection domainOwnedCollection in ownedCollections)
    {
      DomainClass partDomainClass = domainModel.ClassesEquatableArray.First(candidateDomainClass => candidateDomainClass.Name == domainOwnedCollection.Part);
      if (partDomainClass.DomainClassKind == DomainClassKind.Entity)
      {
        stringBuilder.Append("    builder.HasMany(").Append(root).Append(" => ").Append(root).Append('.').Append(domainOwnedCollection.Role).Append(")\n")
          .Append("      .WithOne()\n")
          .Append("      .HasForeignKey(part => part.").Append(domainClass.Name).Append("Id)\n")
          .Append("      .IsRequired()\n")
          .Append("      .OnDelete(").Append(EntityFrameworkCore).Append(".DeleteBehavior.Cascade)\n")
          .Append("      .HasAnnotation(\"TimeWarp:Composition\", true);\n");
      }
      else
      {
        string partType = "global::" + domainModel.DomainNamespace + "." + partDomainClass.Name;
        string owned = DomainModelEmitter.Identifier(domainOwnedCollection.Role + "Builder");
        stringBuilder.Append("\n    builder.OwnsMany(").Append(root).Append(" => ").Append(root).Append('.').Append(domainOwnedCollection.Role)
          .Append(", ").Append(owned).Append(" =>\n    {\n");
        stringBuilder.Append("      ").Append(owned).Append(".ToTable(").Append(domainOwnedCollection.Role).Append("TableName").Append(tableArguments).Append(");\n");
        stringBuilder.Append("      ").Append(owned).Append(".WithOwner().HasForeignKey(").Append(ownerIdColumn).Append(");\n");
        stringBuilder.Append("      ").Append(owned).Append(".Property<").Append(idType).Append(">(").Append(ownerIdColumn).Append(")\n");
        stringBuilder.Append("        .HasConversion(id => id.Value, value => ").Append(idType).Append(".From(value));\n");
        stringBuilder.Append("      ").Append(owned).Append(".HasKey(").Append(ownerIdColumn);
        bool explicitKey = partDomainClass.AttributesEquatableArray.Any(static domainAttribute => domainAttribute.Key);
        bool IsOwnedKey(DomainAttribute domainAttribute) =>
          !domainAttribute.IsDerived && !domainAttribute.IsOptional && (!explicitKey || domainAttribute.Key);

        foreach (DomainAttribute partDomainAttribute in partDomainClass.AttributesEquatableArray)
        {
          if (!IsOwnedKey(partDomainAttribute))
          {
            continue;
          }

          stringBuilder.Append(", nameof(").Append(partType).Append('.').Append(partDomainAttribute.Name).Append(')');
        }

        stringBuilder.Append(");\n");
        foreach (DomainAttribute partDomainAttribute in partDomainClass.AttributesEquatableArray)
        {
          if (partDomainAttribute.IsDerived)
          {
            stringBuilder.Append("      ").Append(owned).Append(".Ignore(entry => entry.").Append(partDomainAttribute.Name).Append(");\n");
            continue;
          }

          string facets = Facets(partType, partDomainClass, partDomainAttribute);
          if (IsOwnedKey(partDomainAttribute))
          {
            facets += ".ValueGeneratedNever()";
          }

          stringBuilder.Append("      ").Append(owned).Append(".Property(entry => entry.").Append(partDomainAttribute.Name).Append(')').Append(facets).Append(";\n");
        }

        stringBuilder.Append("    });\n");
      }

      stringBuilder.Append("    builder.Navigation(").Append(root).Append(" => ").Append(root).Append('.').Append(domainOwnedCollection.Role).Append(")\n");
      stringBuilder.Append("      .HasField(").Append(Literal(domainOwnedCollection.Field)).Append(")\n");
      stringBuilder.Append("      .UsePropertyAccessMode(").Append(EntityFrameworkCore).Append(".PropertyAccessMode.Field);\n");
    }

    foreach (DomainIndex domainIndex in domainClass.IndexesEquatableArray)
    {
      string[] members = [.. domainIndex.PropertiesEquatableArray.Select(property => root + "." + property)];
      string key = members.Length == 1 ? members[0] : "new { " + string.Join(", ", members) + " }";
      stringBuilder.Append("    builder.HasIndex(").Append(root).Append(" => ").Append(key).Append(')');
      if (domainIndex.Unique)
      {
        stringBuilder.Append(".IsUnique()");
      }

      if (domainIndex.FilterMember is string filterMember)
      {
        stringBuilder.Append(".HasFilter(").Append(filterMember).Append(')');
      }
      else if (domainIndex.Filter is string filter)
      {
        stringBuilder.Append(".HasFilter(").Append(Literal(filter)).Append(')');
      }

      stringBuilder.Append(";\n");
    }

    if (domainClass.DomainClassKind == DomainClassKind.AggregateRoot)
    {
      stringBuilder.Append("\n    builder.Property(").Append(root).Append(" => ").Append(root).Append(".Version)\n");
      stringBuilder.Append("      .UsePropertyAccessMode(").Append(EntityFrameworkCore).Append(".PropertyAccessMode.Property);\n");
    }

    stringBuilder.Append("  }\n}\n");
    return stringBuilder.ToString();
  }

  private static string Facets(string ownerType, DomainClass domainClass, DomainAttribute domainAttribute)
  {
    StringBuilder stringBuilder = new();
    if (domainAttribute.ColumnName is string columnName)
    {
      stringBuilder.Append(".HasColumnName(").Append(Literal(columnName)).Append(')');
    }

    if (domainClass.DomainClassKind == DomainClassKind.Row && domainAttribute.IsTypedId)
    {
      if (domainAttribute.IsOptional)
      {
        stringBuilder.Append(".HasConversion(id => id.HasValue ? id.Value.Value : (global::System.Guid?)null, value => value.HasValue ? ")
          .Append(domainAttribute.TypeName).Append(".From(value.Value) : (").Append(domainAttribute.TypeName).Append("?)null)");
      }
      else
      {
        stringBuilder.Append(".HasConversion(id => id.Value, value => ").Append(domainAttribute.TypeName).Append(".From(value))");
      }
    }

    if (domainAttribute.TypeName == "byte[]")
    {
      stringBuilder.Append(".HasColumnType(\"bytea\")");
      if (domainAttribute.CopyOnGetField is string field)
      {
        stringBuilder.Append(".HasField(").Append(Literal(field)).Append(").UsePropertyAccessMode(").Append(EntityFrameworkCore).Append(".PropertyAccessMode.Field)");
      }
    }

    if (domainAttribute.EnumAsString)
    {
      stringBuilder.Append(".HasConversion<string>()");
    }

    if (DomainModelEmitter.MaxLengthConstant(domainClass, domainAttribute) is string maxLengthConstant)
    {
      stringBuilder.Append(".HasMaxLength(").Append(ownerType).Append('.').Append(maxLengthConstant).Append(')');
    }
    else if (domainAttribute.MaxLength > 0)
    {
      stringBuilder.Append(".HasMaxLength(").Append(domainAttribute.MaxLength.ToString(CultureInfo.InvariantCulture)).Append(')');
    }

    if (domainAttribute.Precision > 0)
    {
      stringBuilder.Append(".HasPrecision(").Append(domainAttribute.Precision.ToString(CultureInfo.InvariantCulture));
      if (domainAttribute.Scale > 0)
      {
        stringBuilder.Append(", ").Append(domainAttribute.Scale.ToString(CultureInfo.InvariantCulture));
      }

      stringBuilder.Append(')');
    }

    if (domainAttribute.DomainJsonbStringList is DomainJsonbStringList domainJsonbStringList)
    {
      stringBuilder.Append(".HasColumnType(\"jsonb\").HasConversion(").Append(domainJsonbStringList.Converter).Append(", ").Append(domainJsonbStringList.Comparer).Append(')');
    }

    if (domainAttribute.DefaultValue is bool value)
    {
      stringBuilder.Append(value ? ".HasDefaultValue(true)" : ".HasDefaultValue(false)");
    }

    if (domainAttribute.DefaultValueSql is string sql)
    {
      stringBuilder.Append(".HasDefaultValueSql(").Append(Literal(sql)).Append(')');
    }

    if (domainAttribute.IsReferenceType && !domainAttribute.IsOptional)
    {
      stringBuilder.Append(".IsRequired()");
    }

    return stringBuilder.ToString();
  }

  private static void EmitForeignKeys(StringBuilder stringBuilder, DomainModel domainModel, DomainClass domainClass, string entityType, string root)
  {
    foreach (DomainRelationship domainRelationship in domainModel.RelationshipsEquatableArray)
    {
      if (domainRelationship.Dependent != domainClass.Name || domainRelationship.PartIsValueObject || domainRelationship.EfDeleteBehavior.Length == 0)
      {
        continue;
      }

      DomainClass principalDomainClass = domainModel.ClassesEquatableArray.First(candidateDomainClass => candidateDomainClass.Name == domainRelationship.Principal);
      string principalType = "global::" + domainModel.TypeNamespace(principalDomainClass) + "." + principalDomainClass.Name;
      stringBuilder.Append("    builder.Property(").Append(root).Append(" => ").Append(root).Append('.').Append(domainRelationship.ForeignKeyName).Append(')');
      if (domainRelationship.ForeignKeyRequired)
      {
        stringBuilder.Append("\n      .HasConversion(id => id.Value, value => ").Append(domainRelationship.ForeignKeyTypeName).Append(".From(value))");
      }
      else
      {
        stringBuilder.Append("\n      .HasConversion(id => id.HasValue ? id.Value.Value : (global::System.Guid?)null, value => value.HasValue ? ")
          .Append(domainRelationship.ForeignKeyTypeName).Append(".From(value.Value) : (").Append(domainRelationship.ForeignKeyTypeName).Append("?)null)");
      }

      stringBuilder.Append(";\n");
      if (domainRelationship.DomainRelationshipKind == DomainRelationshipKind.Composition)
      {
        continue;
      }

      stringBuilder.Append("    builder.HasOne<").Append(principalType).Append(">()\n");
      if (domainRelationship.OneToOne)
      {
        stringBuilder.Append("      .WithOne()\n")
          .Append("      .HasForeignKey<").Append(entityType).Append(">(").Append(root).Append(" => ").Append(root).Append('.').Append(domainRelationship.ForeignKeyName).Append(")\n");
      }
      else
      {
        stringBuilder.Append("      .WithMany()\n")
          .Append("      .HasForeignKey(").Append(root).Append(" => ").Append(root).Append('.').Append(domainRelationship.ForeignKeyName).Append(")\n");
      }

      stringBuilder
        .Append(domainRelationship.ForeignKeyRequired ? "      .IsRequired()\n" : "      .IsRequired(false)\n")
        .Append("      .OnDelete(").Append(EntityFrameworkCore).Append(".DeleteBehavior.").Append(domainRelationship.EfDeleteBehavior).Append(");\n");
    }
  }

  private static string Literal(string value) => SymbolDisplay.FormatLiteral(value, quote: true);
}
