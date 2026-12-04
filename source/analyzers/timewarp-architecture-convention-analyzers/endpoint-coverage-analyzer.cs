#region Purpose
// Enforces TWA0006: every routed contract in a server project is served or explicitly opted out.
#endregion

#region Design
// Targets the 405 bug class: a contract with [ApiRoute] but no server endpoint.
// Scope gates keep this quiet outside servers: the analyzer only acts when the compilation
// declares at least one BaseFastEndpoint subclass, and contract discovery walks only
// referenced assemblies named *contracts* that share the server's first name segment
// (web-server <-> web-contracts) — a server referencing another server's contracts as a
// CLIENT (web-server uses api-contracts for the SPA) must not vouch for them.
// TWA0005 (MVC verb mismatch) was retired with BaseEndpoint: FastEndpoints
// are source-generated from the contract's [ApiRoute] verb, so hand-written verb drift cannot
// occur. ID TWA0005 is reserved and must not be reused. Contracts using the manual IApiRequest
// form (no [ApiRoute]) are invisible by design — the attribute is the contract of enforcement.
// [ClientOnlyContract(reason)] is the explicit TWA0006 opt-out — on the routed type OR its
// containing outer operation. Reports with no location (the defect is an absence);
// suppress per-contract via the attribute, not pragmas.
// Discovery via HostedRouteDiscovery (linked shared source shared with generators).
// VerbMismatchId: Retired with MVC BaseEndpoint. Do not reuse this ID.
// Analyze: Collect endpoint subclasses declared (or source-generated) in THIS compilation.
// Analyze: TWA0006 — every routed contract in the PAIRED contracts assemblies must be covered.
// Pairing = shared first name segment (web-server <-> web-contracts): a server may reference
// another server's contracts as a client (web-server references api-contracts for the SPA) and must
// not vouch for those.
#endregion

namespace TimeWarp.Architecture.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public class EndpointCoverageAnalyzer : DiagnosticAnalyzer
{
  public const string VerbMismatchId = "TWA0005";

  public const string MissingEndpointId = "TWA0006";

  private const string Category = "Design";

  private static readonly DiagnosticDescriptor MissingEndpointDiagnosticDescriptor =
    new
    (
      MissingEndpointId,
      title: "Routed contract has no server endpoint",
      messageFormat: "Contract '{0}' declares route '{1}' ({2}) but no endpoint in this project serves it; add an endpoint or mark the contract [ClientOnlyContract(reason)]",
      Category,
      DiagnosticSeverity.Warning,
      isEnabledByDefault: true,
      description: "A contract with [ApiRoute] promises a server endpoint. Absence is the 405 bug class; deliberate absence must be declared with [ClientOnlyContract].",
      customTags: WellKnownDiagnosticTags.CompilationEnd
    );

  public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
    ImmutableArray.Create(MissingEndpointDiagnosticDescriptor);

  public override void Initialize(AnalysisContext context)
  {
    context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
    context.EnableConcurrentExecution();
    context.RegisterCompilationAction(Analyze);
  }

  private static void Analyze(CompilationAnalysisContext compilationAnalysisContext)
  {
    INamedTypeSymbol? baseFastEndpointNamedTypeSymbol = compilationAnalysisContext.Compilation.GetTypeByMetadataName("TimeWarp.Foundation.Features.BaseFastEndpoint`2");
    if (baseFastEndpointNamedTypeSymbol is null) return;

    var covered = new HashSet<INamedTypeSymbol>(SymbolEqualityComparer.Default);

    foreach (INamedTypeSymbol namedTypeSymbol in HostedRouteDiscovery.GetAllTypes(compilationAnalysisContext.Compilation.Assembly.GlobalNamespace))
    {
      for (INamedTypeSymbol? baseNamedTypeSymbol = namedTypeSymbol.BaseType; baseNamedTypeSymbol is not null; baseNamedTypeSymbol = baseNamedTypeSymbol.BaseType)
      {
        INamedTypeSymbol originalNamedTypeSymbol = baseNamedTypeSymbol.OriginalDefinition;
        if (!SymbolEqualityComparer.Default.Equals(originalNamedTypeSymbol, baseFastEndpointNamedTypeSymbol)) continue;

        if (baseNamedTypeSymbol.TypeArguments[0] is INamedTypeSymbol requestNamedTypeSymbol)
        {
          covered.Add(requestNamedTypeSymbol);
        }

        break;
      }
    }

    if (covered.Count == 0) return;

    IEnumerable<IAssemblySymbol> contractAssemblies = HostedRouteDiscovery.GetPairedContractAssemblies(compilationAnalysisContext.Compilation);

    foreach (IAssemblySymbol assemblySymbol in contractAssemblies)
    {
      foreach (INamedTypeSymbol typeNamedTypeSymbol in HostedRouteDiscovery.GetAllTypes(assemblySymbol.GlobalNamespace))
      {
        if (!HostedRouteDiscovery.TryGetRoutedRequest(typeNamedTypeSymbol, out RoutedRequestInfo routedRequestInfo))
        {
          continue;
        }

        if (!covered.Contains(typeNamedTypeSymbol))
        {
          compilationAnalysisContext.ReportDiagnostic(Diagnostic.Create(
            MissingEndpointDiagnosticDescriptor, Location.None, typeNamedTypeSymbol.ToDisplayString(), routedRequestInfo.RouteTemplate, routedRequestInfo.HttpVerbName));
        }
      }
    }
  }
}
