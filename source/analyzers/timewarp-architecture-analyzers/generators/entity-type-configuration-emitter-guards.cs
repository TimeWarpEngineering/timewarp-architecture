#region Purpose
// Freeze strict ownership guard definitions in EF annotations and expose non-migration provisioning.
#endregion

namespace TimeWarp.Architecture.Analyzers;

internal static partial class EntityTypeConfigurationEmitter
{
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
      guardSqlStringBuilder.Append(CompositionSql(ownerDomainClass.Schema, domainOwnedCollection.Table, domainOwnedCollection.Owner + "Id")).Append(' ');
    }

    foreach (DomainRelationship parentDomainRelationship in domainModel.RelationshipsEquatableArray.Where(static edgeDomainRelationship => edgeDomainRelationship.IsRecursiveParent))
    {
      DomainClass folderDomainClass = domainModel.ClassesEquatableArray.Single(candidateDomainClass => candidateDomainClass.Name == parentDomainRelationship.Part);
      guardSqlStringBuilder.Append(' ').Append(TreeGuardSql(folderDomainClass));
    }

    return guardSqlStringBuilder.ToString();
  }

  private static string CompositionSql(string? schema, string name, string ownerColumn)
  {
    StringBuilder guardSqlStringBuilder = new();
    string table = Qualify(schema, name);
    string function = Qualify(schema, name + "_reject_owner_reparent");
    string trigger = Quote(name + "_owner_immutable");
    string column = Quote(ownerColumn);
    guardSqlStringBuilder.Append("CREATE OR REPLACE FUNCTION ").Append(function)
      .Append("() RETURNS trigger LANGUAGE plpgsql AS $fn$ BEGIN IF NEW.").Append(column)
      .Append(" IS DISTINCT FROM OLD.").Append(column)
      .Append(" THEN RAISE EXCEPTION 'composition owner is immutable' USING ERRCODE = '23514'; END IF; RETURN NEW; END; $fn$; ");
    guardSqlStringBuilder.Append("DROP TRIGGER IF EXISTS ").Append(trigger).Append(" ON ").Append(table).Append("; ");
    guardSqlStringBuilder.Append("CREATE TRIGGER ").Append(trigger)
      .Append(" BEFORE UPDATE OF ").Append(column).Append(" ON ").Append(table)
      .Append(" FOR EACH ROW EXECUTE FUNCTION ").Append(function).Append("();");
    return guardSqlStringBuilder.ToString();
  }

  private static void EmitPolicy(StringBuilder outputStringBuilder, string builder, string column, string sql)
  {
    outputStringBuilder.Append("    ").Append(builder).Append(".HasAnnotation(\"TimeWarp:Ownership:v1\", ")
      .Append(Literal(column + "\n" + sql)).Append(");\n");
  }

  private static string Qualify(string? schema, string name) =>
    schema is null ? Quote(name) : Quote(schema) + "." + Quote(name);

  private static string Quote(string name) => "\"" + name.Replace("\"", "\"\"", StringComparison.Ordinal) + "\"";
}
