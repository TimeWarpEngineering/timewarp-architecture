#region Purpose
// The navigation destinations and placement-filtered menu groups one principal may open from PageRegistry.
#endregion

#region Design
// One policy filter for every surface that lists pages (task 300, evolved in tasks 556, 557, and 558).
// - ForAsync filters PageRegistry.All ([Page(Navigable = true)]): CommandPaletteRoster turns it
//   into Ctrl-K Page rows, the agent's navigate and site_map tools read it, and SiteMapPage
//   (via SiteMapGroups) renders it for humans, regardless of whether a page appears in any menu
//   or which placement it belongs to.
// - GroupsForAsync and ForPlacementAsync filter PageRegistry.ForPlacement(placement) (declared via
//   [Nav(NavGroup.X, Order = n)]): NavMenu renders NavPlacement.Sidebar and NavPlacement.SidebarBottom,
//   Profile.razor renders NavPlacement.Account, and TimeWarpPage.razor renders NavPlacement.Footer.
//   Each menu component asks for its own placement and omits groups whose permitted page list is empty.
// A page is kept when its Policy authorizes the principal through IAuthorizationService (policy
// name == permission id). The Anonymous policy always succeeds, and an empty policy string is
// treated the same. There is no category gate: a menu group shows when one of its pages does.
// Sign in is not a registry page. Signed-out surfaces add CommandPaletteRoster.SignInRow themselves.
#endregion

namespace TimeWarp.Architecture.Features.Applications;

/// <summary>Registry pages and menu groups a principal may open.</summary>
public static class NavigationDestinations
{
  /// <summary>The generated <see cref="PageRegistry.All"/> filtered for <paramref name="user"/>.</summary>
  public static Task<IReadOnlyList<PageRegistryEntry>> ForAsync
  (
    ClaimsPrincipal user,
    IAuthorizationService authorizationService
  ) =>
    ForAsync(user, authorizationService, PageRegistry.All);

  /// <summary><paramref name="pages"/> filtered for <paramref name="user"/>, order kept.</summary>
  public static async Task<IReadOnlyList<PageRegistryEntry>> ForAsync
  (
    ClaimsPrincipal user,
    IAuthorizationService authorizationService,
    IEnumerable<PageRegistryEntry> pages
  )
  {
    ArgumentNullException.ThrowIfNull(user);
    ArgumentNullException.ThrowIfNull(authorizationService);
    ArgumentNullException.ThrowIfNull(pages);
    List<PageRegistryEntry> permitted = [];
    foreach (PageRegistryEntry page in pages)
    {
      if (await IsAuthorizedAsync(user, authorizationService, page.Policy))
      {
        permitted.Add(page);
      }
    }

    return permitted;
  }

  /// <summary>Permitted menu groups for <paramref name="placement"/>, in declaration order; empty groups are omitted.</summary>
  public static Task<IReadOnlyList<PageNavGroup>> GroupsForAsync
  (
    ClaimsPrincipal user,
    IAuthorizationService authorizationService,
    NavPlacement placement
  ) =>
    GroupsForAsync(user, authorizationService, PageRegistry.ForPlacement(placement));

  /// <summary><paramref name="groups"/> filtered for <paramref name="user"/>, omitting groups with no permitted pages.</summary>
  public static async Task<IReadOnlyList<PageNavGroup>> GroupsForAsync
  (
    ClaimsPrincipal user,
    IAuthorizationService authorizationService,
    IEnumerable<PageNavGroup> groups
  )
  {
    ArgumentNullException.ThrowIfNull(user);
    ArgumentNullException.ThrowIfNull(authorizationService);
    ArgumentNullException.ThrowIfNull(groups);
    List<PageNavGroup> permittedGroups = [];
    foreach (PageNavGroup group in groups)
    {
      IReadOnlyList<PageRegistryEntry> permittedPages = await ForAsync(user, authorizationService, group.Pages);
      if (permittedPages.Count > 0)
      {
        permittedGroups.Add(group with { Pages = permittedPages });
      }
    }

    return permittedGroups;
  }

  /// <summary>Permitted pages for <paramref name="placement"/>, in group declaration order then item Order.</summary>
  public static async Task<IReadOnlyList<PageRegistryEntry>> ForPlacementAsync
  (
    ClaimsPrincipal user,
    IAuthorizationService authorizationService,
    NavPlacement placement
  )
  {
    IReadOnlyList<PageNavGroup> groups = await GroupsForAsync(user, authorizationService, placement);
    List<PageRegistryEntry> pages = [];
    foreach (PageNavGroup group in groups)
    {
      pages.AddRange(group.Pages);
    }

    return pages;
  }

  /// <summary>True when <paramref name="policy"/> is empty or authorizes <paramref name="user"/>.</summary>
  public static async Task<bool> IsAuthorizedAsync(ClaimsPrincipal user, IAuthorizationService authorizationService, string policy)
  {
    if (string.IsNullOrEmpty(policy))
    {
      return true;
    }

    AuthorizationResult result = await authorizationService.AuthorizeAsync(user, policy);
    return result.Succeeded;
  }
}
