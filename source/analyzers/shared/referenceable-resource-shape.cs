#region Purpose
// Reads and validates a [ReferenceableResource] contract: prefix, query search, item id and label.
#endregion

#region Design
// Linked into both analyzer packages, like HostedRouteDiscovery. ReferenceableResourceAnalyzer
// (TWA0033) reports Problem on the contract; ResourceReferenceRegistryGenerator emits only
// contracts that read cleanly, so a bad shape is a warning in contracts and absent from the
// registry, never a broken generated call. Attributes match by simple name: the attribute lives
// in the attributes package, and [TypedId] is an internal attribute generated into each assembly.
// A referenced-assembly typed id is also recognized by its generated surface (a struct with a
// Guid Value and a static From(Guid)), the same fallback TypedIdSourceGenerator uses.
// The item id must be a [TypedId]: an id contracts and domain both name lives in the shared ids
// project, so contracts can always reference it (TWA0056 makes a raw Guid id a warning anyway).
// IdTypeName is the type name TWA0055 and the agent match on.
// The query must carry [EndpointAuthorize(Policy = ...)]: the list runs as the signed-in user, and
// its Policy is how the SPA filters the type list. Roles alone is rejected because the SPA filter
// reads only Policy, so a Roles-gated type would be offered to users the server then refuses.
// Read also rejects every shape the generated ResourceReferenceType.Create call cannot compile:
// Query, Response and item type must be public (with public containing types), Query must
// implement IApiRequest, have a public parameterless constructor and no required member besides
// Search, and Response must be a reference type. The generated search sets Search only: a
// request does not name its caller, so the handler resolves the user from the
// authenticated principal, as GetCredentials does.
#endregion

namespace TimeWarp.Architecture.Analyzers;

internal sealed class ReferenceableResourceShape
{
  public const string AttributeSimpleName = "ReferenceableResourceAttribute";
  public const int MaxPrefixLength = 32;

  public string Prefix { get; private set; } = "";
  public string DisplayName { get; private set; } = "";
  public string? Policy { get; private set; }
  public string ContractType { get; private set; } = "";
  public string QueryType { get; private set; } = "";
  public string ResponseType { get; private set; } = "";
  public string ItemType { get; private set; } = "";
  public string ItemsProperty { get; private set; } = "";
  public string IdProperty { get; private set; } = "";
  public string IdTypeName { get; private set; } = "";
  public string LabelProperty { get; private set; } = "";

  public static AttributeData? FindAttribute(INamedTypeSymbol namedTypeSymbol) =>
    namedTypeSymbol.GetAttributes().FirstOrDefault(static attributeData => attributeData.AttributeClass?.Name == AttributeSimpleName);

  public static ReferenceableResourceShape? Read(INamedTypeSymbol contractNamedTypeSymbol, AttributeData attributeData, out string? problem)
  {
    problem = null;
    string prefix = attributeData.ConstructorArguments.Length > 0 ? attributeData.ConstructorArguments[0].Value as string ?? "" : "";
    string displayName = attributeData.ConstructorArguments.Length > 1 ? attributeData.ConstructorArguments[1].Value as string ?? "" : "";
    string idProperty = Named(attributeData, "IdProperty") ?? "";
    string labelProperty = Named(attributeData, "LabelProperty") ?? "";
    string itemsProperty = Named(attributeData, "ItemsProperty") ?? "Items";

    if (!IsValidPrefix(prefix))
    {
      problem = $"prefix '{prefix}' must be 1-{MaxPrefixLength} lowercase letters, digits or '-', starting with a letter";
      return null;
    }

    if (string.IsNullOrWhiteSpace(displayName))
    {
      problem = "DisplayName is empty";
      return null;
    }

    if (!contractNamedTypeSymbol.GetAttributes().Any(static attributeData => attributeData.AttributeClass?.Name == HostedRouteDiscovery.ApiEndpointAttributeSimpleName))
    {
      problem = "the contract has no [ApiEndpoint]";
      return null;
    }

    AttributeData? authorizeAttributeData = contractNamedTypeSymbol.GetAttributes()
      .FirstOrDefault(static attributeData => attributeData.AttributeClass?.Name == "EndpointAuthorizeAttribute");
    if (authorizeAttributeData is null)
    {
      problem = "the contract has no [EndpointAuthorize]; a referenceable list runs as the signed-in user";
      return null;
    }

    string? policy = authorizeAttributeData.NamedArguments.FirstOrDefault(static keyValuePair => keyValuePair.Key == "Policy").Value.Value as string;
    if (string.IsNullOrWhiteSpace(policy))
    {
      problem = "[EndpointAuthorize] has no Policy; the SPA filters referenceable types by Policy, so set Policy (Roles alone is not read)";
      return null;
    }

    INamedTypeSymbol? queryNamedTypeSymbol = contractNamedTypeSymbol.GetTypeMembers("Query").FirstOrDefault();
    if (queryNamedTypeSymbol is null)
    {
      problem = "the contract has no nested Query";
      return null;
    }

    if (!IsPublic(queryNamedTypeSymbol))
    {
      problem = "Query (and every containing type) must be public";
      return null;
    }

    if (!queryNamedTypeSymbol.AllInterfaces.Any(static namedTypeSymbol => namedTypeSymbol.Name == "IApiRequest"))
    {
      problem = "Query does not implement IApiRequest";
      return null;
    }

    if (!queryNamedTypeSymbol.IsValueType
      && (queryNamedTypeSymbol.IsAbstract
        || !queryNamedTypeSymbol.InstanceConstructors.Any(static methodSymbol => methodSymbol.Parameters.Length == 0 && methodSymbol.DeclaredAccessibility == Accessibility.Public)))
    {
      problem = "Query has no public parameterless constructor";
      return null;
    }

    IPropertySymbol? searchPropertySymbol = FindProperty(queryNamedTypeSymbol, "Search");
    if (searchPropertySymbol is null
      || searchPropertySymbol.Type.SpecialType != SpecialType.System_String
      || searchPropertySymbol.SetMethod is not { DeclaredAccessibility: Accessibility.Public })
    {
      problem = "Query has no public settable string Search property";
      return null;
    }

    string? required = RequiredMembers(queryNamedTypeSymbol)
      .FirstOrDefault(static name => name != "Search");
    if (required is not null)
    {
      problem = $"Query has required member '{required}'; only Search may be required";
      return null;
    }

    INamedTypeSymbol? responseNamedTypeSymbol = contractNamedTypeSymbol.GetTypeMembers("Response").FirstOrDefault();
    if (responseNamedTypeSymbol is null)
    {
      problem = "the contract has no nested Response";
      return null;
    }

    if (!responseNamedTypeSymbol.IsReferenceType)
    {
      problem = "Response must be a class or record class";
      return null;
    }

    if (!IsPublic(responseNamedTypeSymbol))
    {
      problem = "Response (and every containing type) must be public";
      return null;
    }

    IPropertySymbol? itemsPropertySymbol = FindProperty(responseNamedTypeSymbol, itemsProperty);
    ITypeSymbol? itemTypeSymbol = itemsPropertySymbol is null ? null : ElementType(itemsPropertySymbol.Type);
    if (itemTypeSymbol is null)
    {
      problem = $"Response has no public enumerable '{itemsProperty}' property (set ItemsProperty)";
      return null;
    }

    if (!IsPublic(itemTypeSymbol))
    {
      problem = $"item type {itemTypeSymbol.Name} (and every containing type) must be public";
      return null;
    }

    IPropertySymbol? idPropertySymbol = idProperty.Length == 0 ? null : FindProperty(itemTypeSymbol, idProperty);
    if (idPropertySymbol is null)
    {
      problem = $"item type {itemTypeSymbol.Name} has no public IdProperty '{idProperty}'";
      return null;
    }

    if (!IsTypedId(idPropertySymbol.Type))
    {
      problem = $"IdProperty '{idProperty}' is {idPropertySymbol.Type.Name}; it must be a [TypedId] struct";
      return null;
    }

    IPropertySymbol? labelPropertySymbol = labelProperty.Length == 0 ? null : FindProperty(itemTypeSymbol, labelProperty);
    if (labelPropertySymbol is null || labelPropertySymbol.Type.SpecialType != SpecialType.System_String)
    {
      problem = $"item type {itemTypeSymbol.Name} has no public string LabelProperty '{labelProperty}'";
      return null;
    }

    return new ReferenceableResourceShape
    {
      Prefix = prefix,
      DisplayName = displayName,
      Policy = policy,
      ContractType = contractNamedTypeSymbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
      QueryType = queryNamedTypeSymbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
      ResponseType = responseNamedTypeSymbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
      ItemType = itemTypeSymbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
      ItemsProperty = itemsProperty,
      IdProperty = idProperty,
      IdTypeName = idPropertySymbol.Type.Name,
      LabelProperty = labelProperty,
    };
  }

  public static bool IsValidPrefix(string prefix)
  {
    if (prefix.Length == 0 || prefix.Length > MaxPrefixLength || prefix[0] < 'a' || prefix[0] > 'z')
    {
      return false;
    }

    foreach (char character in prefix)
    {
      bool ok = character is (>= 'a' and <= 'z') or (>= '0' and <= '9') or '-';
      if (!ok)
      {
        return false;
      }
    }

    return true;
  }

  private static bool IsPublic(ITypeSymbol typeSymbol)
  {
    if (typeSymbol is IArrayTypeSymbol arrayTypeSymbol)
    {
      return IsPublic(arrayTypeSymbol.ElementType);
    }

    if (typeSymbol is ITypeParameterSymbol)
    {
      return false;
    }

    for (ITypeSymbol? currentTypeSymbol = typeSymbol; currentTypeSymbol is not null; currentTypeSymbol = currentTypeSymbol.ContainingType)
    {
      if (currentTypeSymbol.DeclaredAccessibility != Accessibility.Public)
      {
        return false;
      }
    }

    return typeSymbol is not INamedTypeSymbol { IsGenericType: true } genericNamedTypeSymbol
      || genericNamedTypeSymbol.TypeArguments.All(IsPublic);
  }

  private static IEnumerable<string> RequiredMembers(INamedTypeSymbol namedTypeSymbol)
  {
    for (INamedTypeSymbol? currentNamedTypeSymbol = namedTypeSymbol; currentNamedTypeSymbol is not null; currentNamedTypeSymbol = currentNamedTypeSymbol.BaseType)
    {
      foreach (ISymbol memberSymbol in currentNamedTypeSymbol.GetMembers())
      {
        bool isRequired = memberSymbol switch
        {
          IPropertySymbol propertySymbol => propertySymbol.IsRequired,
          IFieldSymbol fieldSymbol => fieldSymbol.IsRequired,
          _ => false,
        };
        if (isRequired)
        {
          yield return memberSymbol.Name;
        }
      }
    }
  }

  private static string? Named(AttributeData attributeData, string name) =>
    attributeData.NamedArguments.FirstOrDefault(keyValuePair => keyValuePair.Key == name).Value.Value as string;

  private static IPropertySymbol? FindProperty(ITypeSymbol typeSymbol, string name)
  {
    for (ITypeSymbol? currentTypeSymbol = typeSymbol; currentTypeSymbol is not null; currentTypeSymbol = currentTypeSymbol.BaseType)
    {
      IPropertySymbol? propertySymbol = currentTypeSymbol.GetMembers(name).OfType<IPropertySymbol>()
        .FirstOrDefault(static propertySymbol => propertySymbol is { IsStatic: false, DeclaredAccessibility: Accessibility.Public, GetMethod: not null });
      if (propertySymbol is not null)
      {
        return propertySymbol;
      }
    }

    return null;
  }

  private static ITypeSymbol? ElementType(ITypeSymbol typeSymbol)
  {
    if (typeSymbol.SpecialType == SpecialType.System_String)
    {
      return null;
    }

    if (typeSymbol is IArrayTypeSymbol arrayTypeSymbol)
    {
      return arrayTypeSymbol.ElementType;
    }

    IEnumerable<INamedTypeSymbol> candidates = typeSymbol is INamedTypeSymbol namedTypeSymbol
      ? new[] { namedTypeSymbol }.Concat(typeSymbol.AllInterfaces)
      : typeSymbol.AllInterfaces;
    INamedTypeSymbol? enumerableNamedTypeSymbol = candidates.FirstOrDefault(static namedTypeSymbol =>
      namedTypeSymbol.IsGenericType
      && namedTypeSymbol.ConstructedFrom.SpecialType == SpecialType.System_Collections_Generic_IEnumerable_T);
    return enumerableNamedTypeSymbol?.TypeArguments[0];
  }

  private static bool IsGuid(ITypeSymbol typeSymbol) =>
    typeSymbol.Name == "Guid" && typeSymbol.ContainingNamespace?.ToDisplayString() == "System";

  public static bool IsTypedId(ITypeSymbol typeSymbol)
  {
    if (!typeSymbol.IsValueType)
    {
      return false;
    }

    if (typeSymbol.GetAttributes().Any(static attributeData => attributeData.AttributeClass?.Name is "TypedIdAttribute" or "TypedId"))
    {
      return true;
    }

    bool guidValue = typeSymbol.GetMembers("Value").OfType<IPropertySymbol>().Any(static propertySymbol => IsGuid(propertySymbol.Type));
    bool from = typeSymbol.GetMembers("From").OfType<IMethodSymbol>()
      .Any(static methodSymbol => methodSymbol.IsStatic && methodSymbol.Parameters.Length == 1 && IsGuid(methodSymbol.Parameters[0].Type));
    return guidValue && from;
  }
}
