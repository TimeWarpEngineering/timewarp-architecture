#region Purpose
// Read aggregate indexes and stored attribute facets for the domain and EF generators.
#endregion

#region Design
// Index keys use model property names, never column names or SQL expressions. An index filter
// uses literal SQL or a member of the configuration partial. A jsonb list names members on the configuration partial so the
// domain model has no EF reference. A missing boolean default differs from an explicit false.
#endregion

namespace TimeWarp.Architecture.Analyzers;

internal static partial class DomainClassReader
{
  private static EquatableArray<DomainIndex> MapIndexes
  (
    ClassModelClass classModelClass,
    string profileTypeName,
    DomainClassKind domainClassKind,
    List<DomainAttribute> attributes,
    List<string> errors
  )
  {
    List<DomainIndex> indexes = [];
    foreach (ClassModelStereotype indexClassModelStereotype in Ours(classModelClass.StereotypesEquatableArray, profileTypeName).Where(static classModelStereotype => classModelStereotype.Name == "Index"))
    {
      string[] properties = [.. (StringTag(indexClassModelStereotype, "Properties") ?? "").Split(',').Select(static property => property.Trim())];
      if (domainClassKind is not (DomainClassKind.AggregateRoot or DomainClassKind.Row) || properties.Distinct(StringComparer.Ordinal).Count() != properties.Length ||
          properties.Any(property => (domainClassKind == DomainClassKind.Row || property != "Id") && !attributes.Exists(domainAttribute => domainAttribute.Name == property && !domainAttribute.IsDerived)))
      {
        errors.Add("class '" + classModelClass.Name + "' needs distinct stored aggregate or row properties for «Index»");
        continue;
      }

      string? filter = StringTag(indexClassModelStereotype, "Filter");
      string? filterMember = StringTag(indexClassModelStereotype, "FilterMember");
      if (filterMember is not null && (filter is not null || !SyntaxFacts.IsValidIdentifier(filterMember)))
      {
        errors.Add("class '" + classModelClass.Name + "' needs a valid FilterMember identifier without Filter for «Index»");
        continue;
      }

      indexes.Add(new DomainIndex(new EquatableArray<string>(properties), BoolTag(indexClassModelStereotype, "Unique"), filter, filterMember));
    }

    return new EquatableArray<DomainIndex>(indexes);
  }

  private static DomainAttribute? MapAttribute
  (
    ClassModelAttribute classModelAttribute,
    string attributeLabel,
    DomainClassKind domainClassKind,
    List<ClassModelStereotype> attributeStereotypes,
    Dictionary<string, DomainResolvedType> resolvedTypeByName,
    HashSet<string> enumNames,
    HashSet<string> valueObjectNames,
    List<string> errors
  )
  {
    bool isValueObject = domainClassKind == DomainClassKind.ValueObject;
    bool isTypedId = false;
    bool isOptional = classModelAttribute.ClassModelMultiplicity.Text == "0..1";
    bool isMany = DomainModelReader.IsMany(classModelAttribute.ClassModelMultiplicity.Text);
    ClassModelStereotype? listClassModelStereotype = attributeStereotypes.Find(static classModelStereotype => classModelStereotype.Name == "JsonbStringList");
    resolvedTypeByName.TryGetValue(classModelAttribute.TypeName, out DomainResolvedType? domainResolvedType);
    bool isRecordList = isMany && domainClassKind == DomainClassKind.Entity && listClassModelStereotype is null &&
      (domainResolvedType is { IsRecord: true } || valueObjectNames.Contains(classModelAttribute.TypeName));
    if (!isOptional && classModelAttribute.ClassModelMultiplicity.Text != "1" && !isRecordList && (!isMany || isValueObject || listClassModelStereotype is null))
    {
      errors.Add(attributeLabel + " has multiplicity '" + classModelAttribute.ClassModelMultiplicity.Text + "'; expected 1, 0..1 or a many-valued «JsonbStringList» or a list of records or model value objects on a non-root «Entity»");
      return null;
    }

    string typeName;
    bool isReferenceType;
    bool isEnum = enumNames.Contains(classModelAttribute.TypeName);
    if (isRecordList)
    {
      string elementTypeName = domainResolvedType?.DisplayName ?? classModelAttribute.TypeName;
      typeName = "global::System.Collections.Generic.IReadOnlyList<" + elementTypeName + ">";
      isReferenceType = true;
    }
    else if (isEnum)
    {
      typeName = classModelAttribute.TypeName;
      isReferenceType = false;
    }
    else if (domainResolvedType?.DisplayName is string displayName)
    {
      isTypedId = domainResolvedType.IsTypedId;
      isEnum = domainResolvedType.IsEnum;
      typeName = displayName;
      isReferenceType = domainResolvedType.IsReferenceType;
    }
    else
    {
      errors.Add(attributeLabel + " has type '" + classModelAttribute.TypeName + "', which is a model class or does not bind in the model file; relate classes with a composition");
      return null;
    }

    bool isString = typeName == "string";
    DomainJsonbStringList? domainJsonbStringList = null;
    if (listClassModelStereotype is not null)
    {
      if (!isMany || !isString || classModelAttribute.IsDerived ||
          StringTag(listClassModelStereotype, "Converter") is not string converter || !SyntaxFacts.IsValidIdentifier(converter) ||
          StringTag(listClassModelStereotype, "Comparer") is not string comparer || !SyntaxFacts.IsValidIdentifier(comparer))
      {
        errors.Add(attributeLabel + " needs a stored many-valued string and named converter and comparer for «JsonbStringList»");
        return null;
      }

      domainJsonbStringList = new DomainJsonbStringList(converter, comparer);
      typeName = "global::System.Collections.Generic.IReadOnlyList<string>";
      isString = false;
    }

    ClassModelStereotype? columnClassModelStereotype = attributeStereotypes.Find(static classModelStereotype => classModelStereotype.Name == ColumnStereotype);
    string? columnName = columnClassModelStereotype is null ? null : StringTag(columnClassModelStereotype, "Name");
    int maxLength = columnClassModelStereotype is null ? 0 : IntTag(columnClassModelStereotype, "MaxLength");
    int precision = columnClassModelStereotype is null ? 0 : IntTag(columnClassModelStereotype, "Precision");
    int scale = columnClassModelStereotype is null ? 0 : IntTag(columnClassModelStereotype, "Scale");
    bool nonBlank = columnClassModelStereotype is not null && BoolTag(columnClassModelStereotype, "NonBlank");

    bool? defaultValue = columnClassModelStereotype is null ? null : Tag(columnClassModelStereotype, "DefaultValue")?.Value as bool?;
    string? defaultValueSql = columnClassModelStereotype is null ? null : StringTag(columnClassModelStereotype, "DefaultValueSql");
    if (defaultValue.HasValue && (typeName != "bool" || defaultValueSql is not null))
    {
      errors.Add(attributeLabel + " needs a boolean column without DefaultValueSql for DefaultValue");
    }

    bool enumAsString = columnClassModelStereotype is not null && BoolTag(columnClassModelStereotype, "EnumAsString");
    bool key = columnClassModelStereotype is not null && BoolTag(columnClassModelStereotype, "Key");
    bool omitFromConstructor = columnClassModelStereotype is not null && BoolTag(columnClassModelStereotype, "OmitFromConstructor");
    if (omitFromConstructor && (isValueObject || (!isOptional && (isReferenceType || isMany))))
    {
      errors.Add(attributeLabel + " needs an optional or value-type entity attribute for OmitFromConstructor");
    }

    string? copyOnGetField = columnClassModelStereotype is null ? null : StringTag(columnClassModelStereotype, "CopyOnGetField");
    if (copyOnGetField is not null &&
        (typeName != "byte[]" || isValueObject || omitFromConstructor || !SyntaxFacts.IsValidIdentifier(copyOnGetField) ||
         SyntaxFacts.GetKeywordKind(copyOnGetField) != SyntaxKind.None || copyOnGetField == classModelAttribute.Name))
    {
      errors.Add(attributeLabel + " needs a distinct field name and a stored byte[] constructor parameter on a row or entity for CopyOnGetField");
    }

    bool isReadOnly = attributeStereotypes.Exists(static classModelStereotype => classModelStereotype.Name == "ReadOnly");
    if (isReadOnly && (omitFromConstructor || classModelAttribute.IsDerived || isValueObject))
    {
      errors.Add(attributeLabel + " needs a stored entity attribute included in the constructor for «ReadOnly»");
    }

    if (enumAsString && !isEnum)
    {
      errors.Add(attributeLabel + " needs an enum for EnumAsString");
    }

    if (!isString && (nonBlank || (maxLength > 0 && !enumAsString)))
    {
      errors.Add(attributeLabel + " sets «Column» MaxLength or NonBlank, which apply only to string unless MaxLength limits an EnumAsString column");
    }

    if (maxLength < 0 || precision < 0 || scale < 0 || (scale > 0 && precision == 0))
    {
      errors.Add(attributeLabel + " sets a negative «Column» facet, or Scale without Precision");
    }

    if (classModelAttribute.IsDerived && (columnClassModelStereotype is not null || (!isValueObject && isOptional)))
    {
      errors.Add(attributeLabel + " is derived, so it is not stored: no «Column» or optional entity attribute");
    }

    if (key && ((!isValueObject && domainClassKind != DomainClassKind.Row) || isOptional || isMany))
    {
      errors.Add(attributeLabel + " needs a required «ValueObject» or «Row» scalar attribute for Key");
    }

    return new DomainAttribute
    (
      classModelAttribute.Name,
      typeName,
      isOptional,
      isReferenceType,
      isString,
      isTypedId,
      classModelAttribute.IsDerived,
      isReadOnly,
      columnName,
      maxLength,
      precision,
      scale,
      nonBlank,
      enumAsString,
      key,
      omitFromConstructor,
      copyOnGetField,
      defaultValue,
      defaultValueSql,
      domainJsonbStringList
    );
  }
}
