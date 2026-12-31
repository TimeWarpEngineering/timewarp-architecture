#region Purpose
// Renders the domain code of one DomainModel: entity and row structural partials, each value object,
// and each enumeration.
#endregion

#region Design
// Task 585, task 580 Decision 3 (3C) and the generated-output sketch. Recursive aggregation generates
// MoveTo to set the exclusive container and parent IDs together after the same validation as
// the constructor. Other operations supply their own bodies.
// Factories, operation bodies, derived members, custom navigation reads and Invariants stay
// hand-written (Q2 (a), Decision 4B), so an entity is a `public sealed partial class` and the
// hand-written partial completes it. A derived attribute and a NavigationRead.Custom navigation are
// partial property declarations here, and a plain operation is a `public partial void Name(...);`
// (or with the bound return type when the model has Returns). DomainParameter.TypeName is already
// the emit type: bound TypeName, with ? for 0..1, or IEnumerable<T> when the parameter is
// many-valued (ReturnTypeName likewise carries ? for 0..1), so a missing hand-written body is a
// compile error. Pre, Post and Guarded never reach this emitter.
// Entity shape (tw-aggregate-pattern, the Role/Profile exemplar): base Entity<TId> (plus
// IAggregateRoot for «AggregateRoot»), one private readonly List<TPart> per owned collection named
// by «Owned» Field, a private constructor with the id then stored attributes in model order except
// those marked OmitFromConstructor, which EF sets through the mapped properties
// (EF Core binds it by parameter name; owned collections are not parameters), and public get /
// private set properties by default. «ReadOnly» attributes are get-only. The «Id» attribute is
// Entity<TId>.Id, so it is a constructor parameter and not a property.
// With «Column» CopyOnGetField, the caller transfers ownership of the array to the constructor,
// which assigns it to the named private readonly field via this.<field>, and the expression-bodied
// getter returns a copy using [..] or ?[..] for an optional array.
// Rows share the property and assignment rules without the entity base or implicit id.
// Value object shape (PermissionGrant): a sealed partial record with get-only properties and a
// public or private constructor that checks stored values: NonBlank → ThrowIfNullOrWhiteSpace; any other
// non-optional reference type → ThrowIfNull; string MaxLength → ThrowIfGreaterThan on Length.
// Optional strings run the blank and length checks only when non-null. Derived properties get
// a public partial getter declaration that the hand-written record implements.
// MaxLength constant naming convention (task 580 Sonnet ballot): by default each attribute with «Column»
// {MaxLength > 0} gets a public const int on its class, which the EF configuration reads, so the
// length is written once. A «ValueObject» with exactly one such attribute names it MaxLength (the
// PermissionGrant.MaxLength shape). Every other case, an entity or a value object with two or
// more, names it <Attribute>MaxLength. MaxLengthConstant is the one place that rule lives; the EF
// emitter calls it. With RowForeignKey.UsePrincipalMapping the row and mapping share the
// principal configuration's Infrastructure namespace. The row exposes no length constants.
// EF uses a literal in HasMaxLength and the principal configuration's SchemaName in ToTable.
// Types are written fully qualified (global::), so the generated file needs no using and means the
// same thing in web-domain and web-infrastructure. A model enumeration is emitted beside the
// classes and named bare. Files carry the auto-generated header comment and #nullable enable.
//
// Emit:
// Adds one source per class and per enumeration of the model.
//
// MaxLengthConstant:
// The constant name for an attribute's MaxLength, or null for an unset length or a UsePrincipalMapping row.
//
// Identifier:
// camelCase of a name, escaped with @ when it is a C# keyword.
//
// AppendOperations:
// One `public partial` method declaration per operation, void when Returns is omitted. Parameter
// types are DomainParameter.TypeName (? and IEnumerable<T> already applied by DomainClassReader).
#endregion

namespace TimeWarp.Architecture.Analyzers;

internal static class DomainModelEmitter
{
  private const string ListType = "global::System.Collections.Generic.List";
  private const string ReadOnlyListType = "global::System.Collections.Generic.IReadOnlyList";

  public static void Emit(SourceProductionContext sourceProductionContext, DomainModel domainModel)
  {
    foreach (DomainClass domainClass in domainModel.ClassesEquatableArray)
    {
      string source = domainClass.DomainClassKind == DomainClassKind.ValueObject
        ? EmitValueObject(domainModel, domainClass)
        : EmitEntity(domainModel, domainClass);
      sourceProductionContext.AddSource(domainModel.TypeNamespace(domainClass) + "." + domainClass.Name + ".g.cs", SourceText.From(source, Encoding.UTF8));
    }

    foreach (DomainEnum domainEnum in domainModel.EnumsEquatableArray)
    {
      sourceProductionContext.AddSource(domainModel.DomainNamespace + "." + domainEnum.Name + ".g.cs", SourceText.From(EmitEnum(domainModel, domainEnum), Encoding.UTF8));
    }

    if (domainModel.Strict)
    {
      sourceProductionContext.AddSource
      (
        domainModel.DomainNamespace + "." + OwnershipTypeName(domainModel.ModelName) + ".g.cs",
        SourceText.From(EmitOwnership(domainModel), Encoding.UTF8)
      );
    }
  }

  private static List<DomainRelationship> ForeignKeys(DomainModel domainModel, DomainClass domainClass) =>
  [
    .. domainModel.RelationshipsEquatableArray.Where(domainRelationship =>
      domainRelationship.Dependent == domainClass.Name && !domainRelationship.PartIsValueObject),
  ];

  private static string ForeignKeyType(DomainRelationship domainRelationship) =>
    domainRelationship.ForeignKeyRequired ? domainRelationship.ForeignKeyTypeName : domainRelationship.ForeignKeyTypeName + "?";

  private static string OwnershipTypeName(string modelName) =>
    modelName.Length == 0 ? "ModelOwnership" : char.ToUpperInvariant(modelName[0]) + modelName[1..] + "Ownership";

  private static string EmitOwnership(DomainModel domainModel)
  {
    StringBuilder stringBuilder = new();
    stringBuilder.Append(Header(domainModel, "ownership"));
    stringBuilder.Append("namespace ").Append(domainModel.DomainNamespace).Append(";\n\n");
    stringBuilder.Append("internal static class ").Append(OwnershipTypeName(domainModel.ModelName)).Append("\n{\n");
    foreach (DomainClass domainClass in domainModel.ClassesEquatableArray)
    {
      DomainRelationship? ownershipDomainRelationship = null;
      foreach (DomainRelationship domainRelationship in domainModel.RelationshipsEquatableArray)
      {
        if (domainRelationship.DomainRelationshipKind != DomainRelationshipKind.Association && !domainRelationship.IsRecursiveParent && domainRelationship.Part == domainClass.Name)
        {
          ownershipDomainRelationship = domainRelationship;
          break;
        }
      }

      string classification = domainClass.IsApplicationRoot
        ? "ApplicationRoot"
        : ownershipDomainRelationship is null
          ? "Unreachable"
          : ownershipDomainRelationship.DomainRelationshipKind.ToString();
      string owner = ownershipDomainRelationship is null ? "" : ownershipDomainRelationship.Whole;
      if (ownershipDomainRelationship?.IsOwnerAlternative == true)
      {
        classification = "RecursiveAggregation";
        owner += " or " + domainClass.Name;
      }

      string policy = ownershipDomainRelationship is null ? "" : ownershipDomainRelationship.MatrixBehavior;
      string efBehavior = ownershipDomainRelationship is null ? "" : ownershipDomainRelationship.EfDeleteBehavior;
      string origin = domainClass.IsApplicationRoot
        ? DomainPolicyOrigin.Explicit.ToString()
        : ownershipDomainRelationship is null
          ? DomainPolicyOrigin.Legacy.ToString()
          : ownershipDomainRelationship.DomainPolicyOrigin.ToString();
      stringBuilder.Append("  public const string ").Append(domainClass.Name).Append("Classification = ").Append(Literal(classification)).Append(";\n");
      stringBuilder.Append("  public const string ").Append(domainClass.Name).Append("Owner = ").Append(Literal(owner)).Append(";\n");
      stringBuilder.Append("  public const string ").Append(domainClass.Name).Append("Policy = ").Append(Literal(policy)).Append(";\n");
      stringBuilder.Append("  public const string ").Append(domainClass.Name).Append("Ef = ").Append(Literal(efBehavior)).Append(";\n");
      stringBuilder.Append("  public const string ").Append(domainClass.Name).Append("Origin = ").Append(Literal(origin)).Append(";\n");
    }

    foreach (DomainRelationship domainRelationship in domainModel.RelationshipsEquatableArray)
    {
      if (domainRelationship.DomainRelationshipKind != DomainRelationshipKind.Association)
      {
        continue;
      }

      string prefix = domainRelationship.Dependent + domainRelationship.Principal;
      stringBuilder.Append("  public const string ").Append(prefix).Append("ForeignKey = ").Append(Literal(domainRelationship.ForeignKeyName)).Append(";\n");
      stringBuilder.Append("  public const string ").Append(prefix).Append("Policy = ").Append(Literal(domainRelationship.MatrixBehavior)).Append(";\n");
      stringBuilder.Append("  public const string ").Append(prefix).Append("Ef = ").Append(Literal(domainRelationship.EfDeleteBehavior)).Append(";\n");
      stringBuilder.Append("  public const string ").Append(prefix).Append("Origin = ").Append(Literal(domainRelationship.DomainPolicyOrigin.ToString())).Append(";\n");
    }

    stringBuilder.Append("}\n");
    return stringBuilder.ToString();
  }

  private static string Literal(string value) => SyntaxFactory.Literal(value).ToFullString();

  public static string? MaxLengthConstant(DomainClass domainClass, DomainAttribute domainAttribute)
  {
    if (domainAttribute.MaxLength <= 0 || domainClass.DomainRowForeignKey?.UsePrincipalMapping == true)
    {
      return null;
    }

    int withMaxLength = domainClass.AttributesEquatableArray.Count(static domainAttribute => domainAttribute.MaxLength > 0);
    return domainClass.DomainClassKind == DomainClassKind.ValueObject && withMaxLength == 1
      ? "MaxLength"
      : domainAttribute.Name + "MaxLength";
  }

  public static string Identifier(string name)
  {
    string camel = char.ToLowerInvariant(name[0]) + name[1..];
    return SyntaxFacts.GetKeywordKind(camel) == SyntaxKind.None && SyntaxFacts.GetContextualKeywordKind(camel) == SyntaxKind.None
      ? camel
      : "@" + camel;
  }

  public static string Header(DomainModel domainModel, string element) =>
    "// <auto-generated/>\n// Generated from class model '" + domainModel.ModelName + "', " + element + ".\n#nullable enable\n\n";

  private static string EmitEntity(DomainModel domainModel, DomainClass domainClass)
  {
    bool isRoot = domainClass.DomainClassKind == DomainClassKind.AggregateRoot;
    List<DomainOwnedCollection> ownedCollections = [.. domainModel.OwnedCollectionsEquatableArray.Where(domainOwnedCollection => domainOwnedCollection.Owner == domainClass.Name)];
    List<DomainAttribute> storedAttributes = [.. domainClass.AttributesEquatableArray.Where(static domainAttribute => !domainAttribute.IsDerived)];
    List<DomainAttribute> constructorAttributes = [.. storedAttributes.Where(static domainAttribute => !domainAttribute.OmitFromConstructor)];
    List<DomainRelationship> foreignKeys = ForeignKeys(domainModel, domainClass);
    StringBuilder stringBuilder = new();
    stringBuilder.Append(Header(domainModel, "«" + domainClass.DomainClassKind + "» " + domainClass.Name));
    if (domainClass.ExportKey)
    {
      string key = CrossModelReferences.ExportName(domainModel.ModelName, domainClass.Name, "Id");
      stringBuilder.Append("[assembly: global::System.Reflection.AssemblyMetadata(")
        .Append(SymbolDisplay.FormatLiteral(key, true)).Append(", ")
        .Append(SymbolDisplay.FormatLiteral(domainClass.IdTypeName!, true)).Append(")]\n\n");
    }

    stringBuilder.Append("namespace ").Append(domainModel.TypeNamespace(domainClass)).Append(";\n\n");
    if (domainClass.DomainClassKind == DomainClassKind.Row && domainModel.EnumsEquatableArray.Count > 0)
    {
      stringBuilder.Append("using global::").Append(domainModel.DomainNamespace).Append(";\n\n");
    }

    stringBuilder.Append("public sealed partial class ").Append(domainClass.Name);
    if (domainClass.IdTypeName is string idType)
    {
      stringBuilder.Append(" : global::TimeWarp.Foundation.Entities.Entity<").Append(idType).Append('>');
    }

    if (isRoot)
    {
      stringBuilder.Append(", global::TimeWarp.Foundation.Entities.IAggregateRoot");
    }

    stringBuilder.Append("\n{\n");
    AppendMaxLengthConstants(stringBuilder, domainClass);
    foreach (DomainOwnedCollection domainOwnedCollection in ownedCollections)
    {
      stringBuilder.Append("  private readonly ").Append(ListType).Append('<').Append(domainOwnedCollection.Part).Append("> ")
        .Append(domainOwnedCollection.Field).Append(" = [];\n");
    }

    if (ownedCollections.Count > 0)
    {
      stringBuilder.Append('\n');
    }

    foreach (DomainAttribute domainAttribute in constructorAttributes)
    {
      if (domainAttribute.CopyOnGetField is string field)
      {
        stringBuilder.Append("  private readonly ").Append(PropertyType(domainAttribute)).Append(' ').Append(field).Append(";\n");
      }
    }

    List<string> parameters = [];
    if (domainClass.IdTypeName is string identity)
    {
      parameters.Add(identity + " id");
    }

    foreach (DomainRelationship domainRelationship in foreignKeys)
    {
      parameters.Add(ForeignKeyType(domainRelationship) + " " + Identifier(domainRelationship.ForeignKeyName));
    }

    parameters.AddRange(constructorAttributes.Select(static domainAttribute => PropertyType(domainAttribute) + " " + Identifier(domainAttribute.Name)));
    if (domainClass.StoreOwnedVersion)
    {
      parameters.Add("long version");
    }

    stringBuilder.Append("  private ").Append(domainClass.Name).Append("\n  (\n    ").Append(string.Join(",\n    ", parameters));
    stringBuilder.Append("\n  )");
    if (domainClass.IdTypeName is not null)
    {
      stringBuilder.Append(domainClass.StoreOwnedVersion ? " : base(id, version)" : " : base(id)");
    }

    stringBuilder.Append("\n  {\n");
    DomainRelationship? containerDomainRelationship = foreignKeys.Find(static edgeDomainRelationship => edgeDomainRelationship.IsOwnerAlternative && !edgeDomainRelationship.IsRecursiveParent);
    if (containerDomainRelationship is not null)
    {
      stringBuilder.Append("    MoveTo(").Append(Identifier(containerDomainRelationship.ForeignKeyName)).Append(", parentId);\n");
    }

    foreach (DomainRelationship domainRelationship in foreignKeys.Where(static edgeDomainRelationship => !edgeDomainRelationship.IsOwnerAlternative))
    {
      stringBuilder.Append("    ").Append(domainRelationship.ForeignKeyName).Append(" = ").Append(Identifier(domainRelationship.ForeignKeyName)).Append(";\n");
    }

    foreach (DomainAttribute domainAttribute in constructorAttributes)
    {
      string target = domainAttribute.CopyOnGetField is string field ? "this." + field : domainAttribute.Name;
      stringBuilder.Append("    ").Append(target).Append(" = ").Append(Identifier(domainAttribute.Name)).Append(";\n");
    }

    stringBuilder.Append("  }\n");
    foreach (DomainRelationship domainRelationship in foreignKeys)
    {
      stringBuilder.Append('\n');
      stringBuilder.Append("  public ").Append(ForeignKeyType(domainRelationship)).Append(' ').Append(domainRelationship.ForeignKeyName)
        .Append(" { get; private set; }\n");
    }

    if (containerDomainRelationship is not null)
    {
      stringBuilder.AppendLine(global::System.Globalization.CultureInfo.InvariantCulture, $$"""

          public void MoveTo({{ForeignKeyType(containerDomainRelationship)}} containerId, {{domainClass.IdTypeName}}? parentId)
          {
            if (containerId.HasValue == parentId.HasValue || containerId?.IsEmpty == true ||
                parentId?.IsEmpty == true || parentId == Id)
            {
              throw new global::System.ArgumentException("Supply one nonempty container or a different parent.");
            }

            {{containerDomainRelationship.ForeignKeyName}} = containerId;
            ParentId = parentId;
          }
        """);
    }

    foreach (DomainAttribute domainAttribute in domainClass.AttributesEquatableArray)
    {
      stringBuilder.Append('\n');
      stringBuilder.Append(domainAttribute.IsDerived ? "  public partial " : "  public ")
        .Append(PropertyType(domainAttribute)).Append(' ').Append(domainAttribute.Name);
      if (domainAttribute.CopyOnGetField is string field)
      {
        stringBuilder.Append(" => ").Append(field).Append(domainAttribute.IsOptional ? "?[..];\n" : "[..];\n");
      }
      else
      {
        stringBuilder.Append(domainAttribute.IsDerived || domainAttribute.IsReadOnly ? " { get; }\n" : " { get; private set; }\n");
      }
    }

    foreach (DomainOwnedCollection domainOwnedCollection in ownedCollections)
    {
      string navigationType = ReadOnlyListType + "<" + domainOwnedCollection.Part + ">";
      stringBuilder.Append('\n');
      if (domainOwnedCollection.IsCustomRead)
      {
        stringBuilder.Append("  public partial ").Append(navigationType).Append(' ').Append(domainOwnedCollection.Role).Append(" { get; }\n");
      }
      else
      {
        stringBuilder.Append("  public ").Append(navigationType).Append(' ').Append(domainOwnedCollection.Role)
          .Append(" => ").Append(domainOwnedCollection.Field);
        if (domainModel.ClassesEquatableArray.Any(partDomainClass => partDomainClass.Name == domainOwnedCollection.Part && partDomainClass.DomainClassKind == DomainClassKind.Entity))
        {
          stringBuilder.Append(".AsReadOnly()");
        }

        stringBuilder.Append(";\n");
      }
    }

    AppendOperations(stringBuilder, domainClass);
    stringBuilder.Append("}\n");
    return stringBuilder.ToString();
  }

  private static string EmitValueObject(DomainModel domainModel, DomainClass domainClass)
  {
    StringBuilder stringBuilder = new();
    stringBuilder.Append(Header(domainModel, "«ValueObject» " + domainClass.Name));
    stringBuilder.Append("namespace ").Append(domainModel.DomainNamespace).Append(";\n\n");
    stringBuilder.Append("public sealed partial record ").Append(domainClass.Name).Append("\n{\n");
    AppendMaxLengthConstants(stringBuilder, domainClass);
    List<DomainAttribute> storedAttributes = [.. domainClass.AttributesEquatableArray.Where(static domainAttribute => !domainAttribute.IsDerived)];
    stringBuilder.Append(domainClass.PrivateConstructor ? "  private " : "  public ").Append(domainClass.Name).Append('(');
    stringBuilder.Append(string.Join(", ", storedAttributes.Select(static domainAttribute => PropertyType(domainAttribute) + " " + Identifier(domainAttribute.Name))));
    stringBuilder.Append(")\n  {\n");
    foreach (DomainAttribute domainAttribute in storedAttributes)
    {
      string parameter = Identifier(domainAttribute.Name);
      bool guardNull = domainAttribute.IsOptional && domainAttribute.IsString && (domainAttribute.NonBlank || domainAttribute.MaxLength > 0);
      string indent = guardNull ? "      " : "    ";
      if (guardNull)
      {
        stringBuilder.Append("    if (").Append(parameter).Append(" is not null)\n    {\n");
      }

      if (domainAttribute.NonBlank)
      {
        stringBuilder.Append(indent).Append("global::System.ArgumentException.ThrowIfNullOrWhiteSpace(").Append(parameter).Append(");\n");
      }
      else if (domainAttribute.IsReferenceType && !domainAttribute.IsOptional)
      {
        stringBuilder.Append(indent).Append("global::System.ArgumentNullException.ThrowIfNull(").Append(parameter).Append(");\n");
      }

      if (domainAttribute.IsString && MaxLengthConstant(domainClass, domainAttribute) is string maxLengthConstant)
      {
        stringBuilder.Append(indent).Append("global::System.ArgumentOutOfRangeException.ThrowIfGreaterThan(").Append(parameter).Append(".Length, ")
          .Append(maxLengthConstant).Append(", nameof(").Append(parameter).Append("));\n");
      }

      if (guardNull)
      {
        stringBuilder.Append("    }\n");
      }
    }

    foreach (DomainAttribute domainAttribute in storedAttributes)
    {
      stringBuilder.Append("    ").Append(domainAttribute.Name).Append(" = ").Append(Identifier(domainAttribute.Name)).Append(";\n");
    }

    stringBuilder.Append("  }\n");
    foreach (DomainAttribute domainAttribute in domainClass.AttributesEquatableArray)
    {
      stringBuilder.Append(domainAttribute.IsDerived ? "\n  public partial " : "\n  public ").Append(PropertyType(domainAttribute)).Append(' ').Append(domainAttribute.Name).Append(" { get; }\n");
    }

    AppendOperations(stringBuilder, domainClass);
    stringBuilder.Append("}\n");
    return stringBuilder.ToString();
  }

  private static string EmitEnum(DomainModel domainModel, DomainEnum domainEnum)
  {
    StringBuilder stringBuilder = new();
    stringBuilder.Append(Header(domainModel, "enumeration " + domainEnum.Name));
    stringBuilder.Append("namespace ").Append(domainModel.DomainNamespace).Append(";\n\n");
    stringBuilder.Append("public enum ").Append(domainEnum.Name).Append("\n{\n");
    foreach (string literal in domainEnum.LiteralsEquatableArray)
    {
      stringBuilder.Append("  ").Append(literal).Append(",\n");
    }

    stringBuilder.Append("}\n");
    return stringBuilder.ToString();
  }

  private static void AppendMaxLengthConstants(StringBuilder stringBuilder, DomainClass domainClass)
  {
    bool any = false;
    foreach (DomainAttribute domainAttribute in domainClass.AttributesEquatableArray)
    {
      if (MaxLengthConstant(domainClass, domainAttribute) is string maxLengthConstant)
      {
        stringBuilder.Append("  public const int ").Append(maxLengthConstant).Append(" = ")
          .Append(domainAttribute.MaxLength.ToString(CultureInfo.InvariantCulture)).Append(";\n");
        any = true;
      }
    }

    if (any)
    {
      stringBuilder.Append('\n');
    }
  }

  private static void AppendOperations(StringBuilder stringBuilder, DomainClass domainClass)
  {
    foreach (DomainOperation domainOperation in domainClass.OperationsEquatableArray)
    {
      stringBuilder.Append('\n');
      stringBuilder.Append("  public partial ").Append(domainOperation.ReturnTypeName ?? "void").Append(' ').Append(domainOperation.Name).Append('(');
      stringBuilder.Append(string.Join(", ", domainOperation.ParametersEquatableArray.Select(static domainParameter => domainParameter.TypeName + " " + Identifier(domainParameter.Name))));
      stringBuilder.Append(");\n");
    }
  }

  private static string PropertyType(DomainAttribute domainAttribute) =>
    domainAttribute.IsOptional ? domainAttribute.TypeName + "?" : domainAttribute.TypeName;
}
