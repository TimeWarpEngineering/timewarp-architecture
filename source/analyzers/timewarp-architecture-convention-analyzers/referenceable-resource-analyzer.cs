#region Purpose
// Enforces the [ReferenceableResource] contract shape (TWA0033) and unique @ prefixes (TWA0034).
#endregion

#region Design
// Runs on the contracts compilation, where the attribute is written, so the warning
// lands on the attribute. Shape rules live in ReferenceableResourceShape (shared with the SPA
// registry generator, which skips any contract this analyzer flags). TWA0034 is a compilation-end
// check: every marked contract with the same prefix is reported, since none of them is the
// obvious winner. Prefixes are compared ordinally; the shape rule already forces lowercase.
#endregion

namespace TimeWarp.Architecture.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class ReferenceableResourceAnalyzer : DiagnosticAnalyzer
{
  public const string ShapeId = "TWA0033";
  public const string DuplicatePrefixId = "TWA0034";

  private const string Category = "Design";

  private static readonly DiagnosticDescriptor ShapeDiagnosticDescriptor =
    new
    (
      ShapeId,
      title: "[ReferenceableResource] contract has the wrong shape",
      messageFormat: "Contract '{0}' is marked [ReferenceableResource] but {1}; it is left out of the @ registry",
      Category,
      DiagnosticSeverity.Warning,
      isEnabledByDefault: true,
      description: "A referenceable resource is a list query the Ask composer calls as the user: [ApiEndpoint] + [EndpointAuthorize(Policy = ...)], a public nested IApiRequest Query with a public parameterless constructor, a settable string Search and no other required member, a public nested Response class with an enumerable items property of a public item type, and items carrying a [TypedId] IdProperty and a string LabelProperty."
    );

  private static readonly DiagnosticDescriptor DuplicatePrefixDiagnosticDescriptor =
    new
    (
      DuplicatePrefixId,
      title: "Duplicate [ReferenceableResource] prefix",
      messageFormat: "Prefix '{0}' on '{1}' is also used by {2}; @ prefixes must be unique",
      Category,
      DiagnosticSeverity.Warning,
      isEnabledByDefault: true,
      description: "Each @prefix:id token names one resource type, so two contracts cannot share a prefix.",
      customTags: WellKnownDiagnosticTags.CompilationEnd
    );

  public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
    ImmutableArray.Create(ShapeDiagnosticDescriptor, DuplicatePrefixDiagnosticDescriptor);

  public override void Initialize(AnalysisContext context)
  {
    context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
    context.EnableConcurrentExecution();
    context.RegisterCompilationStartAction(static compilationStartAnalysisContext =>
    {
      ConcurrentBag<(string Prefix, string Contract, Location Location)> prefixes = [];
      compilationStartAnalysisContext.RegisterSymbolAction(symbolAnalysisContext => Analyze(symbolAnalysisContext, prefixes), SymbolKind.NamedType);
      compilationStartAnalysisContext.RegisterCompilationEndAction(compilationAnalysisContext => ReportDuplicates(compilationAnalysisContext, prefixes));
    });
  }

  private static void Analyze
  (
    SymbolAnalysisContext symbolAnalysisContext,
    ConcurrentBag<(string Prefix, string Contract, Location Location)> prefixes
  )
  {
    var namedTypeSymbol = (INamedTypeSymbol)symbolAnalysisContext.Symbol;
    AttributeData? attributeData = ReferenceableResourceShape.FindAttribute(namedTypeSymbol);
    if (attributeData is null) return;

    Location location = attributeData.ApplicationSyntaxReference?.GetSyntax(symbolAnalysisContext.CancellationToken).GetLocation()
      ?? namedTypeSymbol.Locations.FirstOrDefault() ?? Location.None;

    var referenceableResourceShape = ReferenceableResourceShape.Read(namedTypeSymbol, attributeData, out string? problem);
    if (referenceableResourceShape is null)
    {
      symbolAnalysisContext.ReportDiagnostic(Diagnostic.Create(ShapeDiagnosticDescriptor, location, namedTypeSymbol.ToDisplayString(), problem));
      return;
    }

    prefixes.Add((referenceableResourceShape.Prefix, namedTypeSymbol.ToDisplayString(), location));
  }

  private static void ReportDuplicates
  (
    CompilationAnalysisContext compilationAnalysisContext,
    ConcurrentBag<(string Prefix, string Contract, Location Location)> prefixes
  )
  {
    foreach (IGrouping<string, (string Prefix, string Contract, Location Location)> groupGrouping in prefixes
      .GroupBy(static entry => entry.Prefix, System.StringComparer.Ordinal))
    {
      List<(string Prefix, string Contract, Location Location)> entries = [.. groupGrouping.OrderBy(static e => e.Contract, System.StringComparer.Ordinal)];
      if (entries.Count < 2) continue;

      foreach ((string prefix, string contract, Location location) in entries)
      {
        string others = string.Join(", ", entries.Where(e => e.Contract != contract).Select(static e => "'" + e.Contract + "'"));
        compilationAnalysisContext.ReportDiagnostic(Diagnostic.Create(DuplicatePrefixDiagnosticDescriptor, location, prefix, contract, others));
      }
    }
  }
}
