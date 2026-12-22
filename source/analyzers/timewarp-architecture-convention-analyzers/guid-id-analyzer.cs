#region Purpose
// TWA0056: a Guid named as an id (Id, …Id, or a Guid collection named …Ids) must be a [TypedId] type or carry [ExternalId(reason)].
#endregion

#region Design
// A typed id makes the compiler keep a RoleId out of a PrincipalId slot. The other typed-id rules
// (TWE006, TWA0055, TWA0033) start from an id that is already typed, so this rule is the one that
// makes "use a typed id" a check instead of a memory.
// Checked members: fields, properties, and the parameters of methods, constructors, delegates and
// record primary constructors declared in source. A record's positional parameter is reported once,
// on the parameter; its synthesized property is skipped. Locals and lambda parameters are not
// members and are not checked: their type follows from what they are assigned or passed.
// Shape: the type is Guid or Guid? and the name is "Id" or ends in "Id" (ordinal, so "Valid" and
// "Paid" are not ids; "Guid" itself is not a name match); or the type is a Guid[]/Guid?[] or
// implements IEnumerable<Guid> or IEnumerable<Guid?> and the name ends in "Ids". A leading
// underscore or @ is ignored for the name check.
// Overrides and explicit interface implementations are skipped: the declaration they follow is
// reported where it is written. An implicit implementation of an interface member declared in
// metadata is skipped too, since its signature is not ours to change.
// Exemption: [ExternalId(reason)] (attributes package, matched by simple name) on the member says
// the Guid is an id another system mints (an Entra tenant, a correlation id, a tool call id). A
// blank reason does not exempt; it is reported with its own message so the fix is to write the
// reason, not to type the id. There is no name list and no .editorconfig switch: the opt-out sits on
// the member with its reason beside it.
// Generated code is exempt, except Razor-generated trees: a .razor @code block is hand-written and
// compiles only into the Razor generator's output (its members sit in *_razor.decl.g.cs, markup in
// *_razor.g.cs), so the analyzer runs on generated code and skips every generated tree whose path
// is not a Razor one, as TWA0052 does. The contracts generator emits a Guid member for an
// [ApiRoute] segment `{Name:guid}`, so that segment is checked on the attribute itself: a guid
// segment whose name is Id or ends in Id is reported at the route argument, and the fix is a
// typed-id segment (`{AgentHumanLinkId:AgentHumanLinkId}`), which generates the typed member.
// [ApiRoute] is matched by FQN through HostedRouteDiscovery, as TWA0051 does.
#endregion

namespace TimeWarp.Architecture.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed partial class GuidIdAnalyzer : DiagnosticAnalyzer
{
  public const string DiagnosticId = "TWA0056";
  public const string ExternalIdAttributeSimpleName = "ExternalIdAttribute";

  private const string Category = "Design";

  private static readonly DiagnosticDescriptor GuidIdDiagnosticDescriptor = new
  (
    DiagnosticId,
    title: "A Guid named as an id must be a typed id",
    messageFormat: "'{0}' is a {1} named as an id; use a [TypedId] type, or mark '{0}' [ExternalId(reason)] when another system mints the id",
    Category,
    DiagnosticSeverity.Warning,
    isEnabledByDefault: true,
    description: "A Guid property, field or parameter named Id or …Id, or a Guid collection named …Ids, is an id. Our ids are [TypedId] types so the compiler keeps one id out of another id's slot. A Guid another system mints (an Entra tenant, a correlation id, a tool call id) carries [ExternalId(reason)] with a non-empty reason."
  );

  private static readonly DiagnosticDescriptor EmptyExternalIdReasonDiagnosticDescriptor = new
  (
    DiagnosticId,
    title: "[ExternalId] needs a reason",
    messageFormat: "'{0}' is marked [ExternalId] with an empty reason; say which system mints the id",
    Category,
    DiagnosticSeverity.Warning,
    isEnabledByDefault: true,
    description: "[ExternalId(reason)] exempts a Guid id from TWA0056 only with a non-empty reason naming the system that mints it."
  );

  private static readonly DiagnosticDescriptor GuidRouteSegmentDiagnosticDescriptor = new
  (
    DiagnosticId,
    title: "An [ApiRoute] id segment must be a typed id",
    messageFormat: "[ApiRoute] segment '{{{0}:{1}}}' on '{2}' generates a Guid member named as an id; use a typed-id segment '{{{0}:<TypedId>}}'",
    Category,
    DiagnosticSeverity.Warning,
    isEnabledByDefault: true,
    description: "A `{Name:guid}` [ApiRoute] segment named Id or …Id generates a Guid member, which generated-code exemption would otherwise hide. A typed-id segment generates the [TypedId] member instead."
  );

  [GeneratedRegex(@"\{(\w+)\s*:\s*(guid)\??\}", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
  private static partial Regex RouteSegmentRegex();

  public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
    ImmutableArray.Create(GuidIdDiagnosticDescriptor, EmptyExternalIdReasonDiagnosticDescriptor, GuidRouteSegmentDiagnosticDescriptor);

  public override void Initialize(AnalysisContext context)
  {
    context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.Analyze | GeneratedCodeAnalysisFlags.ReportDiagnostics);
    context.EnableConcurrentExecution();
    context.RegisterSymbolAction(AnalyzeField, SymbolKind.Field);
    context.RegisterSymbolAction(AnalyzeProperty, SymbolKind.Property);
    context.RegisterSymbolAction(AnalyzeMethod, SymbolKind.Method);
    context.RegisterSymbolAction(AnalyzeRoute, SymbolKind.NamedType);
  }

  private static void AnalyzeField(SymbolAnalysisContext symbolAnalysisContext)
  {
    var fieldSymbol = (IFieldSymbol)symbolAnalysisContext.Symbol;
    if (fieldSymbol.IsImplicitlyDeclared || fieldSymbol.AssociatedSymbol is not null) return;

    Check(symbolAnalysisContext, fieldSymbol, fieldSymbol.Type);
  }

  private static void AnalyzeProperty(SymbolAnalysisContext symbolAnalysisContext)
  {
    var propertySymbol = (IPropertySymbol)symbolAnalysisContext.Symbol;
    if (propertySymbol.IsImplicitlyDeclared || propertySymbol.IsOverride || propertySymbol.IsIndexer) return;
    if (!propertySymbol.ExplicitInterfaceImplementations.IsEmpty) return;
    if (IsRecordPositionalProperty(propertySymbol)) return;
    if (ImplementsMetadataInterfaceMember(propertySymbol)) return;

    Check(symbolAnalysisContext, propertySymbol, propertySymbol.Type);
  }

  private static void AnalyzeMethod(SymbolAnalysisContext symbolAnalysisContext)
  {
    var methodSymbol = (IMethodSymbol)symbolAnalysisContext.Symbol;
    if (methodSymbol.IsImplicitlyDeclared || methodSymbol.IsOverride) return;
    if (!methodSymbol.ExplicitInterfaceImplementations.IsEmpty) return;
    if (methodSymbol.MethodKind is not (MethodKind.Ordinary or MethodKind.Constructor or MethodKind.DelegateInvoke)) return;
    if (ImplementsMetadataInterfaceMember(methodSymbol)) return;

    foreach (IParameterSymbol parameterSymbol in methodSymbol.Parameters)
    {
      Check(symbolAnalysisContext, parameterSymbol, parameterSymbol.Type);
    }
  }

  private static void AnalyzeRoute(SymbolAnalysisContext symbolAnalysisContext)
  {
    var namedTypeSymbol = (INamedTypeSymbol)symbolAnalysisContext.Symbol;
    if (symbolAnalysisContext.IsGeneratedCode) return;

    foreach (AttributeData attributeData in namedTypeSymbol.GetAttributes())
    {
      if (!HostedRouteDiscovery.IsApiRouteAttribute(attributeData)) continue;
      if (attributeData.ConstructorArguments.Length == 0 || attributeData.ConstructorArguments[0].Value is not string route) continue;

      foreach (Match match in RouteSegmentRegex().Matches(route))
      {
        string name = match.Groups[1].Value;
        if (!EndsWithIdSuffix(name, "Id")) continue;

        Location location = RouteArgumentLocation(attributeData, symbolAnalysisContext.CancellationToken)
          ?? namedTypeSymbol.Locations.FirstOrDefault()
          ?? Location.None;
        symbolAnalysisContext.ReportDiagnostic(Diagnostic.Create(GuidRouteSegmentDiagnosticDescriptor, location, name, match.Groups[2].Value, namedTypeSymbol.ToDisplayString()));
      }
    }
  }

  private static Location? RouteArgumentLocation(AttributeData attributeData, CancellationToken cancellationToken)
  {
    if (attributeData.ApplicationSyntaxReference?.GetSyntax(cancellationToken) is not AttributeSyntax attributeSyntax) return null;

    return attributeSyntax.ArgumentList?.Arguments.FirstOrDefault()?.Expression.GetLocation()
      ?? attributeSyntax.GetLocation();
  }

  private static void Check(SymbolAnalysisContext symbolAnalysisContext, ISymbol symbol, ITypeSymbol typeSymbol)
  {
    string? shape = IdShape(symbol.Name, typeSymbol);
    if (shape is null) return;

    Location? location = symbol.Locations.FirstOrDefault(static location => location.IsInSource);
    if (location is null) return;
    if (symbolAnalysisContext.IsGeneratedCode && !IsRazorGeneratedPath(location.SourceTree?.FilePath ?? "")) return;

    AttributeData? externalAttributeData = FindExternalId(symbol);
    if (externalAttributeData is not null)
    {
      if (externalAttributeData.ConstructorArguments.FirstOrDefault().Value is string reason && !string.IsNullOrWhiteSpace(reason)) return;

      symbolAnalysisContext.ReportDiagnostic(Diagnostic.Create(EmptyExternalIdReasonDiagnosticDescriptor, location, symbol.Name));
      return;
    }

    symbolAnalysisContext.ReportDiagnostic(Diagnostic.Create(GuidIdDiagnosticDescriptor, location, symbol.Name, shape));
  }

  internal static string? IdShape(string name, ITypeSymbol typeSymbol)
  {
    string trimmedName = name.TrimStart('_', '@');
    if (IsGuidOrNullableGuid(typeSymbol))
    {
      return EndsWithIdSuffix(trimmedName, "Id") ? typeSymbol.ToDisplayString() : null;
    }

    if (!EndsWithIdSuffix(trimmedName, "Ids")) return null;

    return IsGuidCollection(typeSymbol) ? typeSymbol.ToDisplayString() : null;
  }

  private static bool EndsWithIdSuffix(string name, string suffix)
  {
    if (name.Length == 0) return false;
    if (string.Equals(name, suffix, StringComparison.Ordinal) || string.Equals(name, suffix.ToLowerInvariant(), StringComparison.Ordinal)) return true;

    return name.Length > suffix.Length && name.EndsWith(suffix, StringComparison.Ordinal);
  }

  private static bool IsGuidCollection(ITypeSymbol typeSymbol)
  {
    if (typeSymbol is IArrayTypeSymbol arrayTypeSymbol) return IsGuidOrNullableGuid(arrayTypeSymbol.ElementType);
    if (typeSymbol.SpecialType == SpecialType.System_String) return false;

    IEnumerable<INamedTypeSymbol> candidates = typeSymbol is INamedTypeSymbol namedTypeSymbol
      ? new[] { namedTypeSymbol }.Concat(typeSymbol.AllInterfaces)
      : typeSymbol.AllInterfaces;
    return candidates.Any(static namedTypeSymbol =>
      namedTypeSymbol.IsGenericType
      && namedTypeSymbol.ConstructedFrom.SpecialType == SpecialType.System_Collections_Generic_IEnumerable_T
      && IsGuidOrNullableGuid(namedTypeSymbol.TypeArguments[0]));
  }

  private static bool IsGuidOrNullableGuid(ITypeSymbol typeSymbol)
  {
    ITypeSymbol candidateTypeSymbol = typeSymbol is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T } nullableNamedTypeSymbol
      ? nullableNamedTypeSymbol.TypeArguments[0]
      : typeSymbol;
    return candidateTypeSymbol is INamedTypeSymbol { Name: "Guid", ContainingNamespace: { Name: "System", ContainingNamespace.IsGlobalNamespace: true } };
  }

  private static bool IsRazorGeneratedPath(string path) =>
    path.EndsWith("_razor.g.cs", StringComparison.OrdinalIgnoreCase)
    || path.EndsWith("_razor.decl.g.cs", StringComparison.OrdinalIgnoreCase)
    || path.EndsWith(".razor.g.cs", StringComparison.OrdinalIgnoreCase);

  private static AttributeData? FindExternalId(ISymbol symbol) =>
    symbol.GetAttributes().FirstOrDefault(static attributeData => attributeData.AttributeClass?.Name == ExternalIdAttributeSimpleName);

  private static bool IsRecordPositionalProperty(IPropertySymbol propertySymbol) =>
    propertySymbol.ContainingType.IsRecord
    && propertySymbol.DeclaringSyntaxReferences.Any(static syntaxReference => syntaxReference.GetSyntax() is ParameterSyntax);

  private static bool ImplementsMetadataInterfaceMember(ISymbol memberSymbol)
  {
    INamedTypeSymbol containingNamedTypeSymbol = memberSymbol.ContainingType;
    foreach (INamedTypeSymbol interfaceNamedTypeSymbol in containingNamedTypeSymbol.AllInterfaces)
    {
      if (interfaceNamedTypeSymbol.Locations.Any(static location => location.IsInSource)) continue;

      foreach (ISymbol interfaceMemberSymbol in interfaceNamedTypeSymbol.GetMembers(memberSymbol.Name))
      {
        ISymbol? implementationSymbol = containingNamedTypeSymbol.FindImplementationForInterfaceMember(interfaceMemberSymbol);
        if (SymbolEqualityComparer.Default.Equals(implementationSymbol, memberSymbol)) return true;
      }
    }

    return false;
  }
}
