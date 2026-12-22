#region Purpose
// Requires [Operation] with a Description (TWA0035, warning) on a routed contract's request, so
// every served operation has a transport-neutral name and summary.
#endregion

#region Design
// TimeWarp.Contracts gives a contract one name and description that HTTP, CLI, and MCP
// hosts share. raised the rule from info to warning (warnings are errors) once every
// hosted contract carried one: the OpenAPI operationId is the [Operation] name and the OpenAPI
// summary is its Description, so a contract without either publishes an unnamed or
// unsummarized operation. A missing, empty, or whitespace Description is reported like a missing
// attribute. Since task 562-002 nothing falls back to an XML doc comment: the OpenAPI summary is
// [Operation].Description and the description is [Operation].Details, so this rule is the only
// thing that keeps a summary on every operation.
// Routed = HostedRouteDiscovery.TryGetRoutedRequest, the TWA0006 coverage gate: a type carrying
// [ApiRoute] whose own type and containing type are not [ClientOnlyContract]. That covers every
// [ApiEndpoint] contract the FastEndpoint generator hosts and a routed contract a server serves
// with a hand-written endpoint, which reads the same generated OperationDescription constant.
// Unrouted and client-only contracts are never reported, because no server publishes them.
// [Operation] is matched by FQN (TimeWarp.Contracts.OperationAttribute), the name the contracts
// generator and EndpointEmitModel read, so a foreign OperationAttribute does not count. A
// whitespace name counts as missing: the generators treat it as no operation, and the attribute
// constructor throws on it. One descriptor carries both cases; the second message argument says
// which part is missing.
// Location = the request class identifier on the declaration that carries [ApiRoute], which is
// where the attribute goes. Generated partial declarations are never the location.
// SymbolAction on NamedType, like EndpointAuthPostureAnalyzer: one contract's own attributes.
#endregion

namespace TimeWarp.Architecture.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public class OperationAttributeAnalyzer : DiagnosticAnalyzer
{
  public const string MissingOperationId = "TWA0035";

  private const string Category = "Design";
  private const string OperationAttributeFullName = "TimeWarp.Contracts.OperationAttribute";

  private static readonly DiagnosticDescriptor MissingOperationDiagnosticDescriptor =
    new
    (
      MissingOperationId,
      title: "Routed contract has no [Operation] with a Description",
      messageFormat: "'{0}' is routed but {1} — add [Operation(\"<resource>.<action>\", Description = \"...\")] so HTTP, CLI, and MCP share one operation name and summary",
      Category,
      DiagnosticSeverity.Warning,
      isEnabledByDefault: true,
      description: "TimeWarp.Contracts' [Operation] gives a request its transport-neutral name and description. The OpenAPI operationId is the name, the OpenAPI summary is the Description, and the OpenAPI description is Details; no XML doc comment is read. CLI and MCP hosts read the same values. A whitespace name or Description counts as missing."
    );

  public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
    ImmutableArray.Create(MissingOperationDiagnosticDescriptor);

  public override void Initialize(AnalysisContext context)
  {
    context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
    context.EnableConcurrentExecution();
    context.RegisterSymbolAction(Analyze, SymbolKind.NamedType);
  }

  private static void Analyze(SymbolAnalysisContext symbolAnalysisContext)
  {
    var namedTypeSymbol = (INamedTypeSymbol)symbolAnalysisContext.Symbol;
    if (!HostedRouteDiscovery.TryGetRoutedRequest(namedTypeSymbol, out RoutedRequestInfo routedRequestInfo))
      return;

    string? missing = MissingPart(routedRequestInfo.RequestNamedTypeSymbol);
    if (missing is null)
      return;

    Location location = routedRequestInfo.ApiRouteAttributeData.ApplicationSyntaxReference?
        .GetSyntax(symbolAnalysisContext.CancellationToken)
        .FirstAncestorOrSelf<ClassDeclarationSyntax>()?
        .Identifier.GetLocation()
      ?? routedRequestInfo.RequestNamedTypeSymbol.Locations.FirstOrDefault()
      ?? Location.None;

    symbolAnalysisContext.ReportDiagnostic(Diagnostic.Create(MissingOperationDiagnosticDescriptor, location, routedRequestInfo.RequestNamedTypeSymbol.ToDisplayString(), missing));
  }

  private static string? MissingPart(INamedTypeSymbol requestNamedTypeSymbol)
  {
    AttributeData? operationAttributeData = requestNamedTypeSymbol.GetAttributes().FirstOrDefault(static attributeData =>
      HostedRouteDiscovery.HasMetadataName(attributeData.AttributeClass, OperationAttributeFullName)
      && attributeData.ConstructorArguments.Length > 0
      && attributeData.ConstructorArguments[0].Value is string name
      && !string.IsNullOrWhiteSpace(name));
    if (operationAttributeData is null)
      return "has no [Operation]";

    bool hasDescription = operationAttributeData.NamedArguments.Any(static argumentKeyValuePair =>
      argumentKeyValuePair.Key == "Description"
      && argumentKeyValuePair.Value.Value is string description
      && !string.IsNullOrWhiteSpace(description));
    return hasDescription ? null : "its [Operation] has no Description";
  }
}
