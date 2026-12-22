#region Purpose
// TWA0022: SPA client code must not call the mediator's Send directly — dispatch goes through the
// TimeWarp.State generated ActionSet methods, which wire the CancellationToken automatically.
#endregion

#region Design
// Access modifiers cannot enforce this: Mediator is a protected member inherited from
// TimeWarp.State's base component, a derived class cannot reduce inherited visibility, and
// `private new` shadowing is defeated by a base-type cast. Hence an analyzer, per the standing
// "prefer analyzers over convention-by-memory" directive.
//
// Scope is ALL SPA client code with no carve-out for handlers or pipeline behaviors.
// A client-side direct send is replaceable, including inside an IRequestHandler:
// each site is a one-line swap for an already-generated dispatcher.
//
// SPA gating is `build_property.UsingMicrosoftNETSdkBlazorWebAssembly`, which the Blazor WASM SDK
// sets itself, so the rule needs zero per-project opt-in and stays correct in generated apps.
// Reference detection was rejected: web-server references web-spa for prerendering, so WASM
// assemblies flow transitively into the server compilation and the rule would misfire there.
//
// Both Invocation AND MethodReference operations are analyzed: a method-group conversion
// (`Func<IRequest, CancellationToken, ValueTask> dispatch = Mediator.Send;` — the token parameter
// is not optional in a method-group conversion, CS0123) produces no Invocation at the reference
// site, and is the one realistic way to rebuild the deleted BaseComponent.Send wrapper. Extension
// methods named Send on ISender would still slip through — their ContainingType is the static
// host, not ISender. TimeWarp.Mediator 15 ISender returns ValueTask and has no CreateStream.
// ISender<TScope> (: ISender) remains.
//
// Generated-code handling is the one divergence from every sibling TWA analyzer, which use
// GeneratedCodeAnalysisFlags.None. User-authored `@code` blocks compile into `*_razor.g.cs` trees
// that Roslyn's path heuristic classifies as generated, so `.None` would blind the rule to exactly
// the component code it exists to police. Instead the rule analyzes generated trees and applies its
// own path-based exemption: razor/cshtml-generated trees ARE analyzed (their #line pragmas map
// diagnostics back to the .razor), while other generated trees are exempt. The path check is
// load-bearing rather than belt-and-braces for the TimeWarp.State dispatchers themselves: their
// emitted `*ActionSet_Method.g.cs` bodies call Sender.Send and carry NO GeneratedCodeAttribute.
// The attribute check is kept as a secondary net for generators that do mark their output.
// The suffix list cuts both ways and is deliberately biased toward silence: a hand-authored file
// merely named `*.g.cs` is exempted without comment, while a generator emitting an unmarked file
// under some other hint name would be false-positived. Both are preferable to the alternative —
// a false positive on generated code cannot be suppressed from source the user controls.
//
// No escape-hatch attribute in v1 — `#pragma warning disable TWA0022` remains the standard Roslyn
// valve if a legitimate case ever appears.
// Initialize: Deliberately NOT GeneratedCodeAnalysisFlags.None — razor `@code` blocks live in
// generated trees and are the primary target of this rule.
// Initialize: Method-group conversions never produce an Invocation at the reference site, so
// without this the deleted BaseComponent.Send wrapper could be rebuilt as `Func<IRequest,
// CancellationToken, ValueTask> dispatch = Mediator.Send;` and dispatch unflagged.
// AnalyzeInvocation: Report the receiver's declared type so the message names what the author
// actually wrote (Mediator, Sender, MediatorSender, ...), falling back to the declaring interface.
// IsSenderType: Covers IMediator (: ISender), ISender<TScope>, and concrete implementations.
// IsExemptGeneratedCode: Razor/cshtml-generated trees carry user-authored @code — analyze them.
// IsExemptGeneratedCode: Secondary net for generators that mark their output (the TimeWarp.State
// ActionSet dispatchers do not, which is why the path check above is load-bearing).
#endregion

namespace TimeWarp.Architecture.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class SpaMediatorSendAnalyzer : DiagnosticAnalyzer
{
  public const string DiagnosticId = "TWA0022";

  private const string BlazorWasmSdkProperty = "build_property.UsingMicrosoftNETSdkBlazorWebAssembly";
  private const string SenderInterfaceFullName = "TimeWarp.Mediator.ISender";
  private const string ScopedSenderInterfaceFullName = "TimeWarp.Mediator.ISender`1";
  private const string SendMethodName = "Send";
  private const string GeneratedCodeAttributeFullName = "System.CodeDom.Compiler.GeneratedCodeAttribute";

  private static readonly DiagnosticDescriptor RuleDiagnosticDescriptor =
    new
    (
      DiagnosticId,
      title: "SPA client code must not call the mediator's Send directly",
      messageFormat: "Direct '{0}.Send' call in SPA client code; dispatch through the state's generated ActionSet method instead (name the nested action container '<Name>ActionSet' so TimeWarp.State generates one, and it wires the CancellationToken automatically)",
      category: "Design",
      DiagnosticSeverity.Warning,
      isEnabledByDefault: true,
      description: "Client-side dispatch goes through the TimeWarp.State generated ActionSet methods, which link the component's CancellationToken into the action. A raw Mediator/ISender Send skips that wiring and cannot be prevented by access modifiers, because Mediator is inherited protected."
    );

  public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(RuleDiagnosticDescriptor);

  public override void Initialize(AnalysisContext context)
  {
    context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.Analyze | GeneratedCodeAnalysisFlags.ReportDiagnostics);
    context.EnableConcurrentExecution();
    context.RegisterCompilationStartAction(static compilationStartAnalysisContext =>
    {
      if (!IsBlazorWebAssemblyCompilation(compilationStartAnalysisContext.Options)) return;

      INamedTypeSymbol? senderInterfaceNamedTypeSymbol =
        compilationStartAnalysisContext.Compilation.GetTypeByMetadataName(SenderInterfaceFullName);
      INamedTypeSymbol? scopedSenderInterfaceNamedTypeSymbol =
        compilationStartAnalysisContext.Compilation.GetTypeByMetadataName(ScopedSenderInterfaceFullName);
      if (senderInterfaceNamedTypeSymbol is null && scopedSenderInterfaceNamedTypeSymbol is null) return;

      compilationStartAnalysisContext.RegisterOperationAction
      (
        operationAnalysisContext => AnalyzeInvocation(operationAnalysisContext, senderInterfaceNamedTypeSymbol, scopedSenderInterfaceNamedTypeSymbol),
        OperationKind.Invocation
      );

      compilationStartAnalysisContext.RegisterOperationAction
      (
        operationAnalysisContext => AnalyzeMethodReference(operationAnalysisContext, senderInterfaceNamedTypeSymbol, scopedSenderInterfaceNamedTypeSymbol),
        OperationKind.MethodReference
      );
    });
  }

  private static bool IsBlazorWebAssemblyCompilation(AnalyzerOptions analyzerOptions) =>
    analyzerOptions.AnalyzerConfigOptionsProvider.GlobalOptions
      .TryGetValue(BlazorWasmSdkProperty, out string? value)
    && string.Equals(value?.Trim(), "true", StringComparison.OrdinalIgnoreCase);

  private static void AnalyzeInvocation
  (
    OperationAnalysisContext operationAnalysisContext,
    INamedTypeSymbol? senderInterfaceNamedTypeSymbol,
    INamedTypeSymbol? scopedSenderInterfaceNamedTypeSymbol
  )
  {
    var invocationOperation = (IInvocationOperation)operationAnalysisContext.Operation;
    IMethodSymbol methodSymbol = invocationOperation.TargetMethod;

    if (!string.Equals(methodSymbol.Name, SendMethodName, StringComparison.Ordinal)) return;
    if (!IsSenderType(methodSymbol.ContainingType, senderInterfaceNamedTypeSymbol, scopedSenderInterfaceNamedTypeSymbol)) return;
    if (IsExemptGeneratedCode(operationAnalysisContext)) return;

    string receiverName =
      invocationOperation.Instance?.Type?.Name
      ?? methodSymbol.ContainingType.Name;

    operationAnalysisContext.ReportDiagnostic(Diagnostic.Create(RuleDiagnosticDescriptor, invocationOperation.Syntax.GetLocation(), receiverName));
  }

  private static void AnalyzeMethodReference
  (
    OperationAnalysisContext operationAnalysisContext,
    INamedTypeSymbol? senderInterfaceNamedTypeSymbol,
    INamedTypeSymbol? scopedSenderInterfaceNamedTypeSymbol
  )
  {
    var methodReferenceOperation = (IMethodReferenceOperation)operationAnalysisContext.Operation;
    IMethodSymbol methodSymbol = methodReferenceOperation.Method;

    if (!string.Equals(methodSymbol.Name, SendMethodName, StringComparison.Ordinal)) return;
    if (!IsSenderType(methodSymbol.ContainingType, senderInterfaceNamedTypeSymbol, scopedSenderInterfaceNamedTypeSymbol)) return;
    if (IsExemptGeneratedCode(operationAnalysisContext)) return;

    string receiverName =
      methodReferenceOperation.Instance?.Type?.Name
      ?? methodSymbol.ContainingType.Name;

    operationAnalysisContext.ReportDiagnostic(Diagnostic.Create(RuleDiagnosticDescriptor, methodReferenceOperation.Syntax.GetLocation(), receiverName));
  }

  private static bool IsSenderType
  (
    INamedTypeSymbol? containingNamedTypeSymbol,
    INamedTypeSymbol? senderInterfaceNamedTypeSymbol,
    INamedTypeSymbol? scopedSenderInterfaceNamedTypeSymbol
  )
  {
    if (containingNamedTypeSymbol is null) return false;

    if (MatchesSender(containingNamedTypeSymbol.OriginalDefinition, senderInterfaceNamedTypeSymbol, scopedSenderInterfaceNamedTypeSymbol))
      return true;

    return containingNamedTypeSymbol.AllInterfaces
      .Any(namedTypeSymbol => MatchesSender(namedTypeSymbol.OriginalDefinition, senderInterfaceNamedTypeSymbol, scopedSenderInterfaceNamedTypeSymbol));
  }

  private static bool MatchesSender
  (
    INamedTypeSymbol namedTypeSymbol,
    INamedTypeSymbol? senderInterfaceNamedTypeSymbol,
    INamedTypeSymbol? scopedSenderInterfaceNamedTypeSymbol
  )
  {
    if (senderInterfaceNamedTypeSymbol is not null
      && SymbolEqualityComparer.Default.Equals(namedTypeSymbol, senderInterfaceNamedTypeSymbol))
    {
      return true;
    }

    return scopedSenderInterfaceNamedTypeSymbol is not null
      && SymbolEqualityComparer.Default.Equals(namedTypeSymbol, scopedSenderInterfaceNamedTypeSymbol);
  }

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
