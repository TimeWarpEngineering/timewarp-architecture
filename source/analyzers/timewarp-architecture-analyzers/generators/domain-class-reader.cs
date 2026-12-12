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

internal static class DomainClassReader
{
  private const string EnumerableType = "global::System.Collections.Generic.IEnumerable";
  private const string AggregateRootStereotype = "AggregateRoot";
  private const string EntityStereotype = "Entity";
  private const string ValueObjectStereotype = "ValueObject";
  private const string IdStereotype = "Id";
  private const string ColumnStereotype = "Column";
  public const string OwnedStereotype = "Owned";

  public static DomainClass? MapClass
  (
    ClassModelClass classModelClass,
    string profileTypeName,
    Dictionary<string, DomainResolvedType> resolvedTypeByName,
    HashSet<string> enumNames,
    List<string> errors
  )
  {
    string className = classModelClass.Name;
    List<ClassModelStereotype> classStereotypes =
    [
      .. Ours(classModelClass.StereotypesEquatableArray, profileTypeName)
        .Where(static classModelStereotype => classModelStereotype.Name is AggregateRootStereotype or EntityStereotype or ValueObjectStereotype)
    ];
    if (classStereotypes.Count != 1)
    {
      errors.Add("class '" + className + "' needs exactly one of «AggregateRoot», «Entity» or «ValueObject»");
      return null;
    }

    ClassModelStereotype classClassModelStereotype = classStereotypes[0];
    DomainClassKind domainClassKind = classClassModelStereotype.Name switch
    {
      AggregateRootStereotype => DomainClassKind.AggregateRoot,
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
        idCount++;
        idTypeName = MapId(classModelAttribute, attributeLabel, isValueObject, resolvedTypeByName, errors) ?? idTypeName;
        continue;
      }

      if (MapAttribute(classModelAttribute, attributeLabel, isValueObject, attributeStereotypes, resolvedTypeByName, enumNames, errors) is DomainAttribute domainAttribute)
      {
        domainAttributes.Add(domainAttribute);
      }
    }

    if (!isValueObject && idCount != 1)
    {
      errors.Add("class '" + className + "' is an entity and needs exactly one «Id» attribute (it has " + idCount.ToString(CultureInfo.InvariantCulture) + ")");
    }

    if (isValueObject && domainAttributes.Count == 0)
    {
      errors.Add("class '" + className + "' is a «ValueObject» with no stored attribute; its owned row would have no key");
    }

    return new DomainClass
    (
      className,
      domainClassKind,
      StringTag(classClassModelStereotype, "Table"),
      StringTag(classClassModelStereotype, "Schema"),
      isValueObject ? null : idTypeName,
      new EquatableArray<DomainAttribute>(domainAttributes),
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
        if (classModelCondition.Kind == "Pre")
        {
          hasPre = true;
        }
        else if (classModelCondition.Kind == "Post")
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
        else if (ParameterType(parameterTypeName, classModelParameter.Multiplicity) is string emitTypeName)
        {
          domainParameters.Add(new DomainParameter(classModelParameter.Name, emitTypeName));
        }
        else
        {
          bound = false;
          errors.Add(parameterLabel + " has multiplicity '" + classModelParameter.Multiplicity + "'; a parameter is generated only for 1, 0..1 or a many-valued upper bound");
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
        else if (SingleValuedType(boundReturnTypeName, classModelOperation.ReturnMultiplicity) is string emitReturnTypeName)
        {
          returnTypeName = emitReturnTypeName;
        }
        else
        {
          bound = false;
          errors.Add(operationLabel + " returns multiplicity '" + classModelOperation.ReturnMultiplicity + "'; only 1 and 0..1 returns are generated in the first cut");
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

    if (classModelAttribute.Name != "Id" || classModelAttribute.Multiplicity != "1" || classModelAttribute.IsDerived)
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

  private static DomainAttribute? MapAttribute
  (
    ClassModelAttribute classModelAttribute,
    string attributeLabel,
    bool isValueObject,
    List<ClassModelStereotype> attributeStereotypes,
    Dictionary<string, DomainResolvedType> resolvedTypeByName,
    HashSet<string> enumNames,
    List<string> errors
  )
  {
    bool isOptional = classModelAttribute.Multiplicity == "0..1";
    if (!isOptional && classModelAttribute.Multiplicity != "1")
    {
      errors.Add(attributeLabel + " has multiplicity '" + classModelAttribute.Multiplicity + "'; only 1 and 0..1 are generated in the first cut");
      return null;
    }

    string typeName;
    bool isReferenceType;
    if (enumNames.Contains(classModelAttribute.TypeName))
    {
      typeName = classModelAttribute.TypeName;
      isReferenceType = false;
    }
    else if (resolvedTypeByName.TryGetValue(classModelAttribute.TypeName, out DomainResolvedType? domainResolvedType) && domainResolvedType.DisplayName is string displayName)
    {
      typeName = displayName;
      isReferenceType = domainResolvedType.IsReferenceType;
    }
    else
    {
      errors.Add(attributeLabel + " has type '" + classModelAttribute.TypeName + "', which is a model class or does not bind in the model file; relate classes with a composition");
      return null;
    }

    bool isString = typeName == "string";
    ClassModelStereotype? columnClassModelStereotype = attributeStereotypes.Find(static classModelStereotype => classModelStereotype.Name == ColumnStereotype);
    string? columnName = columnClassModelStereotype is null ? null : StringTag(columnClassModelStereotype, "Name");
    int maxLength = columnClassModelStereotype is null ? 0 : IntTag(columnClassModelStereotype, "MaxLength");
    int precision = columnClassModelStereotype is null ? 0 : IntTag(columnClassModelStereotype, "Precision");
    int scale = columnClassModelStereotype is null ? 0 : IntTag(columnClassModelStereotype, "Scale");
    bool nonBlank = columnClassModelStereotype is not null && BoolTag(columnClassModelStereotype, "NonBlank");

    if ((maxLength > 0 || nonBlank) && !isString)
    {
      errors.Add(attributeLabel + " sets «Column» MaxLength or NonBlank, which apply only to string");
    }

    if (maxLength < 0 || precision < 0 || scale < 0 || (scale > 0 && precision == 0))
    {
      errors.Add(attributeLabel + " sets a negative «Column» facet, or Scale without Precision");
    }

    if (classModelAttribute.IsDerived && (columnClassModelStereotype is not null || isValueObject || isOptional))
    {
      errors.Add(attributeLabel + " is derived, so it is not stored: no «Column», not optional, and not on a «ValueObject»");
    }

    if (isValueObject && isOptional)
    {
      errors.Add(attributeLabel + " is optional, but every «ValueObject» attribute is part of its owned row's key");
    }

    return new DomainAttribute
    (
      classModelAttribute.Name,
      typeName,
      isOptional,
      isReferenceType,
      isString,
      classModelAttribute.IsDerived,
      columnName,
      maxLength,
      precision,
      scale,
      nonBlank
    );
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
