#region Purpose
// Collector for FastEndpointSourceGenerator: finds [ApiEndpoint] contracts in allow-listed marked
// referenced assemblies and checks the allow-list.
#endregion
#region Design
// DiscoverCandidates: ClientOnly on outer or nested → not hosted (TWA0020 warns separately).
#endregion

namespace TimeWarp.Architecture.Analyzers;

internal static class FastEndpointCollector
{
  internal static ImmutableArray<string> FindMissingContractAssemblies(
    Compilation compilation,
    FastEndpointGenerationOptions fastEndpointGenerationOptions)
  {
    if (!fastEndpointGenerationOptions.Enabled)
    {
      return ImmutableArray<string>.Empty;
    }

    if (fastEndpointGenerationOptions.ContractAssemblies.IsDefaultOrEmpty)
    {
      return ImmutableArray.Create(
        "the property is empty or unset; set it to the hosted contracts AssemblyName (web-contracts, api-contracts)");
    }

    var markedNames = HostedRouteDiscovery.GetMarkedReferencedAssemblies(compilation)
      .Select(static assemblySymbol => assemblySymbol.Name)
      .ToImmutableHashSet(StringComparer.OrdinalIgnoreCase);

    ImmutableArray<string>.Builder missingBuilder = ImmutableArray.CreateBuilder<string>();
    foreach (string configured in fastEndpointGenerationOptions.ContractAssemblies)
    {
      if (!markedNames.Contains(configured))
      {
        missingBuilder.Add(
          $"'{configured}' matches no marked referenced assembly (typo, renamed AssemblyName, or missing [assembly: ApiEndpointsEmbedded])");
      }
    }

    return missingBuilder.ToImmutable();
  }

  internal static ImmutableArray<EndpointEmitModel> DiscoverCandidates(
    Compilation compilation,
    ImmutableArray<string> contractAssemblies)
  {
    INamedTypeSymbol? apiEndpointAttributeNamedTypeSymbol =
      compilation.GetTypeByMetadataName(HostedRouteDiscovery.ApiEndpointAttributeFullName);
    if (apiEndpointAttributeNamedTypeSymbol is null)
    {
      return ImmutableArray<EndpointEmitModel>.Empty;
    }

    var allowed = contractAssemblies.ToImmutableHashSet(StringComparer.OrdinalIgnoreCase);

    ImmutableArray<EndpointEmitModel>.Builder builder = ImmutableArray.CreateBuilder<EndpointEmitModel>();

    foreach (IAssemblySymbol assemblySymbol in HostedRouteDiscovery.GetMarkedReferencedAssemblies(compilation))
    {
      if (!allowed.Contains(assemblySymbol.Name))
      {
        continue;
      }

      foreach (INamespaceSymbol namespaceSymbol in HostedRouteDiscovery.GetAllNamespaces(assemblySymbol.GlobalNamespace))
      {
        foreach (INamedTypeSymbol namedTypeSymbol in namespaceSymbol.GetTypeMembers())
        {
          bool hasApiEndpoint = namedTypeSymbol.GetAttributes().Any(attributeData =>
            SymbolEqualityComparer.Default.Equals(attributeData.AttributeClass, apiEndpointAttributeNamedTypeSymbol)
            || attributeData.AttributeClass?.Name == HostedRouteDiscovery.ApiEndpointAttributeSimpleName);
          if (!hasApiEndpoint)
          {
            continue;
          }

          INamedTypeSymbol? requestClassNamedTypeSymbol = namedTypeSymbol.GetTypeMembers()
            .FirstOrDefault(static namedTypeSymbol => namedTypeSymbol.Name is "Query" or "Command");

          if (HostedRouteDiscovery.HasClientOnlyOnOperationOrRequest(namedTypeSymbol, requestClassNamedTypeSymbol))
          {
            continue;
          }

          builder.Add(EndpointEmitModel.FromSymbol(namedTypeSymbol));
        }
      }
    }

    builder.Sort(static (leftEndpointEmitModel, rightEndpointEmitModel) =>
    {
      int namespaceOrder = string.CompareOrdinal(leftEndpointEmitModel.Namespace, rightEndpointEmitModel.Namespace);
      return namespaceOrder != 0
        ? namespaceOrder
        : string.CompareOrdinal(leftEndpointEmitModel.ClassName, rightEndpointEmitModel.ClassName);
    });

    return builder.ToImmutable();
  }
}
