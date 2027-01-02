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
// The sidebar and site map cache policy results and apply availability at render time, because the
// offered methods arrive after sign-in and can change when Authentication is saved.
// All other consumers check the same scoped state through the availability requirement.
// Sign in is not a registry page. Signed-out surfaces add CommandPaletteRoster.SignInRow themselves.
#endregion

namespace TimeWarp.Architecture.Features.Applications;

public static class NavigationDestinations
{
  internal static bool IsAvailable(PageRegistryEntry pageRegistryEntry, bool directoryAvailable) =>
    directoryAvailable || pageRegistryEntry.Url != MicrosoftAdministration.DirectoryRoute;

  public static Task<IReadOnlyList<PageRegistryEntry>> ForAsync
  (
    ClaimsPrincipal userClaimsPrincipal,
    IAuthorizationService authorizationService
  ) =>
    ForAsync(userClaimsPrincipal, authorizationService, PageRegistry.All);

  public static async Task<IReadOnlyList<PageRegistryEntry>> ForAsync
  (
    ClaimsPrincipal userClaimsPrincipal,
    IAuthorizationService authorizationService,
    IEnumerable<PageRegistryEntry> pages,
    bool deferAvailability = false
  )
  {
    ArgumentNullException.ThrowIfNull(userClaimsPrincipal);
    ArgumentNullException.ThrowIfNull(authorizationService);
    ArgumentNullException.ThrowIfNull(pages);
    List<PageRegistryEntry> permitted = [];
    foreach (PageRegistryEntry pageRegistryEntry in pages)
    {
      if (pageRegistryEntry.Url == MailExplorer.Route &&
          !(await authorizationService.AuthorizeAsync(userClaimsPrincipal, null, new DevelopmentMail())).Succeeded)
      {
        continue;
      }

      if (!deferAvailability && !IsAvailable(pageRegistryEntry, directoryAvailable: false) &&
          !(await authorizationService.AuthorizeAsync(userClaimsPrincipal, null, new DirectoryAvailable())).Succeeded)
      {
        continue;
      }

      if (await IsAuthorizedAsync(userClaimsPrincipal, authorizationService, pageRegistryEntry.Policy))
      {
        permitted.Add(pageRegistryEntry);
      }
    }

    return permitted;
  }

  public static Task<IReadOnlyList<PageNavGroup>> GroupsForAsync
  (
    ClaimsPrincipal userClaimsPrincipal,
    IAuthorizationService authorizationService,
    NavPlacement navPlacement,
    bool deferAvailability = false
  ) =>
    GroupsForAsync(userClaimsPrincipal, authorizationService, PageRegistry.ForPlacement(navPlacement), deferAvailability);

  public static async Task<IReadOnlyList<PageNavGroup>> GroupsForAsync
  (
    ClaimsPrincipal userClaimsPrincipal,
    IAuthorizationService authorizationService,
    IEnumerable<PageNavGroup> groups,
    bool deferAvailability = false
  )
  {
    ArgumentNullException.ThrowIfNull(userClaimsPrincipal);
    ArgumentNullException.ThrowIfNull(authorizationService);
    ArgumentNullException.ThrowIfNull(groups);
    List<PageNavGroup> permittedGroups = [];
    foreach (PageNavGroup pageNavGroup in groups)
    {
      IReadOnlyList<PageRegistryEntry> permittedPages = await ForAsync(userClaimsPrincipal, authorizationService, pageNavGroup.Pages, deferAvailability);
      if (permittedPages.Count > 0)
      {
        permittedGroups.Add(pageNavGroup with { Pages = permittedPages });
      }
    }

    return permittedGroups;
  }

  public static async Task<IReadOnlyList<PageRegistryEntry>> ForPlacementAsync
  (
    ClaimsPrincipal userClaimsPrincipal,
    IAuthorizationService authorizationService,
    NavPlacement navPlacement
  )
  {
    IReadOnlyList<PageNavGroup> groups = await GroupsForAsync(userClaimsPrincipal, authorizationService, navPlacement);
    List<PageRegistryEntry> pages = [];
    foreach (PageNavGroup pageNavGroup in groups)
    {
      pages.AddRange(pageNavGroup.Pages);
    }

    return pages;
  }

  public static async Task<bool> IsAuthorizedAsync(ClaimsPrincipal userClaimsPrincipal, IAuthorizationService authorizationService, string policy)
  {
    if (string.IsNullOrEmpty(policy))
    {
      return true;
    }

    AuthorizationResult authorizationResult = await authorizationService.AuthorizeAsync(userClaimsPrincipal, policy);
    return authorizationResult.Succeeded;
  }
}
