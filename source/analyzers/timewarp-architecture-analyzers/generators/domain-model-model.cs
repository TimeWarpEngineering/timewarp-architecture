#region Purpose
// Equatable typed view of one Ramani class model that applies the TimeWarp domain profile: the input
// of DomainModelSourceGenerator and EntityTypeConfigurationSourceGenerator.
#endregion

#region Design
// DomainModelReader maps Ramani's ClassModelModel into these records, so the emitters read profile
// tags as typed fields and never look up a tag by name. Every record is equatable over
// EquatableArray, so the incremental pipeline reruns an emitter only when a model changes.
//
// DomainResolvedType:
// One attribute type name as the model file's semantic model binds it at the Build() call.
// DisplayName is fully qualified (null when the name does not bind). IsTypedId is true for a type
// carrying [TypedId] (matched by simple name, as TypedIdSourceGenerator does).
// ExportedKeysEquatableArray holds the assembly metadata keys matching this exact type.
//
// DomainModelExtraction:
// Ramani's extraction of one chain plus the resolved attribute types of that chain.
//
// DomainClassKind:
// The class stereotype: «AggregateRoot», «Entity» (a non-root entity), «Row» or «ValueObject».
//
// DomainAttribute:
// One non-identity attribute with its «Column» facets. TypeName is fully qualified, or the bare
// name of a model enumeration (emitted into the same namespace). MaxLength, Precision and Scale
// are 0 when not set.
//
// DomainOwnedCollection:
// One composition from an entity to a value-object part: the «Owned» tags with their defaults
// applied (Table, Field) and whether the navigation body is hand-written (IsCustomRead).
//
// DomainParameter:
// One operation parameter. TypeName is the C# type to emit: the bound fully qualified name (or a
// model enumeration's bare name) for multiplicity 1, that type with ? for 0..1, or IEnumerable<T>
// of that type when the upper bound is greater than 1. Ramani's TypeOf rewrite would be IReadOnlyList<T>;
// Role's setters take IEnumerable<string>, and CM009 accepts only scalars and model classifiers as
// TypeName, so a collection is the element type plus multiplicity.
//
// DomainOperation:
// One operation. ReturnTypeName is null when the model omits Returns (emitted as void), and ends in
// ? for a 0..1 return. Pre, Post and Guarded never reach this record: DomainClassReader refuses
// them as TWE021.
//
// DomainReference:
// A stored Property bound by Role to Model.Class.Key. CascadeTarget names the fully qualified
// local aggregate for CascadeWhileLinked and is null for a logical reference.
//
// DomainClass:
// One class. IdTypeName is the fully qualified «Id» type for an entity and null for a value object or row.
// ExportKey publishes the typed identity in assembly metadata. ReferencesEquatableArray holds
// the resolved cross-model ends declared on this class.
//
// DomainEnum:
// One model enumeration and its literals.
//
// DomainModel:
// One model with its generated namespaces: the holder's namespace plus an optional ".Domain" for the aggregate,
// value objects and enums, and plus ".Infrastructure" for the EF configuration. Rows use the holder namespace for both.
//
// DomainRelationship:
// One resolved composition, aggregation or plain association. MatrixBehavior is the matrix name.
// EfDeleteBehavior is the EF enum the mapping emitter writes, or empty when a value-object
// composition cascades by the EF ownership convention (Origin Convention). Dependent is the type
// that holds the foreign key. OneToOne is true when both ends of an association are single-valued,
// so the mapping emitter writes WithOne and the foreign key is unique. Task 724.
//
// DomainModelDiagnostic:
// One TWE021 or TWE022 message and where to report it. DiagnosticId selects the descriptor.
//
// DomainModelReadResult:
// Every usable model of a compilation, and the diagnostics for the models that are not usable.
#endregion

namespace TimeWarp.Architecture.Analyzers;

internal sealed record DomainResolvedType(string ModelTypeName, string? DisplayName, bool IsReferenceType, bool IsTypedId, bool IsEnum, bool IsRecord)
{
  public EquatableArray<string> ExportedKeysEquatableArray { get; init; }
}

internal sealed record DomainReference(string Model, string Class, string Role, string Key, string Property, string? CascadeTarget);

internal sealed record DomainModelExtraction(ClassModelExtraction ClassModelExtraction, EquatableArray<DomainResolvedType> ResolvedTypesEquatableArray);

internal enum DomainClassKind
{
  AggregateRoot,

  Entity,

  Row,

  ValueObject,
}

internal sealed record DomainAttribute
(
  string Name,
  string TypeName,
  bool IsOptional,
  bool IsReferenceType,
  bool IsString,
  bool IsTypedId,
  bool IsDerived,
  bool IsReadOnly,
  string? ColumnName,
  int MaxLength,
  int Precision,
  int Scale,
  bool NonBlank,
  bool EnumAsString,
  bool Key,
  bool OmitFromConstructor,
  string? CopyOnGetField,
  bool? DefaultValue,
  string? DefaultValueSql,
  DomainJsonbStringList? DomainJsonbStringList
);

internal sealed record DomainJsonbStringList(string Converter, string Comparer);

internal sealed record DomainIndex(EquatableArray<string> PropertiesEquatableArray, bool Unique, string? Filter, string? FilterMember);

internal sealed record DomainOwnedCollection(string Owner, string Role, string Part, string Table, string Field, bool IsCustomRead);

internal sealed record DomainParameter(string Name, string TypeName);

internal sealed record DomainOperation
(
  string Name,
  EquatableArray<DomainParameter> ParametersEquatableArray,
  string? ReturnTypeName
);

internal sealed record DomainRowForeignKey(string Principal, string OnDelete, bool UsePrincipalMapping);

internal sealed record DomainCheckConstraint(string Name, string Sql);

internal enum DomainRelationshipKind
{
  Composition,

  Aggregation,

  Association,
}

internal enum DomainPolicyOrigin
{
  Default,

  Explicit,

  Convention,

  Legacy,
}

internal sealed record DomainRelationship
(
  DomainRelationshipKind DomainRelationshipKind,
  string Whole,
  string WholeRole,
  string Part,
  string PartRole,
  string Dependent,
  string Principal,
  string ForeignKeyName,
  string ForeignKeyTypeName,
  bool ForeignKeyRequired,
  string MatrixBehavior,
  string EfDeleteBehavior,
  DomainPolicyOrigin DomainPolicyOrigin,
  bool PartIsValueObject,
  bool OneToOne
)
{
  public bool IsOwnerAlternative => DomainRelationshipKind == DomainRelationshipKind.Aggregation && !ForeignKeyRequired;

  public bool IsRecursiveParent => IsOwnerAlternative && Whole == Part;
}

internal sealed record DomainClass
(
  string Name,
  DomainClassKind DomainClassKind,
  bool IsApplicationRoot,
  bool PrivateConstructor,
  bool UseHolderNamespace,
  bool StoreOwnedVersion,
  string? Table,
  string? Schema,
  string? IdTypeName,
  EquatableArray<DomainAttribute> AttributesEquatableArray,
  EquatableArray<DomainIndex> IndexesEquatableArray,
  DomainRowForeignKey? DomainRowForeignKey,
  DomainCheckConstraint? DomainCheckConstraint,
  EquatableArray<DomainOperation> OperationsEquatableArray
)
{
  public bool ExportKey { get; init; }
  public EquatableArray<DomainReference> ReferencesEquatableArray { get; init; }
}

internal sealed record DomainEnum(string Name, EquatableArray<string> LiteralsEquatableArray);

internal sealed record DomainModel
(
  string ModelName,
  string HolderNamespace,
  EquatableArray<DomainClass> ClassesEquatableArray,
  EquatableArray<DomainEnum> EnumsEquatableArray,
  EquatableArray<DomainOwnedCollection> OwnedCollectionsEquatableArray,
  EquatableArray<DomainRelationship> RelationshipsEquatableArray,
  bool Strict
)
{
  public string DomainNamespace => ClassesEquatableArray.Any(static domainClass => domainClass.UseHolderNamespace)
    ? HolderNamespace
    : HolderNamespace + ".Domain";

  public string TypeNamespace(DomainClass domainClass) =>
    domainClass.DomainClassKind == DomainClassKind.Row ? ConfigurationNamespace(domainClass) : DomainNamespace;

  public string ConfigurationNamespace(DomainClass domainClass) =>
    domainClass.DomainClassKind == DomainClassKind.Row && domainClass.DomainRowForeignKey?.UsePrincipalMapping != true
      ? HolderNamespace
      : HolderNamespace + ".Infrastructure";
}

internal sealed record DomainModelDiagnostic(string DiagnosticId, string Message, string FilePath, TextSpan TextSpan, LinePositionSpan LinePositionSpan)
{
  public Location ToLocation() => Location.Create(FilePath, TextSpan, LinePositionSpan);
}

internal sealed record DomainModelReadResult(EquatableArray<DomainModel> ModelsEquatableArray, EquatableArray<DomainModelDiagnostic> DiagnosticsEquatableArray);
