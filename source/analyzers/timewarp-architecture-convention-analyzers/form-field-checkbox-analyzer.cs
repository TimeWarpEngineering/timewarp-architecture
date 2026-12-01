#region Purpose
// TWA0052: A form checkbox row uses CheckboxField (label beside the box), never FormField
// wrapping a lone FluentCheckbox (which stacks the label above the box).
#endregion

#region Design
// FormField always stacks its label above ChildContent. Wrapping a bare FluentCheckbox in
// FormField puts the label on one line and the small box alone on the next line (task 550).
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
#endregion

namespace TimeWarp.Architecture.Analyzers;

using Microsoft.CodeAnalysis.Operations;

/// <summary>Roslyn analyzer for TWA0052: checkbox fields use CheckboxField instead of FormField.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class FormFieldCheckboxAnalyzer : DiagnosticAnalyzer
{
  /// <summary>Diagnostic identifier TWA0052.</summary>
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

  private static readonly DiagnosticDescriptor Rule =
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

  /// <summary>Diagnostics this analyzer reports.</summary>
  public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(Rule);

  /// <summary>Registers the operation action that reports TWA0052.</summary>
  public override void Initialize(AnalysisContext context)
  {
    // Deliberately NOT GeneratedCodeAnalysisFlags.None: razor markup lives in generated trees.
    context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.Analyze | GeneratedCodeAnalysisFlags.ReportDiagnostics);
    context.EnableConcurrentExecution();
    context.RegisterCompilationStartAction(static startContext =>
    {
      if (!IsBlazorWebAssemblyCompilation(startContext.Options)) return;

      startContext.RegisterOperationAction(AnalyzeOpenComponent, OperationKind.Invocation);
    });
  }

  private static bool IsBlazorWebAssemblyCompilation(AnalyzerOptions options) =>
    options.AnalyzerConfigOptionsProvider.GlobalOptions
      .TryGetValue(BlazorWasmSdkProperty, out string? value)
    && string.Equals(value?.Trim(), "true", StringComparison.OrdinalIgnoreCase);

  private static void AnalyzeOpenComponent(OperationAnalysisContext context)
  {
    var invocation = (IInvocationOperation)context.Operation;
    if (!string.Equals(invocation.TargetMethod.Name, OpenComponentMethodName, StringComparison.Ordinal))
      return;

    if (invocation.TargetMethod.TypeArguments.Length != 1)
      return;

    if (!IsFormFieldType(invocation.TargetMethod.TypeArguments[0]))
      return;

    string path = invocation.Syntax.SyntaxTree.FilePath ?? string.Empty;
    if (!IsRazorGeneratedPath(path) && IsGeneratedPath(path))
      return;

    IOperation? statement = invocation.Parent is IExpressionStatementOperation ? invocation.Parent : invocation;
    if (statement?.Parent is not IBlockOperation block)
      return;

    int openIndex = block.Operations.IndexOf(statement);
    if (openIndex < 0)
      return;

    IAnonymousFunctionOperation? childContent = FindChildContentLambda(block, openIndex);
    if (childContent is null)
      return;

    if (!WrapsLoneFluentCheckbox(childContent.Body))
      return;

    context.ReportDiagnostic(Diagnostic.Create(Rule, ReportLocation(invocation, block, openIndex)));
  }

  private static IAnonymousFunctionOperation? FindChildContentLambda(IBlockOperation block, int openIndex)
  {
    int depth = 0;
    for (int i = openIndex + 1; i < block.Operations.Length; i++)
    {
      IInvocationOperation? call = ExtractInvocation(block.Operations[i]);
      if (call is null)
        continue;

      string name = call.TargetMethod.Name;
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

      if (call.Arguments.Length < 3)
        continue;

      if (!IsChildContentName(call.Arguments[1].Value))
        continue;

      return UnwrapLambda(call.Arguments[2].Value);
    }

    return null;
  }

  private static bool WrapsLoneFluentCheckbox(IOperation body)
  {
    int checkboxCount = 0;
    int otherControlCount = 0;
    InspectDirectRenderOperations(body, ref checkboxCount, ref otherControlCount);
    return checkboxCount == 1 && otherControlCount == 0;
  }

  private static void InspectDirectRenderOperations(IOperation root, ref int checkboxCount, ref int otherControlCount)
  {
    foreach (IOperation child in root.ChildOperations)
    {
      // Do not descend into nested RenderFragment lambdas (e.g. a FluentCheckbox's own templates).
      if (child is IAnonymousFunctionOperation)
        continue;

      if (child is IInvocationOperation invocation)
      {
        ClassifyRenderInvocation(invocation, ref checkboxCount, ref otherControlCount);
      }

      InspectDirectRenderOperations(child, ref checkboxCount, ref otherControlCount);
    }
  }

  private static void ClassifyRenderInvocation
  (
    IInvocationOperation invocation,
    ref int checkboxCount,
    ref int otherControlCount
  )
  {
    string methodName = invocation.TargetMethod.Name;
    if (string.Equals(methodName, OpenComponentMethodName, StringComparison.Ordinal))
    {
      if (invocation.TargetMethod.TypeArguments.Length == 1)
      {
        ITypeSymbol componentType = invocation.TargetMethod.TypeArguments[0];
        if (IsFluentCheckboxType(componentType))
        {
          checkboxCount++;
        }
        else if (!IsValidationMessageType(componentType))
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
      if (invocation.Arguments.Length >= 2 && !IsConstantWhitespace(invocation.Arguments[1].Value))
      {
        otherControlCount++;
      }
    }
  }

  private static bool IsConstantWhitespace(IOperation operation)
  {
    IOperation unwrapped = UnwrapConversions(operation);
    return unwrapped.ConstantValue is { HasValue: true, Value: null or "" }
      || (unwrapped.ConstantValue is { HasValue: true, Value: string text } && string.IsNullOrWhiteSpace(text));
  }

  private static bool IsChildContentName(IOperation operation)
  {
    IOperation unwrapped = UnwrapConversions(operation);
    return unwrapped.ConstantValue is { HasValue: true, Value: string name }
      && string.Equals(name, ChildContentParameterName, StringComparison.Ordinal);
  }

  private static IAnonymousFunctionOperation? UnwrapLambda(IOperation? operation)
  {
    IOperation? current = operation;
    while (current is not null)
    {
      switch (current)
      {
        case IAnonymousFunctionOperation lambda:
          return lambda;
        case IConversionOperation conversion:
          current = conversion.Operand;
          break;
        case IDelegateCreationOperation delegateCreation:
          current = delegateCreation.Target;
          break;
        case IParenthesizedOperation parenthesized:
          current = parenthesized.Operand;
          break;
        case IInvocationOperation invocation
          when string.Equals(invocation.TargetMethod.Name, TypeCheckMethodName, StringComparison.Ordinal)
          && invocation.Arguments.Length == 1:
          current = invocation.Arguments[0].Value;
          break;
        default:
          return null;
      }
    }

    return null;
  }

  private static IOperation UnwrapConversions(IOperation operation)
  {
    IOperation current = operation;
    while (current is IConversionOperation conversion)
    {
      current = conversion.Operand;
    }

    return current;
  }

  private static IInvocationOperation? ExtractInvocation(IOperation operation) =>
    operation switch
    {
      IExpressionStatementOperation { Operation: IInvocationOperation call } => call,
      IInvocationOperation call => call,
      _ => null,
    };

  private static Location ReportLocation(IInvocationOperation invocation, IBlockOperation block, int openIndex)
  {
    Location fallback = invocation.Syntax.GetLocation();
    int depth = 0;
    for (int i = openIndex + 1; i < block.Operations.Length; i++)
    {
      IOperation operation = block.Operations[i];
      if (ExtractInvocation(operation) is { } call)
      {
        if (string.Equals(call.TargetMethod.Name, OpenComponentMethodName, StringComparison.Ordinal))
        {
          depth++;
        }
        else if (string.Equals(call.TargetMethod.Name, CloseComponentMethodName, StringComparison.Ordinal))
        {
          if (depth == 0)
            break;

          depth--;
        }
      }

      foreach (SyntaxNode node in operation.Syntax.DescendantNodesAndSelf())
      {
        Location location = node.GetLocation();
        if (location.GetMappedLineSpan().HasMappedPath && IsVisibleLine(node))
          return location;
      }
    }

    return fallback;
  }

  private static bool IsVisibleLine(SyntaxNode node) =>
    node.SyntaxTree.GetLineVisibility(node.SpanStart) == LineVisibility.Visible;

  private static bool IsFormFieldType(ITypeSymbol type)
  {
    if (!string.Equals(type.Name, FormFieldTypeName, StringComparison.Ordinal))
      return false;

    string ns = type.ContainingNamespace.ToDisplayString();
    return string.Equals(ns, SharedComponentsNamespaceSegment, StringComparison.Ordinal)
      || ns.EndsWith("." + SharedComponentsNamespaceSegment, StringComparison.Ordinal);
  }

  private static bool IsFluentCheckboxType(ITypeSymbol type) =>
    string.Equals(type.Name, FluentCheckboxTypeName, StringComparison.Ordinal)
    && string.Equals(type.ContainingNamespace.ToDisplayString(), FluentUiNamespace, StringComparison.Ordinal);

  private static bool IsValidationMessageType(ITypeSymbol type) =>
    string.Equals(type.Name, ValidationMessageTypeName, StringComparison.Ordinal)
    || string.Equals(type.Name, FluentValidationMessageTypeName, StringComparison.Ordinal);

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
