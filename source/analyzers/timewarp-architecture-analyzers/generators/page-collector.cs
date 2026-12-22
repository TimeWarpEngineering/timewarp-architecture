#region Purpose
// Collector for PageSourceGenerator: reads one [Page] class declaration (syntax plus semantic
// model) into a location-free PageModel, including TWE005/009/010/011 judgments and delegating
// [Nav] placements to PageNavCollector.
#endregion

#region Design
// [Page] routing, Policy, and Navigable key off attribute syntax (see PageSourceGenerator Design).
// Typed [Nav(group, Order = n)] collection and cross-page Order validation live in PageNavCollector.
// RouteParam: {name:type}? — page route tokens carry real C# type names (Guid, int, …), used
// directly. An untyped token ({name}) is a string; the previous greedy pattern split its name
// instead.
// GetPage: Primary route: first positional argument (or named RouteTemplate) — string literal only.
// GetPage: Additional routes: every further positional argument (params string[]).
// GetPage: Agreement is checked against every token seen so far, so two aliases cannot give one
// alias-only token different types (the [Parameter] property has exactly one).
// GetPage: Tokens only an additional route declares still need a [Parameter] for Blazor to bind.
// GetPage: A hand-written [Route] on the same declaration that repeats a [Page] route is the same
// ambiguous-route bug; distinct hand-written aliases stay legal.
// GetPage: Navigable judges the primary route only; parameterized additional routes are plain
// aliases.
#endregion

namespace TimeWarp.Architecture.Analyzers;

internal static partial class PageCollector
{
  private const string AttributeName = "Page";

  [GeneratedRegex(@"\{(\w+)\s*(?::\s*(\w+))?\}")]
  private static partial Regex RouteParam();

  internal static PageModel? GetPage(ClassDeclarationSyntax clsClassDeclarationSyntax, SemanticModel semanticModel)
  {
    AttributeSyntax[] allAttributes =
    [
      .. clsClassDeclarationSyntax.AttributeLists.SelectMany(static attributeListSyntax => attributeListSyntax.Attributes),
    ];

    AttributeSyntax[] pageAttributes =
    [
      .. allAttributes.Where(static attributeSyntax => StripAttribute(attributeSyntax.Name.ToString()) == AttributeName),
    ];

    AttributeSyntax? attributeSyntax = pageAttributes.FirstOrDefault();
    if (attributeSyntax?.ArgumentList is null) return null;

    string className = clsClassDeclarationSyntax.Identifier.Text;
    string? route = null;
    List<(string Route, SyntaxNode Node)> additionalRoutes = [];
    List<PageDiagnostic> errors = [];
    string? policyExpression = null;
    bool policyArgumentPresent = false;
    bool navigableRequested = false;
    ExpressionSyntax? invalidNavigableExpressionSyntax = null;
    string description = "";
    List<string> agentActions = [];

    foreach (AttributeArgumentSyntax attributeArgumentSyntax in attributeSyntax.ArgumentList.Arguments)
    {
      string? argName = attributeArgumentSyntax.NameEquals?.Name.Identifier.Text;

      if (argName == "Policy")
      {
        policyArgumentPresent = true;
        if (TryGetConstPolicyExpression(attributeArgumentSyntax.Expression, out string expression))
          policyExpression = expression;
        else
          errors.Add(PageDiagnostic.From(DiagnosticDescriptors.PageInvalidPolicyDiagnosticDescriptor, attributeArgumentSyntax.Expression));

        continue;
      }

      if (argName == "Navigable")
      {
        if (attributeArgumentSyntax.Expression.IsKind(SyntaxKind.TrueLiteralExpression)) navigableRequested = true;
        else if (!attributeArgumentSyntax.Expression.IsKind(SyntaxKind.FalseLiteralExpression)) invalidNavigableExpressionSyntax = attributeArgumentSyntax.Expression;
        continue;
      }

      if (argName == "Description")
      {
        if (semanticModel.GetConstantValue(attributeArgumentSyntax.Expression) is { HasValue: true, Value: string text })
          description = text;
        continue;
      }

      if (argName == "AgentActions")
      {
        foreach (TypeOfExpressionSyntax typeOfExpressionSyntax in attributeArgumentSyntax.Expression.DescendantNodesAndSelf().OfType<TypeOfExpressionSyntax>())
        {
          ITypeSymbol? typeSymbol = semanticModel.GetTypeInfo(typeOfExpressionSyntax.Type).Type;
          agentActions.Add(typeSymbol is null or IErrorTypeSymbol
            ? typeOfExpressionSyntax.Type.WithoutTrivia().ToString()
            : typeSymbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat));
        }

        continue;
      }

      string? literal = attributeArgumentSyntax.Expression is LiteralExpressionSyntax literalExpressionSyntax && literalExpressionSyntax.Token.Value is string value ? value : null;

      if (route is null && (argName is null || argName == "RouteTemplate"))
      {
        if (literal is null) return null;
        route = literal;
        continue;
      }

      if (argName is null)
      {
        if (literal is null)
        {
          errors.Add(PageDiagnostic.From(
            DiagnosticDescriptors.PageConflictingRouteDeclarationDiagnosticDescriptor, attributeArgumentSyntax.Expression, className,
            $"has a non-literal additional route '{attributeArgumentSyntax.Expression}' (additional routes must be string literals)"));
        }
        else
        {
          additionalRoutes.Add((literal, attributeArgumentSyntax.Expression));
        }
      }
    }

    if (route is null) return null;

    foreach (AttributeSyntax extraAttributeSyntax in pageAttributes.Skip(1))
    {
      errors.Add(PageDiagnostic.From(
        DiagnosticDescriptors.PageConflictingRouteDeclarationDiagnosticDescriptor, extraAttributeSyntax, className,
        "is declared more than once (pass additional routes as further arguments of the one [Page]: [Page(\"/primary\", \"/alias\")])"));
    }

    string? ns = null;
    for (SyntaxNode? syntaxNode = clsClassDeclarationSyntax.Parent; syntaxNode is not null; syntaxNode = syntaxNode.Parent)
    {
      if (syntaxNode is BaseNamespaceDeclarationSyntax baseNamespaceDeclarationSyntax) { ns = baseNamespaceDeclarationSyntax.Name.ToString(); break; }
    }

    if (ns is null && errors.Count == 0) return null;

    PageParsedRoute primaryPageParsedRoute = ParseRoute(route, knownParameters: null, out _);
    Dictionary<string, string> seen = new(StringComparer.Ordinal) { [primaryPageParsedRoute.ShapeKey] = route };
    List<string> additionalAttributes = [];
    List<(string Type, string Name)> parameters = [.. primaryPageParsedRoute.Parameters];

    foreach ((string additional, SyntaxNode nodeSyntaxNode) in additionalRoutes)
    {
      PageParsedRoute pageParsedRoute = ParseRoute(additional, parameters, out string? conflict);
      if (conflict is not null)
      {
        errors.Add(PageDiagnostic.From(DiagnosticDescriptors.PageConflictingRouteDeclarationDiagnosticDescriptor, nodeSyntaxNode, className, conflict));
        continue;
      }

      if (seen.ContainsKey(pageParsedRoute.ShapeKey))
      {
        errors.Add(PageDiagnostic.From(DiagnosticDescriptors.PageDuplicateRouteDiagnosticDescriptor, nodeSyntaxNode, className, additional));
        continue;
      }

      seen[pageParsedRoute.ShapeKey] = additional;
      additionalAttributes.Add(pageParsedRoute.RouteAttribute);

      foreach ((string Type, string Name) p in pageParsedRoute.Parameters)
      {
        if (!parameters.Any(existing => string.Equals(existing.Name, p.Name, StringComparison.OrdinalIgnoreCase)))
          parameters.Add(p);
      }
    }

    foreach (AttributeSyntax routeAttrAttributeSyntax in allAttributes.Where(static attributeSyntax => StripAttribute(attributeSyntax.Name.ToString()) == "Route"))
    {
      if (routeAttrAttributeSyntax.ArgumentList?.Arguments.FirstOrDefault()?.Expression is LiteralExpressionSyntax { Token.Value: string handWritten }
        && seen.ContainsKey(ParseRoute(handWritten, primaryPageParsedRoute.Parameters, out _).ShapeKey))
      {
        errors.Add(PageDiagnostic.From(DiagnosticDescriptors.PageDuplicateRouteDiagnosticDescriptor, routeAttrAttributeSyntax, className, handWritten));
      }
    }

    if (errors.Count > 0 || ns is null) return PageModel.Failed(clsClassDeclarationSyntax, route, errors);

    string signature = string.Join(", ", primaryPageParsedRoute.Parameters.Select(static p => p.Type + " " + p.Name));
    string hint = ns + "." + className;
    string policy = policyArgumentPresent
      ? policyExpression!
      : "Policies.Anonymous";

    PageDiagnostic? navigablePageDiagnostic = null;
    if (invalidNavigableExpressionSyntax is not null)
    {
      navigablePageDiagnostic = PageDiagnostic.From(
        DiagnosticDescriptors.PageInvalidNavigableDiagnosticDescriptor, invalidNavigableExpressionSyntax, className, "must be the literal true or false");
    }
    else if (navigableRequested && primaryPageParsedRoute.Parameters.Count > 0)
    {
      navigablePageDiagnostic = PageDiagnostic.From(
        DiagnosticDescriptors.PageInvalidNavigableDiagnosticDescriptor, attributeSyntax, className, $"requires a static route, but '{route}' has parameters");
    }

    bool navigable = navigableRequested && navigablePageDiagnostic is null;

    (ImmutableArray<PageNavModel> navPlacements, ImmutableArray<PageDiagnostic> navDiagnostics) =
      PageNavCollector.ReadNavAttributes(allAttributes, semanticModel, className, route, primaryPageParsedRoute.Parameters.Count > 0, navigable);

    return new PageModel(
      ns, className, hint, primaryPageParsedRoute.RouteAttribute, [.. additionalAttributes], signature, primaryPageParsedRoute.Format, [.. parameters], policy,
      Errors: [], RouteTemplate: route, Navigable: navigable, NavigablePageDiagnostic: navigablePageDiagnostic,
      Description: description, RouteTemplates: [route, .. additionalRoutes.Select(static r => r.Route)],
      NavPlacements: navPlacements, NavDiagnostics: navDiagnostics, AgentActions: [.. agentActions]);
  }

  private static PageParsedRoute ParseRoute(string route, List<(string Type, string Name)>? knownParameters, out string? conflict)
  {
    conflict = null;
    PageParsedRoute resultPageParsedRoute = new();
    List<string> urlSegments = [];
    List<string> formatParts = [];
    List<string> keyParts = [];

    foreach (string segment in route.Split('/'))
    {
      Match mMatch = RouteParam().Match(segment);
      if (!mMatch.Success)
      {
        urlSegments.Add(segment);
        formatParts.Add(segment);
        keyParts.Add(segment.ToLowerInvariant());
        continue;
      }

      string name = mMatch.Groups[1].Value;
      string? declared = mMatch.Groups[2].Success ? mMatch.Groups[2].Value : null;
      string type = declared ?? "string";

      if (knownParameters is not null)
      {
        (string Type, string Name) match = knownParameters
          .FirstOrDefault(p => string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase));
        if (match.Name is not null)
        {
          if (declared is not null && !string.Equals(declared, match.Type, StringComparison.OrdinalIgnoreCase))
            conflict ??= $"route '{route}' declares token '{name}' as {declared} but an earlier route declares it as {match.Type}";
          name = match.Name;
          type = match.Type;
        }
      }

      string lower = type.ToLowerInvariant();
      string fmt = lower == "datetime" ? ":yyyy-MM-dd" : string.Empty;

      formatParts.Add("{" + name + fmt + "}");
      resultPageParsedRoute.Parameters.Add((type, name));
      urlSegments.Add(lower != "string" ? "{" + name + ":" + lower + "}" : "{" + name + "}");
      keyParts.Add("{" + (lower != "string" ? lower : "") + "}");
    }

    resultPageParsedRoute.RouteAttribute = string.Join("/", urlSegments);
    resultPageParsedRoute.Format = string.Join("/", formatParts);
    resultPageParsedRoute.ShapeKey = string.Join("/", keyParts).TrimEnd('/');
    return resultPageParsedRoute;
  }

  private static bool TryGetConstPolicyExpression(ExpressionSyntax expressionSyntax, out string expressionText)
  {
    expressionText = "";

    if (IsNameOfExpression(expressionSyntax))
      return false;

    if (expressionSyntax is LiteralExpressionSyntax)
      return false;

    if (expressionSyntax is MemberAccessExpressionSyntax or IdentifierNameSyntax)
    {
      expressionText = expressionSyntax.WithoutTrivia().ToString();
      return expressionText.Length > 0;
    }

    return false;
  }

  private static bool IsNameOfExpression(ExpressionSyntax expressionSyntax)
  {
    if (expressionSyntax is not InvocationExpressionSyntax invocationExpressionSyntax)
      return false;

    return invocationExpressionSyntax.Expression switch
    {
      IdentifierNameSyntax identifierNameSyntax => identifierNameSyntax.Identifier.Text == "nameof",
      MemberAccessExpressionSyntax memberAccessExpressionSyntax => memberAccessExpressionSyntax.Name.Identifier.Text == "nameof",
      _ => false
    };
  }

  internal static string StripAttribute(string name)
  {
    int dot = name.LastIndexOf('.', StringComparison.Ordinal);
    if (dot >= 0) name = name.Substring(dot + 1);
    return name.EndsWith("Attribute", System.StringComparison.Ordinal) ? name.Substring(0, name.Length - "Attribute".Length) : name;
  }
}
