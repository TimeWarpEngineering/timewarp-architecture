#region Purpose
// Classifies details-interface symbols for the details-copy generator.
#endregion

#region Design
// Collection kinds are the ones From and Clone can construct. Other collection types stay
// scalars and are shared. I*Details, mutability, the partial chain, From, Clone, and the
// parameterless constructor live in DetailsCopyClassification so the analyzer uses the same answers.
#endregion

namespace TimeWarp.Foundation.Contracts.Generators;

internal static class DetailsCopySymbols
{
  private static readonly SymbolDisplayFormat SymbolDisplayFormat = new(
    globalNamespaceStyle: SymbolDisplayGlobalNamespaceStyle.Included,
    typeQualificationStyle: SymbolDisplayTypeQualificationStyle.NameAndContainingTypesAndNamespaces,
    genericsOptions: SymbolDisplayGenericsOptions.IncludeTypeParameters,
    miscellaneousOptions: SymbolDisplayMiscellaneousOptions.IncludeNullableReferenceTypeModifier);

  internal static DetailsMember Describe(ITypeSymbol typeSymbol)
  {
    DetailsMember detailsMember = new()
    {
      TypeDisplay = Display(typeSymbol),
      Nullable = IsNullable(typeSymbol)
    };

    if (TryClassifyCollection(typeSymbol, out DetailsCollectionKind detailsCollectionKind, out ITypeSymbol? elementTypeSymbol, out ITypeSymbol? keyTypeSymbol, out ITypeSymbol? valueTypeSymbol))
    {
      detailsMember.DetailsCollectionKind = detailsCollectionKind;
      if (elementTypeSymbol is not null)
      {
        detailsMember.ElementDisplay = Display(elementTypeSymbol);
        detailsMember.ElementNullable = IsNullable(elementTypeSymbol);
        detailsMember.ElementCloneable = IsCloneableReference(elementTypeSymbol);
      }

      if (keyTypeSymbol is not null && valueTypeSymbol is not null)
      {
        detailsMember.KeyDisplay = Display(keyTypeSymbol);
        detailsMember.ValueDisplay = Display(valueTypeSymbol);
        detailsMember.KeyNullable = IsNullable(keyTypeSymbol);
        detailsMember.ValueNullable = IsNullable(valueTypeSymbol);
        detailsMember.KeyCloneable = IsCloneableReference(keyTypeSymbol);
        detailsMember.ValueCloneable = IsCloneableReference(valueTypeSymbol);
      }

      return detailsMember;
    }

    detailsMember.CloneableReference = IsCloneableReference(typeSymbol);
    return detailsMember;
  }

  internal static bool NeedsDeepCopy(ITypeSymbol typeSymbol) =>
    TryClassifyCollection(typeSymbol, out _, out _, out _, out _) || IsCloneableReference(typeSymbol);

  internal static bool TryClassifyCollection(
    ITypeSymbol typeSymbol,
    out DetailsCollectionKind detailsCollectionKind,
    out ITypeSymbol? elementTypeSymbol,
    out ITypeSymbol? keyTypeSymbol,
    out ITypeSymbol? valueTypeSymbol)
  {
    detailsCollectionKind = DetailsCollectionKind.None;
    elementTypeSymbol = null;
    keyTypeSymbol = null;
    valueTypeSymbol = null;

    if (typeSymbol is IArrayTypeSymbol { Rank: 1 } arrayTypeSymbol)
    {
      detailsCollectionKind = DetailsCollectionKind.Array;
      elementTypeSymbol = arrayTypeSymbol.ElementType;
      return true;
    }

    if (typeSymbol is not INamedTypeSymbol namedTypeSymbol || namedTypeSymbol.SpecialType == SpecialType.System_String)
    {
      return false;
    }

    INamedTypeSymbol definitionNamedTypeSymbol = namedTypeSymbol.OriginalDefinition;
    if (IsType(definitionNamedTypeSymbol, "System.Collections.Generic", "List", 1))
    {
      detailsCollectionKind = DetailsCollectionKind.List;
      elementTypeSymbol = namedTypeSymbol.TypeArguments[0];
      return true;
    }

    if (IsType(definitionNamedTypeSymbol, "System.Collections.Generic", "HashSet", 1))
    {
      detailsCollectionKind = DetailsCollectionKind.HashSet;
      elementTypeSymbol = namedTypeSymbol.TypeArguments[0];
      return true;
    }

    if (IsType(definitionNamedTypeSymbol, "System.Collections.Generic", "Dictionary", 2))
    {
      detailsCollectionKind = DetailsCollectionKind.Dictionary;
      keyTypeSymbol = namedTypeSymbol.TypeArguments[0];
      valueTypeSymbol = namedTypeSymbol.TypeArguments[1];
      return true;
    }

    if (namedTypeSymbol.TypeKind != TypeKind.Interface)
    {
      return false;
    }

    if (IsType(definitionNamedTypeSymbol, "System.Collections.Generic", "IList", 1)
      || IsType(definitionNamedTypeSymbol, "System.Collections.Generic", "IReadOnlyList", 1)
      || IsType(definitionNamedTypeSymbol, "System.Collections.Generic", "ICollection", 1)
      || IsType(definitionNamedTypeSymbol, "System.Collections.Generic", "IReadOnlyCollection", 1)
      || IsType(definitionNamedTypeSymbol, "System.Collections.Generic", "IEnumerable", 1))
    {
      detailsCollectionKind = DetailsCollectionKind.List;
      elementTypeSymbol = namedTypeSymbol.TypeArguments[0];
      return true;
    }

    if (IsType(definitionNamedTypeSymbol, "System.Collections.Generic", "ISet", 1)
      || IsType(definitionNamedTypeSymbol, "System.Collections.Generic", "IReadOnlySet", 1))
    {
      detailsCollectionKind = DetailsCollectionKind.HashSet;
      elementTypeSymbol = namedTypeSymbol.TypeArguments[0];
      return true;
    }

    if (IsType(definitionNamedTypeSymbol, "System.Collections.Generic", "IDictionary", 2)
      || IsType(definitionNamedTypeSymbol, "System.Collections.Generic", "IReadOnlyDictionary", 2))
    {
      detailsCollectionKind = DetailsCollectionKind.Dictionary;
      keyTypeSymbol = namedTypeSymbol.TypeArguments[0];
      valueTypeSymbol = namedTypeSymbol.TypeArguments[1];
      return true;
    }

    return false;
  }

  internal static bool IsType(INamedTypeSymbol definitionNamedTypeSymbol, string namespaceName, string name, int arity) =>
    definitionNamedTypeSymbol.Name == name
    && definitionNamedTypeSymbol.Arity == arity
    && definitionNamedTypeSymbol.ContainingNamespace.ToDisplayString() == namespaceName;

  internal static bool IsCloneableReference(ITypeSymbol typeSymbol)
  {
    ITypeSymbol currentTypeSymbol = typeSymbol;
    if (currentTypeSymbol is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T } nullableNamedTypeSymbol
      && nullableNamedTypeSymbol.TypeArguments.Length == 1)
    {
      currentTypeSymbol = nullableNamedTypeSymbol.TypeArguments[0];
    }

    if (currentTypeSymbol.IsValueType || currentTypeSymbol.SpecialType == SpecialType.System_String)
    {
      return false;
    }

    return ImplementsCloneable(currentTypeSymbol);
  }

  internal static bool ImplementsCloneable(ITypeSymbol typeSymbol)
  {
    if (typeSymbol.Name == "ICloneable" && typeSymbol.ContainingNamespace.ToDisplayString() == "System")
    {
      return true;
    }

    foreach (INamedTypeSymbol ifaceNamedTypeSymbol in typeSymbol.AllInterfaces)
    {
      if (ifaceNamedTypeSymbol.Name == "ICloneable" && ifaceNamedTypeSymbol.ContainingNamespace.ToDisplayString() == "System")
      {
        return true;
      }
    }

    return false;
  }

  internal static bool IsNullable(ITypeSymbol typeSymbol) =>
    typeSymbol.NullableAnnotation == NullableAnnotation.Annotated
    || typeSymbol is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T };

  internal static bool HasGenericContainer(INamedTypeSymbol namedTypeSymbol)
  {
    for (INamedTypeSymbol? currentNamedTypeSymbol = namedTypeSymbol.ContainingType; currentNamedTypeSymbol is not null; currentNamedTypeSymbol = currentNamedTypeSymbol.ContainingType)
    {
      if (currentNamedTypeSymbol.IsGenericType)
      {
        return true;
      }
    }

    return false;
  }

  internal static bool DeclaredOn(INamedTypeSymbol namedTypeSymbol, INamedTypeSymbol containingNamedTypeSymbol)
  {
    for (INamedTypeSymbol? currentNamedTypeSymbol = namedTypeSymbol; currentNamedTypeSymbol is not null; currentNamedTypeSymbol = currentNamedTypeSymbol.BaseType)
    {
      if (SymbolEqualityComparer.Default.Equals(currentNamedTypeSymbol, containingNamedTypeSymbol))
      {
        return true;
      }
    }

    return false;
  }

  internal static bool CanUse(IMethodSymbol? methodSymbol, INamedTypeSymbol declaringNamedTypeSymbol, INamedTypeSymbol currentNamedTypeSymbol)
  {
    if (methodSymbol is null)
    {
      return false;
    }

    if (SymbolEqualityComparer.Default.Equals(declaringNamedTypeSymbol, currentNamedTypeSymbol))
    {
      return true;
    }

    return methodSymbol.DeclaredAccessibility switch
    {
      Accessibility.Public or Accessibility.Protected or Accessibility.ProtectedOrInternal => true,
      Accessibility.Internal or Accessibility.ProtectedAndInternal =>
        SymbolEqualityComparer.Default.Equals(methodSymbol.ContainingAssembly, currentNamedTypeSymbol.ContainingAssembly),
      _ => false
    };
  }

  internal static IFieldSymbol? BackingField(IPropertySymbol propertySymbol)
  {
    foreach (ISymbol memberSymbol in propertySymbol.ContainingType.GetMembers())
    {
      if (memberSymbol is IFieldSymbol fieldSymbol && SymbolEqualityComparer.Default.Equals(fieldSymbol.AssociatedSymbol, propertySymbol))
      {
        return fieldSymbol;
      }
    }

    return null;
  }

  internal static string Display(ITypeSymbol typeSymbol) => typeSymbol.ToDisplayString(SymbolDisplayFormat);
}
