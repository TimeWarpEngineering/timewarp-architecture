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
#endregion

namespace TimeWarp.Architecture.Analyzers;

using System;
using System.Collections.Generic;
using System.Globalization;

/// <summary>Collects [Nav] placements from [Page] classes and checks cross-page Order conflicts.</summary>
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
      .. allAttributes.Where(a => IsNavAttribute(a, semanticModel)),
    ];

    if (navAttributes.Length == 0)
    {
      return ([], []);
    }

    List<PageDiagnostic> diagnostics = [];

    if (hasParameterizedPrimaryRoute)
    {
      foreach (AttributeSyntax navAttr in navAttributes)
      {
        diagnostics.Add(PageDiagnostic.From(
          DiagnosticDescriptors.PageNavParameterizedRoute, navAttr, className, primaryRoute));
      }

      return ([], [.. diagnostics]);
    }

    if (!navigable)
    {
      foreach (AttributeSyntax navAttr in navAttributes)
      {
        diagnostics.Add(PageDiagnostic.From(
          DiagnosticDescriptors.PageNavRequiresNavigable, navAttr, className));
      }

      return ([], [.. diagnostics]);
    }

    List<PageNavModel> placements = [];
    HashSet<(string GroupType, string GroupName)> seenGroups = [];

    foreach (AttributeSyntax navAttr in navAttributes)
    {
      if (navAttr.ArgumentList?.Arguments.Any() != true)
      {
        diagnostics.Add(PageDiagnostic.From(
          DiagnosticDescriptors.PageNavInvalidDeclaration, navAttr, className, "is missing its group argument"));
        continue;
      }

      AttributeArgumentSyntax? groupArg = null;
      AttributeArgumentSyntax? orderArg = null;

      foreach (AttributeArgumentSyntax arg in navAttr.ArgumentList.Arguments)
      {
        string? argName = arg.NameEquals?.Name.Identifier.Text;
        if (argName == "Order")
        {
          orderArg = arg;
        }
        else if (argName is null && groupArg is null)
        {
          groupArg = arg;
        }
      }

      if (groupArg is null)
      {
        diagnostics.Add(PageDiagnostic.From(
          DiagnosticDescriptors.PageNavInvalidDeclaration, navAttr, className, "is missing its group argument"));
        continue;
      }

      ISymbol? groupSymbol = semanticModel.GetSymbolInfo(groupArg.Expression).Symbol;
      if (groupSymbol is not IFieldSymbol { HasConstantValue: true, ContainingType.TypeKind: TypeKind.Enum } groupField)
      {
        diagnostics.Add(PageDiagnostic.From(
          DiagnosticDescriptors.PageNavInvalidDeclaration, groupArg.Expression, className,
          $"has invalid group '{groupArg.Expression}' (must be an enum member)"));
        continue;
      }

      AttributeData? groupInAttr = groupField.GetAttributes().FirstOrDefault(static a =>
        a.AttributeClass?.ToDisplayString() == NavGroupInMetadataName);
      if (groupInAttr is null || groupInAttr.ConstructorArguments.Length == 0)
      {
        diagnostics.Add(PageDiagnostic.From(
          DiagnosticDescriptors.PageNavInvalidDeclaration, groupArg.Expression, className,
          $"references '{groupField.ContainingType.Name}.{groupField.Name}', which is missing [NavGroupIn(NavPlacement.…)]"));
        continue;
      }

      TypedConstant placementArg = groupInAttr.ConstructorArguments[0];
      if (placementArg.Type is not INamedTypeSymbol { TypeKind: TypeKind.Enum } placementEnumType
        || placementArg.Value is not int placementValue)
      {
        diagnostics.Add(PageDiagnostic.From(
          DiagnosticDescriptors.PageNavInvalidDeclaration, groupArg.Expression, className,
          $"references '{groupField.ContainingType.Name}.{groupField.Name}', which is missing [NavGroupIn(NavPlacement.…)]"));
        continue;
      }

      IFieldSymbol? placementMember = placementEnumType.GetMembers()
        .OfType<IFieldSymbol>()
        .FirstOrDefault(field => field.HasConstantValue && field.ConstantValue is int value && value == placementValue);
      if (placementMember is null)
      {
        diagnostics.Add(PageDiagnostic.From(
          DiagnosticDescriptors.PageNavInvalidDeclaration, groupArg.Expression, className,
          $"references '{groupField.ContainingType.Name}.{groupField.Name}' with undefined {placementEnumType.Name} value {placementValue.ToString(CultureInfo.InvariantCulture)}"));
        continue;
      }

      string groupTitle = groupField.Name;
      foreach (KeyValuePair<string, TypedConstant> named in groupInAttr.NamedArguments)
      {
        if (named.Key == "Title" && named.Value.Value is string explicitTitle)
        {
          groupTitle = explicitTitle;
        }
      }

      int order = 0;
      if (orderArg is not null)
      {
        Optional<object?> constant = semanticModel.GetConstantValue(orderArg.Expression);
        if (constant is { HasValue: true, Value: int parsedOrder })
        {
          order = parsedOrder;
        }
        else
        {
          diagnostics.Add(PageDiagnostic.From(
            DiagnosticDescriptors.PageNavInvalidDeclaration, orderArg.Expression, className,
            $"has non-constant Order '{orderArg.Expression}'"));
          continue;
        }
      }

      string groupTypeFullName = groupField.ContainingType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
      if (!seenGroups.Add((groupTypeFullName, groupField.Name)))
      {
        diagnostics.Add(PageDiagnostic.From(
          DiagnosticDescriptors.PageNavDuplicateGroup, navAttr, className, groupField.Name));
        continue;
      }

      int groupOrder = GetEnumDeclarationOrder(groupField);
      FileLinePositionSpan line = navAttr.GetLocation().GetLineSpan();
      placements.Add(new PageNavModel(
        groupTypeFullName,
        groupField.Name,
        groupTitle,
        groupOrder,
        placementMember.Name,
        order,
        line.Path,
        navAttr.Span,
        line.Span));
    }

    return ([.. placements], [.. diagnostics]);
  }

  /// <summary>Reports TWE018 for every pair of pages that share a group and Order.</summary>
  internal static ImmutableArray<PageDiagnostic> FindDuplicateNavOrders(ImmutableArray<PageModel> pages)
  {
    Dictionary<(string GroupType, string GroupName, int Order), List<(PageModel Page, PageNavModel Nav)>> buckets = [];
    foreach (PageModel page in pages)
    {
      if (!page.Errors.IsEmpty || !page.Navigable)
      {
        continue;
      }

      foreach (PageNavModel nav in page.NavPlacements)
      {
        (string, string, int) key = (nav.GroupTypeFullName, nav.GroupName, nav.Order);
        if (!buckets.TryGetValue(key, out List<(PageModel Page, PageNavModel Nav)>? list))
        {
          list = [];
          buckets[key] = list;
        }

        list.Add((page, nav));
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
          .ThenBy(static item => item.Nav.Span.Start),
      ];

      for (int index = 0; index < ordered.Count; index++)
      {
        (PageModel page, PageNavModel nav) = ordered[index];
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
            DiagnosticDescriptors.PageNavDuplicateOrder,
            nav.FilePath,
            nav.Span,
            nav.LineSpan,
            page.ClassName,
            nav.Order.ToString(CultureInfo.InvariantCulture),
            nav.GroupName,
            others
          )
        );
      }
    }

    return [.. diagnostics];
  }

  private static bool IsNavAttribute(AttributeSyntax attribute, SemanticModel semanticModel)
  {
    if (PageCollector.StripAttribute(attribute.Name.ToString()) != NavAttributeName)
    {
      return false;
    }

    SymbolInfo info = semanticModel.GetSymbolInfo(attribute);
    if (info.Symbol is IMethodSymbol ctor)
    {
      return ctor.ContainingType.ToDisplayString() == NavAttributeMetadataName;
    }

    if (info.CandidateSymbols.Length > 0)
    {
      return info.CandidateSymbols.OfType<IMethodSymbol>()
        .Any(static candidate => candidate.ContainingType.ToDisplayString() == NavAttributeMetadataName);
    }

    // Unbound (for example when the attribute assembly is absent) still matches by simple name so
    // syntax diagnostics remain clear rather than silently disappearing.
    return true;
  }

  private static int GetEnumDeclarationOrder(IFieldSymbol target)
  {
    List<IFieldSymbol> fields =
    [
      .. target.ContainingType.GetMembers()
        .OfType<IFieldSymbol>()
        .Where(static field => field.HasConstantValue),
    ];

    if (fields.All(static field => field.DeclaringSyntaxReferences.Length > 0))
    {
      fields.Sort(static (left, right) =>
      {
        SyntaxReference leftRef = left.DeclaringSyntaxReferences[0];
        SyntaxReference rightRef = right.DeclaringSyntaxReferences[0];
        int treeCompare = StringComparer.Ordinal.Compare(leftRef.SyntaxTree.FilePath, rightRef.SyntaxTree.FilePath);
        return treeCompare != 0 ? treeCompare : leftRef.Span.Start.CompareTo(rightRef.Span.Start);
      });
    }

    for (int index = 0; index < fields.Count; index++)
    {
      if (SymbolEqualityComparer.Default.Equals(fields[index], target))
      {
        return index;
      }
    }

    return fields.Count;
  }
}
