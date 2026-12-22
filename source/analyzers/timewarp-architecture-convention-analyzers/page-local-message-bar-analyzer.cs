#region Purpose
// TWA0025: Operation-outcome message bars (Error/Success intent) belong in the shell's
// MessageBars.razor host, fed by NotificationState. Pages/cards/features must never render
// their own FluentMessageBar or shared MessageBar for operation outcomes; static Info/Warning
// guidance is allowed.
#endregion

#region Design
// Duplicate message bars appeared on the Settings page — multiple components each rendered
// their own Success/Error FluentMessageBar, violating the single-notification-region design.
// This is a direct example of "prefer analyzers/source generators over convention-by-memory"
// (standing directive): the rule cannot be enforced by access modifiers, and convention
// documentation alone was insufficient to prevent the issue.
//
// Scope is ALL razor/cshtml-generated web-spa .cs trees (same as TWA0022): user-authored
// @code in razor components compiles into *_razor.g.cs trees, which Roslyn's path heuristic
// would otherwise classify as generated and exempt from the default GeneratedCodeAnalysisFlags.
// None behavior. Instead, this analyzer uses GeneratedCodeAnalysisFlags.Analyze and applies
// its own path-based exemption: razor/cshtml-generated trees ARE analyzed (their #line pragmas
// map diagnostics back to the .razor source), while other .g.cs trees are exempt. The pattern
// follows TWA0022 precedent (spa-mediator-send-analyzer.cs).
//
// Silence bias (false negatives preferred over false positives): if the Intent value cannot
// be statically resolved to a MessageBarIntent.Error or MessageBarIntent.Success enum member
// (e.g. a ternary, a property reference, or a method call), the analyzer does NOT report.
// A ternary like `IsRequired ? MessageBarIntent.Success: MessageBarIntent.Info` is too complex
// to prove violates the rule, so it is silently approved. This bias prevents false positives
// in edge cases where control flow is too intricate to analyze safely.
//
// Opt-out mechanism: @attribute [PageLocalMessageBar("reason")] in the .razor file, or
// [PageLocalMessageBar("reason")] on the .razor.cs partial class. A non-empty, non-whitespace
// reason string suppresses the diagnostic for the entire type hierarchy (any FluentMessageBar
// in that component, or in a containing type). Empty reason does not opt out — the rule still
// fires; there is no separate diagnostic for that case.
//
// Both component types are checked: FluentMessageBar (Microsoft.FluentUI.AspNetCore.Components)
// and the app's shared MessageBar control, matched by simple name in a namespace whose last
// segment is Components (the root namespace is renamed per generated app). TWA0037 makes every
// product bar a MessageBar, so matching only FluentMessageBar would miss them all. The control
// itself passes Intent="@Intent", a property reference, so the silence bias leaves it alone.
// Initialize: Deliberately NOT GeneratedCodeAnalysisFlags.None — razor `@code` blocks live in
// generated trees and are the primary target of this rule.
// AnalyzeOpenComponent: Exempt non-razor generated code (only analyze razor/@code and ordinary .cs
// files).
// AnalyzeOpenComponent: Exempt components with [PageLocalMessageBar] opt-out attribute.
// ResolveEnumMember: Case 1: IFieldReferenceOperation (e.g., MessageBarIntent.Error).
// ResolveEnumMember: Case 2: Constant value with MessageBarIntent enum type (or nullable variant).
// ResolveEnumMember: Handle nullable MessageBarIntent? — unwrap to underlying type
// IsExemptGeneratedCode: Razor/cshtml-generated trees carry user-authored @code — analyze them.
// HasOptOutAttribute: Match by simple name to avoid ProjectReference dependency.
#endregion

namespace TimeWarp.Architecture.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PageLocalMessageBarAnalyzer : DiagnosticAnalyzer
{
  public const string DiagnosticId = "TWA0025";

  private const string BlazorWasmSdkProperty = "build_property.UsingMicrosoftNETSdkBlazorWebAssembly";
  private const string FluentMessageBarTypeName = "FluentMessageBar";
  private const string SharedMessageBarTypeName = "MessageBar";
  private const string SharedComponentsNamespaceSegment = "Components";
  private const string MessageBarIntentTypeName = "MessageBarIntent";
  private const string FluentUiNamespace = "Microsoft.FluentUI.AspNetCore.Components";
  private const string OpenComponentMethodName = "OpenComponent";
  private const string CloseComponentMethodName = "CloseComponent";
  private const string AddComponentParameterMethodName = "AddComponentParameter";
  private const string AddAttributeMethodName = "AddAttribute";
  private const string IntentParameterName = "Intent";
  private const string TypeCheckMethodName = "TypeCheck";
  private const string PageLocalMessageBarAttributeName = "PageLocalMessageBarAttribute";

  private static readonly DiagnosticDescriptor RuleDiagnosticDescriptor =
    new
    (
      DiagnosticId,
      title: "Operation-outcome message bars belong to the shell's MessageBars host",
      messageFormat: "Message bar with Intent '{0}' outside shell's MessageBars host. Report outcomes through NotificationState so the shell paints them. [PageLocalMessageBar(reason)] on the component opts out.",
      category: "Design",
      DiagnosticSeverity.Warning,
      isEnabledByDefault: true,
      description: "Each page has exactly one notification region: the shell's MessageBars.razor component, fed by NotificationState. Pages and feature components must dispatch operation outcomes through NotificationState (AddNotification / ReportProblem from a component, or OutcomeNotification / ProblemDetailsNotification published from a handler), never render their own Error/Success message bars."
    );

  public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(RuleDiagnosticDescriptor);

  public override void Initialize(AnalysisContext context)
  {
    context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.Analyze | GeneratedCodeAnalysisFlags.ReportDiagnostics);
    context.EnableConcurrentExecution();
    context.RegisterCompilationStartAction(static compilationStartAnalysisContext =>
    {
      if (!IsBlazorWebAssemblyCompilation(compilationStartAnalysisContext.Options)) return;

      compilationStartAnalysisContext.RegisterOperationAction(AnalyzeOpenComponent, OperationKind.Invocation);
    });
  }

  private static bool IsBlazorWebAssemblyCompilation(AnalyzerOptions analyzerOptions) =>
    analyzerOptions.AnalyzerConfigOptionsProvider.GlobalOptions
      .TryGetValue(BlazorWasmSdkProperty, out string? value)
    && string.Equals(value?.Trim(), "true", StringComparison.OrdinalIgnoreCase);

  private static void AnalyzeOpenComponent(OperationAnalysisContext operationAnalysisContext)
  {
    var invocationOperation = (IInvocationOperation)operationAnalysisContext.Operation;

    if (!string.Equals(invocationOperation.TargetMethod.Name, OpenComponentMethodName, StringComparison.Ordinal))
      return;

    if (invocationOperation.TargetMethod.TypeParameters.Length != 1)
      return;

    ITypeSymbol componentTypeSymbol = invocationOperation.TargetMethod.TypeArguments[0];
    if (!IsFluentMessageBarType(componentTypeSymbol))
      return;

    if (IsExemptGeneratedCode(operationAnalysisContext))
      return;

    if (HasPageLocalMessageBarOptOut(operationAnalysisContext.ContainingSymbol))
      return;

    IBlockOperation? blockOperation = GetEnclosingBlock(invocationOperation);
    if (blockOperation is null)
      return;

    int openComponentIndex = -1;
    for (int i = 0; i < blockOperation.Operations.Length; i++)
    {
      if (OperationContains(blockOperation.Operations[i], invocationOperation))
      {
        openComponentIndex = i;
        break;
      }
    }

    if (openComponentIndex < 0)
      return;

    for (int i = openComponentIndex + 1; i < blockOperation.Operations.Length; i++)
    {
      IOperation operation = blockOperation.Operations[i];

      IInvocationOperation? invocationOpInvocationOperation = ExtractInvocationFromStatement(operation);
      if (invocationOpInvocationOperation is null)
        continue;

      if (string.Equals(invocationOpInvocationOperation.TargetMethod.Name, CloseComponentMethodName, StringComparison.Ordinal))
      {
        break;
      }

      CheckIntentParameter(invocationOpInvocationOperation, operationAnalysisContext);
    }
  }

  private static bool OperationContains(IOperation parentOperation, IOperation childOperation)
  {
    if (parentOperation == childOperation)
      return true;

    foreach (IOperation childOpOperation in parentOperation.ChildOperations)
    {
      if (OperationContains(childOpOperation, childOperation))
        return true;
    }

    return false;
  }

  private static IInvocationOperation? ExtractInvocationFromStatement(IOperation operation)
  {
    if (operation is IInvocationOperation invocationOperation)
      return invocationOperation;

    if (operation is IExpressionStatementOperation exprStmtExpressionStatementOperation)
      return exprStmtExpressionStatementOperation.Operation as IInvocationOperation;

    return null;
  }

  private static void CheckIntentParameter(IInvocationOperation invocationOperation, OperationAnalysisContext operationAnalysisContext)
  {
    string methodName = invocationOperation.TargetMethod.Name;
    if (!string.Equals(methodName, AddComponentParameterMethodName, StringComparison.Ordinal)
      && !string.Equals(methodName, AddAttributeMethodName, StringComparison.Ordinal))
    {
      return;
    }

    if (invocationOperation.Arguments.Length < 3)
      return;

    IArgumentOperation paramNameArgArgumentOperation = invocationOperation.Arguments[1];
    string paramName = ExtractConstantString(paramNameArgArgumentOperation.Value);
    if (!string.Equals(paramName, IntentParameterName, StringComparison.Ordinal))
      return;

    IArgumentOperation valueArgArgumentOperation = invocationOperation.Arguments[2];
    IOperation valueOperation = UnwrapOperation(valueArgArgumentOperation.Value);

    string? resolvedEnumMember = ResolveEnumMember(valueOperation);
    if (resolvedEnumMember is not null and ("Error" or "Success"))
    {
      if (IsMessageBarsHostForOperation(valueOperation))
        return;

      operationAnalysisContext.ReportDiagnostic(Diagnostic.Create(RuleDiagnosticDescriptor, valueOperation.Syntax.GetLocation(), resolvedEnumMember));
    }
  }

  private static bool IsMessageBarsHostForOperation(IOperation operation)
  {
    string filePath = operation.Syntax.SyntaxTree.FilePath ?? string.Empty;

    if (IsMessageBarsHostPath(filePath))
      return true;

    FileLinePositionSpan fileLinePositionSpan = operation.Syntax.GetLocation().GetMappedLineSpan();
    if (fileLinePositionSpan.HasMappedPath)
    {
      if (IsMessageBarsHostPath(fileLinePositionSpan.Path))
        return true;
    }

    return false;
  }

  private static string? ResolveEnumMember(IOperation operation)
  {
    if (operation is IFieldReferenceOperation fieldRefFieldReferenceOperation)
    {
      if (IsMessageBarIntentEnum(fieldRefFieldReferenceOperation.Field.ContainingType))
      {
        return fieldRefFieldReferenceOperation.Field.Name;
      }

      return null;
    }

    if (operation.ConstantValue.HasValue && operation.Type is not null)
    {
      ITypeSymbol checkTypeSymbol = operation.Type;
      if (checkTypeSymbol is INamedTypeSymbol namedTypeSymbol
        && namedTypeSymbol.OriginalDefinition?.Name == "Nullable`1"
        && namedTypeSymbol.TypeArguments.Length == 1)
      {
        checkTypeSymbol = namedTypeSymbol.TypeArguments[0];
      }

      if (IsMessageBarIntentEnum(checkTypeSymbol))
      {
        object? constVal = operation.ConstantValue.Value;
        if (constVal is int enumInt)
        {
          return GetMessageBarIntentMemberName(enumInt);
        }
      }
    }

    return null;
  }

  private static string? GetMessageBarIntentMemberName(int value) =>
    value switch
    {
      0 => "Info",
      1 => "Warning",
      2 => "Error",
      3 => "Success",
      _ => null
    };

  private static bool IsExemptGeneratedCode(OperationAnalysisContext operationAnalysisContext)
  {
    string path = operationAnalysisContext.Operation.Syntax.SyntaxTree.FilePath ?? string.Empty;

    if (IsRazorGeneratedPath(path))
      return false;

    if (IsGeneratedPath(path))
      return true;

    return false;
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

  private static IOperation UnwrapOperation(IOperation operation)
  {
    while (operation is IConversionOperation conversionOperation)
    {
      operation = conversionOperation.Operand;
    }

    while (operation is IParenthesizedOperation parenParenthesizedOperation)
    {
      operation = parenParenthesizedOperation.Operand;
    }

    if (operation is IInvocationOperation invocationOperation
      && string.Equals(invocationOperation.TargetMethod.Name, TypeCheckMethodName, StringComparison.Ordinal)
      && invocationOperation.Arguments.Length > 0)
    {
      operation = UnwrapOperation(invocationOperation.Arguments[0].Value);
    }

    return operation;
  }

  private static bool IsFluentMessageBarType(ITypeSymbol typeSymbol)
  {
    if (typeSymbol.Name == FluentMessageBarTypeName)
      return typeSymbol.ContainingNamespace.ToDisplayString() == FluentUiNamespace;

    return typeSymbol.Name == SharedMessageBarTypeName
      && typeSymbol.ContainingNamespace is { IsGlobalNamespace: false } containingNamespaceSymbol
      && containingNamespaceSymbol.Name == SharedComponentsNamespaceSegment
      && containingNamespaceSymbol.ToDisplayString() != FluentUiNamespace;
  }

  private static bool IsMessageBarIntentEnum(ITypeSymbol? typeSymbol)
  {
    return typeSymbol?.Name == MessageBarIntentTypeName
      && typeSymbol?.ContainingNamespace.ToDisplayString() == FluentUiNamespace;
  }

  private static string ExtractConstantString(IOperation operation)
  {
    if (operation.ConstantValue.HasValue && operation.ConstantValue.Value is string str)
    {
      return str;
    }

    return string.Empty;
  }

  private static IBlockOperation? GetEnclosingBlock(IInvocationOperation invocationOperation)
  {
    IOperation? currentOperation = invocationOperation;
    while (currentOperation is not null)
    {
      if (currentOperation is IBlockOperation blockOperation)
      {
        return blockOperation;
      }

      currentOperation = currentOperation.Parent;
    }

    return null;
  }

  private static bool IsMessageBarsHostPath(string path)
  {
    path = path.Replace("\\", "/", StringComparison.Ordinal);

    string fileName = Path.GetFileName(path);
    if (string.Equals(fileName, "MessageBars.razor", StringComparison.OrdinalIgnoreCase))
      return true;

    if (path.Contains("MessageBars_razor", StringComparison.OrdinalIgnoreCase)
      || path.Contains("MessageBars.razor", StringComparison.OrdinalIgnoreCase))
    {
      return true;
    }

    return false;
  }

  private static bool HasPageLocalMessageBarOptOut(ISymbol? symbol)
  {
    for (ISymbol? currentSymbol = symbol; currentSymbol is not null; currentSymbol = currentSymbol.ContainingSymbol)
    {
      if (currentSymbol is INamespaceSymbol)
        break;

      if (currentSymbol is INamedTypeSymbol namedTypeSymbol)
      {
        if (HasOptOutAttribute(namedTypeSymbol))
          return true;
      }
    }

    return false;
  }

  private static bool HasOptOutAttribute(INamedTypeSymbol namedTypeSymbol)
  {
    foreach (AttributeData attributeData in namedTypeSymbol.GetAttributes())
    {
      if (attributeData.AttributeClass?.Name == PageLocalMessageBarAttributeName)
      {
        if (attributeData.ConstructorArguments.Length > 0)
        {
          TypedConstant reasonArgTypedConstant = attributeData.ConstructorArguments[0];
          if (reasonArgTypedConstant.Value is string reason && !string.IsNullOrWhiteSpace(reason))
          {
            return true;
          }
        }
      }
    }

    return false;
  }
}
