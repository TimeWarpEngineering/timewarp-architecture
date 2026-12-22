#region Purpose
// TWA0052: A form checkbox row uses CheckboxField (label beside the box), never FormField
// wrapping a lone FluentCheckbox (which stacks the label above the box).
#endregion

#region Design
// FormField always stacks its label above ChildContent. Wrapping a bare FluentCheckbox in
// FormField puts the label on one line and the small box alone on the next line.
// CheckboxField owns the horizontal box-then-label layout, FormGrid span, Ask Tag mark, Agent
// badge, and label-aligned hint. This rule turns "remember not to wrap FluentCheckbox in
// FormField" into a build failure.
//
// Detection: an OpenComponent<FormField> invocation in a Blazor WASM compilation whose
// ChildContent RenderFragment opens exactly one FluentCheckbox and no other UI control or
// non-whitespace markup (ValidationMessage / FluentValidationMessage beside the checkbox is
// ignored so validation does not hide the mistake). Nested lambdas inside FluentCheckbox are
// not walked as FormField children. FormField is matched by simple name in a namespace ending
// with Components so template root-namespace renames still match. Razor-generated trees and
// ordinary .cs files are analyzed; other generated trees are exempt.
// Initialize: Deliberately NOT GeneratedCodeAnalysisFlags.None: razor markup lives in generated
// trees.
// InspectDirectRenderOperations: Do not descend into nested RenderFragment lambdas (e.g. a
// FluentCheckbox's own templates).
#endregion

namespace TimeWarp.Architecture.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class FormFieldCheckboxAnalyzer : DiagnosticAnalyzer
{
  public const string DiagnosticId = "TWA0052";

  private const string BlazorWasmSdkProperty = "build_property.UsingMicrosoftNETSdkBlazorWebAssembly";
  private const string FormFieldTypeName = "FormField";
  private const string SharedComponentsNamespaceSegment = "Components";
  private const string FluentCheckboxTypeName = "FluentCheckbox";
  private const string FluentUiNamespace = "Microsoft.FluentUI.AspNetCore.Components";
  private const string ValidationMessageTypeName = "ValidationMessage";
  private const string FluentValidationMessageTypeName = "FluentValidationMessage";
  private const string OpenComponentMethodName = "OpenComponent";
  private const string CloseComponentMethodName = "CloseComponent";
  private const string OpenElementMethodName = "OpenElement";
  private const string AddComponentParameterMethodName = "AddComponentParameter";
  private const string AddAttributeMethodName = "AddAttribute";
  private const string AddMarkupContentMethodName = "AddMarkupContent";
  private const string AddContentMethodName = "AddContent";
  private const string ChildContentParameterName = "ChildContent";
  private const string TypeCheckMethodName = "TypeCheck";

  private static readonly DiagnosticDescriptor RuleDiagnosticDescriptor =
    new
    (
      DiagnosticId,
      title: "Checkbox fields use CheckboxField instead of FormField",
      messageFormat: "FormField wraps a lone FluentCheckbox, which stacks the label above the box. Use <CheckboxField> so the label sits beside the box.",
      category: "Design",
      DiagnosticSeverity.Warning,
      isEnabledByDefault: true,
      description: "FormField always stacks its label above the control. A lone FluentCheckbox inside FormField belongs in CheckboxField so the box sits on the left, the label sits beside it, and any hint aligns under the label."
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

    if (invocationOperation.TargetMethod.TypeArguments.Length != 1)
      return;

    if (!IsFormFieldType(invocationOperation.TargetMethod.TypeArguments[0]))
      return;

    string path = invocationOperation.Syntax.SyntaxTree.FilePath ?? string.Empty;
    if (!IsRazorGeneratedPath(path) && IsGeneratedPath(path))
      return;

    IOperation? statementOperation = invocationOperation.Parent is IExpressionStatementOperation ? invocationOperation.Parent : invocationOperation;
    if (statementOperation?.Parent is not IBlockOperation blockOperation)
      return;

    int openIndex = blockOperation.Operations.IndexOf(statementOperation);
    if (openIndex < 0)
      return;

    IAnonymousFunctionOperation? childContentAnonymousFunctionOperation = FindChildContentLambda(blockOperation, openIndex);
    if (childContentAnonymousFunctionOperation is null)
      return;

    if (!WrapsLoneFluentCheckbox(childContentAnonymousFunctionOperation.Body))
      return;

    operationAnalysisContext.ReportDiagnostic(Diagnostic.Create(RuleDiagnosticDescriptor, ReportLocation(invocationOperation, blockOperation, openIndex)));
  }

  private static IAnonymousFunctionOperation? FindChildContentLambda(IBlockOperation blockOperation, int openIndex)
  {
    int depth = 0;
    for (int i = openIndex + 1; i < blockOperation.Operations.Length; i++)
    {
      IInvocationOperation? callInvocationOperation = ExtractInvocation(blockOperation.Operations[i]);
      if (callInvocationOperation is null)
        continue;

      string name = callInvocationOperation.TargetMethod.Name;
      if (string.Equals(name, OpenComponentMethodName, StringComparison.Ordinal))
      {
        depth++;
        continue;
      }

      if (string.Equals(name, CloseComponentMethodName, StringComparison.Ordinal))
      {
        if (depth == 0)
          break;

        depth--;
        continue;
      }

      if (depth != 0)
        continue;

      if (!string.Equals(name, AddAttributeMethodName, StringComparison.Ordinal)
        && !string.Equals(name, AddComponentParameterMethodName, StringComparison.Ordinal))
      {
        continue;
      }

      if (callInvocationOperation.Arguments.Length < 3)
        continue;

      if (!IsChildContentName(callInvocationOperation.Arguments[1].Value))
        continue;

      return UnwrapLambda(callInvocationOperation.Arguments[2].Value);
    }

    return null;
  }

  private static bool WrapsLoneFluentCheckbox(IOperation bodyOperation)
  {
    int checkboxCount = 0;
    int otherControlCount = 0;
    InspectDirectRenderOperations(bodyOperation, ref checkboxCount, ref otherControlCount);
    return checkboxCount == 1 && otherControlCount == 0;
  }

  private static void InspectDirectRenderOperations(IOperation rootOperation, ref int checkboxCount, ref int otherControlCount)
  {
    foreach (IOperation childOperation in rootOperation.ChildOperations)
    {
      if (childOperation is IAnonymousFunctionOperation)
        continue;

      if (childOperation is IInvocationOperation invocationOperation)
      {
        ClassifyRenderInvocation(invocationOperation, ref checkboxCount, ref otherControlCount);
      }

      InspectDirectRenderOperations(childOperation, ref checkboxCount, ref otherControlCount);
    }
  }

  private static void ClassifyRenderInvocation
  (
    IInvocationOperation invocationOperation,
    ref int checkboxCount,
    ref int otherControlCount
  )
  {
    string methodName = invocationOperation.TargetMethod.Name;
    if (string.Equals(methodName, OpenComponentMethodName, StringComparison.Ordinal))
    {
      if (invocationOperation.TargetMethod.TypeArguments.Length == 1)
      {
        ITypeSymbol componentTypeSymbol = invocationOperation.TargetMethod.TypeArguments[0];
        if (IsFluentCheckboxType(componentTypeSymbol))
        {
          checkboxCount++;
        }
        else if (!IsValidationMessageType(componentTypeSymbol))
        {
          otherControlCount++;
        }
      }
      else
      {
        otherControlCount++;
      }

      return;
    }

    if (string.Equals(methodName, OpenElementMethodName, StringComparison.Ordinal))
    {
      otherControlCount++;
      return;
    }

    if (string.Equals(methodName, AddMarkupContentMethodName, StringComparison.Ordinal)
      || string.Equals(methodName, AddContentMethodName, StringComparison.Ordinal))
    {
      if (invocationOperation.Arguments.Length >= 2 && !IsConstantWhitespace(invocationOperation.Arguments[1].Value))
      {
        otherControlCount++;
      }
    }
  }

  private static bool IsConstantWhitespace(IOperation operation)
  {
    IOperation unwrappedOperation = UnwrapConversions(operation);
    return unwrappedOperation.ConstantValue is { HasValue: true, Value: null or "" }
      || (unwrappedOperation.ConstantValue is { HasValue: true, Value: string text } && string.IsNullOrWhiteSpace(text));
  }

  private static bool IsChildContentName(IOperation operation)
  {
    IOperation unwrappedOperation = UnwrapConversions(operation);
    return unwrappedOperation.ConstantValue is { HasValue: true, Value: string name }
      && string.Equals(name, ChildContentParameterName, StringComparison.Ordinal);
  }

  private static IAnonymousFunctionOperation? UnwrapLambda(IOperation? operation)
  {
    IOperation? currentOperation = operation;
    while (currentOperation is not null)
    {
      switch (currentOperation)
      {
        case IAnonymousFunctionOperation lambdaAnonymousFunctionOperation:
          return lambdaAnonymousFunctionOperation;
        case IConversionOperation conversionOperation:
          currentOperation = conversionOperation.Operand;
          break;
        case IDelegateCreationOperation delegateCreationOperation:
          currentOperation = delegateCreationOperation.Target;
          break;
        case IParenthesizedOperation parenthesizedOperation:
          currentOperation = parenthesizedOperation.Operand;
          break;
        case IInvocationOperation invocationOperation
          when string.Equals(invocationOperation.TargetMethod.Name, TypeCheckMethodName, StringComparison.Ordinal)
          && invocationOperation.Arguments.Length == 1:
          currentOperation = invocationOperation.Arguments[0].Value;
          break;
        default:
          return null;
      }
    }

    return null;
  }

  private static IOperation UnwrapConversions(IOperation operation)
  {
    IOperation currentOperation = operation;
    while (currentOperation is IConversionOperation conversionOperation)
    {
      currentOperation = conversionOperation.Operand;
    }

    return currentOperation;
  }

  private static IInvocationOperation? ExtractInvocation(IOperation operation) =>
    operation switch
    {
      IExpressionStatementOperation { Operation: IInvocationOperation callInvocationOperation } => callInvocationOperation,
      IInvocationOperation invocationOperation => invocationOperation,
      _ => null,
    };

  private static Location ReportLocation(IInvocationOperation invocationOperation, IBlockOperation blockOperation, int openIndex)
  {
    Location fallbackLocation = invocationOperation.Syntax.GetLocation();
    int depth = 0;
    for (int i = openIndex + 1; i < blockOperation.Operations.Length; i++)
    {
      IOperation operation = blockOperation.Operations[i];
      if (ExtractInvocation(operation) is { } callInvocationOperation)
      {
        if (string.Equals(callInvocationOperation.TargetMethod.Name, OpenComponentMethodName, StringComparison.Ordinal))
        {
          depth++;
        }
        else if (string.Equals(callInvocationOperation.TargetMethod.Name, CloseComponentMethodName, StringComparison.Ordinal))
        {
          if (depth == 0)
            break;

          depth--;
        }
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

  private static bool IsFormFieldType(ITypeSymbol typeSymbol)
  {
    if (!string.Equals(typeSymbol.Name, FormFieldTypeName, StringComparison.Ordinal))
      return false;

    string ns = typeSymbol.ContainingNamespace.ToDisplayString();
    return string.Equals(ns, SharedComponentsNamespaceSegment, StringComparison.Ordinal)
      || ns.EndsWith("." + SharedComponentsNamespaceSegment, StringComparison.Ordinal);
  }

  private static bool IsFluentCheckboxType(ITypeSymbol typeSymbol) =>
    string.Equals(typeSymbol.Name, FluentCheckboxTypeName, StringComparison.Ordinal)
    && string.Equals(typeSymbol.ContainingNamespace.ToDisplayString(), FluentUiNamespace, StringComparison.Ordinal);

  private static bool IsValidationMessageType(ITypeSymbol typeSymbol) =>
    string.Equals(typeSymbol.Name, ValidationMessageTypeName, StringComparison.Ordinal)
    || string.Equals(typeSymbol.Name, FluentValidationMessageTypeName, StringComparison.Ordinal);

  private static bool IsRazorGeneratedPath(string path) =>
    path.EndsWith("_razor.g.cs", StringComparison.OrdinalIgnoreCase)
    || path.EndsWith(".razor.g.cs", StringComparison.OrdinalIgnoreCase)
    || path.EndsWith("_cshtml.g.cs", StringComparison.OrdinalIgnoreCase)
    || path.EndsWith(".cshtml.g.cs", StringComparison.OrdinalIgnoreCase);

  private static bool IsGeneratedPath(string path) =>
    path.EndsWith(".g.cs", StringComparison.OrdinalIgnoreCase)
    || path.EndsWith(".generated.cs", StringComparison.OrdinalIgnoreCase)
    || path.EndsWith(".designer.cs", StringComparison.OrdinalIgnoreCase);
}
