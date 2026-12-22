#region Purpose
// TWA0036: every date or time rendered as text is ISO 8601. Flags culture-shaped renderings of
// DateTime, DateTimeOffset, DateOnly, and TimeOnly.
#endregion

#region Design
// Flagged shapes (each on a DateTime / DateTimeOffset / DateOnly / TimeOnly value, nullable or not):
// ToShortDateString / ToLongDateString / ToShortTimeString / ToLongTimeString.
// ToString with no format (ToString, ToString(IFormatProvider), Nullable<T>.ToString):
//     the culture's "G" shape.
// ToString with a constant format that is not an approved ISO shape. A non-constant format
//     is not flagged; the analyzer cannot see it.
// ToString with an approved custom format and no CultureInfo.InvariantCulture (or
//     DateTimeFormatInfo.InvariantInfo) provider. Custom formats follow the provider: `:` renders
//     the culture's TimeSeparator and `yyyy` its calendar (th-TH gives 2569). Only "O", "o", and
//     "s" are invariant on their own. WASM forces en-US, but the server renders the same razor
//     under the host culture.
// An interpolation hole of a date type with no format or a non-ISO one, or with an approved
//     custom format outside an invariant call. Invariant calls are FormattableString.Invariant and
//     a handler-taking call given the invariant provider (string.Create(CultureInfo.InvariantCulture,
//     $"…"), StringBuilder.Append(provider, $"…")): the interpolated string binds to a handler whose
//     constructor takes that call's IFormatProvider argument. An interpolated string passed as a
//     plain string, object, or FormattableString parameter is built under the current culture
//     before the callee sees the provider, so Foo(CultureInfo.InvariantCulture, $"…") and
//     string.Format(CultureInfo.InvariantCulture, $"…") still flag.
//     The interpolated string must be that call's argument directly. Both hole shapes are
//     covered: an interpolated string converted to string, object, or FormattableString binds
//     as IInterpolationOperation (the DefaultInterpolatedStringHandler rewrite happens in
//     lowering, which IOperation does not see); a bind-time handler conversion (string.Create,
//     StringBuilder.Append) binds AppendFormatted invocations. Only one shape exists per hole, so
//     no double report.
// String concatenation of a date (`"on " + date`, `text += date`): implicit ToString.
// Razor `@date` content: RenderTreeBuilder.AddContent(int, object) with a boxed date.
//     Attribute values are not flagged, because component parameters share that path.
// Not covered: string.Format / StringBuilder.Append / Console.Write of a date. Those are rare
// render paths in this template; `#pragma warning disable TWA0036` is the valve for a real
// exception.
//
// Approved formats: standard "O", "o", "s"; and custom formats whose shape is ISO 8601 extended
// (yyyy, yyyy-MM, yyyy-MM-dd, yyyy-MM-ddTHH:mm[:ss[.f…]][Z|zzz|K], HH:mm[:ss[.f…]][Z|zzz|K]) or
// basic (yyyyMMdd[THHmm[ss[.f…]]][Z|zzz|K]). Quote and backslash escapes are stripped before the
// match, so `yyyy-MM-dd'T'HH:mm:ss'Z'` and `yyyy-MM-ddTHH:mm:ssZ` both pass. "u" is NOT approved:
// it separates date and time with a space. "R" (RFC 1123) and every single-letter culture
// specifier ("d", "t", "g", ...) are not ISO.
//
// Scope is every compilation the convention analyzers attach to, test projects included, so a
// test that pins a rendered date is written in the same shape the app renders. Generated-code
// handling matches TWA0022: razor/cshtml-generated trees ARE analyzed (component markup and
// @code live there), other generated trees (EF migrations, protobuf) are exempt.
// Initialize: Razor markup and @code compile into generated trees;
// IsExemptGeneratedCode: Razor/cshtml-generated trees carry component markup and @code — analyze
// them.
#endregion

namespace TimeWarp.Architecture.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed partial class IsoDateRenderingAnalyzer : DiagnosticAnalyzer
{
  public const string DiagnosticId = "TWA0036";

  private const string GeneratedCodeAttributeFullName = "System.CodeDom.Compiler.GeneratedCodeAttribute";
  private const string InterpolatedStringHandlerAttributeFullName = "System.Runtime.CompilerServices.InterpolatedStringHandlerAttribute";
  private const string RenderTreeBuilderFullName = "Microsoft.AspNetCore.Components.Rendering.RenderTreeBuilder";
  private const string WithoutInvariant = " without CultureInfo.InvariantCulture";

  private static readonly string[] DateTypeNames =
    ["System.DateTime", "System.DateTimeOffset", "System.DateOnly", "System.TimeOnly"];

  private static readonly ImmutableHashSet<string> CultureShortcutMethods =
    ImmutableHashSet.Create
    (
      StringComparer.Ordinal,
      "ToShortDateString",
      "ToLongDateString",
      "ToShortTimeString",
      "ToLongTimeString"
    );

  private static readonly ImmutableHashSet<string> ApprovedStandardFormats =
    ImmutableHashSet.Create(StringComparer.Ordinal, "O", "o", "s");

  [GeneratedRegex(@"^yyyy(-MM(-dd(THH:mm(:ss(\.(f{1,7}|F{1,7}))?)?(Z|zzz|K)?)?)?)?$", RegexOptions.CultureInvariant)]
  private static partial Regex ExtendedDateShape();

  [GeneratedRegex(@"^HH:mm(:ss(\.(f{1,7}|F{1,7}))?)?(Z|zzz|K)?$", RegexOptions.CultureInvariant)]
  private static partial Regex ExtendedTimeShape();

  [GeneratedRegex(@"^yyyyMMdd(THHmm(ss(\.(f{1,7}|F{1,7}))?)?(Z|zzz|K)?)?$", RegexOptions.CultureInvariant)]
  private static partial Regex BasicShape();

  private static readonly DiagnosticDescriptor RuleDiagnosticDescriptor =
    new
    (
      DiagnosticId,
      title: "Dates and times render as ISO 8601",
      messageFormat: "{0} does not render ISO 8601; use an ISO 8601 format (yyyy-MM-dd for a date, yyyy-MM-ddTHH:mm:sszzz for an instant) with CultureInfo.InvariantCulture",
      category: "Design",
      DiagnosticSeverity.Warning,
      isEnabledByDefault: true,
      description: "Every user-visible date or time is ISO 8601. Culture shortcuts (ToShortDateString and friends), format-less ToString, string concatenation, and non-ISO format strings render in whatever shape the current culture or the author chose. A custom format also follows the culture's separators and calendar unless the provider is CultureInfo.InvariantCulture."
    );

  public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(RuleDiagnosticDescriptor);

  public override void Initialize(AnalysisContext context)
  {
    context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.Analyze | GeneratedCodeAnalysisFlags.ReportDiagnostics);
    context.EnableConcurrentExecution();
    context.RegisterCompilationStartAction(static compilationStartAnalysisContext =>
    {
      var dateTypes =
        DateTypeNames
          .Select(compilationStartAnalysisContext.Compilation.GetTypeByMetadataName)
          .Where(namedTypeSymbol => namedTypeSymbol is not null)
          .Select(namedTypeSymbol => namedTypeSymbol!)
          .ToImmutableArray();
      if (dateTypes.IsEmpty) return;

      compilationStartAnalysisContext.RegisterOperationAction(operationAnalysisContext => AnalyzeInvocation(operationAnalysisContext, dateTypes), OperationKind.Invocation);
      compilationStartAnalysisContext.RegisterOperationAction(operationAnalysisContext => AnalyzeInterpolation(operationAnalysisContext, dateTypes), OperationKind.Interpolation);
      compilationStartAnalysisContext.RegisterOperationAction(operationAnalysisContext => AnalyzeBinary(operationAnalysisContext, dateTypes), OperationKind.Binary);
      compilationStartAnalysisContext.RegisterOperationAction(operationAnalysisContext => AnalyzeCompoundAssignment(operationAnalysisContext, dateTypes), OperationKind.CompoundAssignment);
    });
  }

  private static void AnalyzeInvocation(OperationAnalysisContext operationAnalysisContext, ImmutableArray<INamedTypeSymbol> dateTypes)
  {
    var invocationOperation = (IInvocationOperation)operationAnalysisContext.Operation;
    IMethodSymbol methodSymbol = invocationOperation.TargetMethod;

    string? description = methodSymbol.Name switch
    {
      "ToString" => DescribeToString(invocationOperation, dateTypes),
      "AppendFormatted" => DescribeAppendFormatted(invocationOperation, dateTypes),
      "AddContent" => DescribeAddContent(invocationOperation, dateTypes),
      _ when CultureShortcutMethods.Contains(methodSymbol.Name)
        && IsDateType(invocationOperation.Instance?.Type ?? methodSymbol.ContainingType, dateTypes) => methodSymbol.Name + "()",
      _ => null
    };

    if (description is null || IsExemptGeneratedCode(operationAnalysisContext)) return;

    operationAnalysisContext.ReportDiagnostic(Diagnostic.Create(RuleDiagnosticDescriptor, invocationOperation.Syntax.GetLocation(), description));
  }

  private static string? DescribeToString(IInvocationOperation invocationOperation, ImmutableArray<INamedTypeSymbol> dateTypes)
  {
    ITypeSymbol? receiverTypeSymbol = invocationOperation.Instance?.Type;
    if (!IsDateType(receiverTypeSymbol, dateTypes)) return null;

    IArgumentOperation? formatArgumentOperation = FormatArgument(invocationOperation);
    if (formatArgumentOperation is null) return "ToString() without a format";

    if (NonIsoConstantFormat(formatArgumentOperation.Value) is string text) return $"ToString(\"{text}\")";

    return NeedsInvariantProvider(formatArgumentOperation.Value) && !HasInvariantProviderArgument(invocationOperation)
      ? $"ToString(\"{formatArgumentOperation.Value.ConstantValue.Value}\"){WithoutInvariant}"
      : null;
  }

  private static string? DescribeAppendFormatted(IInvocationOperation invocationOperation, ImmutableArray<INamedTypeSymbol> dateTypes)
  {
    if (!IsInterpolatedStringHandler(invocationOperation.TargetMethod.ContainingType)) return null;
    if (invocationOperation.Arguments.Length == 0) return null;

    IOperation valueOperation = Unwrap(invocationOperation.Arguments[0].Value);
    if (!IsDateType(valueOperation.Type, dateTypes)) return null;

    IArgumentOperation? formatArgumentOperation = FormatArgument(invocationOperation);
    if (formatArgumentOperation is null || formatArgumentOperation.ArgumentKind == ArgumentKind.DefaultValue) return "An interpolation hole without a format";

    return DescribeHoleFormat(formatArgumentOperation.Value, invocationOperation);
  }

  private static string? DescribeAddContent(IInvocationOperation invocationOperation, ImmutableArray<INamedTypeSymbol> dateTypes)
  {
    if (invocationOperation.TargetMethod.ContainingType?.ToDisplayString() != RenderTreeBuilderFullName) return null;

    IArgumentOperation? contentArgumentOperation =
      invocationOperation.Arguments.FirstOrDefault(argumentOperation => argumentOperation.Parameter?.Type.SpecialType == SpecialType.System_Object);
    if (contentArgumentOperation is null) return null;

    return IsDateType(Unwrap(contentArgumentOperation.Value).Type, dateTypes) ? "Razor content of a date value" : null;
  }

  private static void AnalyzeInterpolation(OperationAnalysisContext operationAnalysisContext, ImmutableArray<INamedTypeSymbol> dateTypes)
  {
    var interpolationOperation = (IInterpolationOperation)operationAnalysisContext.Operation;
    if (!IsDateType(Unwrap(interpolationOperation.Expression).Type, dateTypes)) return;

    string? description =
      interpolationOperation.FormatString is null
        ? "An interpolation hole without a format"
        : DescribeHoleFormat(interpolationOperation.FormatString, interpolationOperation);

    if (description is null || IsExemptGeneratedCode(operationAnalysisContext)) return;

    operationAnalysisContext.ReportDiagnostic(Diagnostic.Create(RuleDiagnosticDescriptor, interpolationOperation.Syntax.GetLocation(), description));
  }

  private static void AnalyzeBinary(OperationAnalysisContext operationAnalysisContext, ImmutableArray<INamedTypeSymbol> dateTypes)
  {
    var binaryOperation = (IBinaryOperation)operationAnalysisContext.Operation;
    if (binaryOperation.OperatorKind != BinaryOperatorKind.Add) return;
    if (binaryOperation.Type?.SpecialType != SpecialType.System_String) return;

    IOperation? dateOperandOperation =
      new[] { binaryOperation.LeftOperand, binaryOperation.RightOperand }
        .FirstOrDefault(operation => IsDateType(Unwrap(operation).Type, dateTypes));
    if (dateOperandOperation is null || IsExemptGeneratedCode(operationAnalysisContext)) return;

    operationAnalysisContext.ReportDiagnostic(Diagnostic.Create(RuleDiagnosticDescriptor, dateOperandOperation.Syntax.GetLocation(), "String concatenation of a date"));
  }

  private static void AnalyzeCompoundAssignment(OperationAnalysisContext operationAnalysisContext, ImmutableArray<INamedTypeSymbol> dateTypes)
  {
    var compoundAssignmentOperation = (ICompoundAssignmentOperation)operationAnalysisContext.Operation;
    if (compoundAssignmentOperation.OperatorKind != BinaryOperatorKind.Add) return;
    if (compoundAssignmentOperation.Target.Type?.SpecialType != SpecialType.System_String) return;
    if (!IsDateType(Unwrap(compoundAssignmentOperation.Value).Type, dateTypes) || IsExemptGeneratedCode(operationAnalysisContext)) return;

    operationAnalysisContext.ReportDiagnostic(Diagnostic.Create(RuleDiagnosticDescriptor, compoundAssignmentOperation.Value.Syntax.GetLocation(), "String concatenation of a date"));
  }

  private static string? DescribeHoleFormat(IOperation formatOperation, IOperation holeOperation)
  {
    if (NonIsoConstantFormat(formatOperation) is string text) return $"Interpolation format \":{text}\"";

    return NeedsInvariantProvider(formatOperation) && !IsInInvariantInterpolation(holeOperation)
      ? $"Interpolation format \":{formatOperation.ConstantValue.Value}\"{WithoutInvariant}"
      : null;
  }

  private static bool NeedsInvariantProvider(IOperation formatOperation) =>
    formatOperation.ConstantValue is { HasValue: true, Value: string text } && !ApprovedStandardFormats.Contains(text);

  private static bool HasInvariantProviderArgument(IInvocationOperation invocationOperation) =>
    invocationOperation.Arguments.Any
    (
      argumentOperation =>
        IsFormatProviderType(argumentOperation.Parameter?.Type) && IsInvariantProvider(argumentOperation.Value)
    );

  private static bool IsFormatProviderType(ITypeSymbol? typeSymbol) =>
    typeSymbol is INamedTypeSymbol { Name: "IFormatProvider" } providerNamedTypeSymbol
    && providerNamedTypeSymbol.ContainingNamespace?.ToDisplayString() == "System";

  private static bool IsInvariantProvider(IOperation providerOperation) =>
    Unwrap(providerOperation) is IPropertyReferenceOperation { Property: { IsStatic: true } propertySymbol }
    && (propertySymbol.Name, propertySymbol.ContainingType?.ToDisplayString()) is
      ("InvariantCulture", "System.Globalization.CultureInfo")
      or ("InvariantInfo", "System.Globalization.DateTimeFormatInfo");

  private static bool IsInInvariantInterpolation(IOperation holeOperation)
  {
    IOperation? currentOperation = holeOperation.Parent;
    while (currentOperation is not null and not IInterpolatedStringOperation)
    {
      currentOperation = currentOperation.Parent;
    }

    currentOperation = currentOperation?.Parent;
    IInterpolatedStringHandlerCreationOperation? interpolatedStringHandlerCreationOperation = null;
    while (currentOperation is IConversionOperation or IInterpolatedStringHandlerCreationOperation)
    {
      interpolatedStringHandlerCreationOperation ??= currentOperation as IInterpolatedStringHandlerCreationOperation;
      currentOperation = currentOperation.Parent;
    }

    if (currentOperation is not IArgumentOperation { Parent: IInvocationOperation callInvocationOperation }) return false;

    IMethodSymbol methodSymbol = callInvocationOperation.TargetMethod;
    bool formattableInvariant =
      methodSymbol.Name == "Invariant" && methodSymbol.ContainingType?.ToDisplayString() == "System.FormattableString";
    return formattableInvariant
      || (interpolatedStringHandlerCreationOperation is not null && HandlerTakesCallProvider(interpolatedStringHandlerCreationOperation) && HasInvariantProviderArgument(callInvocationOperation));
  }

  private static bool HandlerTakesCallProvider(IInterpolatedStringHandlerCreationOperation interpolatedStringHandlerCreationOperation) =>
    interpolatedStringHandlerCreationOperation.HandlerCreation is IObjectCreationOperation objectCreationOperation
    && objectCreationOperation.Arguments.Any
    (
      argumentOperation =>
        IsFormatProviderType(argumentOperation.Parameter?.Type)
        && Unwrap(argumentOperation.Value) is IInterpolatedStringHandlerArgumentPlaceholderOperation
        {
          PlaceholderKind: InterpolatedStringArgumentPlaceholderKind.CallsiteArgument,
        }
    );

  private static IArgumentOperation? FormatArgument(IInvocationOperation invocationOperation) =>
    invocationOperation.Arguments.FirstOrDefault
    (
      argumentOperation =>
        argumentOperation.Parameter?.Type.SpecialType == SpecialType.System_String
        && string.Equals(argumentOperation.Parameter.Name, "format", StringComparison.Ordinal)
    );

  private static string? NonIsoConstantFormat(IOperation formatOperation)
  {
    Optional<object?> constantOptional = formatOperation.ConstantValue;
    if (!constantOptional.HasValue) return null;

    string text = constantOptional.Value as string ?? string.Empty;
    return IsApprovedFormat(text) ? null : text;
  }

  internal static bool IsApprovedFormat(string format)
  {
    if (ApprovedStandardFormats.Contains(format)) return true;

    string shape = format
        .Replace("'", string.Empty, StringComparison.Ordinal)
        .Replace("\"", string.Empty, StringComparison.Ordinal)
        .Replace("\\", string.Empty, StringComparison.Ordinal);
    if (shape.Length <= 1) return false;

    return ExtendedDateShape().IsMatch(shape) || ExtendedTimeShape().IsMatch(shape) || BasicShape().IsMatch(shape);
  }

  private static IOperation Unwrap(IOperation operation)
  {
    while (operation is IConversionOperation { IsImplicit: true } conversionOperation)
    {
      operation = conversionOperation.Operand;
    }

    return operation;
  }

  private static bool IsDateType(ITypeSymbol? typeSymbol, ImmutableArray<INamedTypeSymbol> dateTypes)
  {
    if (typeSymbol is null) return false;

    if (typeSymbol is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T } nullableNamedTypeSymbol)
    {
      typeSymbol = nullableNamedTypeSymbol.TypeArguments[0];
    }

    return dateTypes.Any(dateTypeNamedTypeSymbol => SymbolEqualityComparer.Default.Equals(typeSymbol, dateTypeNamedTypeSymbol));
  }

  private static bool IsInterpolatedStringHandler(INamedTypeSymbol? namedTypeSymbol) =>
    namedTypeSymbol?.GetAttributes().Any(attributeData =>
      attributeData.AttributeClass?.ToDisplayString() == InterpolatedStringHandlerAttributeFullName) == true;

  private static bool IsExemptGeneratedCode(OperationAnalysisContext operationAnalysisContext)
  {
    string path = operationAnalysisContext.Operation.Syntax.SyntaxTree.FilePath ?? string.Empty;

    if (IsRazorGeneratedPath(path)) return false;

    if (IsGeneratedPath(path)) return true;

    return HasGeneratedCodeAttribute(operationAnalysisContext.ContainingSymbol);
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

  private static bool HasGeneratedCodeAttribute(ISymbol? symbol)
  {
    for (ISymbol? currentSymbol = symbol; currentSymbol is not null; currentSymbol = currentSymbol.ContainingSymbol)
    {
      if (currentSymbol is INamespaceSymbol) break;

      if (currentSymbol.GetAttributes().Any(attributeData =>
            attributeData.AttributeClass?.ToDisplayString() == GeneratedCodeAttributeFullName))
      {
        return true;
      }
    }

    return false;
  }
}
