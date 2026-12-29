#region Purpose
// TWA0059 keeps whole documents in web-spa so administrators retain shell navigation and theme.
#endregion

namespace TimeWarp.Architecture.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class ServerHtmlAnalyzer : DiagnosticAnalyzer
{
  private static readonly DiagnosticDescriptor DiagnosticDescriptor = new(
    "TWA0059", "Server code must not render HTML documents",
    "Make a page in web-spa instead of returning an HTML document from server code",
    "Design", DiagnosticSeverity.Error, isEnabledByDefault: true);

  public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => [DiagnosticDescriptor];

  public override void Initialize(AnalysisContext context)
  {
    context.EnableConcurrentExecution();
    context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
    context.RegisterOperationAction(Analyze, OperationKind.Literal, OperationKind.Argument,
      OperationKind.SimpleAssignment, OperationKind.Binary);
  }

  private static void Analyze(OperationAnalysisContext operationAnalysisContext)
  {
    IOperation operation = operationAnalysisContext.Operation;
    if (operationAnalysisContext.Compilation.AssemblyName?.EndsWith("-server", System.StringComparison.OrdinalIgnoreCase) != true &&
        !operation.Syntax.SyntaxTree.FilePath.Replace('\\', '/').Contains("-server/", System.StringComparison.Ordinal))
    {
      return;
    }

    static bool IsHtml(IOperation valueOperation)
    {
      while (valueOperation is IConversionOperation conversionOperation)
      {
        valueOperation = conversionOperation.Operand;
      }

      return valueOperation.ConstantValue is { HasValue: true, Value: string media } &&
        media.Split(';')[0].Trim().Equals("text/html", System.StringComparison.OrdinalIgnoreCase);
    }

    bool report = operation switch
    {
      IArgumentOperation argumentOperation => IsHtml(argumentOperation.Value) &&
        argumentOperation.Parent is IInvocationOperation invocationOperation &&
        (invocationOperation.TargetMethod.ContainingType.Name is "Results" or "TypedResults" or "HttpResponse" or "HttpResponseWritingExtensions" ||
          invocationOperation.TargetMethod.ReturnType.Name is "IResult" or "ContentHttpResult" or "ContentResult"),
      ISimpleAssignmentOperation simpleAssignmentOperation => IsHtml(simpleAssignmentOperation.Value) &&
        simpleAssignmentOperation.Target is IPropertyReferenceOperation { Property.Name: "ContentType" } or IPropertyReferenceOperation { Property.IsIndexer: true },
      _ => operation.ConstantValue is { HasValue: true, Value: string text } &&
        operation.Parent is not IBinaryOperation { ConstantValue.HasValue: true } &&
        (text.Contains("<!doctype html", System.StringComparison.OrdinalIgnoreCase) ||
         text.Contains("<html", System.StringComparison.OrdinalIgnoreCase))
    };
    if (report) operationAnalysisContext.ReportDiagnostic(Diagnostic.Create(DiagnosticDescriptor, operation.Syntax.GetLocation()));
  }
}
