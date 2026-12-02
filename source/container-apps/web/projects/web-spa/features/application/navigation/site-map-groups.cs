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

/// <summary>One section on the site map page.</summary>
public sealed record SiteMapGroup(
  string Name,
  string Heading,
  int Order,
  IReadOnlyList<PageRegistryEntry> Pages);

/// <summary>Builds ordered <see cref="SiteMapGroup"/> sections from <see cref="NavigationDestinations"/>.</summary>
public static class SiteMapGroups
{
  /// <summary>Heading for a flat [NavGroupIn] group whose Title is empty (for example <see cref="NavGroup.Main"/>).</summary>
  public const string UntitledGroupHeading = "General";

  /// <summary>Name and heading of the trailing group for navigable pages that declare no [Nav].</summary>
  public const string UnplacedHeading = "Other";

  /// <summary>Permitted destinations for <paramref name="user"/> grouped for <see cref="SiteMapPage"/>.</summary>
  public static async Task<IReadOnlyList<SiteMapGroup>> ForAsync
  (
    ClaimsPrincipal user,
    IAuthorizationService authorizationService
  )
  {
    IReadOnlyList<PageRegistryEntry> destinations = await NavigationDestinations.ForAsync(user, authorizationService);
    return Group(destinations);
  }

  /// <summary>Groups <paramref name="destinations"/> by first [Nav] group declaration order, then Order, with unplaced pages last.</summary>
  public static IReadOnlyList<SiteMapGroup> Group(IEnumerable<PageRegistryEntry> destinations)
  {
    ArgumentNullException.ThrowIfNull(destinations);

    Dictionary<(int GroupOrder, string GroupName), GroupBucket> placed = [];
    List<PageRegistryEntry> unplaced = [];
    HashSet<string> seenRoutes = new(StringComparer.Ordinal);

    foreach (PageRegistryEntry entry in destinations)
    {
      if (!seenRoutes.Add(entry.RouteTemplate))
      {
        continue;
      }

      if (entry.NavPlacements.Count == 0)
      {
        unplaced.Add(entry);
        continue;
      }

      PageNavPlacement first = entry.NavPlacements[0];
      (int GroupOrder, string GroupName) key = (first.GroupOrder, first.GroupName);
      if (!placed.TryGetValue(key, out GroupBucket? bucket))
      {
        string heading = string.IsNullOrWhiteSpace(first.GroupTitle) ? UntitledGroupHeading : first.GroupTitle;
        bucket = new GroupBucket(first.GroupName, heading, first.GroupOrder);
        placed[key] = bucket;
      }

      bucket.Items.Add((first.Order, entry));
    }

    List<SiteMapGroup> groups = [];
    foreach (GroupBucket bucket in placed.Values
      .OrderBy(static item => item.Order)
      .ThenBy(static item => item.Name, StringComparer.Ordinal))
    {
      List<PageRegistryEntry> orderedPages =
      [
        .. bucket.Items
          .OrderBy(static item => item.Order)
          .ThenBy(static item => item.Entry.RouteTemplate, StringComparer.Ordinal)
          .ThenBy(static item => item.Entry.Title, StringComparer.Ordinal)
          .Select(static item => item.Entry),
      ];
      groups.Add(new SiteMapGroup(bucket.Name, bucket.Heading, bucket.Order, orderedPages));
    }

    if (unplaced.Count > 0)
    {
      List<PageRegistryEntry> orderedUnplaced =
      [
        .. unplaced
          .OrderBy(static entry => entry.RouteTemplate, StringComparer.Ordinal)
          .ThenBy(static entry => entry.Title, StringComparer.Ordinal),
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
