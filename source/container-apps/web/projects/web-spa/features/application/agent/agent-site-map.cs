#region Purpose
// The read-only site_map agent tool: every destination the principal's navigation menu shows,
// the static action-hosting pages that principal may open, and the deep links Ctrl-K lists
// under the menu pages.
#endregion

#region Design
// Task 300 / 556: Ask and WebMCP know the whole app, not only the page on screen. Destination rows
// come from NavigationDestinations.ForAsync (the policy-filtered PageRegistry.All that Ctrl-K reads),
// so site_map lists every navigable page for this principal across all placements (sidebar, account,
// footer, and unplaced navigable pages), plus the palette's Sign in row while signed out. Each row uses the
// page's Title, URL, first [Nav] group title (or "" if flat/unplaced), icon name, and [Page] Description;
// nothing about a page is written anywhere else. Task 446: the palette's
// deep links (CommandPaletteRoster.DeepLinks, the design-system parts) follow, in the palette's
// order, each with its parent page url, so Ask finds what Ctrl-K finds. A part is only listed
// when its page is. Task 537: a static route from PageRegistry.ActionScopes that is not already
// a menu or deep-link row is listed too, when IAuthorizationService allows that page's Policy.
// Title and Description are the scope's, the group is empty, and there is no icon, so the row
// stays off the nav rail. A parameterized action route is not a destination. navigate's enum is
// the same list (Destinations), so a site_map URL is always a navigate target and nothing else is.
// site_map takes no arguments, changes nothing, and is never approval-wrapped, like page_context.
// It is offered on every page, signed in or out. The conversation credential still applies: a
// stale or foreign credential gets an error instead of the list.
// Summary is the compact text Ask inlines in its instructions, bounded by a length cap. Deep
// links collapse to one line per parent (DeepLinkLines: the url pattern, then each part's last
// segment), so 30+ parts cost a few hundred characters; navigate's description uses the same
// lines. Summary drops descriptions, then rows, before it exceeds the cap.
#endregion

namespace TimeWarp.Architecture.Features.Applications;

using System.Text;
using System.Text.Json.Serialization;

/// <summary>The site_map tool and the destination list navigate shares.</summary>
public static class AgentSiteMap
{
  public const string ToolName = "site_map";

  public const string ToolDescription =
    "Every page this person may open from the app's navigation menu, plus a static page that hosts "
    + "an action and is not on the menu, plus deep links into a page (parent is the page's url): "
    + "title, url, menu group, icon, and what the page is for. Read-only. "
    + "Use it to answer where something is, then link the page or call navigate with its url.";

  /// <summary>One permitted destination.</summary>
  public sealed record Destination(
    [property: JsonPropertyName("title")] string Title,
    [property: JsonPropertyName("url")] string Route,
    [property: JsonPropertyName("group")] string Group,
    [property: JsonPropertyName("icon")] string? Icon,
    [property: JsonPropertyName("description")] string Description,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [property: JsonPropertyName("parent")] string? Parent = null);

  /// <summary>Result of the site_map tool.</summary>
  public sealed record Result(
    [property: JsonPropertyName("current")] string Current,
    [property: JsonPropertyName("destinations")] IReadOnlyList<Destination> Destinations,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [property: JsonPropertyName("error")] string? Error = null);

  /// <summary>Menu destinations for <paramref name="user"/>, then permitted static action pages, with Sign in first while signed out and deep links last.</summary>
  public static async Task<IReadOnlyList<Destination>> DestinationsAsync
  (
    ClaimsPrincipal user,
    IAuthorizationService authorizationService,
    string? path
  )
  {
    ArgumentNullException.ThrowIfNull(user);
    ArgumentNullException.ThrowIfNull(authorizationService);
    List<Destination> destinations = [];
    if (user.Identity?.IsAuthenticated != true)
    {
      CommandPaletteRow signIn = CommandPaletteRoster.SignInRow(PageAgentScope.Normalize(path));
      destinations.Add(new Destination(signIn.Name, signIn.Target, "", Icon: null, signIn.Description));
    }

    List<Destination> deepLinks = [];
    foreach (PageRegistryEntry page in await NavigationDestinations.ForAsync(user, authorizationService))
    {
      string group = page.NavPlacements.Count > 0 ? page.NavPlacements[0].GroupTitle : "";
      destinations.Add(new Destination(page.Title, page.Url, group, page.NavIcon?.Name, page.Description));
      foreach (CommandPaletteRoster.PageDeepLink link in CommandPaletteRoster.DeepLinks(page))
      {
        deepLinks.Add(new Destination(link.Title, link.Route, group, Icon: null, link.Description, page.Url));
      }
    }

    await AppendStaticActionPagesAsync(user, authorizationService, destinations, deepLinks);
    destinations.AddRange(deepLinks);
    return destinations;
  }

  /// <summary>
  /// Static action-hosting routes the menu and the deep links do not already list, when
  /// <paramref name="user"/> may open that page.
  /// </summary>
  private static async Task AppendStaticActionPagesAsync
  (
    ClaimsPrincipal user,
    IAuthorizationService authorizationService,
    List<Destination> destinations,
    List<Destination> deepLinks
  )
  {
    HashSet<string> taken = new(StringComparer.Ordinal);
    foreach (Destination destination in destinations)
    {
      taken.Add(destination.Route);
    }

    foreach (Destination link in deepLinks)
    {
      taken.Add(link.Route);
    }

    foreach (PageActionScope scope in PageRegistry.ActionScopes)
    {
      if (!await NavigationDestinations.IsAuthorizedAsync(user, authorizationService, scope.Policy))
      {
        continue;
      }

      foreach (string template in scope.RouteTemplates)
      {
        if (template.Contains('{', StringComparison.Ordinal) || !taken.Add(template))
        {
          continue;
        }

        destinations.Add(new Destination(scope.Title, template, "", Icon: null, scope.Description));
      }
    }
  }

  public static CatalogAgentTool Create() =>
    new
    (
      ToolName,
      ToolDescription,
      PageAgentContext.EmptyInputSchema,
      RequiresApproval: false,
      Entry: null
    );

  public static async Task<Result> InvokeAsync
  (
    ClaimsPrincipal user,
    IAuthorizationService authorizationService,
    IStore store,
    string? path,
    CancellationToken cancellationToken
  )
  {
    ArgumentNullException.ThrowIfNull(user);
    ArgumentNullException.ThrowIfNull(store);
    cancellationToken.ThrowIfCancellationRequested();
    string current = PageAgentScope.Normalize(path);
    string? denial = AgentConversationAuthority.Denial(
      store.GetState<AgentSurfaceState>().Conversation,
      user,
      []);
    if (denial is not null)
    {
      return new Result(current, [], denial);
    }

    return new Result(current, await DestinationsAsync(user, authorizationService, current));
  }

  /// <summary>
  /// One line per page ("Title: url [Group] - description") and one per parent's deep links, at most
  /// <paramref name="maxLength"/> characters.
  /// </summary>
  public static string Summary(IReadOnlyList<Destination> destinations, int maxLength)
  {
    ArgumentNullException.ThrowIfNull(destinations);
    ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxLength);
    string full = Render(destinations, withDescriptions: true);
    if (full.Length <= maxLength)
    {
      return full;
    }

    string brief = Render(destinations, withDescriptions: false);
    if (brief.Length <= maxLength)
    {
      return brief;
    }

    int cut = brief.AsSpan(0, maxLength).LastIndexOf('\n');
    return cut <= 0 ? "" : brief[..(cut + 1)];
  }

  private static string Render(IReadOnlyList<Destination> destinations, bool withDescriptions)
  {
    StringBuilder text = new();
    foreach (Destination destination in destinations)
    {
      if (destination.Parent is not null)
      {
        continue;
      }

      text.Append("- ").Append(destination.Title).Append(": ").Append(destination.Route);
      if (destination.Group.Length > 0)
      {
        text.Append(" [").Append(destination.Group).Append(']');
      }

      if (withDescriptions && destination.Description.Length > 0)
      {
        text.Append(" - ").Append(destination.Description);
      }

      text.Append('\n');
    }

    foreach (string line in DeepLinkLines(destinations))
    {
      text.Append("- ").Append(line).Append('\n');
    }

    return text.ToString();
  }

  /// <summary>
  /// One line per parent with deep links, in order: "{parent}/&lt;part&gt; for {Title} parts: a, b, c",
  /// where each name is the url's segment after the parent.
  /// </summary>
  public static IEnumerable<string> DeepLinkLines(IReadOnlyList<Destination> destinations)
  {
    ArgumentNullException.ThrowIfNull(destinations);
    List<string> parents = [];
    Dictionary<string, List<string>> partsByParent = new(StringComparer.Ordinal);
    foreach (Destination destination in destinations)
    {
      if (destination.Parent is not { } parent)
      {
        continue;
      }

      if (!partsByParent.TryGetValue(parent, out List<string>? parts))
      {
        parts = [];
        partsByParent[parent] = parts;
        parents.Add(parent);
      }

      string prefix = parent + "/";
      parts.Add(destination.Route.StartsWith(prefix, StringComparison.Ordinal)
        ? destination.Route[prefix.Length..]
        : destination.Route);
    }

    foreach (string parent in parents)
    {
      string title = destinations.FirstOrDefault(destination =>
        destination.Parent is null && string.Equals(destination.Route, parent, StringComparison.Ordinal))?.Title ?? parent;
      yield return $"{parent}/<part> for {title} parts: {string.Join(", ", partsByParent[parent])}";
    }
  }
}
