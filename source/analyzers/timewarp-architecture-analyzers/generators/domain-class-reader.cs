#region Purpose
// Maps one class of a TimeWarp domain-profile class model, with its attributes and «Id», into a
// DomainClass for DomainModelReader, and reads stereotype tags.
#endregion

#region Design
// Split from DomainModelReader (file length). The first-cut rules for a class and its attributes
// live here and are listed in DomainModelReader's Design region; each broken rule adds one TWE021
// message to the caller's list. A tag is read by its primary-constructor parameter name, the name
// Ramani's reader records, so a renamed tag in DomainProfile must be renamed here too: the
// throwaway-model golden test fails when they disagree.
//
// MapClass:
// The class stereotype, its Table and Schema tags, the «Id» type, and the stored and derived
// attributes. Null when the class has no single class stereotype.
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

    if (classModelClass.OperationsEquatableArray.Length > 0)
    {
      errors.Add("class '" + className + "' declares operations; operations stay hand-written and out of the model (task 580 Q2 (a))");
    }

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
      new EquatableArray<DomainAttribute>(domainAttributes)
    );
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
