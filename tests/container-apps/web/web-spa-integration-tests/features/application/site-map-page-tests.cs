#region Purpose
// Render and unit proof for task 558: /SiteMap renders every NavigationDestinations entry the
// current principal may open (admin, plain user, developer, signed out), grouped by NavGroup
// declaration order then Order, with multi-group pages listed once under their first group and
// unplaced navigable pages last under one "Other" heading.
#endregion

#region Design
// Uses StaticRenderHost and HtmlRenderer to render SiteMapPage inside CascadingAuthenticationState
// for four principals (administrator, plain user, developer, anonymous) and compares the rendered
// entries (order, route, title, description) directly against NavigationDestinations.ForAsync for
// the same principal and IAuthorizationService. Also unit-tests SiteMapGroups.Group with synthetic
// unsorted entries covering enum declaration order, item Order, blank GroupTitle fallback, multi-
// group deduplication (first placement wins), and trailing unplaced ("Other") pages.
#endregion

namespace SiteMapPage_;

using System.Net;
using System.Security.Claims;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.Web.HtmlRendering;
using Microsoft.Extensions.Logging;
using TimeWarp.Architecture;
using TimeWarp.Architecture.Features;
using TimeWarp.Architecture.Features.Applications;

[TestTag("Unit")]
internal sealed partial class SiteMapPage_Should_
{
  private static readonly string[] PlainUserPermissions =
  [
    PermissionIds.ProfileRead,
    PermissionIds.SettingsRead,
    PermissionIds.FeedbackFileSelf,
    PermissionIds.AgentLinkManageSelf,
  ];

  private static readonly string[] DeveloperPermissions =
  [
    PermissionIds.DeveloperAccess,
    PermissionIds.DeveloperClaimsRead,
  ];

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<SiteMapPage_Should_>();

  public static async Task Render_Exact_NavigationDestinations_For_Administrator()
  {
    PageRegistry.All.Single(static e => e.PageType.Name == "SiteMapPage").RouteTemplate.ShouldBe("/SiteMap");
    ClaimsPrincipal admin = PrincipalWith([.. PermissionIds.All]);
    (RenderedSiteMap rendered, IReadOnlyList<PageRegistryEntry> expected) = await RenderAndCompareAsync(admin);

    rendered.Groups.Select(static g => g.Name).ShouldBe(Enum.GetNames<NavGroup>());
    rendered.Groups.Select(static g => g.Heading).ShouldBe(["General", "Account", "Admin", "Demos", "Developer", "Resources"]);
    rendered.Entries.Select(static e => e.Route).ShouldBe([.. expected.Select(static p => p.Url)]);
    rendered.Entries.Select(static e => e.Route).ShouldBeUnique();
    rendered.Groups.ShouldNotContain(static g => g.Name == SiteMapGroups.UnplacedHeading);

#if postgres
    // FeedbackListPage belongs to Account (first) and Footer (second): listed once under Account.
    rendered.Groups.Single(static g => g.Name == nameof(NavGroup.Account)).Routes.ShouldContain("/Feedback");
    rendered.Groups.Single(static g => g.Name == nameof(NavGroup.Footer)).Routes.ShouldBe(["/SiteMap"]);
#else
    rendered.Groups.Single(static g => g.Name == nameof(NavGroup.Footer)).Routes.ShouldBe(["/SiteMap"]);
#endif
  }

  public static async Task Render_Exact_NavigationDestinations_For_Plain_User()
  {
    ClaimsPrincipal plainUser = PrincipalWith(PlainUserPermissions);
    (RenderedSiteMap rendered, IReadOnlyList<PageRegistryEntry> expected) = await RenderAndCompareAsync(plainUser);

    rendered.Groups.Select(static g => g.Name).ShouldBe([nameof(NavGroup.Main), nameof(NavGroup.Account), nameof(NavGroup.Footer)]);
#if postgres
    expected.Select(static p => p.Url).ShouldBe(["/", "/Profile", "/Settings", "/AgentLinks", "/Feedback", "/SiteMap"]);
    rendered.Groups.Single(static g => g.Name == nameof(NavGroup.Account)).Routes.ShouldBe(["/Profile", "/Settings", "/AgentLinks", "/Feedback"]);
#else
    expected.Select(static p => p.Url).ShouldBe(["/", "/Profile", "/Settings", "/AgentLinks", "/SiteMap"]);
    rendered.Groups.Single(static g => g.Name == nameof(NavGroup.Account)).Routes.ShouldBe(["/Profile", "/Settings", "/AgentLinks"]);
#endif
    rendered.Groups.Single(static g => g.Name == nameof(NavGroup.Footer)).Routes.ShouldBe(["/SiteMap"]);
  }

  public static async Task Render_Exact_NavigationDestinations_For_Developer()
  {
    ClaimsPrincipal developer = PrincipalWith(DeveloperPermissions);
    (RenderedSiteMap rendered, IReadOnlyList<PageRegistryEntry> expected) = await RenderAndCompareAsync(developer);

    rendered.Entries.Select(static e => e.Route).ShouldBe([.. expected.Select(static p => p.Url)]);
    rendered.Groups.Select(static g => g.Name).ShouldNotContain(nameof(NavGroup.Admin));
    rendered.Groups.Select(static g => g.Name).ShouldNotContain(nameof(NavGroup.Account));
    rendered.Groups.Select(static g => g.Name).ShouldContain(nameof(NavGroup.Demos));
    rendered.Groups.Select(static g => g.Name).ShouldContain(nameof(NavGroup.Developer));
    rendered.Groups.Select(static g => g.Name).ShouldContain(nameof(NavGroup.Footer));
  }

  public static async Task Render_Exact_NavigationDestinations_For_Anonymous()
  {
    (RenderedSiteMap rendered, IReadOnlyList<PageRegistryEntry> expected) = await RenderAndCompareAsync(user: null);

    expected.Select(static p => p.Url).ShouldBe(["/", "/SiteMap"]);
    rendered.Groups.Select(static g => g.Name).ShouldBe([nameof(NavGroup.Main), nameof(NavGroup.Footer)]);
    rendered.Groups.Select(static g => g.Heading).ShouldBe(["General", "Resources"]);
    rendered.Groups[0].Routes.ShouldBe(["/"]);
    rendered.Groups[1].Routes.ShouldBe(["/SiteMap"]);
  }

  public static Task Group_By_NavGroup_Order_Item_Order_First_Group_Only_And_Unplaced_Last()
  {
    PageRegistryEntry unplacedZ = new(typeof(object), "/Zeta", "/Zeta", "Zeta", null, "", "Hidden zeta page.");
    PageRegistryEntry unplacedA = new(typeof(string), "/Alpha", "/Alpha", "Alpha", null, "", "Hidden alpha page.");
    PageRegistryEntry footerSecond = new(typeof(int), "/SiteMap", "/SiteMap", "Site map", null, "", "Every page.")
    {
      NavPlacements = [new(NavPlacement.Footer, "Footer", "Resources", GroupOrder: 5, Order: 2)],
    };
    PageRegistryEntry multiGroup = new(typeof(long), "/Feedback", "/Feedback", "Feedback", null, "", "File feedback.")
    {
      NavPlacements =
      [
        new(NavPlacement.Account, "Account", "Account", GroupOrder: 1, Order: 4),
        new(NavPlacement.Footer, "Footer", "Resources", GroupOrder: 5, Order: 1),
      ],
    };
    PageRegistryEntry accountFirst = new(typeof(short), "/Profile", "/Profile", "Profile", null, "", "View profile.")
    {
      NavPlacements = [new(NavPlacement.Account, "Account", "Account", GroupOrder: 1, Order: 1)],
    };
    PageRegistryEntry flatMain = new(typeof(byte), "/", "/", "Home", null, "", "Welcome.")
    {
      NavPlacements = [new(NavPlacement.Sidebar, "Main", "", GroupOrder: 0, Order: 1)],
    };

    // Pass deliberately scrambled order plus a duplicate entry.
    IReadOnlyList<SiteMapGroup> groups = SiteMapGroups.Group(
      [unplacedZ, footerSecond, multiGroup, unplacedA, accountFirst, flatMain, multiGroup]);

    groups.Select(static g => g.Name).ShouldBe(["Main", "Account", "Footer", SiteMapGroups.UnplacedHeading]);
    groups.Select(static g => g.Heading).ShouldBe([SiteMapGroups.UntitledGroupHeading, "Account", "Resources", SiteMapGroups.UnplacedHeading]);
    groups[0].Pages.Select(static p => p.Url).ShouldBe(["/"]);
    groups[1].Pages.Select(static p => p.Url).ShouldBe(["/Profile", "/Feedback"]);
    groups[2].Pages.Select(static p => p.Url).ShouldBe(["/SiteMap"]);
    groups[3].Pages.Select(static p => p.Url).ShouldBe(["/Alpha", "/Zeta"]);

    // Every unique destination appears once across all groups.
    groups.SelectMany(static g => g.Pages).Select(static p => p.Url).ShouldBeUnique();
    return Task.CompletedTask;
  }

  private static async Task<(RenderedSiteMap Rendered, IReadOnlyList<PageRegistryEntry> Expected)> RenderAndCompareAsync(ClaimsPrincipal? user)
  {
    ClaimsPrincipal effectiveUser = user ?? new ClaimsPrincipal(new ClaimsIdentity());
    await using ServiceProvider provider = StaticRenderHost.CreateServices(user: user).BuildServiceProvider();
    IAuthorizationService authorization = provider.GetRequiredService<IAuthorizationService>();
    IReadOnlyList<PageRegistryEntry> expected = await NavigationDestinations.ForAsync(effectiveUser, authorization);

    await using HtmlRenderer renderer = new(provider, provider.GetRequiredService<ILoggerFactory>());
    string html = await renderer.Dispatcher.InvokeAsync(async () =>
    {
      HtmlRootComponent root = await renderer.RenderComponentAsync<SiteMapHost>();
      await root.QuiescenceTask;
      return root.ToHtmlString();
    });

    string decoded = WebUtility.HtmlDecode(html);
    RenderedSiteMap rendered = ParseSiteMap(decoded);

    rendered.Entries.Count.ShouldBe(expected.Count);
    rendered.Entries.Select(static e => e.Route).ShouldBe([.. expected.Select(static p => p.Url)]);
    rendered.Entries.Select(static e => e.Href).ShouldBe([.. expected.Select(static p => p.Url)]);
    rendered.Entries.Select(static e => e.Title).ShouldBe([.. expected.Select(static p => p.Title)]);
    rendered.Entries.Select(static e => e.Description).ShouldBe([.. expected.Select(static p => p.Description)]);

    return (rendered, expected);
  }

  private static RenderedSiteMap ParseSiteMap(string html)
  {
    List<RenderedGroup> groups = [];
    List<RenderedEntry> allEntries = [];

    MatchCollection groupMatches = GroupSection().Matches(html);
    for (int index = 0; index < groupMatches.Count; index++)
    {
      Match match = groupMatches[index];
      string name = match.Groups["name"].Value;
      int start = match.Index;
      int end = index + 1 < groupMatches.Count ? groupMatches[index + 1].Index : html.Length;
      string slice = html[start..end];

      Match headingMatch = GroupHeading().Match(slice);
      headingMatch.Success.ShouldBeTrue($"Group {name} should render a section heading.");
      string heading = StripTags(headingMatch.Groups["heading"].Value);

      List<string> routes = [];
      foreach (Match entryMatch in EntryItem().Matches(slice))
      {
        string route = entryMatch.Groups["route"].Value;
        string body = entryMatch.Groups["body"].Value;

        Match linkMatch = EntryLink().Match(body);
        linkMatch.Success.ShouldBeTrue($"Entry {route} should render a RouteLink.");
        string href = linkMatch.Groups["href"].Value;
        string title = StripTags(linkMatch.Groups["title"].Value);

        Match descriptionMatch = EntryDescription().Match(body);
        string description = descriptionMatch.Success ? StripTags(descriptionMatch.Groups["desc"].Value) : "";

        routes.Add(route);
        allEntries.Add(new RenderedEntry(route, href, title, description));
      }

      groups.Add(new RenderedGroup(name, heading, routes));
    }

    return new RenderedSiteMap(groups, allEntries);
  }

  private static string StripTags(string html) => HtmlTag().Replace(html, "").Trim();

  private static ClaimsPrincipal PrincipalWith(string[] permissions) =>
    new(new ClaimsIdentity(
      [
        new Claim("sub", Guid.NewGuid().ToString()),
        .. permissions.Select(static permission => new Claim(PermissionIds.ClaimType, permission)),
      ],
      authenticationType: "test"));

  private sealed record RenderedEntry(string Route, string Href, string Title, string Description);

  private sealed record RenderedGroup(string Name, string Heading, IReadOnlyList<string> Routes);

  private sealed record RenderedSiteMap(IReadOnlyList<RenderedGroup> Groups, IReadOnlyList<RenderedEntry> Entries);

  private sealed class SiteMapHost : ComponentBase
  {
    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
      builder.OpenComponent<CascadingAuthenticationState>(0);
      builder.AddAttribute(1, "ChildContent", (RenderFragment)(child =>
      {
        child.OpenComponent<SiteMapPage>(0);
        child.CloseComponent();
      }));
      builder.CloseComponent();
    }
  }

  [GeneratedRegex("data-qa=\"SiteMapGroup\"[^>]*data-sitemap-group=\"(?<name>[^\"]+)\"")]
  private static partial Regex GroupSection();

  [GeneratedRegex("<h2\\b[^>]*>(?<heading>.*?)</h2>", RegexOptions.Singleline)]
  private static partial Regex GroupHeading();

  [GeneratedRegex("<li\\b[^>]*data-qa=\"SiteMapEntry\"[^>]*data-route=\"(?<route>[^\"]+)\"[^>]*>(?<body>.*?)</li>", RegexOptions.Singleline)]
  private static partial Regex EntryItem();

  [GeneratedRegex("<a\\b[^>]*href=\"(?<href>[^\"]+)\"[^>]*data-qa=\"SiteMapLink\"[^>]*>(?<title>.*?)</a>", RegexOptions.Singleline)]
  private static partial Regex EntryLink();

  [GeneratedRegex("<p\\b[^>]*class=\"twe-sitemap__description\"[^>]*>(?<desc>.*?)</p>", RegexOptions.Singleline)]
  private static partial Regex EntryDescription();

  [GeneratedRegex("<[^>]+>")]
  private static partial Regex HtmlTag();
}
