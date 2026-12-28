#region Purpose
// Reads the Ramani class models of a compilation into DomainModel records for the domain and EF
// mapping generators, and refuses (TWE021) a shape the TimeWarp domain profile does not generate.
#endregion

#region Design
// Task 585, task 580 Decision 2 (2B + 2E, record emission (a)). The chain is read by Ramani's own
// reader (TimeWarp.Ramani.Classes.Generators.Sources): ClassModelChainLocator.Extract per chain,
// then ClassModelResolver.Resolve over the compilation, which keeps one chain per containing type
// and drops a model that has a Ramani error. Ramani's generator reports the CM diagnostics, so this
// reader reports none of them; a model Ramani rejects is skipped.
// A model is this reader's when it applies the profile whose UML name is "TimeWarpDomain". Matching
// the name, not the namespace, keeps a generated app with a renamed root namespace working. A
// stereotype counts only when its profile type is that profile, so another profile's «Column» is
// ignored. A domain-profile model whose records are on is refused: Ramani would emit records and
// the domain generator would not, which is never what the author meant.
// Attribute types are strings in the model. Extract binds each one speculatively at the Build()
// call, so the name means what it means in the model file (its usings, its namespace), and the
// emitters write the fully qualified name. A model enumeration's name is not bound: the domain
// generator emits the enum into the model's domain namespace (DomainNamespace), imported by rows.
// The binding runs in the transform, per chain, so a later step never needs the Compilation.
// First cut (task 585, operations in task 596): one class stereotype per class, no abstract class,
// no generalization, plain operations only (Pre, Post and Guarded stay TWE021; G4 does not carry
// them), operation parameters and returns of multiplicity 1 or 0..1 (T?), a many-valued operation
// parameter as IEnumerable<T> of the bound type (not Ramani's TypeOf IReadOnlyList<T>; a many-valued
// return is refused), single-valued attributes, jsonb string lists or record and model
// value-object lists on non-root entities, exactly one «Id» named Id of a [TypedId] type on
// each entity, rows with explicit keys and no «Id», value objects with single-valued stored attributes only, and compositions from an
// entity to a value-object part with a navigable whole end, a non-navigable part end and a
// many-valued whole role. Anything else is TWE021 with the rule it breaks, so the author learns
// what the generators cannot express rather than getting partial output.
// Defaults: «Owned» Table is the part class name and Field is the role plus "List" (task 580 sketch).
// Two models in one compilation are both read: ClassModelResolver keys chains by containing type,
// so two holder types never collide. The same class name in the same generated namespace from two
// models is TWE021 on the later model.
//
// Extract:
// Ramani's extraction of one chain plus the bound attribute and operation types (only for a
// domain-profile model).
//
// Read:
// Resolves every extraction and maps each domain-profile model, collecting TWE021 messages.
//
// IsEnabled:
// True when the build property names this generator's layer (EnableDomainModelGeneration or
// EnableEntityTypeConfigurationGeneration) as true.
//
// IsMany:
// True when the multiplicity's upper bound is greater than 1 (including *). Shared by owned
// collections and operation parameters.
#endregion

namespace TimeWarp.Architecture.Analyzers;

internal static class DomainModelReader
{
  public const string ProfileName = "TimeWarpDomain";

  public static bool IsEnabled(AnalyzerConfigOptions analyzerConfigOptions, string property) =>
    analyzerConfigOptions.TryGetValue("build_property." + property, out string? value)
    && string.Equals(value?.Trim(), "true", StringComparison.OrdinalIgnoreCase);

  public static DomainModelExtraction? Extract(GeneratorSyntaxContext generatorSyntaxContext, CancellationToken cancellationToken)
  {
    ClassModelExtraction? classModelExtraction = ClassModelChainLocator.Extract(generatorSyntaxContext, cancellationToken);
    if (classModelExtraction is null)
    {
      return null;
    }

    List<DomainResolvedType> resolvedTypesEquatableArray = [];
    if (classModelExtraction.ClassModelModel is ClassModelModel classModelModel && DomainProfile(classModelModel) is not null)
    {
      HashSet<string> modelNames = ModelNames(classModelModel);
      HashSet<string> seen = new(StringComparer.Ordinal);
      foreach (ClassModelClass classModelClass in classModelModel.ClassesEquatableArray)
      {
        foreach (ClassModelAttribute classModelAttribute in classModelClass.AttributesEquatableArray)
        {
          BindSeen(classModelAttribute.TypeName, modelNames, seen, resolvedTypesEquatableArray, generatorSyntaxContext, cancellationToken);
        }

        foreach (ClassModelOperation classModelOperation in classModelClass.OperationsEquatableArray)
        {
          foreach (ClassModelParameter classModelParameter in classModelOperation.ParametersEquatableArray)
          {
            BindSeen(classModelParameter.TypeName, modelNames, seen, resolvedTypesEquatableArray, generatorSyntaxContext, cancellationToken);
          }

          if (classModelOperation.ReturnType is string returnType)
          {
            BindSeen(returnType, modelNames, seen, resolvedTypesEquatableArray, generatorSyntaxContext, cancellationToken);
          }
        }
      }
    }

    return new DomainModelExtraction(classModelExtraction, new EquatableArray<DomainResolvedType>(resolvedTypesEquatableArray));
  }

  public static DomainModelReadResult Read(ImmutableArray<DomainModelExtraction> domainModelExtractions, CancellationToken cancellationToken)
  {
    Dictionary<LocationInfo, EquatableArray<DomainResolvedType>> resolvedTypesByLocation = [];
    foreach (DomainModelExtraction domainModelExtraction in domainModelExtractions)
    {
      if (domainModelExtraction.ClassModelExtraction.ClassModelModel is ClassModelModel classModelModel)
      {
        resolvedTypesByLocation[classModelModel.LocationInfo] = domainModelExtraction.ResolvedTypesEquatableArray;
      }
    }

    ImmutableArray<ClassModelResult> classModelResults = ClassModelResolver.Resolve
    (
      [.. domainModelExtractions.Select(static domainModelExtraction => domainModelExtraction.ClassModelExtraction)]
    );

    List<DomainModel> domainModels = [];
    List<DomainModelDiagnostic> diagnostics = [];
    HashSet<string> generatedTypeNames = new(StringComparer.Ordinal);
    foreach (ClassModelResult classModelResult in classModelResults)
    {
      cancellationToken.ThrowIfCancellationRequested();
      if (classModelResult.ClassModelModel is not ClassModelModel classModelModel || DomainProfile(classModelModel) is not ClassModelProfile classModelProfile)
      {
        continue;
      }

      List<string> errors = [];
      resolvedTypesByLocation.TryGetValue(classModelModel.LocationInfo, out EquatableArray<DomainResolvedType> resolvedTypesEquatableArray);
      DomainModel? domainModel = Map(classModelModel, classModelProfile.TypeName, resolvedTypesEquatableArray, errors);
      if (domainModel is not null)
      {
        foreach (string typeName in GeneratedTypeNames(domainModel))
        {
          if (!generatedTypeNames.Add(typeName))
          {
            errors.Add("'" + typeName + "' is already generated from another class model in this compilation");
          }
        }
      }

      if (errors.Count > 0 || domainModel is null)
      {
        foreach (string error in errors)
        {
          diagnostics.Add(Diagnostic(classModelModel, error));
        }

        continue;
      }

      domainModels.Add(domainModel);
    }

    return new DomainModelReadResult(new EquatableArray<DomainModel>(domainModels), new EquatableArray<DomainModelDiagnostic>(diagnostics));
  }

  private static DomainModel? Map
  (
    ClassModelModel classModelModel,
    string profileTypeName,
    EquatableArray<DomainResolvedType> resolvedTypesEquatableArray,
    List<string> errors
  )
  {
    if (classModelModel.ClassModelRecordEmission != ClassModelRecordEmission.Off)
    {
      errors.Add("it applies the " + ProfileName + " profile with records on; add .Records(RecordEmission.Off) so only the domain generators emit its code");
      return null;
    }

    if (string.IsNullOrEmpty(classModelModel.Namespace))
    {
      errors.Add("its holder type is in the global namespace; generated types need a named namespace");
      return null;
    }

    Dictionary<string, DomainResolvedType> resolvedTypeByName = [];
    foreach (DomainResolvedType domainResolvedType in resolvedTypesEquatableArray)
    {
      resolvedTypeByName[domainResolvedType.ModelTypeName] = domainResolvedType;
    }

    HashSet<string> enumNames = new(classModelModel.EnumerationsEquatableArray.Select(static classModelEnum => classModelEnum.Name), StringComparer.Ordinal);
    HashSet<string> valueObjectNames = new(StringComparer.Ordinal);
    foreach (ClassModelClass classModelClass in classModelModel.ClassesEquatableArray)
    {
      if (DomainClassReader.IsValueObject(classModelClass, profileTypeName))
      {
        valueObjectNames.Add(classModelClass.Name);
      }
    }

    Dictionary<string, DomainClassKind> kindByClass = new(StringComparer.Ordinal);
    List<DomainClass> domainClasses = [];
    foreach (ClassModelClass classModelClass in classModelModel.ClassesEquatableArray)
    {
      if (DomainClassReader.MapClass(classModelClass, profileTypeName, resolvedTypeByName, enumNames, valueObjectNames, errors) is DomainClass domainClass)
      {
        domainClasses.Add(domainClass);
        kindByClass[domainClass.Name] = domainClass.DomainClassKind;
      }
    }

    foreach (DomainClass rowDomainClass in domainClasses)
    {
      if (rowDomainClass.DomainRowForeignKey is not DomainRowForeignKey domainRowForeignKey)
      {
        continue;
      }

      DomainClass? principalDomainClass = domainClasses.Find(domainClass => domainClass.Name == domainRowForeignKey.Principal);
      if (principalDomainClass is null || principalDomainClass == rowDomainClass || principalDomainClass.DomainClassKind is not (DomainClassKind.Row or DomainClassKind.AggregateRoot) ||
          !KeyTypes(rowDomainClass).SequenceEqual(KeyTypes(principalDomainClass), StringComparer.Ordinal))
      {
        errors.Add("class '" + rowDomainClass.Name + "' needs another row or aggregate root with matching key types for «RowForeignKey» to '" + domainRowForeignKey.Principal + "'");
      }
      else if (domainRowForeignKey.UsePrincipalMapping &&
               (principalDomainClass.DomainClassKind != DomainClassKind.AggregateRoot || principalDomainClass.Schema is null || principalDomainClass.Schema != rowDomainClass.Schema))
      {
        errors.Add("class '" + rowDomainClass.Name + "' needs an aggregate root in the same named schema for UsePrincipalMapping");
      }
    }

    foreach (ClassModelGeneralization classModelGeneralization in classModelModel.GeneralizationsEquatableArray)
    {
      errors.Add("generalization '" + classModelGeneralization.Specific + "' → '" + classModelGeneralization.General + "' is not generated in the first cut");
    }

    List<DomainOwnedCollection> ownedCollections = [];
    foreach (ClassModelAssociation classModelAssociation in classModelModel.AssociationsEquatableArray)
    {
      if (MapComposition(classModelAssociation, profileTypeName, kindByClass, errors) is DomainOwnedCollection domainOwnedCollection)
      {
        ownedCollections.Add(domainOwnedCollection);
      }
    }

    List<DomainEnum> domainEnums =
    [
      .. classModelModel.EnumerationsEquatableArray.Select
      (
        static classModelEnum => new DomainEnum(classModelEnum.Name, new EquatableArray<string>(classModelEnum.LiteralsEquatableArray))
      )
    ];

    return new DomainModel
    (
      classModelModel.Name,
      classModelModel.Namespace,
      new EquatableArray<DomainClass>(domainClasses),
      new EquatableArray<DomainEnum>(domainEnums),
      new EquatableArray<DomainOwnedCollection>(ownedCollections)
    );
  }

  private static IEnumerable<string> KeyTypes(DomainClass domainClass) =>
    domainClass.IdTypeName is string idType
      ? [idType]
      : domainClass.AttributesEquatableArray.Where(static domainAttribute => domainAttribute.Key).Select(static domainAttribute => domainAttribute.TypeName);

  private static DomainOwnedCollection? MapComposition
  (
    ClassModelAssociation classModelAssociation,
    string profileTypeName,
    Dictionary<string, DomainClassKind> kindByClass,
    List<string> errors
  )
  {
    string label = "association '" + classModelAssociation.Type1 + "." + classModelAssociation.Role1 + "' — '" + classModelAssociation.Type2 + "." + classModelAssociation.Role2 + "'";
    if (classModelAssociation.ClassModelAssociationKind != ClassModelAssociationKind.Composite)
    {
      errors.Add(label + " is not a composition; only compositions to a «ValueObject» part are generated in the first cut");
      return null;
    }

    bool wholeIsEntity = kindByClass.TryGetValue(classModelAssociation.Type1, out DomainClassKind wholeDomainClassKind) && wholeDomainClassKind is DomainClassKind.Entity or DomainClassKind.AggregateRoot;
    bool partIsValueObject = kindByClass.TryGetValue(classModelAssociation.Type2, out DomainClassKind partDomainClassKind) && partDomainClassKind == DomainClassKind.ValueObject;
    if (!wholeIsEntity || !partIsValueObject)
    {
      errors.Add(label + " must compose a «ValueObject» part into an «AggregateRoot» or «Entity» whole");
      return null;
    }

    if (!classModelAssociation.IsNavigable1 || classModelAssociation.IsNavigable2)
    {
      errors.Add(label + " needs a navigable whole end and a non-navigable part end (partEnd: static end => end.NonNavigable())");
    }

    if (!IsMany(classModelAssociation.FirstClassModelMultiplicity.Text))
    {
      errors.Add(label + " has whole role multiplicity '" + classModelAssociation.FirstClassModelMultiplicity.Text + "'; only many-valued owned collections are generated in the first cut");
    }

    if (DomainClassReader.Ours(classModelAssociation.StereotypesEquatableArray, profileTypeName).Any() || DomainClassReader.Ours(classModelAssociation.Stereotypes2EquatableArray, profileTypeName).Any())
    {
      errors.Add(label + " carries a domain stereotype off the whole end; «Owned» goes on the whole end only");
    }

    ClassModelStereotype? ownedClassModelStereotype = DomainClassReader.Ours(classModelAssociation.Stereotypes1EquatableArray, profileTypeName)
      .FirstOrDefault(static classModelStereotype => classModelStereotype.Name == DomainClassReader.OwnedStereotype);
    string table = (ownedClassModelStereotype is null ? null : DomainClassReader.StringTag(ownedClassModelStereotype, "Table")) ?? classModelAssociation.Type2;
    string field = (ownedClassModelStereotype is null ? null : DomainClassReader.StringTag(ownedClassModelStereotype, "Field")) ?? classModelAssociation.Role1 + "List";
    bool isCustomRead = ownedClassModelStereotype is not null && string.Equals(DomainClassReader.EnumTag(ownedClassModelStereotype, "NavigationRead"), "Custom", StringComparison.Ordinal);
    return new DomainOwnedCollection(classModelAssociation.Type1, classModelAssociation.Role1, classModelAssociation.Type2, table, field, isCustomRead);
  }

  private static ClassModelProfile? DomainProfile(ClassModelModel classModelModel) =>
    classModelModel.ProfilesEquatableArray.FirstOrDefault(static classModelProfile => classModelProfile.Name == ProfileName);

  private static HashSet<string> ModelNames(ClassModelModel classModelModel)
  {
    HashSet<string> modelNames = new(StringComparer.Ordinal);
    foreach (ClassModelClass classModelClass in classModelModel.ClassesEquatableArray)
    {
      modelNames.Add(classModelClass.Name);
    }

    foreach (ClassModelEnum classModelEnum in classModelModel.EnumerationsEquatableArray)
    {
      modelNames.Add(classModelEnum.Name);
    }

    return modelNames;
  }

  private static IEnumerable<string> GeneratedTypeNames(DomainModel domainModel)
  {
    foreach (DomainClass domainClass in domainModel.ClassesEquatableArray)
    {
      yield return domainModel.TypeNamespace(domainClass) + "." + domainClass.Name;
    }

    foreach (DomainEnum domainEnum in domainModel.EnumsEquatableArray)
    {
      yield return domainModel.DomainNamespace + "." + domainEnum.Name;
    }
  }

  private static void BindSeen
  (
    string typeName,
    HashSet<string> modelNames,
    HashSet<string> seen,
    List<DomainResolvedType> resolvedTypesEquatableArray,
    GeneratorSyntaxContext generatorSyntaxContext,
    CancellationToken cancellationToken
  )
  {
    if (!modelNames.Contains(typeName) && seen.Add(typeName))
    {
      resolvedTypesEquatableArray.Add(Bind(generatorSyntaxContext.SemanticModel, generatorSyntaxContext.Node.SpanStart, typeName, cancellationToken));
    }
  }

  private static DomainResolvedType Bind(SemanticModel semanticModel, int position, string typeName, CancellationToken cancellationToken)
  {
    cancellationToken.ThrowIfCancellationRequested();
    TypeSyntax typeSyntax = SyntaxFactory.ParseTypeName(typeName);
    ITypeSymbol? typeSymbol = semanticModel.GetSpeculativeTypeInfo(position, typeSyntax, SpeculativeBindingOption.BindAsTypeOrNamespace).Type;
    if (typeSymbol is null || typeSymbol.TypeKind == TypeKind.Error)
    {
      return new DomainResolvedType(typeName, null, IsReferenceType: false, IsTypedId: false, IsEnum: false, IsRecord: false);
    }

    bool isTypedId = typeSymbol is INamedTypeSymbol { TypeKind: TypeKind.Struct }
      && typeSymbol.GetAttributes().Any(static attributeData => attributeData.AttributeClass?.Name is "TypedId" or "TypedIdAttribute");
    return new DomainResolvedType(typeName, typeSymbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat), typeSymbol.IsReferenceType, isTypedId, typeSymbol.TypeKind == TypeKind.Enum, typeSymbol.IsRecord);
  }

  internal static bool IsMany(string multiplicity)
  {
    int separatorIndex = multiplicity.IndexOf("..", StringComparison.Ordinal);
    string upper = separatorIndex < 0 ? multiplicity : multiplicity[(separatorIndex + 2)..];
    return upper == "*" || (int.TryParse(upper, NumberStyles.None, CultureInfo.InvariantCulture, out int upperBound) && upperBound > 1);
  }

  private static DomainModelDiagnostic Diagnostic(ClassModelModel classModelModel, string error) =>
    new
    (
      "Class model '" + classModelModel.Name + "': " + error + ".",
      classModelModel.LocationInfo.FilePath,
      classModelModel.LocationInfo.TextSpan,
      classModelModel.LocationInfo.LinePositionSpan
    );
}
