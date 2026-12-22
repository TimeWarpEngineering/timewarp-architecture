#region Purpose
// Proves a hand-written aggregate root satisfies the contracts of the [Operation] group it serves
// (TWA0039–TWA0043): details members exist on the root, Set-list commands have a mutation, query
// responses project from root members, and every other command in the group is accounted for.
#endregion

#region Design
// No entity generator. Contracts are UI-first, the domain
// is domain-first, and this build check proves they agree. It runs where both sides are visible as
// metadata: the web-application compilation references web-contracts and web-domain. A
// CompilationAction scans the compilation's own types and every referenced assembly that
// references the IAggregateRoot assembly (roots) or the TimeWarp.Contracts assembly (operations);
// nothing else is enumerated. It reads symbols only (attributes, members, types).
// Reported once: a compilation skips a root/group pair when one of its references already sees
// the root's assembly and every operation assembly of the group, because that reference's own
// compilation reported it. web-application reports; web-server, web-infrastructure, and test
// projects that see both through web-application stay quiet.
// Linking rule (recorded in tw-aggregate-pattern): a root's slice namespace is its namespace with
// a trailing ".Domain" segment removed (Features.Admin.Roles.Domain -> Features.Admin.Roles). The
// root satisfies every operation group that has at least one operation whose request type is in
// that namespace; all operations of a linked group are then checked, wherever they live. No
// declaration on the entity. A group whose operations sit in the slice namespace of two or more
// roots is ambiguous: TWA0043 (warning) and no checks for it.
// Operations: types with TimeWarp.Contracts.OperationAttribute (FQN, like TWA0035) and a
// non-blank Group. Kind is the mediator interface: IQuery<T> is a query, anything else a command.
// The response is the first OneOf argument. The operation's name for Set detection is its
// container class (SetRolePermissions), since the request itself is always Command or Query.
// [NotAggregate("reason")] on the request removes it from every check; a blank reason does not.
// Checks per linked group, members matched by exact name (ContractAgreementTypes Design):
//   TWA0039 (error): each property of each I*Details interface a command implements exists on the
//     root with a compatible type. A details interface is an interface named I<Something>Details.
//   TWA0040 (error): a command whose container is named Set<Name> and declares exactly one
//     collection property needs a public root method Set<Name> (the root's own name stripped from
//     <Name> when it leads: SetRolePermissions on Role -> SetPermissions) with one collection
//     parameter of a compatible element type.
//   TWA0041 (error): each query-response member maps to a root member. A ListResponse<T> response
//     is checked through T. Members inherited from another assembly (BaseResponse, ListResponse)
//     are skipped. [Computed] on the response, the item class, or the member skips it. Child
// classes and a wrapped projection are walked too; the
//     message then names the child or wrapped class and the type it projects from. A response may
//     widen a root T to T? (redaction); TWA0039 and TWA0040 may not.
//   TWA0042 (warning): a command that implements no details interface and is not a Set-list
//     command. Opt out with [NotAggregate("reason")] on the request.
// Drift is an error, not a silent mapping: the only name rule is the "<Root>Id" key (see Types).
// Locations: a symbol's own source location when it is in this compilation, else Location.None
// (metadata). The message names the root, the contract, and the member, so no location is needed.
#endregion

namespace TimeWarp.Architecture.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public class ContractAgreementAnalyzer : DiagnosticAnalyzer
{
  public const string DetailsMemberId = "TWA0039";
  public const string SetMutationId = "TWA0040";
  public const string ProjectionId = "TWA0041";
  public const string UncoveredCommandId = "TWA0042";
  public const string AmbiguousRootId = "TWA0043";

  private const string Category = "Design";
  private const string OperationAttributeFullName = "TimeWarp.Contracts.OperationAttribute";
  private const string AggregateRootFullName = "TimeWarp.Foundation.Entities.IAggregateRoot";
  private const string NotAggregateAttributeName = "NotAggregateAttribute";
  private const string DomainNamespaceSuffix = ".Domain";
  private const string SetPrefix = "Set";

  private static readonly DiagnosticDescriptor DetailsMemberDiagnosticDescriptor =
    new
    (
      DetailsMemberId,
      title: "Aggregate root does not satisfy its group's details interface",
      messageFormat: "'{0}' does not satisfy '{1}.{2}' (operation group '{3}'): {4}",
      Category,
      DiagnosticSeverity.Error,
      isEnabledByDefault: true,
      description: "Every member of an I*Details interface that a command in the group implements must exist on the aggregate root by exact name with a compatible type. Rename the side that drifted; names are never mapped.",
      customTags: WellKnownDiagnosticTags.CompilationEnd
    );

  private static readonly DiagnosticDescriptor SetMutationDiagnosticDescriptor =
    new
    (
      SetMutationId,
      title: "Set command has no matching mutation on the aggregate root",
      messageFormat: "'{0}' replaces one list ('{1}' of {2}), so '{3}' needs a public mutation '{4}' taking a collection of {2} (operation group '{5}')",
      Category,
      DiagnosticSeverity.Error,
      isEnabledByDefault: true,
      description: "A command named Set<Name> with exactly one collection member is a full replace of one child set; the root must expose Set<Name>(collection) with a compatible element type.",
      customTags: WellKnownDiagnosticTags.CompilationEnd
    );

  private static readonly DiagnosticDescriptor ProjectionDiagnosticDescriptor =
    new
    (
      ProjectionId,
      title: "Query response member does not project from the aggregate root",
      messageFormat: "'{0}.{1}' does not project from '{2}' (operation group '{3}'): {4}",
      Category,
      DiagnosticSeverity.Error,
      isEnabledByDefault: true,
      description: "Each member of a query response in the group must map to a root member by exact name and compatible type. A value the handler computes is marked [Computed] on the member or the response.",
      customTags: WellKnownDiagnosticTags.CompilationEnd
    );

  private static readonly DiagnosticDescriptor UncoveredCommandDiagnosticDescriptor =
    new
    (
      UncoveredCommandId,
      title: "Command in a rooted operation group matches no agreement check",
      messageFormat: "'{0}' ('{1}') is in operation group '{2}', which '{3}' satisfies, but implements no I*Details interface and is not a Set command with one list; mark it [NotAggregate(\"reason\")] if it does not write the root",
      Category,
      DiagnosticSeverity.Warning,
      isEnabledByDefault: true,
      description: "Every command in a group linked to an aggregate root is either checked against the root or says why not. [NotAggregate] with a non-blank reason is the opt-out.",
      customTags: WellKnownDiagnosticTags.CompilationEnd
    );

  private static readonly DiagnosticDescriptor AmbiguousRootDiagnosticDescriptor =
    new
    (
      AmbiguousRootId,
      title: "Operation group links to more than one aggregate root",
      messageFormat: "Operation group '{0}' has operations in the slice namespace of more than one aggregate root ({1}); no agreement check runs for it. Give each root's operations their own group.",
      Category,
      DiagnosticSeverity.Warning,
      isEnabledByDefault: true,
      description: "A root links to the groups with operations in its slice namespace (its namespace without a trailing .Domain). Two roots in one slice namespace sharing a group cannot both be checked.",
      customTags: WellKnownDiagnosticTags.CompilationEnd
    );

  public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
    ImmutableArray.Create(DetailsMemberDiagnosticDescriptor, SetMutationDiagnosticDescriptor, ProjectionDiagnosticDescriptor, UncoveredCommandDiagnosticDescriptor, AmbiguousRootDiagnosticDescriptor);

  public override void Initialize(AnalysisContext context)
  {
    context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
    context.EnableConcurrentExecution();
    context.RegisterCompilationAction(Analyze);
  }

  private sealed record OperationShape
  (
    INamedTypeSymbol RequestNamedTypeSymbol,
    string Name,
    string Group,
    string ContainerName,
    bool IsQuery,
    ITypeSymbol? ResponseTypeSymbol,
    bool NotAggregate
  );

  private static void Analyze(CompilationAnalysisContext compilationAnalysisContext)
  {
    Compilation compilation = compilationAnalysisContext.Compilation;
    INamedTypeSymbol? operationAttributeNamedTypeSymbol = compilation.GetTypeByMetadataName(OperationAttributeFullName);
    INamedTypeSymbol? aggregateRootNamedTypeSymbol = compilation.GetTypeByMetadataName(AggregateRootFullName);
    if (operationAttributeNamedTypeSymbol is null || aggregateRootNamedTypeSymbol is null) return;

    List<INamedTypeSymbol> roots = [];
    List<OperationShape> operations = [];
    foreach (IAssemblySymbol assemblySymbol in new[] { compilation.Assembly }.Concat(compilation.SourceModule.ReferencedAssemblySymbols))
    {
      bool own = SymbolEqualityComparer.Default.Equals(assemblySymbol, compilation.Assembly);
      bool scanRoots = own || Sees(assemblySymbol, aggregateRootNamedTypeSymbol.ContainingAssembly);
      bool scanOperations = own || Sees(assemblySymbol, operationAttributeNamedTypeSymbol.ContainingAssembly);
      if (!scanRoots && !scanOperations) continue;

      foreach (INamedTypeSymbol namedTypeSymbol in AllTypes(assemblySymbol.GlobalNamespace))
      {
        compilationAnalysisContext.CancellationToken.ThrowIfCancellationRequested();
        if (scanRoots && IsAggregateRoot(namedTypeSymbol, aggregateRootNamedTypeSymbol)) roots.Add(namedTypeSymbol);
        if (scanOperations && TryGetOperation(namedTypeSymbol, operationAttributeNamedTypeSymbol, out OperationShape? operationShape)) operations.Add(operationShape!);
      }
    }

    if (roots.Count == 0 || operations.Count == 0) return;

    foreach (IGrouping<string, OperationShape> groupGrouping in operations.GroupBy(static operationShape => operationShape.Group, StringComparer.Ordinal).OrderBy(static grouping => grouping.Key, StringComparer.Ordinal))
    {
      HashSet<string> namespaces = [.. groupGrouping.Select(static operationShape => operationShape.RequestNamedTypeSymbol.ContainingNamespace.ToDisplayString())];
      List<INamedTypeSymbol> linked = [.. roots.Where(rootNamedTypeSymbol => namespaces.Contains(SliceNamespace(rootNamedTypeSymbol)))];
      if (linked.Count == 0) continue;

      List<OperationShape> groupOperations = [.. groupGrouping.OrderBy(static operationShape => operationShape.Name, StringComparer.Ordinal)];
      if (AnotherReferenceJoins(compilation, linked, groupOperations)) continue;

      if (linked.Count > 1)
      {
        string rootNames = string.Join(", ", linked.Select(static rootNamedTypeSymbol => rootNamedTypeSymbol.ToDisplayString()).OrderBy(static n => n, StringComparer.Ordinal));
        compilationAnalysisContext.ReportDiagnostic(Diagnostic.Create(AmbiguousRootDiagnosticDescriptor, Location.None, groupGrouping.Key, rootNames));
        continue;
      }

      CheckGroup(compilationAnalysisContext, linked[0], groupGrouping.Key, groupOperations);
    }
  }

  private static void CheckGroup(CompilationAnalysisContext compilationAnalysisContext, INamedTypeSymbol rootNamedTypeSymbol, string group, List<OperationShape> operations)
  {
    Dictionary<string, IPropertySymbol> rootProperties = ContractAgreementTypes.PublicProperties(rootNamedTypeSymbol);
    HashSet<string> checkedInterfaces = new(StringComparer.Ordinal);

    foreach (OperationShape operationShape in operations)
    {
      if (operationShape.NotAggregate) continue;

      if (operationShape.IsQuery)
      {
        CheckProjection(compilationAnalysisContext, rootNamedTypeSymbol, group, operationShape);
        continue;
      }

      bool covered = false;
      foreach (INamedTypeSymbol detailsNamedTypeSymbol in operationShape.RequestNamedTypeSymbol.AllInterfaces.Where(DetailsCopyClassification.IsDetailsInterface))
      {
        covered = true;
        if (checkedInterfaces.Add(detailsNamedTypeSymbol.ToDisplayString()))
        {
          CheckDetails(compilationAnalysisContext, rootNamedTypeSymbol, rootProperties, group, detailsNamedTypeSymbol);
        }
      }

      if (TryGetSetList(operationShape, out IPropertySymbol? listPropertySymbol, out ITypeSymbol? elementTypeSymbol))
      {
        covered = true;
        CheckSetMutation(compilationAnalysisContext, rootNamedTypeSymbol, group, operationShape, listPropertySymbol!, elementTypeSymbol!);
      }

      if (!covered)
      {
        compilationAnalysisContext.ReportDiagnostic(Diagnostic.Create(UncoveredCommandDiagnosticDescriptor, LocationOf(operationShape.RequestNamedTypeSymbol, compilationAnalysisContext.Compilation),
          operationShape.RequestNamedTypeSymbol.ToDisplayString(), operationShape.Name, group, rootNamedTypeSymbol.Name));
      }
    }
  }

  private static void CheckDetails(
    CompilationAnalysisContext compilationAnalysisContext,
    INamedTypeSymbol rootNamedTypeSymbol,
    Dictionary<string, IPropertySymbol> rootProperties,
    string group,
    INamedTypeSymbol detailsNamedTypeSymbol)
  {
    foreach (IPropertySymbol memberPropertySymbol in ContractAgreementTypes.InterfaceProperties(detailsNamedTypeSymbol))
    {
      string? problem = ContractAgreementTypes.Disagreement(rootNamedTypeSymbol, rootProperties, memberPropertySymbol);
      if (problem is null) continue;

      compilationAnalysisContext.ReportDiagnostic(Diagnostic.Create(DetailsMemberDiagnosticDescriptor, LocationOf(rootNamedTypeSymbol, compilationAnalysisContext.Compilation),
        rootNamedTypeSymbol.Name, detailsNamedTypeSymbol.Name, memberPropertySymbol.Name, group, problem));
    }
  }

  private static void CheckSetMutation(
    CompilationAnalysisContext compilationAnalysisContext,
    INamedTypeSymbol rootNamedTypeSymbol,
    string group,
    OperationShape operationShape,
    IPropertySymbol listPropertySymbol,
    ITypeSymbol elementTypeSymbol)
  {
    string rest = operationShape.ContainerName.Substring(SetPrefix.Length);
    if (rest.Length > rootNamedTypeSymbol.Name.Length
      && rest.StartsWith(rootNamedTypeSymbol.Name, StringComparison.Ordinal)
      && char.IsUpper(rest[rootNamedTypeSymbol.Name.Length]))
    {
      rest = rest.Substring(rootNamedTypeSymbol.Name.Length);
    }

    string mutationName = SetPrefix + rest;
    bool found = false;
    for (INamedTypeSymbol? currentNamedTypeSymbol = rootNamedTypeSymbol; currentNamedTypeSymbol is not null && !found; currentNamedTypeSymbol = currentNamedTypeSymbol.BaseType)
    {
      found = currentNamedTypeSymbol.GetMembers(mutationName)
        .OfType<IMethodSymbol>()
        .Any(methodSymbol =>
          !methodSymbol.IsStatic
          && methodSymbol.DeclaredAccessibility == Accessibility.Public
          && methodSymbol.Parameters.Length == 1
          && ContractAgreementTypes.TryGetElement(methodSymbol.Parameters[0].Type, out ITypeSymbol parameterElementTypeSymbol)
          && ContractAgreementTypes.Compatible(elementTypeSymbol, parameterElementTypeSymbol));
    }

    if (found) return;

    compilationAnalysisContext.ReportDiagnostic(Diagnostic.Create(SetMutationDiagnosticDescriptor, LocationOf(rootNamedTypeSymbol, compilationAnalysisContext.Compilation),
      operationShape.RequestNamedTypeSymbol.ToDisplayString(), listPropertySymbol.Name, ContractAgreementTypes.Display(elementTypeSymbol), rootNamedTypeSymbol.Name, mutationName, group));
  }

  private static void CheckProjection(
    CompilationAnalysisContext compilationAnalysisContext,
    INamedTypeSymbol rootNamedTypeSymbol,
    string group,
    OperationShape operationShape)
  {
    if (operationShape.ResponseTypeSymbol is not INamedTypeSymbol responseNamedTypeSymbol) return;

    foreach (ContractAgreementProjection.Problem problem in ContractAgreementProjection.Problems(rootNamedTypeSymbol, responseNamedTypeSymbol))
    {
      compilationAnalysisContext.ReportDiagnostic(Diagnostic.Create(ProjectionDiagnosticDescriptor, LocationOf(problem.MemberPropertySymbol, compilationAnalysisContext.Compilation),
        problem.ProjectedNamedTypeSymbol.ToDisplayString(), problem.MemberPropertySymbol.Name, problem.SourceNamedTypeSymbol.Name, group, problem.Reason));
    }
  }

  private static bool TryGetOperation(INamedTypeSymbol namedTypeSymbol, INamedTypeSymbol operationAttributeNamedTypeSymbol, out OperationShape? operationShape)
  {
    operationShape = null;
    AttributeData? attributeData = namedTypeSymbol.GetAttributes()
      .FirstOrDefault(attributeData => SymbolEqualityComparer.Default.Equals(attributeData.AttributeClass, operationAttributeNamedTypeSymbol));
    if (attributeData is null) return false;

    string? name = attributeData.ConstructorArguments.Length > 0 ? attributeData.ConstructorArguments[0].Value as string : null;
    string? group = attributeData.NamedArguments.FirstOrDefault(static keyValuePair => keyValuePair.Key == "Group").Value.Value as string;
    if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(group)) return false;

    INamedTypeSymbol? kindNamedTypeSymbol = RequestInterface(namedTypeSymbol);
    bool isQuery = kindNamedTypeSymbol?.Name == "IQuery";
    ITypeSymbol? responseTypeSymbol = kindNamedTypeSymbol?.TypeArguments[0];
    if (responseTypeSymbol is INamedTypeSymbol { Name: "OneOf", TypeArguments.Length: > 0 } oneOfNamedTypeSymbol)
    {
      responseTypeSymbol = oneOfNamedTypeSymbol.TypeArguments[0];
    }

    operationShape = new OperationShape(namedTypeSymbol, name!, group!, namedTypeSymbol.ContainingType?.Name ?? namedTypeSymbol.Name, isQuery, responseTypeSymbol, HasNotAggregateReason(namedTypeSymbol));
    return true;
  }

  private static INamedTypeSymbol? RequestInterface(INamedTypeSymbol namedTypeSymbol)
  {
    INamedTypeSymbol? requestNamedTypeSymbol = null;
    foreach (INamedTypeSymbol candidateNamedTypeSymbol in namedTypeSymbol.AllInterfaces)
    {
      if (candidateNamedTypeSymbol.TypeArguments.Length != 1) continue;

      switch (candidateNamedTypeSymbol.Name)
      {
        case "IQuery":
        case "ICommand":
        case "IIdempotentCommand":
          return candidateNamedTypeSymbol;
        case "IRequest":
          requestNamedTypeSymbol ??= candidateNamedTypeSymbol;
          break;
      }
    }

    return requestNamedTypeSymbol;
  }

  private static bool TryGetSetList(OperationShape operationShape, out IPropertySymbol? listPropertySymbol, out ITypeSymbol? elementTypeSymbol)
  {
    listPropertySymbol = null;
    elementTypeSymbol = null;
    string name = operationShape.ContainerName;
    if (name.Length <= SetPrefix.Length || !name.StartsWith(SetPrefix, StringComparison.Ordinal) || !char.IsUpper(name[SetPrefix.Length]))
    {
      return false;
    }

    List<(IPropertySymbol Property, ITypeSymbol Element)> lists = [];
    foreach (IPropertySymbol propertySymbol in ContractAgreementTypes.ContractProperties(operationShape.RequestNamedTypeSymbol))
    {
      if (ContractAgreementTypes.TryGetElement(propertySymbol.Type, out ITypeSymbol propertyElementTypeSymbol))
      {
        lists.Add((propertySymbol, propertyElementTypeSymbol));
      }
    }

    if (lists.Count != 1) return false;

    (listPropertySymbol, elementTypeSymbol) = lists[0];
    return true;
  }

  private static bool IsAggregateRoot(INamedTypeSymbol namedTypeSymbol, INamedTypeSymbol aggregateRootNamedTypeSymbol) =>
    namedTypeSymbol.TypeKind == TypeKind.Class
    && !namedTypeSymbol.IsAbstract
    && namedTypeSymbol.AllInterfaces.Any(namedTypeSymbol => SymbolEqualityComparer.Default.Equals(namedTypeSymbol, aggregateRootNamedTypeSymbol));

  private static string SliceNamespace(INamedTypeSymbol rootNamedTypeSymbol)
  {
    string name = rootNamedTypeSymbol.ContainingNamespace.ToDisplayString();
    return name.EndsWith(DomainNamespaceSuffix, StringComparison.Ordinal)
      ? name.Substring(0, name.Length - DomainNamespaceSuffix.Length)
      : name;
  }

  private static bool HasNotAggregateReason(INamedTypeSymbol namedTypeSymbol) =>
    namedTypeSymbol.GetAttributes().Any(static attributeData =>
      attributeData.AttributeClass?.Name == NotAggregateAttributeName
      && attributeData.ConstructorArguments.Length == 1
      && attributeData.ConstructorArguments[0].Value is string reason
      && !string.IsNullOrWhiteSpace(reason));

  private static bool AnotherReferenceJoins(Compilation compilation, List<INamedTypeSymbol> roots, List<OperationShape> operations)
  {
    List<IAssemblySymbol> sides =
    [
      .. roots.Select(static namedTypeSymbol => namedTypeSymbol.ContainingAssembly),
      .. operations.Select(static operationShape => operationShape.RequestNamedTypeSymbol.ContainingAssembly),
    ];

    return compilation.SourceModule.ReferencedAssemblySymbols
      .Any(referenceAssemblySymbol => sides.All(assemblySymbol => Sees(referenceAssemblySymbol, assemblySymbol)));
  }

  private static bool Sees(IAssemblySymbol assemblySymbol, IAssemblySymbol targetAssemblySymbol) =>
    assemblySymbol.Identity.Name == targetAssemblySymbol.Identity.Name
    || assemblySymbol.Modules.Any(moduleSymbol => moduleSymbol.ReferencedAssemblySymbols.Any(assemblySymbol => assemblySymbol.Identity.Name == targetAssemblySymbol.Identity.Name));

  private static IEnumerable<INamedTypeSymbol> AllTypes(INamespaceSymbol namespaceSymbol)
  {
    foreach (INamedTypeSymbol namedTypeSymbol in namespaceSymbol.GetTypeMembers())
    {
      foreach (INamedTypeSymbol nestedNamedTypeSymbol in WithNested(namedTypeSymbol)) yield return nestedNamedTypeSymbol;
    }

    foreach (INamespaceSymbol childNamespaceSymbol in namespaceSymbol.GetNamespaceMembers())
    {
      foreach (INamedTypeSymbol typeNamedTypeSymbol in AllTypes(childNamespaceSymbol)) yield return typeNamedTypeSymbol;
    }
  }

  private static IEnumerable<INamedTypeSymbol> WithNested(INamedTypeSymbol namedTypeSymbol)
  {
    yield return namedTypeSymbol;
    foreach (INamedTypeSymbol nestedNamedTypeSymbol in namedTypeSymbol.GetTypeMembers())
    {
      foreach (INamedTypeSymbol innerNamedTypeSymbol in WithNested(nestedNamedTypeSymbol)) yield return innerNamedTypeSymbol;
    }
  }

  private static Location LocationOf(ISymbol symbol, Compilation compilation) =>
    symbol.Locations.FirstOrDefault(location =>
      location.IsInSource && location.SourceTree is not null && compilation.ContainsSyntaxTree(location.SourceTree))
    ?? Location.None;
}
