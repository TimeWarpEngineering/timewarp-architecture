#region Purpose
// TWA0002/TWA0003: a contract property's nullability annotation and its FluentValidation
// presence rule must agree.
#endregion

#region Design
// Full rationale (the two contradictions, deliberately skipped shapes) lives in the XML doc on
// the class — reconcile it with any detection change.
// Reference types only: value-type presence semantics do not produce the same contradiction.
// Ships in the contract-analyzers assembly (DiagnosticAnalyzers only, no generators) so contract
// projects can adopt the check without triggering FastEndpoint generation.
// AnalyzeRuleFor: Must be a RuleFor(...) call with a single argument.
// AnalyzeRuleFor: Argument must be a simple lambda whose body is `param.Prop` (member access on the
// parameter).
// AnalyzeRuleFor: Only act when this RuleFor chain applies a presence rule.
// AnalyzeRuleFor: Resolve the validated type T from the enclosing AbstractValidator<T>.
// AnalyzeRuleFor: Resolve the property on T and its declaration.
// AnalyzeRuleFor: Contradiction A: declared nullable (string?) + presence rule.
// AnalyzeRuleFor: Contradiction B: non-nullable + `= string.Empty` / `= ""` + presence rule.
// ChainHasPresenceRule: Walks up the fluent chain from RuleFor(...) collecting the applied
// validator method names.
#endregion

namespace TimeWarp.Architecture.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public class ContractNullabilityValidatorAnalyzer : DiagnosticAnalyzer
{
  public const string NullableWithPresenceRuleId = "TWA0002";
  public const string EmptyDefaultWithPresenceRuleId = "TWA0003";

  private const string Category = "Design";

  private static readonly DiagnosticDescriptor NullableWithPresenceRule =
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

  private static readonly DiagnosticDescriptor EmptyDefaultWithPresenceRule =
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
    ImmutableArray.Create(NullableWithPresenceRule, EmptyDefaultWithPresenceRule);

  public override void Initialize(AnalysisContext context)
  {
    context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
    context.EnableConcurrentExecution();
    context.RegisterSyntaxNodeAction(AnalyzeRuleFor, SyntaxKind.InvocationExpression);
  }

  private static void AnalyzeRuleFor(SyntaxNodeAnalysisContext context)
  {
    var invocation = (InvocationExpressionSyntax)context.Node;

    if (!IsNamed(invocation.Expression, "RuleFor"))
      return;

    if (invocation.ArgumentList.Arguments.Count != 1)
      return;

    if (invocation.ArgumentList.Arguments[0].Expression is not SimpleLambdaExpressionSyntax lambda)
      return;

    if (lambda.Body is not MemberAccessExpressionSyntax { Expression: IdentifierNameSyntax parameterRef } memberAccess)
      return;

    if (parameterRef.Identifier.ValueText != lambda.Parameter.Identifier.ValueText)
      return;

    if (!ChainHasPresenceRule(invocation))
      return;

    if (invocation.FirstAncestorOrSelf<TypeDeclarationSyntax>() is not { } typeDeclaration)
      return;

    if (context.SemanticModel.GetDeclaredSymbol(typeDeclaration) is not INamedTypeSymbol validatorType)
      return;

    INamedTypeSymbol? validatedType = GetValidatedType(validatorType);
    if (validatedType is null)
      return;

    string propertyName = memberAccess.Name.Identifier.ValueText;
    IPropertySymbol? property = validatedType.GetMembers(propertyName).OfType<IPropertySymbol>().FirstOrDefault();
    if (property?.Type.IsReferenceType != true)
      return;

    if (property.DeclaringSyntaxReferences.FirstOrDefault()?.GetSyntax() is not PropertyDeclarationSyntax propertyDeclaration)
      return;

    Location location = propertyDeclaration.Identifier.GetLocation();

    if (propertyDeclaration.Type is NullableTypeSyntax)
    {
      context.ReportDiagnostic(Diagnostic.Create(NullableWithPresenceRule, location, propertyName));
      return;
    }

    if (IsEmptyStringInitializer(propertyDeclaration.Initializer?.Value))
    {
      context.ReportDiagnostic(Diagnostic.Create(EmptyDefaultWithPresenceRule, location, propertyName));
    }
  }

  private static bool IsNamed(ExpressionSyntax expression, string name) =>
    expression switch
    {
      IdentifierNameSyntax identifier => identifier.Identifier.ValueText == name,
      MemberAccessExpressionSyntax memberAccess => memberAccess.Name.Identifier.ValueText == name,
      _ => false
    };

  private static bool ChainHasPresenceRule(InvocationExpressionSyntax ruleForInvocation)
  {
    SyntaxNode node = ruleForInvocation;
    while (node.Parent is MemberAccessExpressionSyntax memberAccess
      && memberAccess.Parent is InvocationExpressionSyntax outerInvocation)
    {
      string methodName = memberAccess.Name.Identifier.ValueText;
      if (methodName is "NotEmpty" or "NotNull")
        return true;

      node = outerInvocation;
    }

    return false;
  }

  private static INamedTypeSymbol? GetValidatedType(INamedTypeSymbol validatorType)
  {
    for (INamedTypeSymbol? baseType = validatorType.BaseType; baseType is not null; baseType = baseType.BaseType)
    {
      if (baseType.Name == "AbstractValidator" && baseType.TypeArguments.Length == 1)
        return baseType.TypeArguments[0] as INamedTypeSymbol;
    }

    return null;
  }

  private static bool IsEmptyStringInitializer(ExpressionSyntax? value) =>
    value switch
    {
      LiteralExpressionSyntax literal =>
        literal.IsKind(SyntaxKind.StringLiteralExpression) && literal.Token.ValueText.Length == 0,
      MemberAccessExpressionSyntax { Name.Identifier.ValueText: "Empty", Expression: var receiver } =>
        receiver is PredefinedTypeSyntax { Keyword.RawKind: (int)SyntaxKind.StringKeyword }
          or IdentifierNameSyntax { Identifier.ValueText: "String" or "string" },
      _ => false
    };
}
