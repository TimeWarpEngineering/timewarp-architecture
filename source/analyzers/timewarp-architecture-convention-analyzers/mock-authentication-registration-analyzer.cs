#region Purpose
// TWA0021: MockAuthenticationStateProvider / MockAccessTokenProvider DI registrations must live
// only in MockAuthenticationRegistration so the fail-closed environment+config gate cannot be
// bypassed.
#endregion

#region Design
// Prefer analyzers over convention-by-memory: a casual AddScoped of MockAuthenticationStateProvider
// at a Program call site would skip MockAuthenticationDefaults and activate mock auth without the
// Development/Testing gate. Restrict references to the mock types, in any DI-registration shape, to
// the containing type named MockAuthenticationRegistration:
// (a) generic type-argument form — AddScoped<TMock> / AddScoped<IFace, TMock>
//   (b) non-generic typeof(...) form — AddScoped(typeof(IFace), typeof(TMock))
// (c) factory-delegate form — AddScoped<IFace>(_ => new TMock) (object-creation anywhere in the
// lambda body, including target-typed `new`)
// Round-2 review empirically proved (a)-only checking evaded via (b) and (c); both were
// zero-diagnostic bypasses that still activated mock auth outside the gated registration site.
// AnalyzeInvocation: Product composition only — in-proc test harnesses (WebTestServerApplication)
// legitimately DI-replace MockAccessTokenProvider.
// AnalyzeInvocation: (a) generic type-argument form: AddScoped<TMock> / AddScoped<IFace, TMock>
// AnalyzeInvocation: (b) non-generic typeof(...) form: AddScoped(typeof(IFace), typeof(TMock))
// AnalyzeInvocation: (c) factory-delegate form: AddScoped<IFace>(_ => new TMock) — inspect every
// object creation anywhere in the lambda body, not just its immediate return expression, so a
// helper-local or multi-statement body cannot hide the mock type from this check.
#endregion

namespace TimeWarp.Architecture.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class MockAuthenticationRegistrationAnalyzer : DiagnosticAnalyzer
{
  public const string DiagnosticId = "TWA0021";

  private static readonly DiagnosticDescriptor RuleDiagnosticDescriptor =
    new
    (
      DiagnosticId,
      title: "Mock auth providers must register only via MockAuthenticationRegistration",
      messageFormat: "Type '{0}' must not be used in a DI registration outside MockAuthenticationRegistration; use MockAuthenticationRegistration.TryAddSpaMockAuthentication so the Development/Testing + Authentication:UseMock fail-closed gate stays enforced",
      category: "Security",
      DiagnosticSeverity.Warning,
      isEnabledByDefault: true,
      description: "SPA mock authentication is fail-closed (Development/Testing and Authentication:UseMock). Direct DI registration of MockAuthenticationStateProvider or MockAccessTokenProvider bypasses that gate."
    );

  private static readonly ImmutableHashSet<string> MockTypeNames =
    ImmutableHashSet.Create
    (
      StringComparer.Ordinal,
      "MockAuthenticationStateProvider",
      "MockAccessTokenProvider"
    );

  private static readonly ImmutableHashSet<string> DiMethodNames =
    ImmutableHashSet.Create
    (
      StringComparer.Ordinal,
      "AddScoped",
      "AddSingleton",
      "AddTransient",
      "TryAddScoped",
      "TryAddSingleton",
      "TryAddTransient",
      "TryAddEnumerable",
      "Replace"
    );

  public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
    ImmutableArray.Create(RuleDiagnosticDescriptor);

  public override void Initialize(AnalysisContext context)
  {
    context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
    context.EnableConcurrentExecution();
    context.RegisterSyntaxNodeAction(AnalyzeInvocation, SyntaxKind.InvocationExpression);
  }

  private static void AnalyzeInvocation(SyntaxNodeAnalysisContext syntaxNodeAnalysisContext)
  {
    string path = syntaxNodeAnalysisContext.Node.SyntaxTree.FilePath ?? string.Empty;
    if (path.Contains($"{Path.DirectorySeparatorChar}tests{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase)
      || path.Contains("/tests/", StringComparison.OrdinalIgnoreCase)
      || path.Contains("\\tests\\", StringComparison.OrdinalIgnoreCase))
    {
      return;
    }

    var invocationExpressionSyntax = (InvocationExpressionSyntax)syntaxNodeAnalysisContext.Node;
    string? methodName = GetInvokedMethodName(invocationExpressionSyntax);
    if (methodName is null || !DiMethodNames.Contains(methodName))
      return;

    INamedTypeSymbol? containingNamedTypeSymbol = syntaxNodeAnalysisContext.ContainingSymbol?.ContainingType;
    if (containingNamedTypeSymbol is not null
      && string.Equals(containingNamedTypeSymbol.Name, "MockAuthenticationRegistration", StringComparison.Ordinal))
    {
      return;
    }

    foreach (TypeSyntax typeSyntax in CollectTypeArguments(invocationExpressionSyntax))
    {
      ITypeSymbol? typeSymbol = syntaxNodeAnalysisContext.SemanticModel.GetTypeInfo(typeSyntax, syntaxNodeAnalysisContext.CancellationToken).Type;
      ReportIfMockType(syntaxNodeAnalysisContext, typeSyntax.GetLocation(), typeSymbol, (typeSyntax as IdentifierNameSyntax)?.Identifier.ValueText);
    }

    foreach (ArgumentSyntax argumentSyntax in invocationExpressionSyntax.ArgumentList.Arguments)
    {
      if (argumentSyntax.Expression is TypeOfExpressionSyntax typeOfExpressionSyntax)
      {
        ITypeSymbol? typeTypeSymbol = syntaxNodeAnalysisContext.SemanticModel.GetTypeInfo(typeOfExpressionSyntax.Type, syntaxNodeAnalysisContext.CancellationToken).Type;
        ReportIfMockType(syntaxNodeAnalysisContext, typeOfExpressionSyntax.Type.GetLocation(), typeTypeSymbol, (typeOfExpressionSyntax.Type as IdentifierNameSyntax)?.Identifier.ValueText);
      }

      if (argumentSyntax.Expression is AnonymousFunctionExpressionSyntax lambdaAnonymousFunctionExpressionSyntax)
      {
        foreach (BaseObjectCreationExpressionSyntax baseObjectCreationExpressionSyntax in lambdaAnonymousFunctionExpressionSyntax.DescendantNodes().OfType<BaseObjectCreationExpressionSyntax>())
        {
          ITypeSymbol? otherTypeSymbol = syntaxNodeAnalysisContext.SemanticModel.GetTypeInfo(baseObjectCreationExpressionSyntax, syntaxNodeAnalysisContext.CancellationToken).Type;
          string? fallbackName = (baseObjectCreationExpressionSyntax as ObjectCreationExpressionSyntax)?.Type is IdentifierNameSyntax identifierNameSyntax
            ? identifierNameSyntax.Identifier.ValueText
            : null;
          ReportIfMockType(syntaxNodeAnalysisContext, baseObjectCreationExpressionSyntax.GetLocation(), otherTypeSymbol, fallbackName);
        }
      }
    }
  }

  private static void ReportIfMockType(SyntaxNodeAnalysisContext syntaxNodeAnalysisContext, Location location, ITypeSymbol? typeSymbol, string? fallbackName)
  {
    string? name = typeSymbol?.Name ?? fallbackName;
    if (name is null || !MockTypeNames.Contains(name))
      return;

    syntaxNodeAnalysisContext.ReportDiagnostic(Diagnostic.Create(RuleDiagnosticDescriptor, location, name));
  }

  private static string? GetInvokedMethodName(InvocationExpressionSyntax invocationExpressionSyntax) =>
    invocationExpressionSyntax.Expression switch
    {
      MemberAccessExpressionSyntax memberAccessExpressionSyntax => memberAccessExpressionSyntax.Name.Identifier.ValueText,
      IdentifierNameSyntax identifierNameSyntax => identifierNameSyntax.Identifier.ValueText,
      GenericNameSyntax genericNameSyntax => genericNameSyntax.Identifier.ValueText,
      MemberBindingExpressionSyntax memberBindingExpressionSyntax => memberBindingExpressionSyntax.Name.Identifier.ValueText,
      _ => null
    };

  private static IEnumerable<TypeSyntax> CollectTypeArguments(InvocationExpressionSyntax invocationExpressionSyntax)
  {
    if (invocationExpressionSyntax.Expression is MemberAccessExpressionSyntax
      {
        Name: GenericNameSyntax memberGenericNameSyntax
      })
    {
      foreach (TypeSyntax argTypeSyntax in memberGenericNameSyntax.TypeArgumentList.Arguments)
        yield return argTypeSyntax;
    }

    if (invocationExpressionSyntax.Expression is GenericNameSyntax genericNameSyntax)
    {
      foreach (TypeSyntax typeSyntax in genericNameSyntax.TypeArgumentList.Arguments)
        yield return typeSyntax;
    }
  }
}
