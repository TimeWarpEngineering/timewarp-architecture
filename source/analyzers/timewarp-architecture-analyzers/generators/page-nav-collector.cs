#region Purpose
// Reads typed [Nav(NavGroup.X, Order = n)] attributes on a [Page] class and validates per-page
// and cross-page navigation placement rules (TWE016–TWE020).
#endregion

#region Design
// Extracted from PageCollector to keep route collection and typed menu-placement collection in
// separate cohesive types. NavAttribute, NavGroupInAttribute, and NavPlacement live in
// TimeWarp.Architecture.Attributes, so Roslyn binds the enum member and its [NavGroupIn]
// attribute semantically. Placement member names are validated and read directly from the
// [NavGroupIn] constructor argument's NavPlacement enum symbol (never hardcoded numeric ranges),
// so new NavPlacement members such as Footer work without generator changes. Group declaration
// order is read from the enum's field declaration order.
// IsNavAttribute: Unbound (for example when the attribute assembly is absent) still matches by
// simple name so syntax diagnostics remain clear rather than silently disappearing.
#endregion

namespace TimeWarp.Architecture.Analyzers;

internal static class PageNavCollector
{
  private const string NavAttributeName = "Nav";
  private const string NavAttributeMetadataName = "TimeWarp.Architecture.Attributes.NavAttribute";
  private const string NavGroupInMetadataName = "TimeWarp.Architecture.Attributes.NavGroupInAttribute";

  internal static (ImmutableArray<PageNavModel> Placements, ImmutableArray<PageDiagnostic> Diagnostics) ReadNavAttributes
  (
    AttributeSyntax[] allAttributes,
    SemanticModel semanticModel,
    string className,
    string primaryRoute,
    bool hasParameterizedPrimaryRoute,
    bool navigable
  )
  {
    AttributeSyntax[] navAttributes =
    [
      .. allAttributes.Where(attributeSyntax => IsNavAttribute(attributeSyntax, semanticModel)),
    ];

    if (navAttributes.Length == 0)
    {
      return ([], []);
    }

    List<PageDiagnostic> diagnostics = [];

    if (hasParameterizedPrimaryRoute)
    {
      foreach (AttributeSyntax navAttrAttributeSyntax in navAttributes)
      {
        diagnostics.Add(PageDiagnostic.From(
          DiagnosticDescriptors.PageNavParameterizedRouteDiagnosticDescriptor, navAttrAttributeSyntax, className, primaryRoute));
      }

      return ([], [.. diagnostics]);
    }

    if (!navigable)
    {
      foreach (AttributeSyntax attributeSyntax in navAttributes)
      {
        diagnostics.Add(PageDiagnostic.From(
          DiagnosticDescriptors.PageNavRequiresNavigableDiagnosticDescriptor, attributeSyntax, className));
      }

      return ([], [.. diagnostics]);
    }

    List<PageNavModel> placements = [];
    HashSet<(string GroupType, string GroupName)> seenGroups = [];

    foreach (AttributeSyntax otherNavAttrAttributeSyntax in navAttributes)
    {
      if (otherNavAttrAttributeSyntax.ArgumentList?.Arguments.Any() != true)
      {
        diagnostics.Add(PageDiagnostic.From(
          DiagnosticDescriptors.PageNavInvalidDeclarationDiagnosticDescriptor, otherNavAttrAttributeSyntax, className, "is missing its group argument"));
        continue;
      }

      AttributeArgumentSyntax? groupArgAttributeArgumentSyntax = null;
      AttributeArgumentSyntax? orderArgAttributeArgumentSyntax = null;

      foreach (AttributeArgumentSyntax attributeArgumentSyntax in otherNavAttrAttributeSyntax.ArgumentList.Arguments)
      {
        string? argName = attributeArgumentSyntax.NameEquals?.Name.Identifier.Text;
        if (argName == "Order")
        {
          orderArgAttributeArgumentSyntax = attributeArgumentSyntax;
        }
        else if (argName is null && groupArgAttributeArgumentSyntax is null)
        {
          groupArgAttributeArgumentSyntax = attributeArgumentSyntax;
        }
      }

      if (groupArgAttributeArgumentSyntax is null)
      {
        diagnostics.Add(PageDiagnostic.From(
          DiagnosticDescriptors.PageNavInvalidDeclarationDiagnosticDescriptor, otherNavAttrAttributeSyntax, className, "is missing its group argument"));
        continue;
      }

      ISymbol? groupSymbol = semanticModel.GetSymbolInfo(groupArgAttributeArgumentSyntax.Expression).Symbol;
      if (groupSymbol is not IFieldSymbol { HasConstantValue: true, ContainingType.TypeKind: TypeKind.Enum } groupFieldSymbol)
      {
        diagnostics.Add(PageDiagnostic.From(
          DiagnosticDescriptors.PageNavInvalidDeclarationDiagnosticDescriptor, groupArgAttributeArgumentSyntax.Expression, className,
          $"has invalid group '{groupArgAttributeArgumentSyntax.Expression}' (must be an enum member)"));
        continue;
      }

      AttributeData? groupInAttrAttributeData = groupFieldSymbol.GetAttributes().FirstOrDefault(static attributeData =>
        attributeData.AttributeClass?.ToDisplayString() == NavGroupInMetadataName);
      if (groupInAttrAttributeData is null || groupInAttrAttributeData.ConstructorArguments.Length == 0)
      {
        diagnostics.Add(PageDiagnostic.From(
          DiagnosticDescriptors.PageNavInvalidDeclarationDiagnosticDescriptor, groupArgAttributeArgumentSyntax.Expression, className,
          $"references '{groupFieldSymbol.ContainingType.Name}.{groupFieldSymbol.Name}', which is missing [NavGroupIn(NavPlacement.…)]"));
        continue;
      }

      TypedConstant placementArgTypedConstant = groupInAttrAttributeData.ConstructorArguments[0];
      if (placementArgTypedConstant.Type is not INamedTypeSymbol { TypeKind: TypeKind.Enum } placementEnumNamedTypeSymbol
        || placementArgTypedConstant.Value is not int placementValue)
      {
        diagnostics.Add(PageDiagnostic.From(
          DiagnosticDescriptors.PageNavInvalidDeclarationDiagnosticDescriptor, groupArgAttributeArgumentSyntax.Expression, className,
          $"references '{groupFieldSymbol.ContainingType.Name}.{groupFieldSymbol.Name}', which is missing [NavGroupIn(NavPlacement.…)]"));
        continue;
      }

      IFieldSymbol? placementMemberFieldSymbol = placementEnumNamedTypeSymbol.GetMembers()
        .OfType<IFieldSymbol>()
        .FirstOrDefault(fieldSymbol => fieldSymbol.HasConstantValue && fieldSymbol.ConstantValue is int value && value == placementValue);
      if (placementMemberFieldSymbol is null)
      {
        diagnostics.Add(PageDiagnostic.From(
          DiagnosticDescriptors.PageNavInvalidDeclarationDiagnosticDescriptor, groupArgAttributeArgumentSyntax.Expression, className,
          $"references '{groupFieldSymbol.ContainingType.Name}.{groupFieldSymbol.Name}' with undefined {placementEnumNamedTypeSymbol.Name} value {placementValue.ToString(CultureInfo.InvariantCulture)}"));
        continue;
      }

      string groupTitle = groupFieldSymbol.Name;
      foreach (KeyValuePair<string, TypedConstant> namedKeyValuePair in groupInAttrAttributeData.NamedArguments)
      {
        if (namedKeyValuePair.Key == "Title" && namedKeyValuePair.Value.Value is string explicitTitle)
        {
          groupTitle = explicitTitle;
        }
      }

      int order = 0;
      if (orderArgAttributeArgumentSyntax is not null)
      {
        Optional<object?> constantOptional = semanticModel.GetConstantValue(orderArgAttributeArgumentSyntax.Expression);
        if (constantOptional is { HasValue: true, Value: int parsedOrder })
        {
          order = parsedOrder;
        }
        else
        {
          diagnostics.Add(PageDiagnostic.From(
            DiagnosticDescriptors.PageNavInvalidDeclarationDiagnosticDescriptor, orderArgAttributeArgumentSyntax.Expression, className,
            $"has non-constant Order '{orderArgAttributeArgumentSyntax.Expression}'"));
          continue;
        }
      }

      string groupTypeFullName = groupFieldSymbol.ContainingType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
      if (!seenGroups.Add((groupTypeFullName, groupFieldSymbol.Name)))
      {
        diagnostics.Add(PageDiagnostic.From(
          DiagnosticDescriptors.PageNavDuplicateGroupDiagnosticDescriptor, otherNavAttrAttributeSyntax, className, groupFieldSymbol.Name));
        continue;
      }

      int groupOrder = GetEnumDeclarationOrder(groupFieldSymbol);
      FileLinePositionSpan fileLinePositionSpan = otherNavAttrAttributeSyntax.GetLocation().GetLineSpan();
      placements.Add(new PageNavModel(
        groupTypeFullName,
        groupFieldSymbol.Name,
        groupTitle,
        groupOrder,
        placementMemberFieldSymbol.Name,
        order,
        fileLinePositionSpan.Path,
        otherNavAttrAttributeSyntax.Span,
        fileLinePositionSpan.Span));
    }

    return ([.. placements], [.. diagnostics]);
  }

  internal static ImmutableArray<PageDiagnostic> FindDuplicateNavOrders(ImmutableArray<PageModel> pages)
  {
    Dictionary<(string GroupType, string GroupName, int Order), List<(PageModel Page, PageNavModel Nav)>> buckets = [];
    foreach (PageModel pageModel in pages)
    {
      if (!pageModel.Errors.IsEmpty || !pageModel.Navigable)
      {
        continue;
      }

      foreach (PageNavModel pageNavModel in pageModel.NavPlacements)
      {
        (string, string, int) key = (pageNavModel.GroupTypeFullName, pageNavModel.GroupName, pageNavModel.Order);
        if (!buckets.TryGetValue(key, out List<(PageModel Page, PageNavModel Nav)>? list))
        {
          list = [];
          buckets[key] = list;
        }

        list.Add((pageModel, pageNavModel));
      }
    }

    List<PageDiagnostic> diagnostics = [];
    foreach (List<(PageModel Page, PageNavModel Nav)> bucket in buckets.Values)
    {
      if (bucket.Count <= 1)
      {
        continue;
      }

      List<(PageModel Page, PageNavModel Nav)> ordered =
      [
        .. bucket
          .OrderBy(static item => item.Page.HintName, StringComparer.Ordinal)
          .ThenBy(static item => item.Nav.FilePath, StringComparer.Ordinal)
          .ThenBy(static item => item.Nav.TextSpan.Start),
      ];

      for (int index = 0; index < ordered.Count; index++)
      {
        (PageModel pagePageModel, PageNavModel navPageNavModel) = ordered[index];
        string others = string.Join
        (
          ", ",
          ordered
            .Where((_, otherIndex) => otherIndex != index)
            .Select(static other => other.Page.ClassName)
        );
        diagnostics.Add
        (
          new PageDiagnostic
          (
            DiagnosticDescriptors.PageNavDuplicateOrderDiagnosticDescriptor,
            navPageNavModel.FilePath,
            navPageNavModel.TextSpan,
            navPageNavModel.LinePositionSpan,
            pagePageModel.ClassName,
            navPageNavModel.Order.ToString(CultureInfo.InvariantCulture),
            navPageNavModel.GroupName,
            others
          )
        );
      }
    }

    return [.. diagnostics];
  }

  private static bool IsNavAttribute(AttributeSyntax attributeSyntax, SemanticModel semanticModel)
  {
    if (PageCollector.StripAttribute(attributeSyntax.Name.ToString()) != NavAttributeName)
    {
      return false;
    }

    SymbolInfo symbolInfo = semanticModel.GetSymbolInfo(attributeSyntax);
    if (symbolInfo.Symbol is IMethodSymbol ctorMethodSymbol)
    {
      return ctorMethodSymbol.ContainingType.ToDisplayString() == NavAttributeMetadataName;
    }

    if (symbolInfo.CandidateSymbols.Length > 0)
    {
      return symbolInfo.CandidateSymbols.OfType<IMethodSymbol>()
        .Any(static methodSymbol => methodSymbol.ContainingType.ToDisplayString() == NavAttributeMetadataName);
    }

    return true;
  }

  private static int GetEnumDeclarationOrder(IFieldSymbol targetFieldSymbol)
  {
    List<IFieldSymbol> fields =
    [
      .. targetFieldSymbol.ContainingType.GetMembers()
        .OfType<IFieldSymbol>()
        .Where(static fieldSymbol => fieldSymbol.HasConstantValue),
    ];

    if (fields.All(static fieldSymbol => fieldSymbol.DeclaringSyntaxReferences.Length > 0))
    {
      fields.Sort(static (leftFieldSymbol, rightFieldSymbol) =>
      {
        SyntaxReference leftRefSyntaxReference = leftFieldSymbol.DeclaringSyntaxReferences[0];
        SyntaxReference rightRefSyntaxReference = rightFieldSymbol.DeclaringSyntaxReferences[0];
        int treeCompare = StringComparer.Ordinal.Compare(leftRefSyntaxReference.SyntaxTree.FilePath, rightRefSyntaxReference.SyntaxTree.FilePath);
        return treeCompare != 0 ? treeCompare : leftRefSyntaxReference.Span.Start.CompareTo(rightRefSyntaxReference.Span.Start);
      });
    }

    for (int index = 0; index < fields.Count; index++)
    {
      if (SymbolEqualityComparer.Default.Equals(fields[index], targetFieldSymbol))
      {
        return index;
      }
    }

    return fields.Count;
  }
}
