#region Purpose
// Groups NavigationDestinations entries for the /SiteMap page by declared NavGroup order, then
// item Order, placing unplaced navigable pages last under one heading.
#endregion

#region Design
// Task 558: SiteMapPage renders the exact same policy-filtered NavigationDestinations.ForAsync
// source that Ctrl-K (CommandPaletteRoster) and the agent site_map tool (AgentSiteMap) read, with
// no new source generator output.
// - Each PageRegistryEntry is listed once. When a page declares multiple [Nav] attributes (for
//   example FeedbackListPage in Account and Footer), it is placed under its first placement
//   (NavPlacements[0]), matching PageRegistry.All and AgentSiteMap.
// - Placed groups are ordered by NavGroup enum declaration order (PageNavPlacement.GroupOrder),
//   and pages within each group by PageNavPlacement.Order (then RouteTemplate, then Title).
// - A group with an empty GroupTitle (such as NavGroup.Main, which renders flat in NavMenu) uses
//   UntitledGroupHeading ("General") as its section heading on /SiteMap so every section has a
//   reader-facing title rather than an internal layout or enum name.
// - Navigable pages with no [Nav] attribute come last under one "Other" heading, ordered by route.
// - Groups with no permitted pages for the current principal are omitted.
#endregion

namespace TimeWarp.Architecture.Features.Applications;

public sealed record SiteMapGroup(
  string Name,
  string Heading,
  int Order,
  IReadOnlyList<PageRegistryEntry> Pages);

public static class SiteMapGroups
{
  public const string UntitledGroupHeading = "General";

  public const string UnplacedHeading = "Other";

  public static async Task<IReadOnlyList<SiteMapGroup>> ForAsync
  (
    ClaimsPrincipal userClaimsPrincipal,
    IAuthorizationService authorizationService,
    bool deferAvailability = false
  )
  {
    IReadOnlyList<PageRegistryEntry> destinations = await NavigationDestinations.ForAsync(userClaimsPrincipal, authorizationService, PageRegistry.All, deferAvailability);
    return Group(destinations);
  }

  public static IReadOnlyList<SiteMapGroup> Group(IEnumerable<PageRegistryEntry> destinations)
  {
    ArgumentNullException.ThrowIfNull(destinations);

    Dictionary<(int GroupOrder, string GroupName), GroupBucket> placed = [];
    List<PageRegistryEntry> unplaced = [];
    HashSet<string> seenRoutes = new(StringComparer.Ordinal);

    foreach (PageRegistryEntry pageRegistryEntry in destinations)
    {
      if (!seenRoutes.Add(pageRegistryEntry.RouteTemplate))
      {
        continue;
      }

      if (pageRegistryEntry.NavPlacements.Count == 0)
      {
        unplaced.Add(pageRegistryEntry);
        continue;
      }

      PageNavPlacement firstPageNavPlacement = pageRegistryEntry.NavPlacements[0];
      (int GroupOrder, string GroupName) key = (firstPageNavPlacement.GroupOrder, firstPageNavPlacement.GroupName);
      if (!placed.TryGetValue(key, out GroupBucket? groupBucket))
      {
        string heading = string.IsNullOrWhiteSpace(firstPageNavPlacement.GroupTitle) ? UntitledGroupHeading : firstPageNavPlacement.GroupTitle;
        groupBucket = new GroupBucket(firstPageNavPlacement.GroupName, heading, firstPageNavPlacement.GroupOrder);
        placed[key] = groupBucket;
      }

      groupBucket.Items.Add((firstPageNavPlacement.Order, pageRegistryEntry));
    }

    List<SiteMapGroup> groups = [];
    foreach (GroupBucket bucketGroupBucket in placed.Values
      .OrderBy(static groupBucket => groupBucket.Order)
      .ThenBy(static groupBucket => groupBucket.Name, StringComparer.Ordinal))
    {
      List<PageRegistryEntry> orderedPages =
      [
        .. bucketGroupBucket.Items
          .OrderBy(static item => item.Order)
          .ThenBy(static item => item.Entry.RouteTemplate, StringComparer.Ordinal)
          .ThenBy(static item => item.Entry.Title, StringComparer.Ordinal)
          .Select(static item => item.Entry),
      ];
      groups.Add(new SiteMapGroup(bucketGroupBucket.Name, bucketGroupBucket.Heading, bucketGroupBucket.Order, orderedPages));
    }

    if (unplaced.Count > 0)
    {
      List<PageRegistryEntry> orderedUnplaced =
      [
        .. unplaced
          .OrderBy(static pageRegistryEntry => pageRegistryEntry.RouteTemplate, StringComparer.Ordinal)
          .ThenBy(static pageRegistryEntry => pageRegistryEntry.Title, StringComparer.Ordinal),
      ];
      groups.Add(new SiteMapGroup(UnplacedHeading, UnplacedHeading, int.MaxValue, orderedUnplaced));
    }

    return groups;
  }

  private sealed class GroupBucket(string name, string heading, int order)
  {
    public string Name { get; } = name;
    public string Heading { get; } = heading;
    public int Order { get; } = order;
    public List<(int Order, PageRegistryEntry Entry)> Items { get; } = [];
  }
}
