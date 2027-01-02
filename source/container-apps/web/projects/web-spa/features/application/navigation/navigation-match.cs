#region Purpose
// Nav-link match for one registry page: exact, unless [Page] also declares a parameterized route.
#endregion

#region Design
// NavMenu used NavLinkMatch.All for every item. A page whose [Page] alias contains a route
// parameter (Design System: /DesignSystem and /DesignSystem/{Part}) then matches nothing on the
// alias, and its group collapses. Prefix is derived from PageRegistryEntry.RouteTemplates,
// which the page generator fills from those [Page] templates. A page with only plain routes
// stays All, so /Admin does not light up on /Admin/Roles. Home is "/" and has no parameter,
// so it stays All: Prefix on "/" would light every page. Role detail is its own
// non-navigable page, so the Roles list item stays All and does not stay active on
// /Admin/Roles/{RoleId}. ContainsChildPath is true when the current path is under an
// item's Url + "/", so that category opens without marking the item active. "/" is
// skipped, or Home would open every group.
// For: Prefix when any declared template has a route parameter; otherwise exact.
#endregion

namespace TimeWarp.Architecture.Features.Applications;

public static class NavigationMatch
{
  public static string AppPath(NavigationManager navigationManager, string route)
  {
    ArgumentNullException.ThrowIfNull(navigationManager);
    ArgumentNullException.ThrowIfNull(route);
    string basePath = new Uri(navigationManager.BaseUri).AbsolutePath;
    if (basePath == "/" || !route.StartsWith('/', StringComparison.Ordinal)
      || route.StartsWith("//", StringComparison.Ordinal) || route.StartsWith(basePath, StringComparison.Ordinal)
      || route.Equals(basePath.TrimEnd('/'), StringComparison.Ordinal))
    {
      return route;
    }

    return basePath + route[1..];
  }

  public static NavLinkMatch For(PageRegistryEntry pageRegistryEntry)
  {
    ArgumentNullException.ThrowIfNull(pageRegistryEntry);
    foreach (string template in pageRegistryEntry.RouteTemplates)
    {
      if (template.Contains('{', StringComparison.Ordinal))
      {
        return NavLinkMatch.Prefix;
      }
    }

    return NavLinkMatch.All;
  }

  public static string Destination(PageRegistryEntry pageRegistryEntry, string relativePath)
  {
    ArgumentNullException.ThrowIfNull(pageRegistryEntry);
    ArgumentNullException.ThrowIfNull(relativePath);
    string path = Normalize(relativePath);
    return pageRegistryEntry.RouteTemplates.Skip(1).Any(template => path.Equals(Normalize(template), StringComparison.OrdinalIgnoreCase))
      ? "/" + relativePath.TrimStart('/') : pageRegistryEntry.Url;
  }

  public static bool ContainsChildPath(IEnumerable<PageRegistryEntry> entries, string relativePath)
  {
    ArgumentNullException.ThrowIfNull(entries);
    ArgumentNullException.ThrowIfNull(relativePath);
    string path = Normalize(relativePath);
    foreach (PageRegistryEntry pageRegistryEntry in entries)
    {
      string url = Normalize(pageRegistryEntry.Url);
      if (url.Length <= 1)
      {
        continue;
      }

      if (path.StartsWith(url + "/", StringComparison.OrdinalIgnoreCase) ||
          pageRegistryEntry.RouteTemplates.Skip(1).Any(template => path.Equals(Normalize(template), StringComparison.OrdinalIgnoreCase)))
      {
        return true;
      }
    }

    return false;
  }

  private static string Normalize(string value)
  {
    int cut = value.IndexOfAny(['?', '#']);
    if (cut >= 0)
    {
      value = value[..cut];
    }

    value = value.Trim();
    if (value.Length == 0)
    {
      return "/";
    }

    if (!value.StartsWith('/', StringComparison.Ordinal))
    {
      value = "/" + value;
    }

    if (value.Length > 1 && value.EndsWith('/', StringComparison.Ordinal))
    {
      value = value.TrimEnd('/');
    }

    return value;
  }
}
