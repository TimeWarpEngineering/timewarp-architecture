#region Purpose
// TWA0044–TWA0046: an SPA handler that sends a contract agrees with that contract — [Destructive] and ConfirmAsync,
// [CatalogAction] Permissions, and a mock response factory.
#endregion

#region Design
// The SPA's server-bound handlers derive from ApiHandler<TAction, TRequest, TResponse> (web-spa features/base); the
// contract is TRequest's containing class. Matching is by name (ApiHandler, arity 3) so the template's namespace
// rename does not matter. SPA gating is build_property.UsingMicrosoftNETSdkBlazorWebAssembly, as TWA0022 does.
// TWA0044: a [Destructive] request (or contract) whose handler does not override ConfirmAsync, or a handler
//   that overrides ConfirmAsync for a request that is not [Destructive]. Both directions, so the SPA's confirm and the
//   transports' destructive hint cannot disagree. A [ContractState] action set is correct by construction: the
//   generator overrides ConfirmAsync exactly when the request is [Destructive] and requires the Confirm hook.
// TWA0045: an Action with [CatalogAction] whose handler sends a contract must list the contract's
//   [EndpointAuthorize] Policy in Permissions, so the palette and agent tools never offer an action the server
//   refuses. Description is not compared: the 9 catalog descriptions are written for the palette and agent reader
//   ("your feedback", "Ctrl-K, the panel") and [Operation] Description for the server transports, so equality would
// replace written-for-audience text. A [ContractState] action has no [CatalogAction] (TimeWarp.State
//   makes its catalog entry from the declaration), so the rule does not apply to it.
// TWA0046: a handler that injects IWebServerApiService, or a [ContractState] contract on that service,
// whose contract has no GetMockResponseFactory. MockWebApiService is that service, and it otherwise falls through
//   to the real API with only a Debug log. Handlers on another API service (IApiServerApiService) are not mocked there. A contract that cannot be mocked
//   carries [NoMockResponse("reason")] (TimeWarp.Architecture.Attributes); a blank reason does not opt out.
// Retired by the generator: none. SPA coverage of every contract is not built here.
// Generated code is not analyzed (GeneratedCodeAnalysisFlags.None): ContractState handlers are checked through the
// [ContractState] attribute instead, which is source, so the report lands where the developer can act.
// HasMockFactory: Same predicate as MockResponseFactoryRegistryGenerator: only a public, static,
// parameterless factory is registered.
#endregion

namespace TimeWarp.Architecture.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class ContractSpaAgreementAnalyzer : DiagnosticAnalyzer
{
  public const string DestructiveId = "TWA0044";

  public const string CatalogId = "TWA0045";

  public const string MockId = "TWA0046";

  private const string Category = "Design";
  private const string BlazorWasmSdkProperty = "build_property.UsingMicrosoftNETSdkBlazorWebAssembly";
  private const string DestructiveAttributeName = "TimeWarp.Contracts.DestructiveAttribute";
  private const string CatalogActionAttributeName = "TimeWarp.State.CatalogActionAttribute";
  private const string MockFactoryName = "GetMockResponseFactory";
  private const string WebServerApiServiceName = "IWebServerApiService";

  private static readonly DiagnosticDescriptor DestructiveDiagnosticDescriptor = new
  (
    DestructiveId,
    title: "[Destructive] and ConfirmAsync disagree",
    messageFormat: "Handler '{0}' sends '{1}': {2}",
    Category,
    DiagnosticSeverity.Warning,
    isEnabledByDefault: true,
    description: "A [Destructive] request is confirmed before it is sent, and a confirmed request is [Destructive], so the SPA and the transports' destructive hint agree."
  );

  private static readonly DiagnosticDescriptor CatalogDiagnosticDescriptor = new
  (
    CatalogId,
    title: "[CatalogAction] disagrees with the contract it sends",
    messageFormat: "[CatalogAction] on '{0}' (sends '{1}'): {2}",
    Category,
    DiagnosticSeverity.Warning,
    isEnabledByDefault: true,
    description: "The catalog's Permissions include the contract's [EndpointAuthorize] Policy, so the palette and agent tools never offer an action the server refuses."
  );

  private static readonly DiagnosticDescriptor MockDiagnosticDescriptor = new
  (
    MockId,
    title: "SPA sends a contract that has no mock response factory",
    messageFormat: "'{0}' sends '{1}', which has no static {2}(); add one, or mark the contract [NoMockResponse(reason)]",
    Category,
    DiagnosticSeverity.Warning,
    isEnabledByDefault: true,
    description: "Without a factory the mock service sends the request to the real API and logs only at Debug."
  );

  public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(DestructiveDiagnosticDescriptor, CatalogDiagnosticDescriptor, MockDiagnosticDescriptor);

  public override void Initialize(AnalysisContext context)
  {
    context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
    context.EnableConcurrentExecution();
    context.RegisterCompilationStartAction(static compilationStartAnalysisContext =>
    {
      if (!compilationStartAnalysisContext.Options.AnalyzerConfigOptionsProvider.GlobalOptions.TryGetValue(BlazorWasmSdkProperty, out string? wasm)
          || !string.Equals(wasm, "true", System.StringComparison.OrdinalIgnoreCase))
      {
        return;
      }

      compilationStartAnalysisContext.RegisterSymbolAction(AnalyzeType, SymbolKind.NamedType);
    });
  }

  private static void AnalyzeType(SymbolAnalysisContext symbolAnalysisContext)
  {
    var namedTypeSymbol = (INamedTypeSymbol)symbolAnalysisContext.Symbol;
    if (namedTypeSymbol.Locations.FirstOrDefault(static location => location.IsInSource) is not { } location) return;

    AnalyzeContractState(symbolAnalysisContext, namedTypeSymbol);

    if (namedTypeSymbol.IsAbstract || FindApiHandler(namedTypeSymbol) is not { } apiHandlerNamedTypeSymbol) return;
    if (apiHandlerNamedTypeSymbol.TypeArguments[0] is not INamedTypeSymbol actionNamedTypeSymbol || apiHandlerNamedTypeSymbol.TypeArguments[1] is not INamedTypeSymbol requestNamedTypeSymbol) return;
    INamedTypeSymbol? contractNamedTypeSymbol = requestNamedTypeSymbol.ContainingType;
    string handlerName = namedTypeSymbol.ToDisplayString();
    string requestName = requestNamedTypeSymbol.ToDisplayString();

    bool destructive = IsDestructive(requestNamedTypeSymbol) ?? (contractNamedTypeSymbol is null ? null : IsDestructive(contractNamedTypeSymbol)) ?? false;
    bool confirms = OverridesConfirm(namedTypeSymbol, apiHandlerNamedTypeSymbol);
    if (destructive && !confirms)
    {
      symbolAnalysisContext.ReportDiagnostic(Diagnostic.Create(DestructiveDiagnosticDescriptor, location, handlerName, requestName,
        "the request is [Destructive] but the handler does not override ConfirmAsync; ask before sending it"));
    }
    else if (!destructive && confirms)
    {
      symbolAnalysisContext.ReportDiagnostic(Diagnostic.Create(DestructiveDiagnosticDescriptor, location, handlerName, requestName,
        "the handler overrides ConfirmAsync but the request is not [Destructive]; mark the request [Destructive]"));
    }

    if (contractNamedTypeSymbol is not null)
    {
      AnalyzeCatalog(symbolAnalysisContext, actionNamedTypeSymbol, requestNamedTypeSymbol, contractNamedTypeSymbol);
      if (InjectsWebServerApi(namedTypeSymbol) && !HasMockFactory(contractNamedTypeSymbol))
        symbolAnalysisContext.ReportDiagnostic(Diagnostic.Create(MockDiagnosticDescriptor, location, handlerName, requestName, MockFactoryName));
    }
  }

  private static void AnalyzeContractState(SymbolAnalysisContext symbolAnalysisContext, INamedTypeSymbol namedTypeSymbol)
  {
    foreach (AttributeData attributeData in namedTypeSymbol.GetAttributes().Where(static attributeData => attributeData.AttributeClass?.Name == "ContractStateAttribute"))
    {
      TypedConstant apiServiceTypedConstant = attributeData.NamedArguments.FirstOrDefault(static keyValuePair => keyValuePair.Key == "ApiService").Value;
      if (apiServiceTypedConstant.Value is INamedTypeSymbol { Name: not WebServerApiServiceName }) continue;

      Location location = attributeData.ApplicationSyntaxReference?.GetSyntax(symbolAnalysisContext.CancellationToken).GetLocation()
        ?? namedTypeSymbol.Locations[0];
      IEnumerable<INamedTypeSymbol> contracts = attributeData.ConstructorArguments
        .SelectMany(static argumentTypedConstant => argumentTypedConstant.Kind == TypedConstantKind.Array ? argumentTypedConstant.Values : [argumentTypedConstant])
        .Select(static typedConstant => typedConstant.Value)
        .OfType<INamedTypeSymbol>();
      foreach (INamedTypeSymbol contractNamedTypeSymbol in contracts.Where(static namedTypeSymbol => !HasMockFactory(namedTypeSymbol)))
      {
        symbolAnalysisContext.ReportDiagnostic(Diagnostic.Create(MockDiagnosticDescriptor, location, namedTypeSymbol.ToDisplayString(), contractNamedTypeSymbol.ToDisplayString(), MockFactoryName));
      }
    }
  }

  private static void AnalyzeCatalog(SymbolAnalysisContext symbolAnalysisContext, INamedTypeSymbol actionNamedTypeSymbol, INamedTypeSymbol requestNamedTypeSymbol, INamedTypeSymbol contractNamedTypeSymbol)
  {
    AttributeData? catalogAttributeData = actionNamedTypeSymbol.GetAttributes().FirstOrDefault(static attributeData => attributeData.AttributeClass?.ToDisplayString() == CatalogActionAttributeName);
    if (catalogAttributeData is null) return;

    Location location = catalogAttributeData.ApplicationSyntaxReference?.GetSyntax(symbolAnalysisContext.CancellationToken).GetLocation() ?? actionNamedTypeSymbol.Locations[0];
    string actionName = actionNamedTypeSymbol.ToDisplayString();
    string requestName = requestNamedTypeSymbol.ToDisplayString();

    string? policy = NamedString(contractNamedTypeSymbol.GetAttributes().FirstOrDefault(static attributeData => attributeData.AttributeClass?.Name == "EndpointAuthorizeAttribute"), "Policy");
    if (!string.IsNullOrEmpty(policy))
    {
      TypedConstant permissionsTypedConstant = catalogAttributeData.NamedArguments.FirstOrDefault(static keyValuePair => keyValuePair.Key == "Permissions").Value;
      bool listed = permissionsTypedConstant.Kind == TypedConstantKind.Array && !permissionsTypedConstant.IsNull
        && permissionsTypedConstant.Values.Any(typedConstant => string.Equals(typedConstant.Value as string, policy, System.StringComparison.Ordinal));
      if (!listed)
      {
        symbolAnalysisContext.ReportDiagnostic(Diagnostic.Create(CatalogDiagnosticDescriptor, location, actionName, requestName,
          $"Permissions must include the contract's [EndpointAuthorize] Policy \"{policy}\""));
      }
    }
  }

  private static bool InjectsWebServerApi(INamedTypeSymbol handlerNamedTypeSymbol) =>
    handlerNamedTypeSymbol.InstanceConstructors.SelectMany(static methodSymbol => methodSymbol.Parameters).Any(static parameterSymbol => parameterSymbol.Type.Name == WebServerApiServiceName);

  private static INamedTypeSymbol? FindApiHandler(INamedTypeSymbol namedTypeSymbol)
  {
    for (INamedTypeSymbol? currentNamedTypeSymbol = namedTypeSymbol.BaseType; currentNamedTypeSymbol is not null; currentNamedTypeSymbol = currentNamedTypeSymbol.BaseType)
    {
      if (currentNamedTypeSymbol.Name == "ApiHandler" && currentNamedTypeSymbol.TypeArguments.Length == 3) return currentNamedTypeSymbol;
    }

    return null;
  }

  private static bool OverridesConfirm(INamedTypeSymbol namedTypeSymbol, INamedTypeSymbol apiHandlerNamedTypeSymbol)
  {
    for (INamedTypeSymbol? currentNamedTypeSymbol = namedTypeSymbol; currentNamedTypeSymbol is not null; currentNamedTypeSymbol = currentNamedTypeSymbol.BaseType)
    {
      if (SymbolEqualityComparer.Default.Equals(currentNamedTypeSymbol.OriginalDefinition, apiHandlerNamedTypeSymbol.OriginalDefinition)) return false;
      if (currentNamedTypeSymbol.GetMembers("ConfirmAsync").OfType<IMethodSymbol>().Any(static methodSymbol => methodSymbol.IsOverride)) return true;
    }

    return false;
  }

  private static bool? IsDestructive(INamedTypeSymbol namedTypeSymbol)
  {
    AttributeData? attributeData = namedTypeSymbol.GetAttributes().FirstOrDefault(static attributeData => attributeData.AttributeClass?.ToDisplayString() == DestructiveAttributeName);
    return attributeData is null ? null : attributeData.ConstructorArguments.FirstOrDefault().Value is not false;
  }

  private static bool HasMockFactory(INamedTypeSymbol contractNamedTypeSymbol)
  {
    bool registered = contractNamedTypeSymbol.GetMembers(MockFactoryName).OfType<IMethodSymbol>()
      .Any(static methodSymbol => methodSymbol is { IsStatic: true, Parameters.Length: 0, DeclaredAccessibility: Accessibility.Public });
    if (registered) return true;
    AttributeData? optOutAttributeData = contractNamedTypeSymbol.GetAttributes().FirstOrDefault(static attributeData => attributeData.AttributeClass?.Name == "NoMockResponseAttribute");
    return optOutAttributeData?.ConstructorArguments.FirstOrDefault().Value is string reason && !string.IsNullOrWhiteSpace(reason);
  }

  private static string? NamedString(AttributeData? attributeData, string name) =>
    attributeData?.NamedArguments.FirstOrDefault(argumentKeyValuePair => argumentKeyValuePair.Key == name).Value.Value as string;
}
