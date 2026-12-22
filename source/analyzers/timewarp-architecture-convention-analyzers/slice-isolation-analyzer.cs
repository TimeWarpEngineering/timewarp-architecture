#region Purpose
// Enforce slice isolation: a type under the configured slice root may not reference types
// owned by a different product slice in the same assembly (TWA0009).
#endregion

#region Design
// Namespace-as-slice (Option A): SliceRoot defaults to {RootNamespace}.Features (optional
// TimeWarpSliceRoot override). Slice id is the full path under the root after stripping
// structural suffixes Pages/Components/Application. Folders are non-normative.
// Tiers: Outside (composition free) · Substrate (bare …Features) · Platform (Applications,
// one-way: product may use it; platform/substrate must not use product) · Product (symmetric).
// Same-assembly only; contracts/metadata free. SimpleNameSyntax walk covers generics.
// [CrossSliceReference(typeof(T), reason)] is edge-scoped and partial-safe via semantic
// GetAttributes. Razor/generated trees out (GeneratedCodeAnalysisFlags.None).
// AnalyzeFile: Opt-out only applies when the target is a product slice (edge into that id).
// IsForbidden: platform / substrate must not reach product without opt-out
#endregion

namespace TimeWarp.Architecture.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public class SliceIsolationAnalyzer : DiagnosticAnalyzer
{
  public const string DiagnosticId = "TWA0009";

  private const string OptOutAttributeFullName = "CrossSliceReferenceAttribute";
  private const string PlatformSliceId = "Applications";
  private const string RootNamespaceProperty = "build_property.RootNamespace";
  private const string SliceRootProperty = "build_property.TimeWarpSliceRoot";

  private static readonly HashSet<string> StructuralSuffixes =
    new(System.StringComparer.Ordinal) { "Pages", "Components", "Application" };

  private static readonly DiagnosticDescriptor RuleDiagnosticDescriptor =
    new
    (
      DiagnosticId,
      title: "Slice references another product slice",
      messageFormat: "Slice '{0}' references '{1}', owned by slice '{2}'; share via Components or contracts, or mark the type [CrossSliceReference(typeof(...), reason)]",
      category: "Design",
      DiagnosticSeverity.Warning,
      isEnabledByDefault: true,
      description: "Slices are independently removable vertical units. A reference from one product slice into another couples them so neither can be deleted cleanly; genuinely shared code belongs in Components or a contracts assembly. Product may depend on the Applications platform slice one-way."
    );

  public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(RuleDiagnosticDescriptor);

  public override void Initialize(AnalysisContext context)
  {
    context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
    context.EnableConcurrentExecution();
    context.RegisterCompilationStartAction(static compilationStartAnalysisContext =>
    {
      string? sliceRoot = ResolveSliceRoot(compilationStartAnalysisContext.Options);
      if (sliceRoot is null) return;

      compilationStartAnalysisContext.RegisterSemanticModelAction(semanticModelAnalysisContext => AnalyzeFile(semanticModelAnalysisContext, sliceRoot));
    });
  }

  private static string? ResolveSliceRoot(AnalyzerOptions analyzerOptions)
  {
    AnalyzerConfigOptions globalAnalyzerConfigOptions = analyzerOptions.AnalyzerConfigOptionsProvider.GlobalOptions;

    if (globalAnalyzerConfigOptions.TryGetValue(SliceRootProperty, out string? overrideRoot) &&
        !string.IsNullOrWhiteSpace(overrideRoot))
    {
      return overrideRoot.Trim();
    }

    if (globalAnalyzerConfigOptions.TryGetValue(RootNamespaceProperty, out string? rootNamespace) &&
        !string.IsNullOrWhiteSpace(rootNamespace))
    {
      return rootNamespace.Trim() + ".Features";
    }

    return null;
  }

  private static void AnalyzeFile(SemanticModelAnalysisContext semanticModelAnalysisContext, string sliceRoot)
  {
    SemanticModel semanticModel = semanticModelAnalysisContext.SemanticModel;
    SyntaxNode rootSyntaxNode = semanticModel.SyntaxTree.GetRoot(semanticModelAnalysisContext.CancellationToken);
    IAssemblySymbol currentAssemblySymbol = semanticModel.Compilation.Assembly;

    foreach (SimpleNameSyntax simpleNameSyntax in rootSyntaxNode.DescendantNodes().OfType<SimpleNameSyntax>())
    {
      ISymbol? symbol = semanticModel.GetSymbolInfo(simpleNameSyntax, semanticModelAnalysisContext.CancellationToken).Symbol;
      if (symbol is null or INamespaceSymbol) continue;
      if (!SymbolEqualityComparer.Default.Equals(symbol.ContainingAssembly, currentAssemblySymbol)) continue;

      INamedTypeSymbol? containingNamedTypeSymbol = GetContainingType(simpleNameSyntax, semanticModel, semanticModelAnalysisContext.CancellationToken);
      if (containingNamedTypeSymbol is null) continue;

      Slice sourceSlice = SliceOf(containingNamedTypeSymbol.ContainingNamespace?.ToDisplayString(), sliceRoot);
      if (sourceSlice.SliceKind == SliceKind.Outside) continue;

      string? targetNamespace = symbol.ContainingNamespace?.ToDisplayString();
      Slice targetSlice = SliceOf(targetNamespace, sliceRoot);

      if (!IsForbidden(sourceSlice, targetSlice)) continue;

      if (targetSlice is { SliceKind: SliceKind.Product, Id: string targetId } &&
          HasOptOutForTarget(containingNamedTypeSymbol, targetId, sliceRoot))
      {
        continue;
      }

      string referenced = ReferencedDisplay(symbol);
      semanticModelAnalysisContext.ReportDiagnostic(
        Diagnostic.Create(RuleDiagnosticDescriptor, simpleNameSyntax.GetLocation(), sourceSlice.Id ?? sourceSlice.SliceKind.ToString(), referenced, targetSlice.Id ?? targetSlice.SliceKind.ToString()));
    }
  }

  private static bool IsForbidden(Slice sourceSlice, Slice targetSlice) =>
    (sourceSlice.SliceKind, targetSlice.SliceKind) switch
    {
      (SliceKind.Product, SliceKind.Product) =>
        !string.Equals(sourceSlice.Id, targetSlice.Id, System.StringComparison.Ordinal),
      (SliceKind.Platform, SliceKind.Product) => true,
      (SliceKind.Substrate, SliceKind.Product) => true,
      _ => false
    };

  private static bool HasOptOutForTarget(INamedTypeSymbol containingNamedTypeSymbol, string targetProductSliceId, string sliceRoot)
  {
    foreach (AttributeData attributeData in containingNamedTypeSymbol.GetAttributes())
    {
      if (attributeData.AttributeClass?.Name is not OptOutAttributeFullName) continue;
      if (attributeData.ConstructorArguments.Length < 1) continue;
      if (attributeData.ConstructorArguments[0].Value is not ITypeSymbol targetTypeSymbol) continue;

      Slice targetSlice = SliceOf(targetTypeSymbol.ContainingNamespace?.ToDisplayString(), sliceRoot);
      if (targetSlice is { SliceKind: SliceKind.Product, Id: string id } &&
          string.Equals(id, targetProductSliceId, System.StringComparison.Ordinal))
      {
        return true;
      }
    }

    return false;
  }

  private static INamedTypeSymbol? GetContainingType(SyntaxNode syntaxNode, SemanticModel semanticModel, System.Threading.CancellationToken cancellationToken)
  {
    TypeDeclarationSyntax? typeDeclarationSyntax = syntaxNode.Ancestors().OfType<TypeDeclarationSyntax>().FirstOrDefault();
    return typeDeclarationSyntax is null
      ? null
      : semanticModel.GetDeclaredSymbol(typeDeclarationSyntax, cancellationToken);
  }

  private static string ReferencedDisplay(ISymbol symbol)
  {
    INamedTypeSymbol? namedTypeSymbol = symbol as INamedTypeSymbol ?? symbol.ContainingType;
    if (namedTypeSymbol is not null) return namedTypeSymbol.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat);
    return symbol.ContainingNamespace?.ToDisplayString() ?? symbol.Name;
  }

  internal static Slice SliceOf(string? namespaceDisplayString, string sliceRoot)
  {
    if (string.IsNullOrEmpty(namespaceDisplayString)) return Slice.OutsideSlice;

    if (string.Equals(namespaceDisplayString, sliceRoot, System.StringComparison.Ordinal))
    {
      return Slice.SubstrateSlice;
    }

    string prefix = sliceRoot + ".";
    if (!namespaceDisplayString.StartsWith(prefix, System.StringComparison.Ordinal))
    {
      return Slice.OutsideSlice;
    }

    string rest = namespaceDisplayString.Substring(prefix.Length);
    if (rest.Length == 0) return Slice.SubstrateSlice;

    var parts = new List<string>(rest.Split('.'));
    while (parts.Count > 0 && StructuralSuffixes.Contains(parts[parts.Count - 1]))
    {
      parts.RemoveAt(parts.Count - 1);
    }

    if (parts.Count == 0) return Slice.SubstrateSlice;

    string id = string.Join(".", parts);
    if (string.Equals(id, PlatformSliceId, System.StringComparison.Ordinal))
    {
      return Slice.Platform(id);
    }

    return Slice.Product(id);
  }

  internal enum SliceKind
  {
    Outside,
    Substrate,
    Platform,
    Product
  }

  internal readonly struct Slice
  {
    public Slice(SliceKind sliceKind, string? id)
    {
      SliceKind = sliceKind;
      Id = id;
    }

    public SliceKind SliceKind { get; }
    public string? Id { get; }

    public static Slice OutsideSlice => new(SliceKind.Outside, null);
    public static Slice SubstrateSlice => new(SliceKind.Substrate, null);
    public static Slice Platform(string id) => new(SliceKind.Platform, id);
    public static Slice Product(string id) => new(SliceKind.Product, id);
  }
}
