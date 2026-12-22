#region Purpose
// Reads one [ContractState] state into a ContractStateModel: the contracts, their request and response, which hooks are
// required, and the web-spa types the generated handlers derive from.
#endregion

#region Design
// The attribute is matched by simple name ContractStateAttribute plus a base chain that reaches
// TimeWarp.Mediator.GeneratedRequestPatternAttribute, so the template's sourceName rename of the web-spa namespace
// does not matter. The web-spa types (IBaseAction, DefaultApiHandler`3) are looked up in the attribute's namespace,
// where they live together in features/base. IWebServerApiService and IConfirmationService are found by name in the
// host's own source; ApiService = typeof(...) on the attribute overrides the API service.
// Contract shape: a static contract class with exactly one nested Query or Command and a nested Response, the
// shape every [ApiEndpoint] contract has. Anything else is TWE015 and the contract is skipped, so one bad contract
// does not hide the others.
// Request copy: every public, non-static, settable (set or init) property of the request, base types included, is
// copied into a new request in the handler, so the page's bound model is never changed. Nothing is stamped: a
// request does not name its caller.
// [Destructive] is read from the request first, then the contract class, the same rule EndpointMetadata uses for the
// transports' hint. A [Destructive(false)] reads as not destructive.
// Read: Missing infrastructure emits nothing for the state (TWE015 says why); a bad contract only
// drops that contract.
#endregion

namespace TimeWarp.Architecture.Analyzers;

internal static class ContractStateReader
{
  internal const string AttributeName = "ContractStateAttribute";
  private const string PatternAttributeMetadataName = "TimeWarp.Mediator.GeneratedRequestPatternAttribute";
  private const string DestructiveAttributeMetadataName = "TimeWarp.Contracts.DestructiveAttribute";
  private const string TrackActionMetadataName = "TimeWarp.Features.ActionTracking.TrackActionAttribute";
  private const string DefaultApiServiceName = "IWebServerApiService";
  private const string ConfirmationServiceName = "IConfirmationService";
  private static readonly SymbolDisplayFormat QualifiedSymbolDisplayFormat = SymbolDisplayFormat.FullyQualifiedFormat;

  public static bool IsCandidate(SyntaxNode syntaxNode) =>
    syntaxNode is ClassDeclarationSyntax { AttributeLists.Count: > 0 } classDeclarationSyntax
    && classDeclarationSyntax.AttributeLists.SelectMany(static attributeListSyntax => attributeListSyntax.Attributes).Any(static attributeSyntax => IsContractStateName(attributeSyntax.Name));

  public static ContractStateModel? Read(GeneratorSyntaxContext generatorSyntaxContext, CancellationToken cancellationToken)
  {
    if (generatorSyntaxContext.SemanticModel.GetDeclaredSymbol(generatorSyntaxContext.Node, cancellationToken) is not INamedTypeSymbol stateNamedTypeSymbol) return null;
    AttributeData? attributeData = stateNamedTypeSymbol.GetAttributes().FirstOrDefault(IsContractState);
    if (attributeData is null) return null;
    if (attributeData.ApplicationSyntaxReference?.SyntaxTree != generatorSyntaxContext.Node.SyntaxTree) return null;

    return Read(stateNamedTypeSymbol, attributeData, generatorSyntaxContext.SemanticModel.Compilation, cancellationToken);
  }

  internal static ContractStateModel Read(INamedTypeSymbol stateNamedTypeSymbol, AttributeData attributeData, Compilation compilation, CancellationToken cancellationToken)
  {
    List<ContractStateDiagnostic> diagnostics = [];
    Location location = attributeData.ApplicationSyntaxReference?.GetSyntax(cancellationToken).GetLocation() ?? Location.None;
    void Report(string message) => diagnostics.Add(ToDiagnostic(message, location));

    string featuresNamespace = attributeData.AttributeClass!.ContainingNamespace.ToDisplayString();
    INamedTypeSymbol? baseActionNamedTypeSymbol = compilation.GetTypeByMetadataName(featuresNamespace + ".IBaseAction");
    INamedTypeSymbol? handlerBaseNamedTypeSymbol = compilation.GetTypeByMetadataName(featuresNamespace + ".DefaultApiHandler`3");
    if (baseActionNamedTypeSymbol is null) Report($"{featuresNamespace}.IBaseAction was not found; [ContractState] needs it beside the attribute");
    if (handlerBaseNamedTypeSymbol is null) Report($"{featuresNamespace}.DefaultApiHandler<TAction, TRequest, TResponse> was not found; [ContractState] needs it beside the attribute");

    IMethodSymbol? handlerConstructorMethodSymbol = handlerBaseNamedTypeSymbol?.InstanceConstructors.FirstOrDefault(static methodSymbol => methodSymbol.Parameters.Length >= 4);
    ITypeSymbol? storeTypeSymbol = handlerConstructorMethodSymbol?.Parameters[0].Type;
    ITypeSymbol? publisherTypeSymbol = handlerConstructorMethodSymbol?.Parameters[3].Type;
    if (handlerBaseNamedTypeSymbol is not null && (storeTypeSymbol is null || publisherTypeSymbol is null))
      Report("DefaultApiHandler has no (store, apiService, logger, publisher, …) constructor");

    ITypeSymbol? apiServiceTypeSymbol = NamedTypeArgument(attributeData, "ApiService") ?? FindSourceType(compilation, DefaultApiServiceName, cancellationToken);
    if (apiServiceTypeSymbol is null) Report($"no {DefaultApiServiceName} in this project; set ApiService = typeof(...) on [ContractState]");

    if (stateNamedTypeSymbol.IsGenericType) Report($"{stateNamedTypeSymbol.Name} is generic; a [ContractState] state must not be");

    HashSet<INamedTypeSymbol> drafts = new(NamedTypeArrayArgument(attributeData, "DraftRequests"), SymbolEqualityComparer.Default);
    List<INamedTypeSymbol> contracts = ContractArguments(attributeData);
    foreach (INamedTypeSymbol draftNamedTypeSymbol in drafts.Where(draftNamedTypeSymbol => !contracts.Contains(draftNamedTypeSymbol, SymbolEqualityComparer.Default)))
      Report($"DraftRequests names {draftNamedTypeSymbol.Name}, which is not one of the [ContractState] contracts");

    List<ContractActionModel> actions = [];
    HashSet<string> names = new(StringComparer.Ordinal);
    foreach (INamedTypeSymbol contractNamedTypeSymbol in contracts)
    {
      cancellationToken.ThrowIfCancellationRequested();
      if (!names.Add(contractNamedTypeSymbol.Name))
      {
        Report($"{contractNamedTypeSymbol.Name} is listed twice, or two contracts share the name");
        continue;
      }

      if (stateNamedTypeSymbol.GetMembers(contractNamedTypeSymbol.Name + "ActionSet").Any() || stateNamedTypeSymbol.GetMembers(contractNamedTypeSymbol.Name).Any())
      {
        Report($"{stateNamedTypeSymbol.Name} already declares {contractNamedTypeSymbol.Name}ActionSet or {contractNamedTypeSymbol.Name}; remove the hand-written action set or the contract from [ContractState]");
        continue;
      }

      ContractActionModel? contractActionModel = ReadContract(contractNamedTypeSymbol, drafts.Contains(contractNamedTypeSymbol), Report);
      if (contractActionModel is not null) actions.Add(contractActionModel);
    }

    INamedTypeSymbol? confirmationNamedTypeSymbol = actions.Any(static contractActionModel => contractActionModel.IsDestructive)
      ? FindSourceType(compilation, ConfirmationServiceName, cancellationToken)
      : null;
    if (actions.Any(static contractActionModel => contractActionModel.IsDestructive) && confirmationNamedTypeSymbol is null)
      Report($"a [Destructive] contract needs {ConfirmationServiceName} in this project");

    List<string> headers = [];
    List<string> hint = [];
    for (INamedTypeSymbol? currentNamedTypeSymbol = stateNamedTypeSymbol; currentNamedTypeSymbol is not null; currentNamedTypeSymbol = currentNamedTypeSymbol.ContainingType)
    {
      headers.Insert(0, $"partial {(currentNamedTypeSymbol.IsRecord ? "record" : "class")} {currentNamedTypeSymbol.Name}");
      hint.Insert(0, currentNamedTypeSymbol.Name);
    }

    string? ns = stateNamedTypeSymbol.ContainingNamespace is { IsGlobalNamespace: false } containingNamespaceSymbol ? containingNamespaceSymbol.ToDisplayString() : null;
    bool usable = baseActionNamedTypeSymbol is not null && storeTypeSymbol is not null && publisherTypeSymbol is not null && apiServiceTypeSymbol is not null
      && !stateNamedTypeSymbol.IsGenericType && (confirmationNamedTypeSymbol is not null || !actions.Any(static contractActionModel => contractActionModel.IsDestructive));

    return new ContractStateModel
    (
      ns,
      new EquatableArray<string>(headers),
      stateNamedTypeSymbol.Name,
      stateNamedTypeSymbol.ToDisplayString(QualifiedSymbolDisplayFormat),
      $"{ns ?? "Global"}.{string.Join("+", hint)}.ContractState.g.cs",
      baseActionNamedTypeSymbol?.ToDisplayString(QualifiedSymbolDisplayFormat) ?? "",
      handlerBaseNamedTypeSymbol is null ? "" : "global::" + featuresNamespace + ".DefaultApiHandler",
      storeTypeSymbol?.ToDisplayString(QualifiedSymbolDisplayFormat) ?? "",
      publisherTypeSymbol?.ToDisplayString(QualifiedSymbolDisplayFormat) ?? "",
      apiServiceTypeSymbol?.ToDisplayString(QualifiedSymbolDisplayFormat) ?? "",
      confirmationNamedTypeSymbol?.ToDisplayString(QualifiedSymbolDisplayFormat),
      compilation.GetTypeByMetadataName(TrackActionMetadataName)?.ToDisplayString(QualifiedSymbolDisplayFormat),
      new EquatableArray<ContractActionModel>(usable ? actions : []),
      new EquatableArray<ContractStateDiagnostic>(diagnostics)
    );
  }

  public static bool IsContractState(AttributeData attributeData)
  {
    if (attributeData.AttributeClass is not { Name: AttributeName } attributeClassNamedTypeSymbol) return false;
    for (INamedTypeSymbol? currentNamedTypeSymbol = attributeClassNamedTypeSymbol.BaseType; currentNamedTypeSymbol is not null; currentNamedTypeSymbol = currentNamedTypeSymbol.BaseType)
    {
      if (currentNamedTypeSymbol.ToDisplayString() == PatternAttributeMetadataName) return true;
    }

    return false;
  }

  private static ContractActionModel? ReadContract(INamedTypeSymbol contractNamedTypeSymbol, bool isDraft, Action<string> report)
  {
    INamedTypeSymbol[] requests = [.. contractNamedTypeSymbol.GetTypeMembers().Where(static namedTypeSymbol => namedTypeSymbol.Name is "Query" or "Command")];
    INamedTypeSymbol? responseNamedTypeSymbol = contractNamedTypeSymbol.GetTypeMembers("Response").FirstOrDefault();
    if (requests.Length != 1 || responseNamedTypeSymbol is null)
    {
      report($"{contractNamedTypeSymbol.Name} needs exactly one nested Query or Command and a nested Response to be a [ContractState] contract");
      return null;
    }

    INamedTypeSymbol requestNamedTypeSymbol = requests[0];
    bool hasParameterlessConstructor = requestNamedTypeSymbol.InstanceConstructors
      .Any(static methodSymbol => methodSymbol.Parameters.Length == 0 && methodSymbol.DeclaredAccessibility == Accessibility.Public);
    if (!hasParameterlessConstructor)
    {
      report($"{contractNamedTypeSymbol.Name}.{requestNamedTypeSymbol.Name} has no public parameterless constructor, so the handler cannot copy it");
      return null;
    }

    List<string> copied = [];
    HashSet<string> seen = new(StringComparer.Ordinal);
    for (INamedTypeSymbol? currentNamedTypeSymbol = requestNamedTypeSymbol; currentNamedTypeSymbol is not null && currentNamedTypeSymbol.SpecialType != SpecialType.System_Object; currentNamedTypeSymbol = currentNamedTypeSymbol.BaseType)
    {
      foreach (IPropertySymbol propertySymbol in currentNamedTypeSymbol.GetMembers().OfType<IPropertySymbol>())
      {
        if (propertySymbol.IsStatic || propertySymbol.IsIndexer || propertySymbol.DeclaredAccessibility != Accessibility.Public) continue;
        if (propertySymbol.SetMethod is not { DeclaredAccessibility: Accessibility.Public }) continue;
        if (!seen.Add(propertySymbol.Name)) continue;

        copied.Add(propertySymbol.Name);
      }
    }

    copied.Sort(StringComparer.Ordinal);
    bool isQuery = requestNamedTypeSymbol.Name == "Query";
    return new ContractActionModel
    (
      contractNamedTypeSymbol.Name,
      requestNamedTypeSymbol.ToDisplayString(QualifiedSymbolDisplayFormat),
      responseNamedTypeSymbol.ToDisplayString(QualifiedSymbolDisplayFormat),
      isQuery,
      isDraft,
      IsDestructive(requestNamedTypeSymbol) ?? IsDestructive(contractNamedTypeSymbol) ?? false,
      RequestIsOptional: isQuery,
      new EquatableArray<string>(copied)
    );
  }

  private static bool? IsDestructive(INamedTypeSymbol namedTypeSymbol)
  {
    AttributeData? attributeData = namedTypeSymbol.GetAttributes()
      .FirstOrDefault(static attributeData => attributeData.AttributeClass?.ToDisplayString() == DestructiveAttributeMetadataName);
    if (attributeData is null) return null;
    return attributeData.ConstructorArguments.FirstOrDefault().Value is not false;
  }

  private static List<INamedTypeSymbol> ContractArguments(AttributeData attributeData) =>
  [
    .. attributeData.ConstructorArguments
      .SelectMany(static argumentTypedConstant => argumentTypedConstant.Kind == TypedConstantKind.Array ? argumentTypedConstant.Values : [argumentTypedConstant])
      .Select(static typedConstant => typedConstant.Value)
      .OfType<INamedTypeSymbol>()
  ];

  private static IEnumerable<INamedTypeSymbol> NamedTypeArrayArgument(AttributeData attributeData, string name) =>
    attributeData.NamedArguments
      .Where(argumentKeyValuePair => argumentKeyValuePair.Key == name && argumentKeyValuePair.Value.Kind == TypedConstantKind.Array && !argumentKeyValuePair.Value.IsNull)
      .SelectMany(static argumentKeyValuePair => argumentKeyValuePair.Value.Values)
      .Select(static typedConstant => typedConstant.Value)
      .OfType<INamedTypeSymbol>();

  private static INamedTypeSymbol? NamedTypeArgument(AttributeData attributeData, string name) =>
    attributeData.NamedArguments
      .Where(argumentKeyValuePair => argumentKeyValuePair.Key == name)
      .Select(static argumentKeyValuePair => argumentKeyValuePair.Value.Value)
      .OfType<INamedTypeSymbol>()
      .FirstOrDefault();

  private static INamedTypeSymbol? FindSourceType(Compilation compilation, string name, CancellationToken cancellationToken) =>
    compilation.GetSymbolsWithName(candidate => candidate == name, SymbolFilter.Type, cancellationToken)
      .OfType<INamedTypeSymbol>()
      .FirstOrDefault(static namedTypeSymbol => namedTypeSymbol.TypeKind == TypeKind.Interface);

  private static bool IsContractStateName(NameSyntax nameSyntax)
  {
    string text = nameSyntax switch
    {
      QualifiedNameSyntax qualifiedNameSyntax => qualifiedNameSyntax.Right.Identifier.Text,
      AliasQualifiedNameSyntax aliasQualifiedNameSyntax => aliasQualifiedNameSyntax.Name.Identifier.Text,
      SimpleNameSyntax simpleNameSyntax => simpleNameSyntax.Identifier.Text,
      _ => nameSyntax.ToString(),
    };
    return text is "ContractState" or AttributeName;
  }

  private static ContractStateDiagnostic ToDiagnostic(string message, Location location)
  {
    FileLinePositionSpan fileLinePositionSpan = location.GetLineSpan();
    return new ContractStateDiagnostic(message, fileLinePositionSpan.Path ?? "", location.SourceSpan, fileLinePositionSpan.Span);
  }
}
