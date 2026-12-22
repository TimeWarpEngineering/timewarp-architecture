#region Purpose
// Collector for TypedIdSourceGenerator: finds [TypedId] declarations in syntax, and builds the
// EF-pass model from them plus [TypedId] types in marked referenced assemblies.
#endregion
#region Design
// BuildEfModel: MSBuild passes the transitive reference closure to the compiler, so this covers
// transitive references too. The marker filter keeps this from walking framework assemblies'
// namespaces.
// IsValidMetadataTypedId: IsRecord does not round-trip through metadata for record structs (they
// compile to plain structs), so referenced-assembly ids are validated by the generated member shape
// instead. A [TypedId] type in a successfully-built referenced assembly has that shape: TWE006
// breaks invalid shapes at its own compile time, and a type that never ran the generator lacks
// Value/From and fails here.
// ToModel: the generated partial repeats the declared accessibility (internal or public), so an
// id that only one assembly uses (a test fixture, a SPA-only id) can stay internal.
#endregion

namespace TimeWarp.Architecture.Analyzers;

internal static class TypedIdCollector
{
  private const string AttributeSimpleName = "TypedId";
  private const string MarkerAttributeSimpleName = "TypedIdsEmbeddedAttribute";
  private const string ValueConverterMetadataName =
    "Microsoft.EntityFrameworkCore.Storage.ValueConversion.ValueConverter`2";

  internal static bool IsCandidate(SyntaxNode syntaxNode) => syntaxNode switch
  {
    StructDeclarationSyntax { AttributeLists.Count: > 0 } => true,
    RecordDeclarationSyntax { AttributeLists.Count: > 0 } recordDeclarationSyntax =>
      recordDeclarationSyntax.IsKind(SyntaxKind.RecordStructDeclaration),
    _ => false,
  };

  internal static TypedIdCandidate? GetCandidate(GeneratorSyntaxContext generatorSyntaxContext, CancellationToken cancellationToken)
  {
    var typeDeclarationSyntax = (TypeDeclarationSyntax)generatorSyntaxContext.Node;

    if (!HasTypedIdAttribute(typeDeclarationSyntax.AttributeLists))
      return null;

    if (generatorSyntaxContext.SemanticModel.GetDeclaredSymbol(typeDeclarationSyntax, cancellationToken) is not INamedTypeSymbol namedTypeSymbol)
      return null;

    bool isPartial = namedTypeSymbol.DeclaringSyntaxReferences
      .Select(syntaxReference => syntaxReference.GetSyntax(cancellationToken))
      .OfType<TypeDeclarationSyntax>()
      .Any(static typeDeclarationSyntax => typeDeclarationSyntax.Modifiers.Any(SyntaxKind.PartialKeyword));

    if (IsValidTypedIdShape(namedTypeSymbol) && isPartial)
      return new TypedIdCandidate(ToModel(namedTypeSymbol), null, null);

    return new TypedIdCandidate(null, namedTypeSymbol.Name, typeDeclarationSyntax.Identifier.GetLocation());
  }

  private static bool IsValidTypedIdShape(INamedTypeSymbol namedTypeSymbol) =>
    namedTypeSymbol is { TypeKind: TypeKind.Struct, IsRecord: true, IsReadOnly: true, IsGenericType: false };

  private static TypedIdModel ToModel(INamedTypeSymbol namedTypeSymbol)
  {
    string fullyQualified = namedTypeSymbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
    string hint = fullyQualified.Replace("global::", string.Empty, StringComparison.Ordinal)
      .Replace('.', '_');
    string ns = namedTypeSymbol.ContainingNamespace.IsGlobalNamespace
      ? string.Empty
      : namedTypeSymbol.ContainingNamespace.ToDisplayString();
    string accessibility = namedTypeSymbol.DeclaredAccessibility == Accessibility.Internal ? "internal" : "public";
    return new TypedIdModel(namedTypeSymbol.Name, fullyQualified, ns, hint, accessibility);
  }

  private static bool HasTypedIdAttribute(SyntaxList<AttributeListSyntax> attributeSyntaxList) =>
    attributeSyntaxList
      .SelectMany(static attributeListSyntax => attributeListSyntax.Attributes)
      .Any(static attributeSyntax => IsTypedIdAttributeName(attributeSyntax.Name.ToString()));

  private static bool IsTypedIdAttributeName(string name)
  {
    int dot = name.LastIndexOf('.', StringComparison.Ordinal);
    if (dot >= 0)
      name = name.Substring(dot + 1);

    return name is AttributeSimpleName or AttributeSimpleName + "Attribute";
  }

  private static bool HasTypedIdAttribute(INamedTypeSymbol namedTypeSymbol) =>
    namedTypeSymbol.GetAttributes().Any(static attributeData =>
    {
      string? name = attributeData.AttributeClass?.Name;
      return name is AttributeSimpleName or AttributeSimpleName + "Attribute";
    });

  internal static TypedIdEfModel BuildEfModel(
    Compilation compilation,
    ImmutableArray<TypedIdCandidate> candidates,
    CancellationToken cancellationToken)
  {
    if (compilation.GetTypeByMetadataName(ValueConverterMetadataName) is null)
      return new TypedIdEfModel(hasEf: false, ImmutableArray<TypedIdModel>.Empty);

    var typedIds = new List<TypedIdModel>();

    foreach (TypedIdCandidate typedIdCandidate in candidates)
    {
      if (typedIdCandidate.TypedIdModel is TypedIdModel typedIdModel)
        typedIds.Add(typedIdModel);
    }

    foreach (IAssemblySymbol assemblySymbol in compilation.SourceModule.ReferencedAssemblySymbols)
    {
      cancellationToken.ThrowIfCancellationRequested();

      if (!HasEmbeddedMarker(assemblySymbol))
        continue;

      CollectTypedIds(assemblySymbol.GlobalNamespace, typedIds);
    }

    typedIds.Sort(static (leftTypedIdModel, rightTypedIdModel) => string.CompareOrdinal(leftTypedIdModel.FullyQualifiedName, rightTypedIdModel.FullyQualifiedName));

    var seen = new HashSet<string>(StringComparer.Ordinal);
    ImmutableArray<TypedIdModel>.Builder uniqueBuilder = ImmutableArray.CreateBuilder<TypedIdModel>(typedIds.Count);
    foreach (TypedIdModel modelTypedIdModel in typedIds)
    {
      if (seen.Add(modelTypedIdModel.FullyQualifiedName))
        uniqueBuilder.Add(modelTypedIdModel);
    }

    return new TypedIdEfModel(hasEf: true, uniqueBuilder.ToImmutable());
  }

  private static bool HasEmbeddedMarker(IAssemblySymbol assemblySymbol) =>
    assemblySymbol.GetAttributes().Any(static attributeData => attributeData.AttributeClass?.Name == MarkerAttributeSimpleName);

  private static void CollectTypedIds(INamespaceSymbol rootNamespaceSymbol, List<TypedIdModel> results)
  {
    foreach (INamedTypeSymbol namedTypeSymbol in GetAllTypes(rootNamespaceSymbol))
    {
      if (!IsValidMetadataTypedId(namedTypeSymbol) || !HasTypedIdAttribute(namedTypeSymbol))
        continue;

      results.Add(ToModel(namedTypeSymbol));
    }
  }

  private static bool IsValidMetadataTypedId(INamedTypeSymbol namedTypeSymbol) =>
    namedTypeSymbol is { TypeKind: TypeKind.Struct, IsGenericType: false }
    && namedTypeSymbol.GetMembers("Value").OfType<IPropertySymbol>().Any(static propertySymbol => IsSystemGuid(propertySymbol.Type))
    && namedTypeSymbol.GetMembers("From").OfType<IMethodSymbol>().Any(static methodSymbol =>
      methodSymbol.IsStatic && methodSymbol.Parameters.Length == 1 && IsSystemGuid(methodSymbol.Parameters[0].Type));

  private static bool IsSystemGuid(ITypeSymbol typeSymbol) =>
    typeSymbol is INamedTypeSymbol
    {
      Name: "Guid",
      ContainingNamespace: { Name: "System", ContainingNamespace.IsGlobalNamespace: true },
    };

  private static IEnumerable<INamedTypeSymbol> GetAllTypes(INamespaceSymbol rootNamespaceSymbol)
  {
    foreach (INamespaceOrTypeSymbol memberNamespaceOrTypeSymbol in rootNamespaceSymbol.GetMembers())
    {
      switch (memberNamespaceOrTypeSymbol)
      {
        case INamespaceSymbol namespaceSymbol:
          foreach (INamedTypeSymbol nestedNamedTypeSymbol in GetAllTypes(namespaceSymbol))
            yield return nestedNamedTypeSymbol;
          break;
        case INamedTypeSymbol namedTypeSymbol:
          yield return namedTypeSymbol;
          foreach (INamedTypeSymbol otherNestedNamedTypeSymbol in GetNestedTypes(namedTypeSymbol))
            yield return otherNestedNamedTypeSymbol;
          break;
        default:
          break;
      }
    }
  }

  private static IEnumerable<INamedTypeSymbol> GetNestedTypes(INamedTypeSymbol namedTypeSymbol)
  {
    foreach (INamedTypeSymbol nestedNamedTypeSymbol in namedTypeSymbol.GetTypeMembers())
    {
      yield return nestedNamedTypeSymbol;
      foreach (INamedTypeSymbol deeperNamedTypeSymbol in GetNestedTypes(nestedNamedTypeSymbol))
        yield return deeperNamedTypeSymbol;
    }
  }

}
