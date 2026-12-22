#region Purpose
// Enforces TWA0024: a hosted [EndpointAuthorize] Policy name is registered by this server.
#endregion

#region Design
// contract Policy strings cannot reference server-layer constants (wrong dependency
// direction), so without this check they agree only by comment. Fail-closed 401/403 catches
// drift at runtime; this analyzer catches it at the server build.
// Mechanism is an agreement check, not generation: web already has PermissionIds as the product
// policy SSOT (AddPermissionPolicies registers All); api-server still registers named policies via
// AddPolicy(AgentTokenDefaults.*). Generating one side from the other would duplicate PermissionIds
// or invert the contracts→server dependency. Checking values at the server compilation sees both
// sides (TWA0006 pairing: this assembly + *contracts with the same first name segment).
// Registered set = constant-evaluated AuthorizationOptions/AuthorizationBuilder.AddPolicy names
// plus, when PermissionPolicyRegistration.AddPermissionPolicies is called, PermissionIds public
// const strings except ClaimType (not a policy). CORS AddPolicy is ignored (different host type).
// ClientOnly / missing Policy / contracts-only compilations are silent. Reports on the Policy
// argument when syntax is available.
// RS1030: do not call Compilation.GetSemanticModel from a CompilationAction — collect AddPolicy
// via CompilationStart + SyntaxNodeAction, then compare at CompilationEnd.
#endregion

namespace TimeWarp.Architecture.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public class EndpointAuthorizePolicyAgreementAnalyzer : DiagnosticAnalyzer
{
  public const string DiagnosticId = "TWA0024";

  private const string Category = "Design";
  private const string PermissionIdsTypeName = "PermissionIds";
  private const string PermissionIdsClaimTypeField = "ClaimType";
  private const string PermissionPolicyRegistrationTypeName = "PermissionPolicyRegistration";

  private static readonly DiagnosticDescriptor UnregisteredPolicyDiagnosticDescriptor =
    new
    (
      DiagnosticId,
      title: "[EndpointAuthorize] Policy is not registered by this server",
      messageFormat: "Contract '{0}' [EndpointAuthorize] Policy '{1}' is not registered by this server (registered: {2})",
      Category,
      DiagnosticSeverity.Warning,
      isEnabledByDefault: true,
      description: "Hosted [EndpointAuthorize] Policy values must equal a policy this server registers via AuthorizationOptions/AuthorizationBuilder.AddPolicy or PermissionIds (when AddPermissionPolicies is called). Contracts cannot reference server-layer constants, so the server compilation is the place the two sides can be checked.",
      customTags: WellKnownDiagnosticTags.CompilationEnd
    );

  public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
    ImmutableArray.Create(UnregisteredPolicyDiagnosticDescriptor);

  public override void Initialize(AnalysisContext context)
  {
    context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
    context.EnableConcurrentExecution();
    context.RegisterCompilationStartAction(StartCompilation);
  }

  private static void StartCompilation(CompilationStartAnalysisContext compilationStartAnalysisContext)
  {
    INamedTypeSymbol? baseFastEndpointNamedTypeSymbol = compilationStartAnalysisContext.Compilation.GetTypeByMetadataName("TimeWarp.Foundation.Features.BaseFastEndpoint`2");
    if (baseFastEndpointNamedTypeSymbol is null) return;
    if (!HasEndpointSubclass(compilationStartAnalysisContext.Compilation, baseFastEndpointNamedTypeSymbol)) return;

    RegistrationCollector registrationCollector = new();

    compilationStartAnalysisContext.RegisterSyntaxNodeAction(
      syntaxNodeAnalysisContext => CollectRegistration(syntaxNodeAnalysisContext, registrationCollector),
      SyntaxKind.InvocationExpression);

    compilationStartAnalysisContext.RegisterCompilationEndAction(compilationAnalysisContext => ReportUnregistered(compilationAnalysisContext, registrationCollector));
  }

  private static bool HasEndpointSubclass(Compilation compilation, INamedTypeSymbol baseFastEndpointNamedTypeSymbol)
  {
    foreach (INamedTypeSymbol namedTypeSymbol in HostedRouteDiscovery.GetAllTypes(compilation.Assembly.GlobalNamespace))
    {
      for (INamedTypeSymbol? baseNamedTypeSymbol = namedTypeSymbol.BaseType; baseNamedTypeSymbol is not null; baseNamedTypeSymbol = baseNamedTypeSymbol.BaseType)
      {
        if (SymbolEqualityComparer.Default.Equals(baseNamedTypeSymbol.OriginalDefinition, baseFastEndpointNamedTypeSymbol))
        {
          return true;
        }
      }
    }

    return false;
  }

  private static void CollectRegistration(SyntaxNodeAnalysisContext syntaxNodeAnalysisContext, RegistrationCollector registrationCollector)
  {
    var invocationExpressionSyntax = (InvocationExpressionSyntax)syntaxNodeAnalysisContext.Node;
    string? methodName = MethodName(invocationExpressionSyntax.Expression);
    if (methodName is null) return;

    if (methodName == "AddPermissionPolicies")
    {
      IMethodSymbol? permissionMethodSymbol = ResolveMethod(syntaxNodeAnalysisContext.SemanticModel, invocationExpressionSyntax, syntaxNodeAnalysisContext.CancellationToken);
      if (permissionMethodSymbol?.ContainingType?.Name == PermissionPolicyRegistrationTypeName)
      {
        Interlocked.Exchange(ref registrationCollector.HarvestPermissionIds, 1);
      }

      return;
    }

    if (methodName != "AddPolicy") return;
    if (!invocationExpressionSyntax.ArgumentList.Arguments.Any()) return;

    IMethodSymbol? methodSymbol = ResolveMethod(syntaxNodeAnalysisContext.SemanticModel, invocationExpressionSyntax, syntaxNodeAnalysisContext.CancellationToken);
    if (methodSymbol is null || !IsAuthorizationAddPolicy(methodSymbol)) return;

    ExpressionSyntax nameArgumentExpressionSyntax = invocationExpressionSyntax.ArgumentList.Arguments[0].Expression;
    Optional<object?> constantValueOptional = syntaxNodeAnalysisContext.SemanticModel.GetConstantValue(nameArgumentExpressionSyntax, syntaxNodeAnalysisContext.CancellationToken);
    if (constantValueOptional is { HasValue: true, Value: string policyName }
        && !string.IsNullOrWhiteSpace(policyName))
    {
      registrationCollector.Registered.TryAdd(policyName, 0);
    }
  }

  private static void ReportUnregistered(CompilationAnalysisContext compilationAnalysisContext, RegistrationCollector registrationCollector)
  {
    HashSet<string> registered = [.. registrationCollector.Registered.Keys];
    if (Volatile.Read(ref registrationCollector.HarvestPermissionIds) != 0)
    {
      HarvestPermissionIdConstants(compilationAnalysisContext.Compilation, registered);
    }

    string registeredDisplay = registered.Count == 0
      ? "(none)"
      : string.Join(", ", registered.OrderBy(static name => name, StringComparer.Ordinal));

    foreach (IAssemblySymbol assemblySymbol in HostedRouteDiscovery.GetPairedContractAssemblies(compilationAnalysisContext.Compilation))
    {
      foreach (INamedTypeSymbol namedTypeSymbol in HostedRouteDiscovery.GetAllTypes(assemblySymbol.GlobalNamespace))
      {
        if (!HostedRouteDiscovery.TryGetHostedOperation(namedTypeSymbol, out _))
        {
          continue;
        }

        AttributeData? endpointAuthorizeAttributeData = namedTypeSymbol.GetAttributes()
          .FirstOrDefault(static attributeData => attributeData.AttributeClass?.Name == "EndpointAuthorizeAttribute");
        if (endpointAuthorizeAttributeData is null) continue;

        string? policyName = GetPolicyName(endpointAuthorizeAttributeData);
        if (policyName is null) continue;

        if (registered.Contains(policyName)) continue;

        Location location = PolicyLocation(endpointAuthorizeAttributeData, namedTypeSymbol, compilationAnalysisContext.CancellationToken);
        compilationAnalysisContext.ReportDiagnostic(Diagnostic.Create(
          UnregisteredPolicyDiagnosticDescriptor,
          location,
          namedTypeSymbol.ToDisplayString(),
          policyName,
          registeredDisplay));
      }
    }
  }

  private static void HarvestPermissionIdConstants(Compilation compilation, HashSet<string> names)
  {
    HarvestPermissionIdConstants(compilation.Assembly.GlobalNamespace, names);
    foreach (IAssemblySymbol referencedAssemblySymbol in compilation.SourceModule.ReferencedAssemblySymbols)
    {
      HarvestPermissionIdConstants(referencedAssemblySymbol.GlobalNamespace, names);
    }
  }

  private static void HarvestPermissionIdConstants(INamespaceSymbol rootNamespaceSymbol, HashSet<string> names)
  {
    foreach (INamedTypeSymbol namedTypeSymbol in HostedRouteDiscovery.GetAllTypes(rootNamespaceSymbol))
    {
      if (namedTypeSymbol.Name != PermissionIdsTypeName) continue;

      foreach (IFieldSymbol fieldSymbol in namedTypeSymbol.GetMembers().OfType<IFieldSymbol>())
      {
        if (fieldSymbol is not { IsConst: true, HasConstantValue: true }) continue;
        if (fieldSymbol.Name == PermissionIdsClaimTypeField) continue;
        if (fieldSymbol.ConstantValue is string value && !string.IsNullOrWhiteSpace(value))
        {
          names.Add(value);
        }
      }
    }
  }

  private static bool IsAuthorizationAddPolicy(IMethodSymbol methodSymbol)
  {
    INamedTypeSymbol? hostNamedTypeSymbol = methodSymbol.ContainingType;
    if (methodSymbol.IsExtensionMethod && methodSymbol.Parameters.Length > 0)
    {
      hostNamedTypeSymbol = methodSymbol.Parameters[0].Type as INamedTypeSymbol;
    }

    string? hostName = hostNamedTypeSymbol?.Name;
    return hostName is "AuthorizationOptions" or "AuthorizationBuilder";
  }

  private static IMethodSymbol? ResolveMethod(
    SemanticModel semanticModel,
    InvocationExpressionSyntax invocationExpressionSyntax,
    CancellationToken cancellationToken)
  {
    SymbolInfo symbolInfo = semanticModel.GetSymbolInfo(invocationExpressionSyntax, cancellationToken);
    if (symbolInfo.Symbol is IMethodSymbol methodSymbol)
    {
      return methodSymbol;
    }

    return symbolInfo.CandidateSymbols.OfType<IMethodSymbol>().FirstOrDefault();
  }

  private static string? GetPolicyName(AttributeData endpointAuthorizeAttributeData)
  {
    foreach (KeyValuePair<string, TypedConstant> argumentKeyValuePair in endpointAuthorizeAttributeData.NamedArguments)
    {
      if (argumentKeyValuePair.Key != "Policy") continue;
      string? value = argumentKeyValuePair.Value.Value?.ToString();
      return string.IsNullOrWhiteSpace(value) ? null : value;
    }

    return null;
  }

  private static Location PolicyLocation(
    AttributeData endpointAuthorizeAttributeData,
    INamedTypeSymbol operationNamedTypeSymbol,
    CancellationToken cancellationToken)
  {
    SyntaxNode? syntaxNode = endpointAuthorizeAttributeData.ApplicationSyntaxReference?.GetSyntax(cancellationToken);
    if (syntaxNode is AttributeSyntax attributeSyntax)
    {
      AttributeArgumentSyntax? policyAttributeArgumentSyntax = attributeSyntax.ArgumentList?.Arguments
        .FirstOrDefault(static attributeArgumentSyntax => attributeArgumentSyntax.NameEquals?.Name.Identifier.ValueText == "Policy");
      if (policyAttributeArgumentSyntax is not null)
      {
        return policyAttributeArgumentSyntax.Expression.GetLocation();
      }

      return attributeSyntax.GetLocation();
    }

    return operationNamedTypeSymbol.Locations.FirstOrDefault() ?? Location.None;
  }

  private static string? MethodName(ExpressionSyntax expressionSyntax) =>
    expressionSyntax switch
    {
      MemberAccessExpressionSyntax memberAccessExpressionSyntax => Identifier(memberAccessExpressionSyntax.Name),
      SimpleNameSyntax simpleNameSyntax => Identifier(simpleNameSyntax),
      _ => null
    };

  private static string Identifier(SimpleNameSyntax simpleNameSyntax) => simpleNameSyntax.Identifier.ValueText;

  private sealed class RegistrationCollector
  {
    public ConcurrentDictionary<string, byte> Registered { get; } = new(StringComparer.Ordinal);
    public int HarvestPermissionIds;
  }
}
