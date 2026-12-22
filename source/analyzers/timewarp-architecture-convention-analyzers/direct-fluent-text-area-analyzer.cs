#region Purpose
// TWA0032: Multi-line text in the SPA renders through the shared components/forms/TextArea.razor.
// A raw FluentTextArea anywhere else is reported.
#endregion

#region Design
// FluentTextArea's visible box is its shadow part="root", sized by --inline-size (default 18rem)
// and --min-block-size. Width="100%" and `block` on the host do not reach it, so every page that
// used the raw control had to remember page CSS. fixed /Feedback that way and
// found the same narrow box on the admin and permalink pages. TextArea.razor owns that sizing
// once; this rule turns "remember to use it" into a build failure (standing directive: prefer
// analyzers over convention-by-memory).
//
// Detection: an OpenComponent<FluentTextArea> invocation (Microsoft.FluentUI.AspNetCore.Components)
// in a Blazor WASM compilation. Razor markup and hand-written RenderTreeBuilder code both compile
// to that call. Scope and generated-code handling follow TWA0025: razor/cshtml-generated trees are
// analyzed, other generated trees are exempt.
//
// Host exemption is by project-relative path, not namespace: the tree name ends in
// components/forms/TextArea_razor.g.cs (the Razor generator's hint name) or
// components_forms_TextArea_razor.g.cs, or the #line mapped path ends in
// components/forms/TextArea.razor (either separator). The folder survives a template root
// namespace rename; a same-named TextArea.razor in another folder is still reported. Opt-out: [DirectFluentTextArea("reason")] on the component or a containing type,
// matched by simple name. An empty or whitespace reason does not opt out.
// Initialize: Deliberately NOT GeneratedCodeAnalysisFlags.None: razor markup lives in generated
// trees.
// ReportLocation: Razor emits OpenComponent under #line hidden, so its own location points into the
// .g.cs. The component's parameters carry #line mappings to the .razor tag; report on the first one
// before CloseComponent so the error lands on the markup. Fall back to the invocation.
// EndsWithSegment: True when path is suffix or ends with separator + suffix, so
// "xcomponents/forms/…" does not match.
// HasOptOutAttribute: Match by simple name to avoid a ProjectReference on the Attributes assembly.
#endregion

namespace TimeWarp.Architecture.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class DirectFluentTextAreaAnalyzer : DiagnosticAnalyzer
{
  public const string DiagnosticId = "TWA0032";

  private const string BlazorWasmSdkProperty = "build_property.UsingMicrosoftNETSdkBlazorWebAssembly";
  private const string FluentTextAreaTypeName = "FluentTextArea";
  private const string FluentUiNamespace = "Microsoft.FluentUI.AspNetCore.Components";
  private const string OpenComponentMethodName = "OpenComponent";
  private const string CloseComponentMethodName = "CloseComponent";
  private const string HostPath = "components/forms/TextArea.razor";
  private const string HostGeneratedPath = "components/forms/TextArea_razor.g.cs";
  private const string HostGeneratedFileName = "components_forms_TextArea_razor.g.cs";
  private const string DirectFluentTextAreaAttributeName = "DirectFluentTextAreaAttribute";

  private static readonly DiagnosticDescriptor RuleDiagnosticDescriptor =
    new
    (
      DiagnosticId,
      title: "Multi-line text uses the shared TextArea component",
      messageFormat: "Raw FluentTextArea outside components/forms/TextArea.razor. Use <TextArea> so the box fills its field and resizes. [DirectFluentTextArea(reason)] on the component opts out.",
      category: "Design",
      DiagnosticSeverity.Warning,
      isEnabledByDefault: true,
      description: "FluentTextArea's visible box is its shadow part=\"root\", whose --inline-size defaults to 18rem; Width=\"100%\" on the host does not size it. The shared TextArea component sets the shadow sizing custom properties once, so pages and feature components render <TextArea>, never a raw FluentTextArea."
    );

  public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(RuleDiagnosticDescriptor);

  public override void Initialize(AnalysisContext context)
  {
    context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.Analyze | GeneratedCodeAnalysisFlags.ReportDiagnostics);
    context.EnableConcurrentExecution();
    context.RegisterCompilationStartAction(static compilationStartAnalysisContext =>
    {
      if (!IsBlazorWebAssemblyCompilation(compilationStartAnalysisContext.Options)) return;

      compilationStartAnalysisContext.RegisterOperationAction(AnalyzeInvocation, OperationKind.Invocation);
    });
  }

  private static bool IsBlazorWebAssemblyCompilation(AnalyzerOptions analyzerOptions) =>
    analyzerOptions.AnalyzerConfigOptionsProvider.GlobalOptions
      .TryGetValue(BlazorWasmSdkProperty, out string? value)
    && string.Equals(value?.Trim(), "true", StringComparison.OrdinalIgnoreCase);

  private static void AnalyzeInvocation(OperationAnalysisContext operationAnalysisContext)
  {
    var invocationOperation = (IInvocationOperation)operationAnalysisContext.Operation;
    if (!string.Equals(invocationOperation.TargetMethod.Name, OpenComponentMethodName, StringComparison.Ordinal))
      return;

    if (invocationOperation.TargetMethod.TypeArguments.Length != 1)
      return;

    if (!IsFluentTextAreaType(invocationOperation.TargetMethod.TypeArguments[0]))
      return;

    SyntaxTree syntaxTree = invocationOperation.Syntax.SyntaxTree;
    string path = syntaxTree.FilePath ?? string.Empty;
    if (!IsRazorGeneratedPath(path) && IsGeneratedPath(path))
      return;

    if (IsHostPath(path))
      return;

    FileLinePositionSpan mappedFileLinePositionSpan = invocationOperation.Syntax.GetLocation().GetMappedLineSpan();
    if (mappedFileLinePositionSpan.HasMappedPath && IsHostPath(mappedFileLinePositionSpan.Path))
      return;

    if (HasOptOut(operationAnalysisContext.ContainingSymbol))
      return;

    operationAnalysisContext.ReportDiagnostic(Diagnostic.Create(RuleDiagnosticDescriptor, ReportLocation(invocationOperation)));
  }

  private static Location ReportLocation(IInvocationOperation invocationOperation)
  {
    Location fallbackLocation = invocationOperation.Syntax.GetLocation();
    IOperation? statementOperation = invocationOperation.Parent is IExpressionStatementOperation ? invocationOperation.Parent : invocationOperation;
    if (statementOperation?.Parent is not IBlockOperation blockOperation)
      return fallbackLocation;

    int index = blockOperation.Operations.IndexOf(statementOperation);
    for (int i = index + 1; i < blockOperation.Operations.Length; i++)
    {
      IOperation operation = blockOperation.Operations[i];
      if (operation is IExpressionStatementOperation { Operation: IInvocationOperation callInvocationOperation }
        && string.Equals(callInvocationOperation.TargetMethod.Name, CloseComponentMethodName, StringComparison.Ordinal))
      {
        break;
      }

      foreach (SyntaxNode syntaxNode in operation.Syntax.DescendantNodesAndSelf())
      {
        Location location = syntaxNode.GetLocation();
        if (location.GetMappedLineSpan().HasMappedPath && IsVisibleLine(syntaxNode))
          return location;
      }
    }

    return fallbackLocation;
  }

  private static bool IsVisibleLine(SyntaxNode syntaxNode) =>
    syntaxNode.SyntaxTree.GetLineVisibility(syntaxNode.SpanStart) == LineVisibility.Visible;

  private static bool IsFluentTextAreaType(ITypeSymbol typeSymbol) =>
    typeSymbol.Name == FluentTextAreaTypeName
    && typeSymbol.ContainingNamespace.ToDisplayString() == FluentUiNamespace;

  private static bool IsHostPath(string path)
  {
    string normalized = path.Replace("\\", "/", StringComparison.Ordinal);
    return EndsWithSegment(normalized, HostPath, '/')
      || EndsWithSegment(normalized, HostGeneratedPath, '/')
      || EndsWithSegment(Path.GetFileName(normalized), HostGeneratedFileName, '_');
  }

  private static bool EndsWithSegment(string path, string suffix, char separator)
  {
    if (!path.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
      return false;

    int start = path.Length - suffix.Length;
    return start == 0 || path[start - 1] == separator || path[start - 1] == '/';
  }

  private static bool IsRazorGeneratedPath(string path) =>
    path.EndsWith("_razor.g.cs", StringComparison.OrdinalIgnoreCase)
    || path.EndsWith(".razor.g.cs", StringComparison.OrdinalIgnoreCase)
    || path.EndsWith("_cshtml.g.cs", StringComparison.OrdinalIgnoreCase)
    || path.EndsWith(".cshtml.g.cs", StringComparison.OrdinalIgnoreCase);

  private static bool IsGeneratedPath(string path) =>
    path.EndsWith(".g.cs", StringComparison.OrdinalIgnoreCase)
    || path.EndsWith(".generated.cs", StringComparison.OrdinalIgnoreCase)
    || path.EndsWith(".designer.cs", StringComparison.OrdinalIgnoreCase);

  private static bool HasOptOut(ISymbol? symbol)
  {
    for (ISymbol? currentSymbol = symbol; currentSymbol is not null and not INamespaceSymbol; currentSymbol = currentSymbol.ContainingSymbol)
    {
      if (currentSymbol is INamedTypeSymbol namedTypeSymbol && HasOptOutAttribute(namedTypeSymbol))
        return true;
    }

    return false;
  }

  private static bool HasOptOutAttribute(INamedTypeSymbol namedTypeSymbol)
  {
    foreach (AttributeData attributeData in namedTypeSymbol.GetAttributes())
    {
      if (attributeData.AttributeClass?.Name != DirectFluentTextAreaAttributeName)
        continue;

      if (attributeData.ConstructorArguments.Length > 0
        && attributeData.ConstructorArguments[0].Value is string reason
        && !string.IsNullOrWhiteSpace(reason))
      {
        return true;
      }
    }

    return false;
  }
}
