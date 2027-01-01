#region Purpose
// TWA0026: SPA components only dispatch TimeWarp.State actions — any member of a ComponentBase
// type that navigates, calls JS, hits an API / HttpClient, writes browser storage, or calls a
// first-party [SideEffectService] is flagged. TWA0027: [DirectComponentSideEffect] needs a reason.
#endregion

#region Design
// adopted "every web-spa user interaction is a TimeWarp.State action, and components only
// dispatch" (tw-blazor skill, "User interactions are actions"); makes it compiler-checked
// per the standing "prefer analyzers over convention-by-memory" directive.
//
// Scope is EVERY member of a type deriving from Microsoft.AspNetCore.Components.ComponentBase,
// lifecycle overrides included (OnInitialized*, OnAfterRender*, Dispose) — not only event handlers.
// A lifecycle redirect is still a side effect the component performs; it belongs in a handler.
// The type checked is the NEAREST containing named type of the operation, so a non-component class
// nested inside a component is not a component. Handlers, services, static helpers and every other
// non-component type are never flagged — that is where the work belongs.
//
// Targets, matched on the receiver type (instance methods: ContainingType; classic extension
// methods: the `this` parameter type, so JSRuntimeExtensions.InvokeVoidAsync and
// HttpClientJsonExtensions.GetFromJsonAsync match their receivers):
// NavigationManager (and subtypes): NavigateTo, NavigateToLogin, Refresh.
// IJSRuntime / IJSObjectReference (and implementers): every member except Dispose/DisposeAsync.
// TimeWarp.Foundation.IApiService and every interface/class that implements it
//     (IWebServerApiService, IApiServerApiService, decorators): every member.
// System.Net.Http.HttpClient: Send*/Get*/Post*/Put*/Delete*/Patch* members.
// Blazored ISessionStorageService / ILocalStorageService (async and sync): SetItem*,
//     RemoveItem*, Clear* — reads stay legal (a component may read to render).
// First-party services carrying [SideEffectService] (by simple name, on the declaring type,
//     the receiver type, or any base/interface of the receiver). Known gaps, accepted while every
//     marked service declares its own members: a member inherited from an UNMARKED base and called
//     through a marked derived type is not flagged (the receiver is the declaring type), and an
//     unreduced extension whose `this` parameter is a type parameter has no receiver to check.
// Framework types are a closed list in this analyzer because they cannot carry our attribute.
// First-party ceremony / JS-module services use the marker attribute instead of a list here: more
// are expected (every new JS module or ceremony client), and the marker keeps the rule's knowledge
// beside the service rather than in an analyzer edit. IApiService is listed by full name because it
// lives in Foundation, which does not reference the Attributes package.
//
// Both Invocation and MethodReference operations are analyzed (a method group like
// `OnClick=NavigationManager.Refresh` produces no Invocation at the reference site) — same reason
// as TWA0022.
//
// Analyze checks "inside a component" before the side-effect match: the component walk is a
// symbol-equality loop, while the target match compares display names, so almost every operation
// in the compilation exits on the cheap check. Targets stay matched by full name (not resolved
// symbols) because most are optional references in any given compilation.
//
// Gating and generated-code handling copy TWA0022 / TWA0025: SPA client code only
// (build_property.UsingMicrosoftNETSdkBlazorWebAssembly), razor/cshtml-generated trees ARE
// analyzed (user `@code` lives there; #line maps diagnostics to the .razor), other generated trees
// are exempt.
//
// Opt-out: [DirectComponentSideEffect("reason")] on the component class (any partial, or the
// razor `@attribute`), an enclosing type, or the member (method, property, constructor). A
// non-empty, non-whitespace reason suppresses TWA0026 in that scope. An empty or whitespace reason
// does NOT opt out and is itself reported as TWA0027 on the attribute — a separate id so the
// missing reason is visible even when the component has no remaining violation.
//
// TWA0050 reads links in markup with the same gating,
// component scope, generated-code rule and opt-out, so those four helpers are internal here.
// Initialize: Deliberately NOT GeneratedCodeAnalysisFlags.None — razor `@code` blocks live in
// generated trees and are the primary target of this rule.
// Analyze: Cheapest filter first: most operations in the compilation are not inside a component.
// GetReceiverType: Unreduced classic extension method: the receiver is the `this` parameter.
// HasOptOut: Accessor bodies: the attribute sits on the property / event, not the accessor.
// IsExemptGeneratedCode: Razor splits user-authored members into *_razor.decl.g.cs and markup into *_razor.g.cs. Analyze both.
#endregion

namespace TimeWarp.Architecture.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class ComponentSideEffectAnalyzer : DiagnosticAnalyzer
{
  public const string DiagnosticId = "TWA0026";

  public const string EmptyReasonDiagnosticId = "TWA0027";

  private const string BlazorWasmSdkProperty = "build_property.UsingMicrosoftNETSdkBlazorWebAssembly";
  private const string ComponentBaseFullName = "Microsoft.AspNetCore.Components.ComponentBase";
  private const string NavigationManagerFullName = "Microsoft.AspNetCore.Components.NavigationManager";
  private const string JsRuntimeFullName = "Microsoft.JSInterop.IJSRuntime";
  private const string JsObjectReferenceFullName = "Microsoft.JSInterop.IJSObjectReference";
  private const string ApiServiceFullName = "TimeWarp.Foundation.IApiService";
  private const string HttpClientFullName = "System.Net.Http.HttpClient";
  private const string GeneratedCodeAttributeFullName = "System.CodeDom.Compiler.GeneratedCodeAttribute";
  private const string OptOutAttributeName = "DirectComponentSideEffectAttribute";
  private const string SideEffectServiceAttributeName = "SideEffectServiceAttribute";

  private static readonly ImmutableHashSet<string> NavigationMethodNames =
    ImmutableHashSet.Create(StringComparer.Ordinal, "NavigateTo", "NavigateToLogin", "Refresh");

  private static readonly ImmutableArray<string> HttpClientMethodPrefixes =
    ImmutableArray.Create("Send", "Get", "Post", "Put", "Delete", "Patch");

  private static readonly ImmutableArray<string> StorageWriteMethodPrefixes =
    ImmutableArray.Create("SetItem", "RemoveItem", "Clear");

  private static readonly ImmutableHashSet<string> BrowserStorageFullNames =
    ImmutableHashSet.Create
    (
      StringComparer.Ordinal,
      "Blazored.SessionStorage.ISessionStorageService",
      "Blazored.SessionStorage.ISyncSessionStorageService",
      "Blazored.LocalStorage.ILocalStorageService",
      "Blazored.LocalStorage.ISyncLocalStorageService"
    );

  private static readonly DiagnosticDescriptor RuleDiagnosticDescriptor =
    new
    (
      DiagnosticId,
      title: "Components only dispatch TimeWarp.State actions",
      messageFormat: "Component calls {0} directly; dispatch a TimeWarp.State action whose handler does it",
      category: "Design",
      DiagnosticSeverity.Warning,
      isEnabledByDefault: true,
      description: "Every SPA user interaction is a TimeWarp.State action and components only dispatch. Navigation, JS interop, API/HttpClient calls, browser-storage writes and first-party [SideEffectService] calls belong in action handlers. [DirectComponentSideEffect(reason)] on the component or member opts out."
    );

  private static readonly DiagnosticDescriptor EmptyReasonRuleDiagnosticDescriptor =
    new
    (
      EmptyReasonDiagnosticId,
      title: "[DirectComponentSideEffect] requires a non-empty reason",
      messageFormat: "[DirectComponentSideEffect] on '{0}' has an empty reason; state why the component performs the side effect itself (an empty reason does not opt out of TWA0026)",
      category: "Design",
      DiagnosticSeverity.Warning,
      isEnabledByDefault: true,
      description: "The TWA0026 opt-out is a stated decision, not a silent override: the reason must be non-empty and non-whitespace."
    );

  public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(RuleDiagnosticDescriptor, EmptyReasonRuleDiagnosticDescriptor);

  public override void Initialize(AnalysisContext context)
  {
    context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.Analyze | GeneratedCodeAnalysisFlags.ReportDiagnostics);
    context.EnableConcurrentExecution();
    context.RegisterCompilationStartAction(static compilationStartAnalysisContext =>
    {
      if (!IsBlazorWebAssemblyCompilation(compilationStartAnalysisContext.Options)) return;

      INamedTypeSymbol? componentBaseNamedTypeSymbol = compilationStartAnalysisContext.Compilation.GetTypeByMetadataName(ComponentBaseFullName);
      if (componentBaseNamedTypeSymbol is null) return;

      compilationStartAnalysisContext.RegisterOperationAction
      (
        operationAnalysisContext =>
        {
          var invocationOperation = (IInvocationOperation)operationAnalysisContext.Operation;
          Analyze(operationAnalysisContext, invocationOperation.TargetMethod, componentBaseNamedTypeSymbol);
        },
        OperationKind.Invocation
      );

      compilationStartAnalysisContext.RegisterOperationAction
      (
        operationAnalysisContext =>
        {
          var methodReferenceOperation = (IMethodReferenceOperation)operationAnalysisContext.Operation;
          Analyze(operationAnalysisContext, methodReferenceOperation.Method, componentBaseNamedTypeSymbol);
        },
        OperationKind.MethodReference
      );

      compilationStartAnalysisContext.RegisterSymbolAction
      (
        AnalyzeOptOutReason,
        SymbolKind.NamedType,
        SymbolKind.Method,
        SymbolKind.Property
      );
    });
  }

  internal static bool IsBlazorWebAssemblyCompilation(AnalyzerOptions analyzerOptions) =>
    analyzerOptions.AnalyzerConfigOptionsProvider.GlobalOptions
      .TryGetValue(BlazorWasmSdkProperty, out string? value)
    && string.Equals(value?.Trim(), "true", StringComparison.OrdinalIgnoreCase);

  private static void Analyze(OperationAnalysisContext operationAnalysisContext, IMethodSymbol methodSymbol, INamedTypeSymbol componentBaseNamedTypeSymbol)
  {
    if (!IsInComponent(operationAnalysisContext.ContainingSymbol, componentBaseNamedTypeSymbol)) return;
    INamedTypeSymbol? receiverNamedTypeSymbol = GetReceiverType(methodSymbol);
    if (receiverNamedTypeSymbol is null) return;
    if (!IsSideEffect(methodSymbol, receiverNamedTypeSymbol)) return;
    if (IsExemptGeneratedCode(operationAnalysisContext)) return;
    if (HasOptOut(operationAnalysisContext.ContainingSymbol)) return;

    string member = $"{receiverNamedTypeSymbol.Name}.{methodSymbol.Name}";
    operationAnalysisContext.ReportDiagnostic(Diagnostic.Create(RuleDiagnosticDescriptor, operationAnalysisContext.Operation.Syntax.GetLocation(), member));
  }

  private static INamedTypeSymbol? GetReceiverType(IMethodSymbol methodSymbol)
  {
    if (methodSymbol.IsExtensionMethod && methodSymbol.ReducedFrom is null && methodSymbol.Parameters.Length > 0)
    {
      return methodSymbol.Parameters[0].Type as INamedTypeSymbol;
    }

    return methodSymbol.ReducedFrom is not null
      ? methodSymbol.ReceiverType as INamedTypeSymbol
      : methodSymbol.ContainingType;
  }

  private static bool IsSideEffect(IMethodSymbol methodSymbol, INamedTypeSymbol receiverNamedTypeSymbol)
  {
    string name = methodSymbol.Name;

    if (IsOrDerivesFrom(receiverNamedTypeSymbol, NavigationManagerFullName))
      return NavigationMethodNames.Contains(name);

    if (IsOrImplements(receiverNamedTypeSymbol, JsRuntimeFullName) || IsOrImplements(receiverNamedTypeSymbol, JsObjectReferenceFullName))
      return !name.StartsWith("Dispose", StringComparison.Ordinal);

    if (IsOrImplements(receiverNamedTypeSymbol, ApiServiceFullName))
      return true;

    if (IsOrDerivesFrom(receiverNamedTypeSymbol, HttpClientFullName))
      return StartsWithAny(name, HttpClientMethodPrefixes);

    if (IsBrowserStorage(receiverNamedTypeSymbol))
      return StartsWithAny(name, StorageWriteMethodPrefixes);

    return HasSideEffectServiceMarker(methodSymbol.ContainingType) || HasSideEffectServiceMarker(receiverNamedTypeSymbol);
  }

  private static bool StartsWithAny(string name, ImmutableArray<string> prefixes) =>
    prefixes.Any(prefix => name.StartsWith(prefix, StringComparison.Ordinal));

  private static bool IsOrDerivesFrom(INamedTypeSymbol namedTypeSymbol, string fullName)
  {
    for (INamedTypeSymbol? currentNamedTypeSymbol = namedTypeSymbol; currentNamedTypeSymbol is not null; currentNamedTypeSymbol = currentNamedTypeSymbol.BaseType)
    {
      if (currentNamedTypeSymbol.ToDisplayString() == fullName) return true;
    }

    return false;
  }

  private static bool IsOrImplements(INamedTypeSymbol namedTypeSymbol, string fullName) =>
    namedTypeSymbol.OriginalDefinition.ToDisplayString() == fullName
    || namedTypeSymbol.AllInterfaces.Any(namedTypeSymbol => namedTypeSymbol.OriginalDefinition.ToDisplayString() == fullName);

  private static bool IsBrowserStorage(INamedTypeSymbol namedTypeSymbol) =>
    BrowserStorageFullNames.Contains(namedTypeSymbol.OriginalDefinition.ToDisplayString())
    || namedTypeSymbol.AllInterfaces.Any(namedTypeSymbol => BrowserStorageFullNames.Contains(namedTypeSymbol.OriginalDefinition.ToDisplayString()));

  private static bool HasSideEffectServiceMarker(INamedTypeSymbol? namedTypeSymbol)
  {
    if (namedTypeSymbol is null) return false;

    for (INamedTypeSymbol? currentNamedTypeSymbol = namedTypeSymbol; currentNamedTypeSymbol is not null; currentNamedTypeSymbol = currentNamedTypeSymbol.BaseType)
    {
      if (HasAttributeNamed(currentNamedTypeSymbol, SideEffectServiceAttributeName)) return true;
    }

    return namedTypeSymbol.AllInterfaces.Any(namedTypeSymbol => HasAttributeNamed(namedTypeSymbol, SideEffectServiceAttributeName));
  }

  private static bool HasAttributeNamed(ISymbol symbol, string attributeName) =>
    symbol.GetAttributes().Any(attributeData => attributeData.AttributeClass?.Name == attributeName);

  internal static bool IsInComponent(ISymbol? containingSymbol, INamedTypeSymbol componentBaseNamedTypeSymbol)
  {
    INamedTypeSymbol? namedTypeSymbol = null;
    for (ISymbol? currentSymbol = containingSymbol; currentSymbol is not null; currentSymbol = currentSymbol.ContainingSymbol)
    {
      if (currentSymbol is INamedTypeSymbol namedTypeNamedTypeSymbol)
      {
        namedTypeSymbol = namedTypeNamedTypeSymbol;
        break;
      }
    }

    for (INamedTypeSymbol? currentNamedTypeSymbol = namedTypeSymbol; currentNamedTypeSymbol is not null; currentNamedTypeSymbol = currentNamedTypeSymbol.BaseType)
    {
      if (SymbolEqualityComparer.Default.Equals(currentNamedTypeSymbol, componentBaseNamedTypeSymbol)) return true;
    }

    return false;
  }

  internal static bool HasOptOut(ISymbol? containingSymbol)
  {
    for (ISymbol? currentSymbol = containingSymbol; currentSymbol is not null; currentSymbol = currentSymbol.ContainingSymbol)
    {
      if (currentSymbol is INamespaceSymbol) break;

      if (HasReasonedOptOut(currentSymbol)) return true;

      if (currentSymbol is IMethodSymbol { AssociatedSymbol: { } associatedSymbol } && HasReasonedOptOut(associatedSymbol))
        return true;
    }

    return false;
  }

  private static bool HasReasonedOptOut(ISymbol symbol) =>
    symbol.GetAttributes().Any(attributeData =>
      attributeData.AttributeClass?.Name == OptOutAttributeName
      && !string.IsNullOrWhiteSpace(GetReason(attributeData)));

  private static string? GetReason(AttributeData attributeData) =>
    attributeData.ConstructorArguments.Length > 0
      ? attributeData.ConstructorArguments[0].Value as string
      : null;

  private static void AnalyzeOptOutReason(SymbolAnalysisContext symbolAnalysisContext)
  {
    foreach (AttributeData attributeData in symbolAnalysisContext.Symbol.GetAttributes())
    {
      if (attributeData.AttributeClass?.Name != OptOutAttributeName) continue;
      if (!string.IsNullOrWhiteSpace(GetReason(attributeData))) continue;

      Location location =
        attributeData.ApplicationSyntaxReference?.GetSyntax(symbolAnalysisContext.CancellationToken).GetLocation()
        ?? symbolAnalysisContext.Symbol.Locations.FirstOrDefault()
        ?? Location.None;

      symbolAnalysisContext.ReportDiagnostic(Diagnostic.Create(EmptyReasonRuleDiagnosticDescriptor, location, symbolAnalysisContext.Symbol.Name));
    }
  }

  internal static bool IsExemptGeneratedCode(OperationAnalysisContext operationAnalysisContext)
  {
    string path = operationAnalysisContext.Operation.Syntax.SyntaxTree.FilePath ?? string.Empty;

    if (IsRazorGeneratedPath(path)) return false;

    if (IsGeneratedPath(path)) return true;

    return HasGeneratedCodeAttribute(operationAnalysisContext.ContainingSymbol);
  }

  private static bool IsRazorGeneratedPath(string path) =>
    path.EndsWith("_razor.g.cs", StringComparison.OrdinalIgnoreCase)
    || path.EndsWith("_razor.decl.g.cs", StringComparison.OrdinalIgnoreCase)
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
