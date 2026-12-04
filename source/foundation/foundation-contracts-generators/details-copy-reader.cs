#region Purpose
// Reads a Command or Response symbol into a details-copy plan.
#endregion

#region Design
// I*Details, mutability, the partial chain, From, Clone, and the parameterless constructor come
// from DetailsCopyClassification. Commands get one From per details interface. Responses get
// Clone only when one of those interfaces has a non-init setter and the type has no Clone of its
// own, including an explicit ICloneable.Clone. Unknown collection types are left as scalars
// (shared). Explicit init-only implementations are skipped because an object initializer cannot
// name them and a later assignment cannot call init.
#endregion

namespace TimeWarp.Foundation.Contracts.Generators;

internal static class DetailsCopyReader
{
  internal static DetailsPlan? TryPlan(INamedTypeSymbol namedTypeSymbol, CancellationToken cancellationToken)
  {
    if (namedTypeSymbol.TypeKind != TypeKind.Class || namedTypeSymbol.IsStatic || namedTypeSymbol.IsAbstract || namedTypeSymbol.IsGenericType)
    {
      return null;
    }

    if (namedTypeSymbol.Name is not ("Command" or "Response"))
    {
      return null;
    }

    if (DetailsCopySymbols.HasGenericContainer(namedTypeSymbol) || !DetailsCopyClassification.IsPartialChain(namedTypeSymbol, cancellationToken))
    {
      return null;
    }

    List<INamedTypeSymbol> details = DetailsCopyClassification.DetailsInterfaces(namedTypeSymbol);
    if (details.Count == 0)
    {
      return null;
    }

    DetailsPlan detailsPlan = new()
    {
      Namespace = namedTypeSymbol.ContainingNamespace is { IsGlobalNamespace: false } containingNamespaceSymbol
        ? containingNamespaceSymbol.ToDisplayString()
        : "",
      ClassName = namedTypeSymbol.Name
    };

    for (INamedTypeSymbol? containerNamedTypeSymbol = namedTypeSymbol.ContainingType; containerNamedTypeSymbol is not null; containerNamedTypeSymbol = containerNamedTypeSymbol.ContainingType)
    {
      detailsPlan.Containers.Add(containerNamedTypeSymbol.Name);
    }

    detailsPlan.Containers.Reverse();

    if (namedTypeSymbol.Name == "Command" && DetailsCopyClassification.HasParameterlessConstructor(namedTypeSymbol))
    {
      foreach (INamedTypeSymbol ifaceNamedTypeSymbol in details)
      {
        if (DetailsCopyClassification.HasFrom(namedTypeSymbol, ifaceNamedTypeSymbol))
        {
          continue;
        }

        DetailsFromPart detailsFromPart = new() { InterfaceDisplay = DetailsCopySymbols.Display(ifaceNamedTypeSymbol) };
        HashSet<string> names = [];
        foreach (IPropertySymbol propertySymbol in DetailsCopyClassification.InterfaceProperties(ifaceNamedTypeSymbol))
        {
          if (!names.Add(propertySymbol.Name))
          {
            continue;
          }

          DetailsMember? detailsMember = CreateFromMember(propertySymbol, ifaceNamedTypeSymbol, namedTypeSymbol);
          if (detailsMember is not null)
          {
            detailsFromPart.Members.Add(detailsMember);
          }
        }

        detailsPlan.Froms.Add(detailsFromPart);
      }
    }

    if (namedTypeSymbol.Name == "Response" && details.Exists(DetailsCopyClassification.IsMutable) && !DetailsCopyClassification.HasClone(namedTypeSymbol))
    {
      detailsPlan.EmitClone = true;
      detailsPlan.AddCloneable = !DetailsCopySymbols.ImplementsCloneable(namedTypeSymbol);
      AddCloneMembers(namedTypeSymbol, detailsPlan.CloneMembers);
    }

    if (detailsPlan.Froms.Count == 0 && !detailsPlan.EmitClone)
    {
      return null;
    }

    return detailsPlan;
  }

  private static DetailsMember? CreateFromMember(
    IPropertySymbol interfacePropertySymbol,
    INamedTypeSymbol ifaceNamedTypeSymbol,
    INamedTypeSymbol namedTypeSymbol)
  {
    if (interfacePropertySymbol.GetMethod is null || interfacePropertySymbol.Type.TypeKind == TypeKind.Error)
    {
      return null;
    }

    if (namedTypeSymbol.FindImplementationForInterfaceMember(interfacePropertySymbol) is not IPropertySymbol implementationPropertySymbol)
    {
      return null;
    }

    if (!DetailsCopySymbols.DeclaredOn(namedTypeSymbol, implementationPropertySymbol.ContainingType) || implementationPropertySymbol.SetMethod is null)
    {
      return null;
    }

    bool explicitOnly = implementationPropertySymbol.ExplicitInterfaceImplementations.Length > 0;
    if (explicitOnly && implementationPropertySymbol.SetMethod.IsInitOnly)
    {
      return null;
    }

    DetailsMember detailsMember = DetailsCopySymbols.Describe(interfacePropertySymbol.Type);
    detailsMember.ReadName = interfacePropertySymbol.Name;
    detailsMember.WriteName = explicitOnly ? interfacePropertySymbol.Name : implementationPropertySymbol.Name;
    detailsMember.DetailsWriteKind = explicitOnly ? DetailsWriteKind.Interface : DetailsWriteKind.Initializer;
    detailsMember.InterfaceDisplay = DetailsCopySymbols.Display(ifaceNamedTypeSymbol);
    return detailsMember;
  }

  private static void AddCloneMembers(INamedTypeSymbol namedTypeSymbol, List<DetailsMember> members)
  {
    HashSet<ISymbol> covered = new(SymbolEqualityComparer.Default);
    for (INamedTypeSymbol? currentNamedTypeSymbol = namedTypeSymbol;
      currentNamedTypeSymbol is not null && currentNamedTypeSymbol.SpecialType != SpecialType.System_Object;
      currentNamedTypeSymbol = currentNamedTypeSymbol.BaseType)
    {
      foreach (ISymbol symbol in currentNamedTypeSymbol.GetMembers())
      {
        if (symbol.IsStatic || symbol.IsImplicitlyDeclared)
        {
          continue;
        }

        if (symbol is IPropertySymbol propertySymbol)
        {
          if (!covered.Add(propertySymbol.OriginalDefinition))
          {
            continue;
          }

          if (propertySymbol.OverriddenProperty is not null)
          {
            covered.Add(propertySymbol.OverriddenProperty.OriginalDefinition);
          }

          DetailsMember? detailsMember = CreateCloneProperty(propertySymbol, namedTypeSymbol);
          if (detailsMember is not null)
          {
            members.Add(detailsMember);
          }
        }
        else if (symbol is IFieldSymbol { IsConst: false } fieldSymbol)
        {
          DetailsMember? memberDetailsMember = CreateCloneField(fieldSymbol, namedTypeSymbol);
          if (memberDetailsMember is not null)
          {
            members.Add(memberDetailsMember);
          }
        }
      }
    }
  }

  private static DetailsMember? CreateCloneProperty(IPropertySymbol propertySymbol, INamedTypeSymbol namedTypeSymbol)
  {
    if (propertySymbol.IsIndexer || propertySymbol.Type.TypeKind == TypeKind.Error || !DetailsCopySymbols.NeedsDeepCopy(propertySymbol.Type))
    {
      return null;
    }

    IFieldSymbol? backingFieldSymbol = DetailsCopySymbols.BackingField(propertySymbol);
    bool explicitOnly = propertySymbol.ExplicitInterfaceImplementations.Length > 0;
    bool readable = DetailsCopySymbols.CanUse(propertySymbol.GetMethod, propertySymbol.ContainingType, namedTypeSymbol);
    bool assignable = DetailsCopySymbols.CanUse(propertySymbol.SetMethod, propertySymbol.ContainingType, namedTypeSymbol)
      && propertySymbol.SetMethod is { IsInitOnly: false };

    DetailsMember detailsMember = DetailsCopySymbols.Describe(propertySymbol.Type);
    detailsMember.ReadName = propertySymbol.Name;
    detailsMember.WriteName = propertySymbol.Name;
    if (explicitOnly && readable)
    {
      detailsMember.InterfaceDisplay = DetailsCopySymbols.Display(propertySymbol.ExplicitInterfaceImplementations[0].ContainingType);
    }

    if (explicitOnly && assignable)
    {
      detailsMember.DetailsWriteKind = DetailsWriteKind.Interface;
    }
    else if (!explicitOnly && assignable)
    {
      detailsMember.DetailsWriteKind = DetailsWriteKind.Property;
    }
    else if (backingFieldSymbol is not null)
    {
      detailsMember.DetailsWriteKind = DetailsWriteKind.UnsafeField;
      detailsMember.FieldOwnerDisplay = DetailsCopySymbols.Display(backingFieldSymbol.ContainingType);
      detailsMember.FieldName = backingFieldSymbol.Name;
    }
    else
    {
      return null;
    }

    if (!readable)
    {
      if (backingFieldSymbol is null)
      {
        return null;
      }

      detailsMember.ReadViaField = true;
      detailsMember.FieldOwnerDisplay = DetailsCopySymbols.Display(backingFieldSymbol.ContainingType);
      detailsMember.FieldName = backingFieldSymbol.Name;
    }

    return detailsMember;
  }

  private static DetailsMember? CreateCloneField(IFieldSymbol fieldSymbol, INamedTypeSymbol namedTypeSymbol)
  {
    if (fieldSymbol.Type.TypeKind == TypeKind.Error || !DetailsCopySymbols.NeedsDeepCopy(fieldSymbol.Type))
    {
      return null;
    }

    bool direct = SymbolEqualityComparer.Default.Equals(fieldSymbol.ContainingType, namedTypeSymbol) && !fieldSymbol.IsReadOnly;
    DetailsMember detailsMember = DetailsCopySymbols.Describe(fieldSymbol.Type);
    detailsMember.ReadName = fieldSymbol.Name;
    detailsMember.WriteName = fieldSymbol.Name;
    if (direct)
    {
      detailsMember.DetailsWriteKind = DetailsWriteKind.Property;
      return detailsMember;
    }

    detailsMember.DetailsWriteKind = DetailsWriteKind.UnsafeField;
    detailsMember.FieldOwnerDisplay = DetailsCopySymbols.Display(fieldSymbol.ContainingType);
    detailsMember.FieldName = fieldSymbol.Name;
    if (!SymbolEqualityComparer.Default.Equals(fieldSymbol.ContainingType, namedTypeSymbol))
    {
      detailsMember.ReadViaField = true;
    }

    return detailsMember;
  }
}
