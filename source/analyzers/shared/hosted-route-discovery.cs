#region Purpose
// Shared symbol-walk helpers for discovering hosted [ApiEndpoint]/[ApiRoute] operations across
// generators (FastEndpoint, ingress) and convention analyzers (endpoint coverage, policy agreement).
#endregion

#region Design
// Linked into BOTH TimeWarp.Architecture.Generators and TimeWarp.Architecture.Analyzers via
// <Compile Include Link=…> — no ProjectReference between those packages.
// [ApiRoute] is matched by FQN (TimeWarp.Foundation.Features.ApiRouteAttribute): the contracts
// generator emits that public type via post-init, so a simple-name match would
// collide with any other ApiRouteAttribute and ForAttributeWithMetadataName would be unusable.
// Compare namespace+name strings, not GetTypeByMetadataName + SymbolEqualityComparer — each
// contracts assembly has its own generated copy of the attribute type.
// ClientOnly stays simple-name (handwritten in foundation-contracts; not this task).
// ClientOnly = outer operation OR nested Query/Command: either placement means "not hosted" for
// generators/ingress and for TWA0006 coverage opt-out.
// TryGetHostedOperation is the generation/ingress gate: [ApiEndpoint] + nested Query|Command +
// RouteTemplate is the server form (ApiRouteTemplate.ServerTemplate): a typed-id segment reads as
// its guid constraint, as the contract's generated RouteTemplate does.
// [ApiRoute] + !ClientOnly. TryGetRoutedRequest is the coverage gate: any type carrying [ApiRoute]
// (typically nested Query/Command), with ClientOnly checked on self and containing type.
// GetPairedContractAssemblies is the TWA0006/TWA0024 family pairing (web-server ↔ web-contracts):
// a server referencing another family's contracts as a client must not vouch for them.
// GetAllNamespaces / GetAllTypes replace the triplicated private copies that previously drifted.
// Host generators (FastEndpoint, ingress, mock-registry) walk only assemblies stamped with
// [assembly: ApiEndpointsEmbedded] (TypedId's TypedIdsEmbedded filter). MSBuild hands the
// compiler the transitive reference closure; without the marker every framework namespace tree
// would be walked on each host compilation. The public attribute lives in the attributes package
// (contracts already reference it); attaching Generators to contracts would also run TWA0001.
// The FastEndpoint generator still stamps an internal copy when it runs on a compilation that
// declares [ApiEndpoint] (test harness). Match is simple name either way.
// Convention analyzers keep GetPairedContractAssemblies (name-prefix pairing) — do not fold
// that into the marker filter.
// ResolveHttpVerbName returns null when the value cannot be mapped to a named enum field.
// Callers report TWE007 and skip. A non-enum constant is accepted only when it is a known verb
// name; the method never invents Get.
#endregion

namespace TimeWarp.Architecture.Analyzers;

internal static class HostedRouteDiscovery
{
  public const string ApiEndpointAttributeFullName = "TimeWarp.Architecture.Attributes.ApiEndpointAttribute";
  public const string ApiEndpointAttributeSimpleName = "ApiEndpointAttribute";
  public const string ApiEndpointsEmbeddedAttributeSimpleName = "ApiEndpointsEmbeddedAttribute";
  public const string ApiRouteAttributeFullName = "TimeWarp.Foundation.Features.ApiRouteAttribute";
  public const string ClientOnlyContractAttributeSimpleName = "ClientOnlyContractAttribute";

  public static bool IsApiRouteAttribute(AttributeData attributeData)
    => HasMetadataName(attributeData.AttributeClass, ApiRouteAttributeFullName);

  public static bool HasMetadataName(INamedTypeSymbol? namedTypeSymbol, string fullName)
  {
    if (namedTypeSymbol is null)
      return false;

    if (namedTypeSymbol.ContainingNamespace is not { IsGlobalNamespace: false } containingNamespaceSymbol)
      return namedTypeSymbol.Name == fullName;

    return containingNamespaceSymbol.ToDisplayString() + "." + namedTypeSymbol.Name == fullName;
  }

  public static IEnumerable<INamespaceSymbol> GetAllNamespaces(INamespaceSymbol rootNamespaceSymbol)
  {
    yield return rootNamespaceSymbol;
    foreach (INamespaceSymbol childNamespaceSymbol in rootNamespaceSymbol.GetNamespaceMembers())
    {
      foreach (INamespaceSymbol descendantNamespaceSymbol in GetAllNamespaces(childNamespaceSymbol))
      {
        yield return descendantNamespaceSymbol;
      }
    }
  }

  public static IEnumerable<INamedTypeSymbol> GetAllTypes(INamespaceSymbol rootNamespaceSymbol)
  {
    foreach (INamespaceOrTypeSymbol memberNamespaceOrTypeSymbol in rootNamespaceSymbol.GetMembers())
    {
      switch (memberNamespaceOrTypeSymbol)
      {
        case INamespaceSymbol namespaceSymbol:
          foreach (INamedTypeSymbol nestedNamedTypeSymbol in GetAllTypes(namespaceSymbol))
          {
            yield return nestedNamedTypeSymbol;
          }

          break;
        case INamedTypeSymbol namedTypeSymbol:
          yield return namedTypeSymbol;
          foreach (INamedTypeSymbol otherNestedNamedTypeSymbol in AllNested(namedTypeSymbol))
          {
            yield return otherNestedNamedTypeSymbol;
          }

          break;
        default:
          break;
      }
    }
  }

  public static bool HasClientOnly(INamedTypeSymbol namedTypeSymbol)
    => namedTypeSymbol.GetAttributes().Any(static attributeData =>
      attributeData.AttributeClass?.Name == ClientOnlyContractAttributeSimpleName);

  public static bool HasClientOnlyOnOperationOrRequest(INamedTypeSymbol operationNamedTypeSymbol, INamedTypeSymbol? requestNamedTypeSymbol)
    => HasClientOnly(operationNamedTypeSymbol) || (requestNamedTypeSymbol is not null && HasClientOnly(requestNamedTypeSymbol));

  public static bool TryGetHostedOperation(INamedTypeSymbol namedTypeSymbol, out HostedOperationInfo hostedOperationInfo)
  {
    hostedOperationInfo = default;

    if (!namedTypeSymbol.GetAttributes().Any(static attributeData => attributeData.AttributeClass?.Name == ApiEndpointAttributeSimpleName))
    {
      return false;
    }

    INamedTypeSymbol? requestClassNamedTypeSymbol = namedTypeSymbol.GetTypeMembers()
      .FirstOrDefault(static namedTypeSymbol => namedTypeSymbol.Name is "Query" or "Command");
    if (requestClassNamedTypeSymbol is null)
    {
      return false;
    }

    if (HasClientOnlyOnOperationOrRequest(namedTypeSymbol, requestClassNamedTypeSymbol))
    {
      return false;
    }

    AttributeData? apiRouteAttributeData = requestClassNamedTypeSymbol.GetAttributes()
      .FirstOrDefault(static attributeData => IsApiRouteAttribute(attributeData));
    if (apiRouteAttributeData is null || apiRouteAttributeData.ConstructorArguments.Length < 2)
    {
      return false;
    }

    string? template = apiRouteAttributeData.ConstructorArguments[0].Value?.ToString();
    if (string.IsNullOrWhiteSpace(template))
    {
      return false;
    }

    string? verb = ResolveHttpVerbName(apiRouteAttributeData.ConstructorArguments[1]);
    hostedOperationInfo = new HostedOperationInfo(
      OperationNamedTypeSymbol: namedTypeSymbol,
      RequestNamedTypeSymbol: requestClassNamedTypeSymbol,
      RouteTemplate: ApiRouteTemplate.ServerTemplate(template),
      HttpVerbName: verb,
      ApiRouteAttributeData: apiRouteAttributeData);
    return true;
  }

  public static bool TryGetRoutedRequest(INamedTypeSymbol namedTypeSymbol, out RoutedRequestInfo routedRequestInfo)
  {
    routedRequestInfo = default;

    AttributeData? apiRouteAttributeData = namedTypeSymbol.GetAttributes()
      .FirstOrDefault(static attributeData => IsApiRouteAttribute(attributeData));
    if (apiRouteAttributeData is null || apiRouteAttributeData.ConstructorArguments.Length < 2)
    {
      return false;
    }

    if (HasClientOnly(namedTypeSymbol))
    {
      return false;
    }

    if (namedTypeSymbol.ContainingType is INamedTypeSymbol containingNamedTypeSymbol && HasClientOnly(containingNamedTypeSymbol))
    {
      return false;
    }

    string? template = apiRouteAttributeData.ConstructorArguments[0].Value?.ToString();
    string? verb = ResolveHttpVerbName(apiRouteAttributeData.ConstructorArguments[1]);

    routedRequestInfo = new RoutedRequestInfo(
      RequestNamedTypeSymbol: namedTypeSymbol,
      RouteTemplate: template is null ? "?" : ApiRouteTemplate.ServerTemplate(template),
      HttpVerbName: verb ?? apiRouteAttributeData.ConstructorArguments[1].Value?.ToString() ?? "?",
      ApiRouteAttributeData: apiRouteAttributeData);
    return true;
  }

  public static string? ResolveHttpVerbName(TypedConstant verbArgumentTypedConstant)
  {
    if (verbArgumentTypedConstant.Type is INamedTypeSymbol { TypeKind: TypeKind.Enum } enumNamedTypeSymbol)
    {
      IFieldSymbol? fieldSymbol = enumNamedTypeSymbol.GetMembers().OfType<IFieldSymbol>()
        .FirstOrDefault(fieldSymbol => fieldSymbol.HasConstantValue && Equals(fieldSymbol.ConstantValue, verbArgumentTypedConstant.Value));
      if (fieldSymbol is not null)
      {
        return fieldSymbol.Name;
      }
    }

    string? raw = verbArgumentTypedConstant.Value?.ToString();
    if (raw is not null && IsAllowedHttpVerbName(raw))
    {
      return raw;
    }

    return null;
  }

  public static bool IsAllowedHttpVerbName(string httpVerb)
    => httpVerb is "Get" or "Post" or "Put" or "Delete" or "Patch" or "Head" or "Options";

  public static string? ConvertHttpVerbToMethodName(string httpVerb)
    => IsAllowedHttpVerbName(httpVerb) ? httpVerb : null;

  public static bool HasApiEndpointsEmbedded(IAssemblySymbol assemblySymbol)
    => assemblySymbol.GetAttributes().Any(static attributeData =>
      attributeData.AttributeClass?.Name == ApiEndpointsEmbeddedAttributeSimpleName);

  public static IEnumerable<IAssemblySymbol> GetMarkedReferencedAssemblies(Compilation compilation)
    => compilation.SourceModule.ReferencedAssemblySymbols.Where(HasApiEndpointsEmbedded);

  public static bool CompilationDeclaresApiEndpoint(Compilation compilation)
  {
    foreach (INamedTypeSymbol namedTypeSymbol in GetAllTypes(compilation.Assembly.GlobalNamespace))
    {
      if (namedTypeSymbol.GetAttributes().Any(static attributeData =>
        attributeData.AttributeClass?.Name == ApiEndpointAttributeSimpleName))
      {
        return true;
      }
    }

    return false;
  }

  public static IEnumerable<IAssemblySymbol> GetPairedContractAssemblies(Compilation compilation)
  {
    string sourcePrefix = FirstSegment(compilation.Assembly.Name);
    return compilation.SourceModule.ReferencedAssemblySymbols
      .Where(assemblySymbol => assemblySymbol.Name.Contains("contracts", StringComparison.OrdinalIgnoreCase)
        && string.Equals(FirstSegment(assemblySymbol.Name), sourcePrefix, StringComparison.OrdinalIgnoreCase))
      .Concat([compilation.Assembly]);
  }

  private static string FirstSegment(string assemblyName)
  {
    int cut = assemblyName.IndexOfAny(['-', '.']);
    return cut < 0 ? assemblyName : assemblyName[..cut];
  }

  private static IEnumerable<INamedTypeSymbol> AllNested(INamedTypeSymbol namedTypeSymbol)
  {
    foreach (INamedTypeSymbol nestedNamedTypeSymbol in namedTypeSymbol.GetTypeMembers())
    {
      yield return nestedNamedTypeSymbol;
      foreach (INamedTypeSymbol deeperNamedTypeSymbol in AllNested(nestedNamedTypeSymbol))
      {
        yield return deeperNamedTypeSymbol;
      }
    }
  }
}

internal readonly record struct HostedOperationInfo(
  INamedTypeSymbol OperationNamedTypeSymbol,
  INamedTypeSymbol RequestNamedTypeSymbol,
  string RouteTemplate,
  string? HttpVerbName,
  AttributeData ApiRouteAttributeData);

internal readonly record struct RoutedRequestInfo(
  INamedTypeSymbol RequestNamedTypeSymbol,
  string RouteTemplate,
  string HttpVerbName,
  AttributeData ApiRouteAttributeData);
