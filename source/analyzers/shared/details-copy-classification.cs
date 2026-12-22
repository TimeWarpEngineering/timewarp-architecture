#region Purpose
// One classification of I*Details, From, and Clone for the convention analyzers and the details-copy generator.
#endregion

#region Design
// Linked into the convention-analyzers assembly and foundation-contracts-generators. No
// ProjectReference joins those packages, same as HostedRouteDiscovery. The predicates used to
// be copied in DetailsCopyAnalyzer, DetailsCopySymbols, and ContractAgreementAnalyzer, and the
// copies disagreed: GetMembers("Clone") misses an explicit ICloneable.Clone, so TWA0047 stayed
// quiet and the generator emitted a public Clone that interface dispatch never calls.
// CloneMethods therefore takes a parameterless instance Clone by name, the method
// FindImplementationForInterfaceMember returns for System.ICloneable.Clone when that method is
// declared on the type, and any declared method whose ExplicitInterfaceImplementations include
// that interface method. A clone inherited from a base type is not this type's clone.
#endregion

namespace TimeWarp.Architecture.Analyzers;

internal static class DetailsCopyClassification
{
  internal static bool IsDetailsInterface(INamedTypeSymbol namedTypeSymbol) =>
    namedTypeSymbol.TypeKind == TypeKind.Interface
    && namedTypeSymbol.Name.Length > "IDetails".Length
    && namedTypeSymbol.Name[0] == 'I'
    && namedTypeSymbol.Name.EndsWith("Details", StringComparison.Ordinal);

  internal static List<INamedTypeSymbol> DetailsInterfaces(INamedTypeSymbol namedTypeSymbol)
  {
    List<INamedTypeSymbol> interfaces = [];
    foreach (INamedTypeSymbol ifaceNamedTypeSymbol in namedTypeSymbol.AllInterfaces)
    {
      if (IsDetailsInterface(ifaceNamedTypeSymbol))
      {
        interfaces.Add(ifaceNamedTypeSymbol);
      }
    }

    return interfaces;
  }

  internal static bool IsMutable(INamedTypeSymbol detailsNamedTypeSymbol)
  {
    foreach (IPropertySymbol propertySymbol in InterfaceProperties(detailsNamedTypeSymbol))
    {
      if (propertySymbol.SetMethod is { IsInitOnly: false })
      {
        return true;
      }
    }

    return false;
  }

  internal static List<IPropertySymbol> InterfaceProperties(INamedTypeSymbol detailsNamedTypeSymbol)
  {
    List<IPropertySymbol> properties = [];
    HashSet<INamedTypeSymbol> seen = new(SymbolEqualityComparer.Default);
    CollectProperties(detailsNamedTypeSymbol, properties, seen);
    return properties;
  }

  internal static bool HasFrom(INamedTypeSymbol namedTypeSymbol, INamedTypeSymbol detailsNamedTypeSymbol)
  {
    foreach (ISymbol memberSymbol in namedTypeSymbol.GetMembers("From"))
    {
      if (memberSymbol is IMethodSymbol { IsStatic: true } methodSymbol
        && methodSymbol.Parameters.Length == 1
        && SymbolEqualityComparer.Default.Equals(methodSymbol.Parameters[0].Type, detailsNamedTypeSymbol))
      {
        return true;
      }
    }

    return false;
  }

  internal static bool HasClone(INamedTypeSymbol namedTypeSymbol) => CloneMethods(namedTypeSymbol).Any();

  internal static IEnumerable<IMethodSymbol> CloneMethods(INamedTypeSymbol namedTypeSymbol)
  {
    HashSet<ISymbol> seen = new(SymbolEqualityComparer.Default);
    foreach (ISymbol memberSymbol in namedTypeSymbol.GetMembers("Clone"))
    {
      if (memberSymbol is IMethodSymbol methodSymbol && IsOwnClone(methodSymbol, namedTypeSymbol) && seen.Add(methodSymbol))
      {
        yield return methodSymbol;
      }
    }

    IMethodSymbol? interfaceCloneMethodSymbol = CloneableClone(namedTypeSymbol);
    if (interfaceCloneMethodSymbol is null)
    {
      yield break;
    }

    if (namedTypeSymbol.FindImplementationForInterfaceMember(interfaceCloneMethodSymbol) is IMethodSymbol implementationMethodSymbol
      && IsOwnClone(implementationMethodSymbol, namedTypeSymbol)
      && seen.Add(implementationMethodSymbol))
    {
      yield return implementationMethodSymbol;
    }

    foreach (ISymbol symbol in namedTypeSymbol.GetMembers())
    {
      if (symbol is not IMethodSymbol methodMethodSymbol || !IsOwnClone(methodMethodSymbol, namedTypeSymbol))
      {
        continue;
      }

      foreach (IMethodSymbol implementedMethodSymbol in methodMethodSymbol.ExplicitInterfaceImplementations)
      {
        if (SymbolEqualityComparer.Default.Equals(implementedMethodSymbol, interfaceCloneMethodSymbol) && seen.Add(methodMethodSymbol))
        {
          yield return methodMethodSymbol;
          break;
        }
      }
    }
  }

  internal static bool HasParameterlessConstructor(INamedTypeSymbol namedTypeSymbol)
  {
    foreach (IMethodSymbol constructorMethodSymbol in namedTypeSymbol.InstanceConstructors)
    {
      if (constructorMethodSymbol.Parameters.Length == 0)
      {
        return true;
      }
    }

    return false;
  }

  internal static bool IsPartialChain(INamedTypeSymbol namedTypeSymbol, CancellationToken cancellationToken)
  {
    for (INamedTypeSymbol? currentNamedTypeSymbol = namedTypeSymbol; currentNamedTypeSymbol is not null; currentNamedTypeSymbol = currentNamedTypeSymbol.ContainingType)
    {
      if (currentNamedTypeSymbol.DeclaringSyntaxReferences.Length == 0)
      {
        return false;
      }

      foreach (SyntaxReference syntaxReference in currentNamedTypeSymbol.DeclaringSyntaxReferences)
      {
        if (syntaxReference.GetSyntax(cancellationToken) is not TypeDeclarationSyntax typeDeclarationSyntax
          || !typeDeclarationSyntax.Modifiers.Any(static syntaxToken => syntaxToken.IsKind(SyntaxKind.PartialKeyword)))
        {
          return false;
        }
      }
    }

    return true;
  }

  private static void CollectProperties(
    INamedTypeSymbol detailsNamedTypeSymbol,
    List<IPropertySymbol> properties,
    HashSet<INamedTypeSymbol> seen)
  {
    if (!seen.Add(detailsNamedTypeSymbol))
    {
      return;
    }

    foreach (ISymbol memberSymbol in detailsNamedTypeSymbol.GetMembers())
    {
      if (memberSymbol is IPropertySymbol { IsStatic: false, IsIndexer: false } propertySymbol)
      {
        properties.Add(propertySymbol);
      }
    }

    foreach (INamedTypeSymbol parentNamedTypeSymbol in detailsNamedTypeSymbol.Interfaces)
    {
      CollectProperties(parentNamedTypeSymbol, properties, seen);
    }
  }

  private static IMethodSymbol? CloneableClone(INamedTypeSymbol namedTypeSymbol)
  {
    foreach (INamedTypeSymbol ifaceNamedTypeSymbol in namedTypeSymbol.AllInterfaces)
    {
      if (ifaceNamedTypeSymbol.Name != "ICloneable" || ifaceNamedTypeSymbol.ContainingNamespace.ToDisplayString() != "System")
      {
        continue;
      }

      foreach (ISymbol memberSymbol in ifaceNamedTypeSymbol.GetMembers("Clone"))
      {
        if (memberSymbol is IMethodSymbol { IsStatic: false } methodSymbol && methodSymbol.Parameters.Length == 0)
        {
          return methodSymbol;
        }
      }
    }

    return null;
  }

  private static bool IsOwnClone(IMethodSymbol methodSymbol, INamedTypeSymbol namedTypeSymbol) =>
    !methodSymbol.IsStatic
    && methodSymbol.Parameters.Length == 0
    && SymbolEqualityComparer.Default.Equals(methodSymbol.ContainingType, namedTypeSymbol);
}
