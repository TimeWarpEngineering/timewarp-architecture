#region Purpose
// Maps one class of a TimeWarp domain-profile class model, with its attributes, «Id» and plain
// operations, into a DomainClass for DomainModelReader, and reads stereotype tags.
#endregion

#region Design
// Split from DomainModelReader (file length). The first-cut rules for a class, its attributes and
// its operations live here and are listed in DomainModelReader's Design region; each broken rule
// adds one TWE021 message to the caller's list. A tag is read by its primary-constructor parameter
// name, the name Ramani's reader records, so a renamed tag in DomainProfile must be renamed here
// too: the throwaway-model golden test fails when they disagree.
// A plain operation is allowed. Pre, Post and Guarded stay TWE021: G4 does not carry them, and this
// generator must not invent bodies. Multiplicity follows the attribute rule: 1 is the bound TypeName
// and 0..1 is that type with ?. A multi-valued parameter (upper bound greater than 1) is
// IEnumerable<T> of that type. Ramani's TypeOf rewrite would be IReadOnlyList<T>, and CM009 accepts
// only scalars and model classifiers as TypeName, so a collection is written as the element type
// with multiplicity 0..* (Role's setters take IEnumerable<string>). A return is 1 or 0..1 only: a
// many-valued return has no consumer and no chosen collection type, so it is TWE021, as is any other
// parameter multiplicity (such as 0 or 1..1), rather than a signature that disagrees with the model.
//
// MapClass:
// The class stereotype, its Table and Schema tags, the «Id» type, the stored and derived
// attributes, and the plain operations. Null when the class has no single class stereotype.
//
// MapOperations:
// Bound parameter and return types with their multiplicities. Pre, Post, Guarded, a type that does
// not bind and a multiplicity outside the rule each add one TWE021 and drop that operation.
//
// ParameterType:
// IEnumerable<T> of the bound type when DomainModelReader.IsMany is true, else SingleValuedType.
//
// SingleValuedType:
// The bound type for 1, that type with ? for 0..1, or null for any other multiplicity.
//
// Ours:
// The stereotypes of an element that belong to the TimeWarpDomain profile.
//
// StringTag:
// A string tag's value, or null when it is null or absent.
//
// EnumTag:
// An enum tag's member name, or null.
#endregion

namespace TimeWarp.Architecture.Analyzers;

internal static partial class DomainClassReader
{
  private const string EnumerableType = "global::System.Collections.Generic.IEnumerable";
  private const string RowStereotype = "Row";
  private const string AggregateRootStereotype = "AggregateRoot";
  private const string EntityStereotype = "Entity";
  private const string ValueObjectStereotype = "ValueObject";
  private const string IdStereotype = "Id";
  private const string ColumnStereotype = "Column";
  public const string OwnedStereotype = "Owned";

  public static bool IsValueObject(ClassModelClass classModelClass, string profileTypeName) =>
    Ours(classModelClass.StereotypesEquatableArray, profileTypeName).Any(static classModelStereotype => classModelStereotype.Name == ValueObjectStereotype);

  public static DomainClass? MapClass
  (
    ClassModelClass classModelClass,
    string profileTypeName,
    Dictionary<string, DomainResolvedType> resolvedTypeByName,
    HashSet<string> enumNames,
    HashSet<string> valueObjectNames,
    List<string> errors
  )
  {
    string className = classModelClass.Name;
    List<ClassModelStereotype> classStereotypes =
    [
      .. Ours(classModelClass.StereotypesEquatableArray, profileTypeName)
        .Where(static classModelStereotype => classModelStereotype.Name is AggregateRootStereotype or EntityStereotype or RowStereotype or ValueObjectStereotype)
    ];
    if (classStereotypes.Count != 1)
    {
      errors.Add("class '" + className + "' needs exactly one of «AggregateRoot», «Entity», «Row» or «ValueObject»");
      return null;
    }

    ClassModelStereotype classClassModelStereotype = classStereotypes[0];
    DomainClassKind domainClassKind = classClassModelStereotype.Name switch
    {
      AggregateRootStereotype => DomainClassKind.AggregateRoot,
      RowStereotype => DomainClassKind.Row,
      EntityStereotype => DomainClassKind.Entity,
      _ => DomainClassKind.ValueObject,
    };
    bool isValueObject = domainClassKind == DomainClassKind.ValueObject;
    if (classModelClass.IsAbstract)
    {
      errors.Add("class '" + className + "' is abstract; abstract classes are not generated in the first cut");
    }

    List<DomainOperation> domainOperations = MapOperations(classModelClass, className, resolvedTypeByName, enumNames, errors);

    string? idTypeName = null;
    int idCount = 0;
    List<DomainAttribute> domainAttributes = [];
    foreach (ClassModelAttribute classModelAttribute in classModelClass.AttributesEquatableArray)
    {
      string attributeLabel = "attribute '" + className + "." + classModelAttribute.Name + "'";
      List<ClassModelStereotype> attributeStereotypes = [.. Ours(classModelAttribute.StereotypesEquatableArray, profileTypeName)];
      if (attributeStereotypes.Exists(static classModelStereotype => classModelStereotype.Name == OwnedStereotype))
      {
        errors.Add(attributeLabel + " carries «Owned», which belongs on the whole end of a composition");
      }

      if (attributeStereotypes.Exists(static classModelStereotype => classModelStereotype.Name == IdStereotype))
      {
        if (domainClassKind == DomainClassKind.Row)
        {
          errors.Add(attributeLabel + " belongs to a «Row» and cannot carry «Id»");
          continue;
        }

        idCount++;
        idTypeName = MapId(classModelAttribute, attributeLabel, isValueObject, resolvedTypeByName, errors) ?? idTypeName;
        continue;
      }

      if (MapAttribute(classModelAttribute, attributeLabel, domainClassKind, attributeStereotypes, resolvedTypeByName, enumNames, valueObjectNames, errors) is DomainAttribute domainAttribute)
      {
        domainAttributes.Add(domainAttribute);
      }
    }

    if (domainClassKind == DomainClassKind.Row && !domainAttributes.Exists(static domainAttribute => domainAttribute.Key))
    {
      errors.Add("class '" + className + "' is a «Row» and needs at least one Column(Key: true) attribute");
    }

    if (domainClassKind is DomainClassKind.AggregateRoot or DomainClassKind.Entity && idCount != 1)
    {
      errors.Add("class '" + className + "' is an entity and needs exactly one «Id» attribute (it has " + idCount.ToString(CultureInfo.InvariantCulture) + ")");
    }

    if (isValueObject && !domainAttributes.Exists(static domainAttribute => !domainAttribute.IsDerived && !domainAttribute.IsOptional))
    {
      errors.Add("class '" + className + "' is a «ValueObject» with no required stored attribute; its owned row would have no key");
    }

    DomainRowForeignKey? domainRowForeignKey = null;
    DomainCheckConstraint? domainCheckConstraint = null;
    foreach (ClassModelStereotype classModelStereotype in Ours(classModelClass.StereotypesEquatableArray, profileTypeName))
    {
      if (classModelStereotype.Name == "RowForeignKey")
      {
        string? onDelete = EnumTag(classModelStereotype, "DeleteBehavior");
        if (domainClassKind != DomainClassKind.Row || domainRowForeignKey is not null ||
            StringTag(classModelStereotype, "Principal") is not string principal || onDelete is not ("Cascade" or "Restrict" or "NoAction"))
        {
          errors.Add("class '" + className + "' needs a single «RowForeignKey» on a row with a principal and delete behavior");
          continue;
        }

        domainRowForeignKey = new DomainRowForeignKey(principal, onDelete, BoolTag(classModelStereotype, "UsePrincipalMapping"));
      }
      else if (classModelStereotype.Name == "CheckConstraint")
      {
        if (domainClassKind is not (DomainClassKind.Row or DomainClassKind.AggregateRoot) || domainCheckConstraint is not null ||
            StringTag(classModelStereotype, "Name") is not string name || string.IsNullOrWhiteSpace(name) ||
            StringTag(classModelStereotype, "Sql") is not string sql || string.IsNullOrWhiteSpace(sql))
        {
          errors.Add("class '" + className + "' needs a single «CheckConstraint» with a name and SQL on a row or aggregate root");
          continue;
        }

        domainCheckConstraint = new DomainCheckConstraint(name, sql);
      }
    }

    bool isApplicationRoot = Ours(classModelClass.StereotypesEquatableArray, profileTypeName)
      .Any(static classModelStereotype => classModelStereotype.Name == "ApplicationRoot");
    return new DomainClass
    (
      className,
      domainClassKind,
      isApplicationRoot,
      BoolTag(classClassModelStereotype, "PrivateConstructor"),
      BoolTag(classClassModelStereotype, "UseHolderNamespace"),
      BoolTag(classClassModelStereotype, "StoreOwnedVersion"),
      StringTag(classClassModelStereotype, "Table"),
      StringTag(classClassModelStereotype, "Schema"),
      isValueObject ? null : idTypeName,
      new EquatableArray<DomainAttribute>(domainAttributes),
      MapIndexes(classModelClass, profileTypeName, domainClassKind, domainAttributes, errors),
      domainRowForeignKey,
      domainCheckConstraint,
      new EquatableArray<DomainOperation>(domainOperations)
    );
  }

  private static List<DomainOperation> MapOperations
  (
    ClassModelClass classModelClass,
    string className,
    Dictionary<string, DomainResolvedType> resolvedTypeByName,
    HashSet<string> enumNames,
    List<string> errors
  )
  {
    List<DomainOperation> domainOperations = [];
    foreach (ClassModelOperation classModelOperation in classModelClass.OperationsEquatableArray)
    {
      string operationLabel = "operation '" + className + "." + classModelOperation.Name + "'";
      if (classModelOperation.IsGuarded)
      {
        errors.Add(operationLabel + " is guarded; Pre, Post and Guarded stay out of the domain generators");
      }

      bool hasPre = false;
      bool hasPost = false;
      foreach (ClassModelCondition classModelCondition in classModelOperation.ConditionsEquatableArray)
      {
        if (classModelCondition.ClassModelConditionKind == ClassModelConditionKind.Pre)
        {
          hasPre = true;
        }
        else if (classModelCondition.ClassModelConditionKind == ClassModelConditionKind.Post)
        {
          hasPost = true;
        }
      }

      if (hasPre)
      {
        errors.Add(operationLabel + " declares a Pre; Pre, Post and Guarded stay out of the domain generators");
      }

      if (hasPost)
      {
        errors.Add(operationLabel + " declares a Post; Pre, Post and Guarded stay out of the domain generators");
      }

      if (classModelOperation.IsGuarded || hasPre || hasPost)
      {
        continue;
      }

      List<DomainParameter> domainParameters = [];
      bool bound = true;
      foreach (ClassModelParameter classModelParameter in classModelOperation.ParametersEquatableArray)
      {
        string parameterLabel = "parameter '" + className + "." + classModelOperation.Name + "." + classModelParameter.Name + "'";
        if (BindType(classModelParameter.TypeName, resolvedTypeByName, enumNames) is not string parameterTypeName)
        {
          bound = false;
          errors.Add(parameterLabel + " has type '" + classModelParameter.TypeName + "', which is a model class or does not bind in the model file");
        }
        else if (ParameterType(parameterTypeName, classModelParameter.ClassModelMultiplicity.Text) is string emitTypeName)
        {
          domainParameters.Add(new DomainParameter(classModelParameter.Name, emitTypeName));
        }
        else
        {
          bound = false;
          errors.Add(parameterLabel + " has multiplicity '" + classModelParameter.ClassModelMultiplicity.Text + "'; a parameter is generated only for 1, 0..1 or a many-valued upper bound");
        }
      }

      string? returnTypeName = null;
      if (classModelOperation.ReturnType is string returnType)
      {
        if (BindType(returnType, resolvedTypeByName, enumNames) is not string boundReturnTypeName)
        {
          bound = false;
          errors.Add(operationLabel + " returns '" + returnType + "', which is a model class or does not bind in the model file");
        }
        else if (SingleValuedType(boundReturnTypeName, classModelOperation.ReturnClassModelMultiplicity.Text) is string emitReturnTypeName)
        {
          returnTypeName = emitReturnTypeName;
        }
        else
        {
          bound = false;
          errors.Add(operationLabel + " returns multiplicity '" + classModelOperation.ReturnClassModelMultiplicity.Text + "'; only 1 and 0..1 returns are generated in the first cut");
        }
      }

      if (bound)
      {
        domainOperations.Add(new DomainOperation(classModelOperation.Name, new EquatableArray<DomainParameter>(domainParameters), returnTypeName));
      }
    }

    return domainOperations;
  }

  private static string? ParameterType(string boundTypeName, string multiplicity) =>
    DomainModelReader.IsMany(multiplicity)
      ? EnumerableType + "<" + boundTypeName + ">"
      : SingleValuedType(boundTypeName, multiplicity);

  private static string? SingleValuedType(string boundTypeName, string multiplicity) =>
    multiplicity switch
    {
      "1" => boundTypeName,
      "0..1" => boundTypeName + "?",
      _ => null,
    };

  private static string? BindType
  (
    string typeName,
    Dictionary<string, DomainResolvedType> resolvedTypeByName,
    HashSet<string> enumNames
  )
  {
    if (enumNames.Contains(typeName))
    {
      return typeName;
    }

    return resolvedTypeByName.TryGetValue(typeName, out DomainResolvedType? domainResolvedType)
      ? domainResolvedType.DisplayName
      : null;
  }

  private static string? MapId
  (
    ClassModelAttribute classModelAttribute,
    string attributeLabel,
    bool isValueObject,
    Dictionary<string, DomainResolvedType> resolvedTypeByName,
    List<string> errors
  )
  {
    if (isValueObject)
    {
      errors.Add(attributeLabel + " carries «Id», but a «ValueObject» has no identity");
      return null;
    }

    if (classModelAttribute.Name != "Id" || classModelAttribute.ClassModelMultiplicity.Text != "1" || classModelAttribute.IsDerived)
    {
      errors.Add(attributeLabel + " carries «Id», so it must be named Id, have multiplicity 1 and not be derived (Entity<TId>.Id holds it)");
    }

    if (!resolvedTypeByName.TryGetValue(classModelAttribute.TypeName, out DomainResolvedType? domainResolvedType)
      || domainResolvedType.DisplayName is null
      || !domainResolvedType.IsTypedId)
    {
      errors.Add(attributeLabel + " carries «Id», so its type '" + classModelAttribute.TypeName + "' must be a [TypedId] type the model file can see");
      return null;
    }

    return domainResolvedType.DisplayName;
  }

  public static IEnumerable<ClassModelStereotype> Ours(IEnumerable<ClassModelStereotype> classModelStereotypes, string profileTypeName) =>
    classModelStereotypes.Where(classModelStereotype => classModelStereotype.ProfileTypeName == profileTypeName);

  private static ClassModelTag? Tag(ClassModelStereotype classModelStereotype, string name) =>
    classModelStereotype.TagsEquatableArray.FirstOrDefault(classModelTag => classModelTag.Name == name);

  public static string? StringTag(ClassModelStereotype classModelStereotype, string name) => Tag(classModelStereotype, name)?.Value as string;

  private static int IntTag(ClassModelStereotype classModelStereotype, string name) =>
    Tag(classModelStereotype, name)?.Value is int value ? value : 0;

  private static bool BoolTag(ClassModelStereotype classModelStereotype, string name) =>
    Tag(classModelStereotype, name)?.Value is true;

  public static string? EnumTag(ClassModelStereotype classModelStereotype, string name) =>
    Tag(classModelStereotype, name) is { IsEnum: true, Value: string member } ? member : null;

}
