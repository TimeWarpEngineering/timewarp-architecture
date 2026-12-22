#region Purpose
// Enforces that Aspire AddDotnetProject resource names are ServiceNames constant values (TWA0007).
#endregion

#region Design
// Service discovery resolves each app's https+http://{name} clients from services__{name}__ env vars
// that Aspire keys by resource name; a name that is not a ServiceNames value leaves the name
// unresolved, and only under server-side rendering — a delayed runtime failure this makes a build
// error instead.
// The first argument is checked via semantic constant evaluation, so literals and const
// references (including aliases of ServiceNames itself) are all covered; non-constant names are
// skipped (nothing to verify at compile time). ServiceNames is resolved by its full metadata name — foundation-contracts ships as a package
// to generated apps, so the namespace is stable.
// Compilations that cannot see ServiceNames are silent (only the AppHost calls AddDotnetProject).
// AddYarp/AddPostgres/etc. are deliberately out of scope: only AddDotnetProject resources back the
// service-discovery names the apps resolve. Aspire 17 made AddProject obsolete (CS0618, an error
// here), so the AppHost declares projects with AddDotnetProject only and that is the name matched.
#endregion

namespace TimeWarp.Architecture.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public class AspireResourceNameAnalyzer : DiagnosticAnalyzer
{
  public const string DiagnosticId = "TWA0007";

  private const string ServiceNamesMetadataName = "TimeWarp.Foundation.Configuration.ServiceNames";

  private static readonly DiagnosticDescriptor RuleDiagnosticDescriptor =
    new
    (
      DiagnosticId,
      title: "Aspire resource name is not a ServiceNames constant value",
      messageFormat: "Aspire resource name '{0}' is not a ServiceNames constant value ({1}); service discovery resolves BaseAddress by these names and a mismatch yields null at runtime",
      category: "Design",
      DiagnosticSeverity.Warning,
      isEnabledByDefault: true,
      description: "AppHost AddDotnetProject resource names must equal the ServiceNames constants the applications use to resolve service URIs."
    );

  public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(RuleDiagnosticDescriptor);

  public override void Initialize(AnalysisContext context)
  {
    context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
    context.EnableConcurrentExecution();
    context.RegisterCompilationStartAction(static compilationStartAnalysisContext =>
    {
      INamedTypeSymbol? serviceNamesNamedTypeSymbol = compilationStartAnalysisContext.Compilation.GetTypeByMetadataName(ServiceNamesMetadataName);
      if (serviceNamesNamedTypeSymbol is null) return;

      var allowedValues = new HashSet<string>(
        serviceNamesNamedTypeSymbol.GetMembers().OfType<IFieldSymbol>()
          .Where(static fieldSymbol => fieldSymbol is { IsConst: true, HasConstantValue: true })
          .Select(static fieldSymbol => fieldSymbol.ConstantValue)
          .OfType<string>(),
        System.StringComparer.Ordinal);
      if (allowedValues.Count == 0) return;

      string allowedDisplay = string.Join(", ", allowedValues.OrderBy(static v => v, System.StringComparer.Ordinal));

      compilationStartAnalysisContext.RegisterSyntaxNodeAction(
        syntaxNodeAnalysisContext => AnalyzeInvocation(syntaxNodeAnalysisContext, allowedValues, allowedDisplay),
        SyntaxKind.InvocationExpression);
    });
  }

  private static void AnalyzeInvocation(SyntaxNodeAnalysisContext syntaxNodeAnalysisContext, HashSet<string> allowedValues, string allowedDisplay)
  {
    var invocationExpressionSyntax = (InvocationExpressionSyntax)syntaxNodeAnalysisContext.Node;

    if (MethodName(invocationExpressionSyntax.Expression) != "AddDotnetProject") return;
    if (!invocationExpressionSyntax.ArgumentList.Arguments.Any()) return;

    ExpressionSyntax nameArgumentExpressionSyntax = invocationExpressionSyntax.ArgumentList.Arguments[0].Expression;
    Optional<object?> constantValueOptional = syntaxNodeAnalysisContext.SemanticModel.GetConstantValue(nameArgumentExpressionSyntax, syntaxNodeAnalysisContext.CancellationToken);
    if (constantValueOptional is not { HasValue: true, Value: string resourceName }) return;

    if (!allowedValues.Contains(resourceName))
    {
      syntaxNodeAnalysisContext.ReportDiagnostic(Diagnostic.Create(RuleDiagnosticDescriptor, nameArgumentExpressionSyntax.GetLocation(), resourceName, allowedDisplay));
    }
  }

  private static string? MethodName(ExpressionSyntax expressionSyntax) =>
    expressionSyntax switch
    {
      MemberAccessExpressionSyntax memberAccessExpressionSyntax => Identifier(memberAccessExpressionSyntax.Name),
      SimpleNameSyntax simpleNameSyntax => Identifier(simpleNameSyntax),
      _ => null
    };

  private static string Identifier(SimpleNameSyntax simpleNameSyntax) => simpleNameSyntax.Identifier.ValueText;
}
