#region Purpose
// Names which catalog actions are bound to the page on screen, and which page executes them.
#endregion

#region Design
// Derived, not hand-written (task 300). A page declares the actions its own controls dispatch
// with [Page(AgentActions = [typeof(...Action)])], and the [Page] generator emits every such page
// as a PageRegistry.ActionScopes row with all its route templates (primary and aliases,
// parameterized or not). This type matches the current path against those templates; it holds no
// route or page list of its own, and the guard test fails if one reappears under agent/.
// A template matches segment by segment, case-insensitive. A {Name} token matches one non-empty
// segment, and a {Name:guid|int|long|bool} token only a value of that type, so /Feedback/{id:Guid}
// serves the Feedback actions on a filing and /Feedback/item or /FeedbackExtra serves none. Any
// other constraint (and optional or catch-all tokens) never matches: fail closed.
// PrimaryPage is the static route of the first scope that lists the action, taking navigable
// pages in menu order (PageRegistry.All) first, so FetchCredentials executes on Settings before
// Passkeys. Serves is true when the action is not page-bound, or a scope listing it matches path.
// CatalogAgentToolSet uses this to decide execution versus a navigate offer. It is not the agent
// tool list: palette commands whose visibility includes Agent are offered on every page.
// Human-only actions may be listed; the visibility filter, not this type, drops them.
// StateTypesFor gives the states that own the page's actions; PageAgentContext asks each one that
// implements IAgentPageFacts for its facts, so page_context has no per-route cases either.
// TokenAccepts: An unknown constraint never matches, so actions are never offered on a path Blazor would not route.
#endregion

namespace TimeWarp.Architecture.Features.Applications;

public static class PageAgentScope
{
  public static IReadOnlyCollection<string> KnownRoutes
  {
    get
    {
      List<string> routes = [];
      foreach (PageActionScope pageActionScope in PageRegistry.ActionScopes)
      {
        foreach (string template in pageActionScope.RouteTemplates)
        {
          if (!template.Contains('{', StringComparison.Ordinal))
          {
            routes.Add(template);
          }
        }
      }

      return routes;
    }
  }

  public static bool IsPageBound(Type actionType) => PrimaryScope(actionType, requireStatic: false) is not null;

  public static string? PrimaryPage(Type actionType)
  {
    PageActionScope? pageActionScope = PrimaryScope(actionType, requireStatic: true);
    return pageActionScope is null ? null : StaticRoute(pageActionScope);
  }

  public static bool Serves(string? path, Type actionType)
  {
    ArgumentNullException.ThrowIfNull(actionType);
    if (!IsPageBound(actionType))
    {
      return true;
    }

    string normalized = Normalize(path);
    foreach (PageActionScope pageActionScope in PageRegistry.ActionScopes)
    {
      if (pageActionScope.ActionTypes.Contains(actionType) && MatchesAny(pageActionScope, normalized))
      {
        return true;
      }
    }

    return false;
  }

  public static IReadOnlyList<Type> ActionTypesFor(string? path)
  {
    string normalized = Normalize(path);
    List<Type> types = [];
    foreach (PageActionScope pageActionScope in PageRegistry.ActionScopes)
    {
      if (!MatchesAny(pageActionScope, normalized))
      {
        continue;
      }

      foreach (Type type in pageActionScope.ActionTypes)
      {
        if (!types.Contains(type))
        {
          types.Add(type);
        }
      }
    }

    return types;
  }

  public static IReadOnlyList<Type> StateTypesFor(string? path)
  {
    List<Type> states = [];
    foreach (Type actionType in ActionTypesFor(path))
    {
      for (Type? ownerType = actionType.DeclaringType; ownerType is not null; ownerType = ownerType.DeclaringType)
      {
        if (typeof(IState).IsAssignableFrom(ownerType))
        {
          if (!states.Contains(ownerType))
          {
            states.Add(ownerType);
          }

          break;
        }
      }
    }

    return states;
  }

  public static string Normalize(string? path)
  {
    if (string.IsNullOrWhiteSpace(path))
    {
      return "/";
    }

    string normalized = path;
    int query = normalized.IndexOf('?', StringComparison.Ordinal);
    if (query >= 0)
    {
      normalized = normalized[..query];
    }

    int hash = normalized.IndexOf('#', StringComparison.Ordinal);
    if (hash >= 0)
    {
      normalized = normalized[..hash];
    }

    if (!normalized.StartsWith('/', StringComparison.Ordinal))
    {
      normalized = "/" + normalized;
    }

    if (normalized.Length > 1)
    {
      normalized = normalized.TrimEnd('/');
    }

    return normalized;
  }

  public static string FromNavigation(NavigationManager navigationManager)
  {
    ArgumentNullException.ThrowIfNull(navigationManager);
    string relative = navigationManager.ToBaseRelativePath(navigationManager.Uri);
    return Normalize(string.IsNullOrEmpty(relative) ? "/" : relative);
  }

  public static bool Matches(string template, string path)
  {
    ArgumentNullException.ThrowIfNull(template);
    string[] expected = Normalize(template).Split('/');
    string[] actual = Normalize(path).Split('/');
    if (expected.Length != actual.Length)
    {
      return false;
    }

    for (int index = 0; index < expected.Length; index++)
    {
      string segment = expected[index];
      bool token = segment.StartsWith('{', StringComparison.Ordinal) && segment.EndsWith('}', StringComparison.Ordinal);
      if (token ? !TokenAccepts(segment, actual[index]) : !string.Equals(segment, actual[index], StringComparison.OrdinalIgnoreCase))
      {
        return false;
      }
    }

    return true;
  }

  private static bool TokenAccepts(string token, string value)
  {
    if (value.Length == 0)
    {
      return false;
    }

    int colon = token.IndexOf(':', StringComparison.Ordinal);
    string constraint = colon < 0 ? "" : token[(colon + 1)..^1].Trim().ToLowerInvariant();
    return constraint switch
    {
      "guid" => Guid.TryParse(value, out _),
      "int" => int.TryParse(value, System.Globalization.CultureInfo.InvariantCulture, out _),
      "long" => long.TryParse(value, System.Globalization.CultureInfo.InvariantCulture, out _),
      "bool" => bool.TryParse(value, out _),
      "" or "string" => true,
      _ => false,
    };
  }

  private static bool MatchesAny(PageActionScope pageActionScope, string normalizedPath)
  {
    foreach (string template in pageActionScope.RouteTemplates)
    {
      if (Matches(template, normalizedPath))
      {
        return true;
      }
    }

    return false;
  }

  private static string? StaticRoute(PageActionScope pageActionScope)
  {
    foreach (string template in pageActionScope.RouteTemplates)
    {
      if (!template.Contains('{', StringComparison.Ordinal))
      {
        return Normalize(template);
      }
    }

    return null;
  }

  private static PageActionScope? PrimaryScope(Type actionType, bool requireStatic)
  {
    ArgumentNullException.ThrowIfNull(actionType);
    PageActionScope? fallbackPageActionScope = null;
    int best = int.MaxValue;
    PageActionScope? chosenPageActionScope = null;
    foreach (PageActionScope pageActionScope in PageRegistry.ActionScopes)
    {
      if (!pageActionScope.ActionTypes.Contains(actionType) || (requireStatic && StaticRoute(pageActionScope) is null))
      {
        continue;
      }

      int rank = MenuRank(pageActionScope.PageType);
      if (rank < best)
      {
        best = rank;
        chosenPageActionScope = pageActionScope;
      }

      fallbackPageActionScope ??= pageActionScope;
    }

    return chosenPageActionScope ?? fallbackPageActionScope;
  }

  private static int MenuRank(Type pageType)
  {
    for (int index = 0; index < PageRegistry.All.Count; index++)
    {
      if (PageRegistry.All[index].PageType == pageType)
      {
        return index;
      }
    }

    return int.MaxValue - 1;
  }
}
