#region Purpose
// TWA0055: every typed id an agent-visible [CatalogAction] takes has a [ReferenceableResource] list query.
#endregion

#region Design
// The agent and the Ask panel's @ picker can only hand a tool an id the user can look up, and lookup
// is a [ReferenceableResource] list query (ResourceReferenceRegistryGenerator builds the @ type list
// from them). An agent-visible action that takes a typed id no list query returns leaves the agent
// guessing, so the action warns where it is declared.
// Scope: an Action carrying TimeWarp.State's [CatalogAction] whose Visibility has the Agent flag
// (Agent or Both; the attribute defaults to Human). Nothing runs in a compilation without that
// attribute type. Parameters are the Action's first explicit constructor, the rule the State catalog
// uses. A complex parameter is walked one level of public instance properties (base types too),
// the shape CatalogAgentSchema gives the agent. System types are not walked.
// An id member is a [TypedId] struct (ReferenceableResourceShape.IsTypedId: the attribute, or the
// generated Guid Value plus static From(Guid)), unwrapped from Nullable<T>, an array or an
// IEnumerable<T>. Guid members are not checked: a Guid names no type a list query could match.
// Lookup set: the IdTypeName of every [ReferenceableResource] contract that reads cleanly, from the
// marked contracts assemblies plus this compilation, the same set the registry generator emits. A
// contract with the wrong shape (TWA0033) is absent from the registry, so it does not satisfy this
// rule either. Ids match by simple type name because IdTypeName is what the registry hands the agent.
// The set is built once per compilation, on the first agent-visible action.
// Exemption: [HandlerStamped(reason)] (attributes package, matched by simple name) on the parameter
// or property says the handler fills that id, as a handler resolves the caller from the signed-in
// principal. A blank reason does not exempt.
// The diagnostic is on the constructor parameter, which is in source here; for a property of a
// referenced command the message names the property.
#endregion

namespace TimeWarp.Architecture.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class AgentIdReferenceAnalyzer : DiagnosticAnalyzer
{
  public const string DiagnosticId = "TWA0055";

  private const string Category = "Design";
  private const string CatalogActionAttributeMetadataName = "TimeWarp.State.CatalogActionAttribute";
  private const string HandlerStampedAttributeSimpleName = "HandlerStampedAttribute";
  private const int AgentVisibilityFlag = 2;

  private static readonly DiagnosticDescriptor AgentIdReferenceDiagnosticDescriptor = new
  (
    DiagnosticId,
    title: "Agent-visible id has no referenceable list query",
    messageFormat: "'{0}' is offered to agents and takes '{1}' of id type {2}, but no [ReferenceableResource] list query returns {2} ids; add [ReferenceableResource] to a list query whose items carry a {2} IdProperty, or mark '{1}' [HandlerStamped(reason)] when the handler sets it",
    Category,
    DiagnosticSeverity.Warning,
    isEnabledByDefault: true,
    description: "An agent can only pass an id the user can look up with @, and lookup is a [ReferenceableResource] list query. Every typed id an agent-visible [CatalogAction] takes, as a constructor parameter or a property of one, needs such a query with a matching IdProperty type, or [HandlerStamped(reason)] when the handler fills it."
  );

  public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(AgentIdReferenceDiagnosticDescriptor);

  public override void Initialize(AnalysisContext context)
  {
    context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
    context.EnableConcurrentExecution();
    context.RegisterCompilationStartAction(static compilationStartAnalysisContext =>
    {
      INamedTypeSymbol? catalogActionAttributeNamedTypeSymbol = compilationStartAnalysisContext.Compilation.GetTypeByMetadataName(CatalogActionAttributeMetadataName);
      if (catalogActionAttributeNamedTypeSymbol is null) return;

      Compilation compilation = compilationStartAnalysisContext.Compilation;
      var referenceableIdTypeNamesLazy = new Lazy<ImmutableHashSet<string>>(() => ReferenceableIdTypeNames(compilation), LazyThreadSafetyMode.ExecutionAndPublication);
      compilationStartAnalysisContext.RegisterSymbolAction
      (
        symbolAnalysisContext => Analyze(symbolAnalysisContext, catalogActionAttributeNamedTypeSymbol, referenceableIdTypeNamesLazy),
        SymbolKind.NamedType
      );
    });
  }

  private static void Analyze
  (
    SymbolAnalysisContext symbolAnalysisContext,
    INamedTypeSymbol catalogActionAttributeNamedTypeSymbol,
    Lazy<ImmutableHashSet<string>> referenceableIdTypeNamesLazy
  )
  {
    var actionNamedTypeSymbol = (INamedTypeSymbol)symbolAnalysisContext.Symbol;
    AttributeData? catalogAttributeData = actionNamedTypeSymbol.GetAttributes()
      .FirstOrDefault(attributeData => SymbolEqualityComparer.Default.Equals(attributeData.AttributeClass, catalogActionAttributeNamedTypeSymbol));
    if (catalogAttributeData is null || !IsAgentVisible(catalogAttributeData)) return;

    IMethodSymbol? constructorMethodSymbol = actionNamedTypeSymbol.InstanceConstructors.FirstOrDefault(static methodSymbol => !methodSymbol.IsImplicitlyDeclared);
    if (constructorMethodSymbol is null) return;

    string actionName = actionNamedTypeSymbol.ToDisplayString();
    foreach (IParameterSymbol parameterSymbol in constructorMethodSymbol.Parameters)
    {
      if (IsHandlerStamped(parameterSymbol)) continue;

      Location location = parameterSymbol.Locations.FirstOrDefault(static location => location.IsInSource) ?? actionNamedTypeSymbol.Locations[0];
      string? parameterIdTypeName = IdTypeName(parameterSymbol.Type);
      if (parameterIdTypeName is not null)
      {
        Check(symbolAnalysisContext, referenceableIdTypeNamesLazy, location, actionName, parameterSymbol.Name, parameterIdTypeName);
        continue;
      }

      foreach (IPropertySymbol propertySymbol in WalkedProperties(parameterSymbol.Type))
      {
        if (IsHandlerStamped(propertySymbol)) continue;

        string? propertyIdTypeName = IdTypeName(propertySymbol.Type);
        if (propertyIdTypeName is not null)
        {
          Check(symbolAnalysisContext, referenceableIdTypeNamesLazy, location, actionName, parameterSymbol.Name + "." + propertySymbol.Name, propertyIdTypeName);
        }
      }
    }
  }

  private static void Check
  (
    SymbolAnalysisContext symbolAnalysisContext,
    Lazy<ImmutableHashSet<string>> referenceableIdTypeNamesLazy,
    Location location,
    string actionName,
    string memberName,
    string idTypeName
  )
  {
    if (referenceableIdTypeNamesLazy.Value.Contains(idTypeName)) return;

    symbolAnalysisContext.ReportDiagnostic(Diagnostic.Create(AgentIdReferenceDiagnosticDescriptor, location, actionName, memberName, idTypeName));
  }

  private static bool IsAgentVisible(AttributeData catalogAttributeData)
  {
    TypedConstant visibilityTypedConstant = catalogAttributeData.NamedArguments.FirstOrDefault(static keyValuePair => keyValuePair.Key == "Visibility").Value;
    return visibilityTypedConstant.Value is int visibility && (visibility & AgentVisibilityFlag) != 0;
  }

  private static bool IsHandlerStamped(ISymbol symbol)
  {
    AttributeData? stampedAttributeData = symbol.GetAttributes().FirstOrDefault(static attributeData => attributeData.AttributeClass?.Name == HandlerStampedAttributeSimpleName);
    return stampedAttributeData?.ConstructorArguments.FirstOrDefault().Value is string reason && !string.IsNullOrWhiteSpace(reason);
  }

  private static string? IdTypeName(ITypeSymbol typeSymbol)
  {
    ITypeSymbol candidateTypeSymbol = ElementOrSelf(Unwrap(typeSymbol));
    candidateTypeSymbol = Unwrap(candidateTypeSymbol);
    return ReferenceableResourceShape.IsTypedId(candidateTypeSymbol) ? candidateTypeSymbol.Name : null;
  }

  private static ITypeSymbol Unwrap(ITypeSymbol typeSymbol) =>
    typeSymbol is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T } nullableNamedTypeSymbol
      ? nullableNamedTypeSymbol.TypeArguments[0]
      : typeSymbol;

  private static ITypeSymbol ElementOrSelf(ITypeSymbol typeSymbol)
  {
    if (typeSymbol is IArrayTypeSymbol arrayTypeSymbol) return arrayTypeSymbol.ElementType;
    if (typeSymbol.SpecialType == SpecialType.System_String || typeSymbol is not INamedTypeSymbol namedTypeSymbol) return typeSymbol;

    INamedTypeSymbol? enumerableNamedTypeSymbol = new[] { namedTypeSymbol }.Concat(namedTypeSymbol.AllInterfaces)
      .FirstOrDefault(static namedTypeSymbol => namedTypeSymbol.IsGenericType && namedTypeSymbol.ConstructedFrom.SpecialType == SpecialType.System_Collections_Generic_IEnumerable_T);
    return enumerableNamedTypeSymbol?.TypeArguments[0] ?? typeSymbol;
  }

  private static IEnumerable<IPropertySymbol> WalkedProperties(ITypeSymbol typeSymbol)
  {
    if (typeSymbol is not INamedTypeSymbol { TypeKind: TypeKind.Class or TypeKind.Struct, SpecialType: SpecialType.None } namedTypeSymbol
      || IsSystemType(namedTypeSymbol))
    {
      yield break;
    }

    var seen = new HashSet<string>(System.StringComparer.Ordinal);
    for (INamedTypeSymbol? currentNamedTypeSymbol = namedTypeSymbol; currentNamedTypeSymbol is not null && !IsSystemType(currentNamedTypeSymbol); currentNamedTypeSymbol = currentNamedTypeSymbol.BaseType)
    {
      foreach (IPropertySymbol propertySymbol in currentNamedTypeSymbol.GetMembers().OfType<IPropertySymbol>())
      {
        if (propertySymbol is { IsStatic: false, IsIndexer: false, DeclaredAccessibility: Accessibility.Public, GetMethod: not null }
          && seen.Add(propertySymbol.Name))
        {
          yield return propertySymbol;
        }
      }
    }
  }

  private static bool IsSystemType(INamedTypeSymbol namedTypeSymbol)
  {
    string namespaceName = namedTypeSymbol.ContainingNamespace?.ToDisplayString() ?? "";
    return namespaceName == "System" || namespaceName.StartsWith("System.", System.StringComparison.Ordinal);
  }

  private static ImmutableHashSet<string> ReferenceableIdTypeNames(Compilation compilation)
  {
    ImmutableHashSet<string>.Builder builder = ImmutableHashSet.CreateBuilder<string>(System.StringComparer.Ordinal);
    IEnumerable<IAssemblySymbol> assemblies = HostedRouteDiscovery.GetMarkedReferencedAssemblies(compilation)
      .Concat(new[] { compilation.Assembly });
    foreach (IAssemblySymbol assemblySymbol in assemblies)
    {
      foreach (INamedTypeSymbol namedTypeSymbol in HostedRouteDiscovery.GetAllTypes(assemblySymbol.GlobalNamespace))
      {
        AttributeData? attributeData = ReferenceableResourceShape.FindAttribute(namedTypeSymbol);
        if (attributeData is null) continue;

        var referenceableResourceShape = ReferenceableResourceShape.Read(namedTypeSymbol, attributeData, out _);
        if (referenceableResourceShape is not null) builder.Add(referenceableResourceShape.IdTypeName);
      }
    }

    return builder.ToImmutable();
  }
}
