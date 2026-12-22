#region Purpose
// Collector for ContractsGenerator: turns one attributed partial class into a ContractTarget,
// reads [Operation] and its hint attributes, parses route templates, and merges duplicate
// targets for one type.
#endregion
#region Design
// RouteParam: Colon is required before a constraint so `{Date}` / `{LocationId}` keep their full
// identifier.
// Typed route ids (ApiRouteTemplate): a constraint that starts with an uppercase letter names a
// Guid-backed typed id (`{CredentialId:CredentialId}`). The member is that type, fully qualified
// when the name resolves at the contract class to a typed id (a value type carrying [TypedId] by
// simple name, or the generated Guid Value plus static From(Guid) when the id comes from a
// referenced assembly), else the name as written. RouteTemplate carries the `guid` constraint,
// the same text ApiRouteTemplate.ServerTemplate gives the FastEndpoints route. GetRoute formats
// the id with ToString, the Guid "D" text the typed id parses.
#endregion

namespace TimeWarp.Foundation.Contracts.Generators;

internal static partial class ContractsCollector
{
  internal const string RouteName = "ApiRoute";
  internal const string OperationPartKind = "Operation";
  private const string OperationAttributeFullName = "TimeWarp.Contracts.OperationAttribute";
  private const string DestructiveAttributeFullName = "TimeWarp.Contracts.DestructiveAttribute";
  private const string OpenWorldAttributeFullName = "TimeWarp.Contracts.OpenWorldAttribute";

  [GeneratedRegex(@"\{(\w+)(?:\s*:\s*(\w+(?:\(\d+\))?))?\}")]
  private static partial Regex RouteParam();

  internal static ImmutableArray<ContractTarget> MergeTargets(ImmutableArray<ContractTarget> routes)
  {
    Dictionary<string, ContractTarget> byHint = new(StringComparer.Ordinal);
    AppendTargets(byHint, routes);

    ImmutableArray<ContractTarget>.Builder builder = ImmutableArray.CreateBuilder<ContractTarget>(byHint.Count);
    foreach (ContractTarget contractTarget in byHint.Values.OrderBy(static contractTarget => contractTarget.HintBase, StringComparer.Ordinal))
      builder.Add(OrderParts(contractTarget));
    return builder.ToImmutable();
  }

  private static void AppendTargets(Dictionary<string, ContractTarget> byHint, ImmutableArray<ContractTarget> targets)
  {
    foreach (ContractTarget contractTarget in targets)
    {
      if (byHint.TryGetValue(contractTarget.HintBase, out ContractTarget existingContractTarget))
      {
        byHint[contractTarget.HintBase] = existingContractTarget with { Parts = existingContractTarget.Parts.AddRange(contractTarget.Parts) };
      }
      else
      {
        byHint[contractTarget.HintBase] = contractTarget;
      }
    }
  }

  private static ImmutableArray<ContractPart> DedupeKind(ImmutableArray<ContractPart> parts, string kind)
  {
    bool seen = false;
    ImmutableArray<ContractPart>.Builder builder = ImmutableArray.CreateBuilder<ContractPart>(parts.Length);
    foreach (ContractPart contractPart in parts)
    {
      if (contractPart.Kind == kind)
      {
        if (seen)
          continue;

        seen = true;
      }

      builder.Add(contractPart);
    }

    return builder.ToImmutable();
  }

  private static ContractTarget OrderParts(ContractTarget contractTarget)
  {
    ImmutableArray<ContractPart> parts = DedupeKind(contractTarget.Parts, OperationPartKind);
    if (parts.Length <= 1)
      return contractTarget with { Parts = parts };

    ImmutableArray<ContractPart> ordered = [.. parts.OrderBy(static contractPart => KindOrder(contractPart.Kind))];
    return contractTarget with { Parts = ordered };
  }

  private static int KindOrder(string kind) => kind switch
  {
    RouteName => 0,
    OperationPartKind => 1,
    _ => 2
  };

  internal static ContractTarget? Transform(GeneratorAttributeSyntaxContext generatorAttributeSyntaxContext, string kind)
  {
    if (generatorAttributeSyntaxContext.TargetSymbol is not INamedTypeSymbol namedTypeSymbol)
      return null;

    ImmutableArray<ContractPart>.Builder partsBuilder = ImmutableArray.CreateBuilder<ContractPart>();
    foreach (AttributeData attributeData in generatorAttributeSyntaxContext.Attributes)
    {
      ContractPart? contractPart = kind == RouteName
        ? BuildRoute(attributeData, name => ResolveTypedId(generatorAttributeSyntaxContext, name))
        : null;
      if (contractPart is not null)
      {
        partsBuilder.Add(contractPart.Value);
        break;
      }
    }

    if (partsBuilder.Count == 0)
      return null;

    AppendOperation(namedTypeSymbol, partsBuilder);
    return ToTarget(namedTypeSymbol, partsBuilder.ToImmutable());
  }

  private static void AppendOperation(INamedTypeSymbol namedTypeSymbol, ImmutableArray<ContractPart>.Builder partsBuilder)
  {
    AttributeData? operationAttributeData = null;
    foreach (AttributeData attributeData in namedTypeSymbol.GetAttributes())
    {
      if (!IsOperationAttribute(attributeData))
        continue;

      operationAttributeData = attributeData;
      break;
    }

    if (operationAttributeData is null)
      return;

    string? name = operationAttributeData.ConstructorArguments.Length > 0
      ? operationAttributeData.ConstructorArguments[0].Value as string
      : null;
    if (string.IsNullOrWhiteSpace(name))
      return;

    string? description = null;
    string? group = null;
    string? title = null;
    foreach (KeyValuePair<string, TypedConstant> namedKeyValuePair in operationAttributeData.NamedArguments)
    {
      if (namedKeyValuePair.Key == "Description")
      {
        description = namedKeyValuePair.Value.Value as string;
      }
      else if (namedKeyValuePair.Key == "Group")
      {
        group = namedKeyValuePair.Value.Value as string;
      }
      else if (namedKeyValuePair.Key == "Title")
      {
        title = namedKeyValuePair.Value.Value as string;
      }
    }

    if (string.IsNullOrWhiteSpace(description))
      description = null;

    if (string.IsNullOrWhiteSpace(group))
      group = null;

    if (string.IsNullOrWhiteSpace(title))
      title = null;

    bool? destructive = ReadBoolHint(namedTypeSymbol, DestructiveAttributeFullName);
    bool? openWorld = ReadBoolHint(namedTypeSymbol, OpenWorldAttributeFullName);
    partsBuilder.Add(new ContractPart(
      OperationPartKind,
      null,
      ContractsEmitter.OperationBody(name, description, group, title, destructive, openWorld)));
  }

  private static bool IsOperationAttribute(AttributeData attributeData) =>
    IsAttributeFullName(attributeData, OperationAttributeFullName);

  private static bool IsAttributeFullName(AttributeData attributeData, string fullName)
  {
    INamedTypeSymbol? namedTypeSymbol = attributeData.AttributeClass;
    if (namedTypeSymbol?.ContainingNamespace is not { IsGlobalNamespace: false } containingNamespaceSymbol)
      return false;

    return containingNamespaceSymbol.ToDisplayString() + "." + namedTypeSymbol.Name == fullName;
  }

  private static bool? ReadBoolHint(INamedTypeSymbol namedTypeSymbol, string attributeFullName)
  {
    foreach (AttributeData attributeData in namedTypeSymbol.GetAttributes())
    {
      if (!IsAttributeFullName(attributeData, attributeFullName))
        continue;

      return attributeData.ConstructorArguments.Length == 0
        || attributeData.ConstructorArguments[0].Value is not false;
    }

    return null;
  }

  private static ContractTarget? ToTarget(INamedTypeSymbol namedTypeSymbol, ImmutableArray<ContractPart> parts)
  {
    if (namedTypeSymbol.ContainingNamespace is not { IsGlobalNamespace: false } containingNamespaceSymbol)
      return null;

    string ns = containingNamespaceSymbol.ToDisplayString();
    List<string> containers = [];
    for (INamedTypeSymbol? containerNamedTypeSymbol = namedTypeSymbol.ContainingType; containerNamedTypeSymbol is not null; containerNamedTypeSymbol = containerNamedTypeSymbol.ContainingType)
      containers.Insert(0, containerNamedTypeSymbol.Name);

    string className = namedTypeSymbol.Name;
    ImmutableArray<string> containerArray = [.. containers];
    string hint = ns + "." + string.Join(".", containerArray.Add(className));
    return new ContractTarget(ns, containerArray, className, hint, parts);
  }

  private static ContractPart? BuildRoute(AttributeData attributeData, Func<string, string?> resolveTypedId)
  {
    if (attributeData.ConstructorArguments.Length < 2)
      return null;

    string? route = attributeData.ConstructorArguments[0].Value as string;
    string? verb = ResolveVerbName(attributeData.ConstructorArguments[1]);
    if (route is null || verb is null)
      return null;

    var urlSegments = new List<string>();
    var formatParts = new List<string>();
    var parameters = new List<(string Type, string Name)>();

    foreach (string segment in route.Split('/'))
    {
      Match match = RouteParam().Match(segment);
      if (!match.Success)
      {
        urlSegments.Add(segment);
        formatParts.Add(segment);
        continue;
      }

      string paramName = match.Groups[1].Value;
      string constraint = match.Groups[2].Success ? match.Groups[2].Value : "string";
      bool typedId = ApiRouteTemplate.IsTypedIdConstraint(constraint);
      string lower = typedId ? ApiRouteTemplate.TypedIdRouteConstraint : constraint.ToLowerInvariant();
      string format = lower == "datetime" ? ":yyyy-MM-dd" : string.Empty;
      string csType = typedId ? resolveTypedId(constraint) ?? constraint : MapConstraintToClrType(constraint);

      formatParts.Add("{" + paramName + format + "}");
      parameters.Add((csType, paramName));
      urlSegments.Add(lower != "string" ? "{" + paramName + ":" + lower + "}" : "{" + paramName + "}");
    }

    string routeConst = string.Join("/", urlSegments);
    string formatString = string.Join("/", formatParts);

    return new ContractPart(RouteName, null, ContractsEmitter.RouteBody(routeConst, verb, formatString, parameters));
  }

  private static string? ResolveTypedId(GeneratorAttributeSyntaxContext generatorAttributeSyntaxContext, string typeName)
  {
    ImmutableArray<ISymbol> symbols = generatorAttributeSyntaxContext.SemanticModel.LookupNamespacesAndTypes(
      generatorAttributeSyntaxContext.TargetNode.SpanStart,
      container: null,
      name: typeName);
    foreach (ISymbol symbol in symbols)
    {
      if (symbol is INamedTypeSymbol namedTypeSymbol && IsTypedId(namedTypeSymbol))
        return namedTypeSymbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
    }

    return null;
  }

  private static bool IsTypedId(INamedTypeSymbol namedTypeSymbol)
  {
    if (!namedTypeSymbol.IsValueType)
      return false;

    if (namedTypeSymbol.GetAttributes().Any(static attributeData => attributeData.AttributeClass?.Name is "TypedIdAttribute" or "TypedId"))
      return true;

    bool guidValue = namedTypeSymbol.GetMembers("Value").OfType<IPropertySymbol>().Any(static propertySymbol => IsGuid(propertySymbol.Type));
    bool from = namedTypeSymbol.GetMembers("From").OfType<IMethodSymbol>()
      .Any(static methodSymbol => methodSymbol.IsStatic && methodSymbol.Parameters.Length == 1 && IsGuid(methodSymbol.Parameters[0].Type));
    return guidValue && from;
  }

  private static bool IsGuid(ITypeSymbol typeSymbol) =>
    typeSymbol.Name == "Guid" && typeSymbol.ContainingNamespace?.ToDisplayString() == "System";

  private static string? ResolveVerbName(TypedConstant verbArgumentTypedConstant)
  {
    if (verbArgumentTypedConstant.Type is INamedTypeSymbol { TypeKind: TypeKind.Enum } enumNamedTypeSymbol)
    {
      IFieldSymbol? fieldSymbol = enumNamedTypeSymbol.GetMembers().OfType<IFieldSymbol>()
        .FirstOrDefault(fieldSymbol => fieldSymbol.HasConstantValue && Equals(fieldSymbol.ConstantValue, verbArgumentTypedConstant.Value));
      if (fieldSymbol is not null)
        return fieldSymbol.Name;
    }

    return verbArgumentTypedConstant.Value?.ToString();
  }

  private static string MapConstraintToClrType(string constraint)
  {
    if (string.IsNullOrEmpty(constraint))
      return "string";

    string lower = constraint.ToLowerInvariant();
    if (lower == "guid")
      return "global::System.Guid";
    if (lower == "datetime")
      return "global::System.DateTime";
    if (lower is "string" or "alpha" or "required"
      || lower.StartsWith("minlength", System.StringComparison.Ordinal)
      || lower.StartsWith("maxlength", System.StringComparison.Ordinal)
      || lower.StartsWith("length", System.StringComparison.Ordinal)
      || lower.StartsWith("range", System.StringComparison.Ordinal)
      || lower.StartsWith("regex", System.StringComparison.Ordinal))
    {
      return "string";
    }

    if (lower.StartsWith("min", System.StringComparison.Ordinal) || lower.StartsWith("max", System.StringComparison.Ordinal))
      return "int";

    return constraint;
  }
}
