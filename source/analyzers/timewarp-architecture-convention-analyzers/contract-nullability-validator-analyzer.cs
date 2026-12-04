#region Purpose
// TWA0002/TWA0003: a contract property's nullability annotation and its FluentValidation
// presence rule must agree.
#endregion

#region Design
// string? is legitimate for an optional field. The defect is the contradiction:
// TWA0002 — declared nullable (string?) plus NotEmpty or NotNull. Make it non-nullable, or drop
// the rule if the field is optional.
// TWA0003 — non-nullable but initialized with = string.Empty or = "". That default hides an unset
// field from the presence rule. The fix is = null! or required, not a fabricated empty string.
// Detection is RuleFor(x => x.Prop) then NotEmpty or NotNull inside AbstractValidator<T>, checked
// against T.Prop. Whole-object rules (RuleFor(x => x)) and non-trivial lambda bodies
// (x => x.Prop.Trim()) are skipped so they do not false-positive.
// Reference types only: value-type presence semantics do not produce the same contradiction.
// Ships in the contract-analyzers assembly (DiagnosticAnalyzers only, no generators) so contract
// projects can adopt the check without triggering FastEndpoint generation.
#endregion

namespace TimeWarp.Architecture.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public class ContractNullabilityValidatorAnalyzer : DiagnosticAnalyzer
{
  public const string NullableWithPresenceRuleId = "TWA0002";
  public const string EmptyDefaultWithPresenceRuleId = "TWA0003";

  private const string Category = "Design";

  private static readonly DiagnosticDescriptor NullableWithPresenceRuleDiagnosticDescriptor =
    new
    (
      NullableWithPresenceRuleId,
      title: "Nullable property has a presence validation rule",
      messageFormat: "Property '{0}' is declared nullable but a NotEmpty()/NotNull() rule requires it; make it non-nullable (or drop the rule if it is optional)",
      Category,
      DiagnosticSeverity.Warning,
      isEnabledByDefault: true,
      description: "A property with an unconditional NotEmpty()/NotNull() rule is required, so its type must not be nullable. The type annotation is the contract; the validator must agree."
    );

  private static readonly DiagnosticDescriptor EmptyDefaultWithPresenceRuleDiagnosticDescriptor =
    new
    (
      EmptyDefaultWithPresenceRuleId,
      title: "Required property has a fabricated empty default",
      messageFormat: "Property '{0}' has a NotEmpty()/NotNull() rule but is initialized with an empty string default that hides an unset value; use '= null!' or 'required' instead",
      Category,
      DiagnosticSeverity.Warning,
      isEnabledByDefault: true,
      description: "Initializing a required property with = string.Empty / = \"\" lets an omitted value slip past the presence rule as a valid-looking empty. Use = null! (or required) so an unset value is caught."
    );

  public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
    ImmutableArray.Create(NullableWithPresenceRuleDiagnosticDescriptor, EmptyDefaultWithPresenceRuleDiagnosticDescriptor);

  public override void Initialize(AnalysisContext context)
  {
    context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
    context.EnableConcurrentExecution();
    context.RegisterSyntaxNodeAction(AnalyzeRuleFor, SyntaxKind.InvocationExpression);
  }

  private static void AnalyzeRuleFor(SyntaxNodeAnalysisContext syntaxNodeAnalysisContext)
  {
    var invocationExpressionSyntax = (InvocationExpressionSyntax)syntaxNodeAnalysisContext.Node;

    if (!IsNamed(invocationExpressionSyntax.Expression, "RuleFor"))
      return;

    if (invocationExpressionSyntax.ArgumentList.Arguments.Count != 1)
      return;

    if (invocationExpressionSyntax.ArgumentList.Arguments[0].Expression is not SimpleLambdaExpressionSyntax simpleLambdaExpressionSyntax)
      return;

    if (simpleLambdaExpressionSyntax.Body is not MemberAccessExpressionSyntax { Expression: IdentifierNameSyntax parameterRefIdentifierNameSyntax } memberAccessExpressionSyntax)
      return;

    if (parameterRefIdentifierNameSyntax.Identifier.ValueText != simpleLambdaExpressionSyntax.Parameter.Identifier.ValueText)
      return;

    if (!ChainHasPresenceRule(invocationExpressionSyntax))
      return;

    if (invocationExpressionSyntax.FirstAncestorOrSelf<TypeDeclarationSyntax>() is not { } typeDeclarationSyntax)
      return;

    if (syntaxNodeAnalysisContext.SemanticModel.GetDeclaredSymbol(typeDeclarationSyntax) is not INamedTypeSymbol validatorNamedTypeSymbol)
      return;

    INamedTypeSymbol? validatedNamedTypeSymbol = GetValidatedType(validatorNamedTypeSymbol);
    if (validatedNamedTypeSymbol is null)
      return;

    string propertyName = memberAccessExpressionSyntax.Name.Identifier.ValueText;
    IPropertySymbol? propertySymbol = validatedNamedTypeSymbol.GetMembers(propertyName).OfType<IPropertySymbol>().FirstOrDefault();
    if (propertySymbol?.Type.IsReferenceType != true)
      return;

    if (propertySymbol.DeclaringSyntaxReferences.FirstOrDefault()?.GetSyntax() is not PropertyDeclarationSyntax propertyDeclarationSyntax)
      return;

    Location location = propertyDeclarationSyntax.Identifier.GetLocation();

    if (propertyDeclarationSyntax.Type is NullableTypeSyntax)
    {
      syntaxNodeAnalysisContext.ReportDiagnostic(Diagnostic.Create(NullableWithPresenceRuleDiagnosticDescriptor, location, propertyName));
      return;
    }

    if (IsEmptyStringInitializer(propertyDeclarationSyntax.Initializer?.Value))
    {
      syntaxNodeAnalysisContext.ReportDiagnostic(Diagnostic.Create(EmptyDefaultWithPresenceRuleDiagnosticDescriptor, location, propertyName));
    }
  }

  private static bool IsNamed(ExpressionSyntax expressionSyntax, string name) =>
    expressionSyntax switch
    {
      IdentifierNameSyntax identifierNameSyntax => identifierNameSyntax.Identifier.ValueText == name,
      MemberAccessExpressionSyntax memberAccessExpressionSyntax => memberAccessExpressionSyntax.Name.Identifier.ValueText == name,
      _ => false
    };

  private static bool ChainHasPresenceRule(InvocationExpressionSyntax ruleForInvocationExpressionSyntax)
  {
    SyntaxNode syntaxNode = ruleForInvocationExpressionSyntax;
    while (syntaxNode.Parent is MemberAccessExpressionSyntax memberAccessExpressionSyntax
      && memberAccessExpressionSyntax.Parent is InvocationExpressionSyntax outerInvocationExpressionSyntax)
    {
      string methodName = memberAccessExpressionSyntax.Name.Identifier.ValueText;
      if (methodName is "NotEmpty" or "NotNull")
        return true;

      syntaxNode = outerInvocationExpressionSyntax;
    }

    return false;
  }

  private static INamedTypeSymbol? GetValidatedType(INamedTypeSymbol validatorNamedTypeSymbol)
  {
    for (INamedTypeSymbol? baseNamedTypeSymbol = validatorNamedTypeSymbol.BaseType; baseNamedTypeSymbol is not null; baseNamedTypeSymbol = baseNamedTypeSymbol.BaseType)
    {
      if (baseNamedTypeSymbol.Name == "AbstractValidator" && baseNamedTypeSymbol.TypeArguments.Length == 1)
        return baseNamedTypeSymbol.TypeArguments[0] as INamedTypeSymbol;
    }

    return null;
  }

  private static bool IsEmptyStringInitializer(ExpressionSyntax? valueExpressionSyntax) =>
    valueExpressionSyntax switch
    {
      LiteralExpressionSyntax literalExpressionSyntax =>
        literalExpressionSyntax.IsKind(SyntaxKind.StringLiteralExpression) && literalExpressionSyntax.Token.ValueText.Length == 0,
      MemberAccessExpressionSyntax { Name.Identifier.ValueText: "Empty", Expression: var receiverExpressionSyntax } =>
        receiverExpressionSyntax is PredefinedTypeSyntax { Keyword.RawKind: (int)SyntaxKind.StringKeyword }
          or IdentifierNameSyntax { Identifier.ValueText: "String" or "string" },
      _ => false
    };
}
