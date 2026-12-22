#region Purpose
// A conditional-compilation directive naming a template.json flag requires that flag in the
// project's DefineConstants — otherwise the region silently vanishes from the real build (TWA0010).
// A compound condition naming a template flag must be wrapped whole in one pair of parentheses,
// or the dotnet-new engine evaluates it wrongly at generation (TWA0057).
#endregion

#region Design
// Template flag regions are kept in the repo build only because each csproj hand-lists the flags
// in DefineConstants; template.json is the authority for which symbols exist. Nothing else checks
// that agreement — miss a constant and the real build compiles WITHOUT a region the template
// still emits into generated apps (silent drift; found live on web-infrastructure).
// Only this direction is checked. The reverse ("constant defined but no directive uses it") would
// false-positive: razor comment-conditionals and csproj XML-conditionals also consume the flags
// and are invisible to the C# compilation (web-spa defines `web` for exactly that reason).
// template.json arrives via AdditionalFiles (wired in source/ and tests/ Directory.Build.props,
// Exists-conditioned). Generated apps have neither the file nor surviving flag directives — the
// engine strips directive lines during generation — so the analyzer is naturally silent there.
// TWA0057: the dotnet-new engine (SDK 11.0.101, probed in task 631) evaluates a bare compound
// condition by its first operand only: `api || grpc` with api off and grpc on generated the
// api-off branch, and `api && grpc` with grpc off generated the on branch. A negated group
// `!(api || grpc)` is misread the same way, and `(api) || (grpc)` crashes generation with exit
// 100. Only a condition wrapped whole in one pair of parentheses evaluates as C# does. The C#
// compiler reads every form correctly, so the repo build cannot see the drift; only the generated
// variant fails. A condition is flagged when it holds a binary operator, is not one parenthesized
// expression, and names a template flag. Single flags and a lone `!flag` stay clean.
// ReadTemplateFlags: Bool symbols from template.json (delivered as an AdditionalFile); empty when
// absent/unreadable.
#endregion

namespace TimeWarp.Architecture.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public class TemplateFlagConstantsAnalyzer : DiagnosticAnalyzer
{
  public const string DiagnosticId = "TWA0010";
  public const string ParenthesesDiagnosticId = "TWA0057";

  private const string TemplateFileName = "template.json";

  private static readonly DiagnosticDescriptor RuleDiagnosticDescriptor =
    new
    (
      DiagnosticId,
      title: "Directive uses a template flag missing from DefineConstants",
      messageFormat: "Directive condition uses template flag '{0}' but the project does not define it; add '{0}' to DefineConstants or this region silently vanishes from the repo build",
      category: "Design",
      DiagnosticSeverity.Warning,
      isEnabledByDefault: true,
      description: "The dotnet-new template's feature-flag regions are kept in the repository build only when the project defines the flag as a preprocessor symbol. template.json is the authority for which flags exist; a directive naming an undefined flag means the repository compiles without code the template ships."
    );

  private static readonly DiagnosticDescriptor ParenthesesDiagnosticDescriptor =
    new
    (
      ParenthesesDiagnosticId,
      title: "Compound template-flag directive condition is not wrapped in parentheses",
      messageFormat: "Directive condition '{0}' combines template flags without one outer pair of parentheses; write '({0})' because the dotnet-new engine evaluates only the first operand of the bare form",
      category: "Design",
      DiagnosticSeverity.Warning,
      isEnabledByDefault: true,
      description: "The dotnet-new template engine evaluates a compound preprocessor condition correctly only when the whole condition is one parenthesized expression. The C# compiler reads the bare form correctly, so the repository builds while a generated variant keeps the wrong branch."
    );

  public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(RuleDiagnosticDescriptor, ParenthesesDiagnosticDescriptor);

  public override void Initialize(AnalysisContext context)
  {
    context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
    context.EnableConcurrentExecution();
    context.RegisterCompilationStartAction(static compilationStartAnalysisContext =>
    {
      ImmutableHashSet<string> templateFlags = ReadTemplateFlags(compilationStartAnalysisContext.Options, compilationStartAnalysisContext.CancellationToken);
      if (templateFlags.IsEmpty) return;

      compilationStartAnalysisContext.RegisterSyntaxTreeAction(syntaxTreeAnalysisContext => AnalyzeTree(syntaxTreeAnalysisContext, templateFlags));
    });
  }

  private static void AnalyzeTree(SyntaxTreeAnalysisContext syntaxTreeAnalysisContext, ImmutableHashSet<string> templateFlags)
  {
    var definedSymbols = new HashSet<string>(
      ((CSharpParseOptions)syntaxTreeAnalysisContext.Tree.Options).PreprocessorSymbolNames,
      System.StringComparer.Ordinal);

    SyntaxNode rootSyntaxNode = syntaxTreeAnalysisContext.Tree.GetRoot(syntaxTreeAnalysisContext.CancellationToken);

    foreach (ConditionalDirectiveTriviaSyntax conditionalDirectiveTriviaSyntax in
      rootSyntaxNode.DescendantNodes(descendIntoTrivia: true).OfType<ConditionalDirectiveTriviaSyntax>())
    {
      if (conditionalDirectiveTriviaSyntax.Condition is null) continue;

      ReportUnparenthesizedCompoundCondition(syntaxTreeAnalysisContext, conditionalDirectiveTriviaSyntax.Condition, templateFlags);

      foreach (IdentifierNameSyntax identifierNameSyntax in
        conditionalDirectiveTriviaSyntax.Condition.DescendantNodesAndSelf().OfType<IdentifierNameSyntax>())
      {
        string name = identifierNameSyntax.Identifier.ValueText;
        if (!templateFlags.Contains(name) || definedSymbols.Contains(name)) continue;

        syntaxTreeAnalysisContext.ReportDiagnostic(Diagnostic.Create(RuleDiagnosticDescriptor, identifierNameSyntax.GetLocation(), name));
      }
    }
  }

  private static void ReportUnparenthesizedCompoundCondition(SyntaxTreeAnalysisContext syntaxTreeAnalysisContext, ExpressionSyntax conditionExpressionSyntax, ImmutableHashSet<string> templateFlags)
  {
    if (conditionExpressionSyntax is ParenthesizedExpressionSyntax) return;
    if (!conditionExpressionSyntax.DescendantNodesAndSelf().OfType<BinaryExpressionSyntax>().Any()) return;
    if (!conditionExpressionSyntax.DescendantNodesAndSelf().OfType<IdentifierNameSyntax>().Any(identifierNameSyntax => templateFlags.Contains(identifierNameSyntax.Identifier.ValueText))) return;

    syntaxTreeAnalysisContext.ReportDiagnostic(Diagnostic.Create(ParenthesesDiagnosticDescriptor, conditionExpressionSyntax.GetLocation(), conditionExpressionSyntax.ToString()));
  }

  private static ImmutableHashSet<string> ReadTemplateFlags(AnalyzerOptions analyzerOptions, System.Threading.CancellationToken cancellationToken)
  {
    AdditionalText? templateFileAdditionalText = analyzerOptions.AdditionalFiles.FirstOrDefault(
      static additionalText => Path.GetFileName(additionalText.Path).Equals(TemplateFileName, System.StringComparison.OrdinalIgnoreCase));

    string? json = templateFileAdditionalText?.GetText(cancellationToken)?.ToString();
    if (json is null) return ImmutableHashSet<string>.Empty;

    try
    {
      using var jsonDocument = JsonDocument.Parse(json);
      if (!jsonDocument.RootElement.TryGetProperty("symbols", out JsonElement symbols))
      {
        return ImmutableHashSet<string>.Empty;
      }

      ImmutableHashSet<string>.Builder flagsBuilder = ImmutableHashSet.CreateBuilder<string>(System.StringComparer.Ordinal);
      foreach (JsonProperty symbolJsonProperty in symbols.EnumerateObject())
      {
        if (symbolJsonProperty.Value.TryGetProperty("datatype", out JsonElement datatype) && datatype.GetString() == "bool")
        {
          flagsBuilder.Add(symbolJsonProperty.Name);
        }
      }

      return flagsBuilder.ToImmutable();
    }
    catch (JsonException)
    {
      return ImmutableHashSet<string>.Empty;
    }
  }
}
