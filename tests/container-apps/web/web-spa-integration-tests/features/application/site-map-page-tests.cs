#region Purpose
// Render and unit proof: /SiteMap renders every NavigationDestinations entry the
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
// Group_By_NavGroup_Order_Item_Order_First_Group_Only_And_Unplaced_Last: Pass deliberately scrambled order plus a duplicate entry.
#endregion

namespace SiteMapPage_;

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
    PageRegistry.All.Single(static pageRegistryEntry => pageRegistryEntry.PageType.Name == "SiteMapPage").RouteTemplate.ShouldBe("/SiteMap");
    ClaimsPrincipal adminClaimsPrincipal = PrincipalWith([.. PermissionIds.All]);
    (RenderedSiteMap renderedSiteMap, IReadOnlyList<PageRegistryEntry> expected) = await RenderAndCompareAsync(adminClaimsPrincipal);

    renderedSiteMap.Groups.Select(static renderedGroup => renderedGroup.Name).ShouldBe(Enum.GetNames<NavGroup>());
    renderedSiteMap.Groups.Select(static renderedGroup => renderedGroup.Heading).ShouldBe(["General", "Account", "Admin", "Demos", "Developer", "Resources"]);
    renderedSiteMap.Entries.Select(static renderedEntry => renderedEntry.Route).ShouldBe([.. expected.Select(static pageRegistryEntry => pageRegistryEntry.Url)]);
    renderedSiteMap.Entries.Select(static renderedEntry => renderedEntry.Route).ShouldBeUnique();
    renderedSiteMap.Groups.ShouldNotContain(static renderedGroup => renderedGroup.Name == SiteMapGroups.UnplacedHeading);

#if postgres
    renderedSiteMap.Groups.Single(static renderedGroup => renderedGroup.Name == nameof(NavGroup.Account)).Routes.ShouldContain("/Feedback");
    renderedSiteMap.Groups.Single(static renderedGroup => renderedGroup.Name == nameof(NavGroup.Footer)).Routes.ShouldBe(["/SiteMap"]);
#else
    renderedSiteMap.Groups.Single(static renderedGroup => renderedGroup.Name == nameof(NavGroup.Footer)).Routes.ShouldBe(["/SiteMap"]);
#endif
  }

  public static async Task Show_Directory_Sync_When_Offered_After_First_Render()
  {
    await using ServiceProvider serviceProvider = StaticRenderHost.CreateServices(userClaimsPrincipal: PrincipalWith([.. PermissionIds.All])).BuildServiceProvider();
    await using HtmlRenderer htmlRenderer = new(serviceProvider, serviceProvider.GetRequiredService<ILoggerFactory>());
    await htmlRenderer.Dispatcher.InvokeAsync(async () =>
    {
      SiteMapPage? siteMapPage = null;
      HtmlRootComponent htmlRootComponent = await htmlRenderer.RenderComponentAsync<CascadingAuthenticationState>(
        ParameterView.FromDictionary(new Dictionary<string, object?>
        {
          ["ChildContent"] = (RenderFragment)(renderTreeBuilder =>
          {
            renderTreeBuilder.OpenComponent<SiteMapPage>(0);
            renderTreeBuilder.AddComponentReferenceCapture(1, component => siteMapPage = (SiteMapPage)component);
            renderTreeBuilder.CloseComponent();
          })
        }));
      string[] Routes() => [.. ParseSiteMap(htmlRootComponent.ToHtmlString()).Entries.Select(static renderedEntry => renderedEntry.Route)];
      Routes().ShouldNotContain(MicrosoftAdministration.DirectoryRoute);
      SignInState signInState = serviceProvider.GetRequiredService<IStore>().GetState<SignInState>();
      typeof(SignInState).GetProperty(nameof(SignInState.DirectorySyncAvailable))!.SetValue(signInState, true);
      siteMapPage!.ReRender();
      Routes().ShouldContain(MicrosoftAdministration.DirectoryRoute);
    });
  }

  public static async Task Render_Exact_NavigationDestinations_For_Plain_User()
  {
    ClaimsPrincipal plainUserClaimsPrincipal = PrincipalWith(PlainUserPermissions);
    (RenderedSiteMap renderedSiteMap, IReadOnlyList<PageRegistryEntry> expected) = await RenderAndCompareAsync(plainUserClaimsPrincipal);

    renderedSiteMap.Groups.Select(static renderedGroup => renderedGroup.Name).ShouldBe([nameof(NavGroup.Main), nameof(NavGroup.Account), nameof(NavGroup.Footer)]);
#if postgres
    expected.Select(static pageRegistryEntry => pageRegistryEntry.Url).ShouldBe(["/", "/Profile", "/Settings", "/AgentLinks", "/Feedback", "/SiteMap"]);
    renderedSiteMap.Groups.Single(static renderedGroup => renderedGroup.Name == nameof(NavGroup.Account)).Routes.ShouldBe(["/Profile", "/Settings", "/AgentLinks", "/Feedback"]);
#else
    expected.Select(static pageRegistryEntry => pageRegistryEntry.Url).ShouldBe(["/", "/Profile", "/Settings", "/AgentLinks", "/SiteMap"]);
    renderedSiteMap.Groups.Single(static renderedGroup => renderedGroup.Name == nameof(NavGroup.Account)).Routes.ShouldBe(["/Profile", "/Settings", "/AgentLinks"]);
#endif
    renderedSiteMap.Groups.Single(static renderedGroup => renderedGroup.Name == nameof(NavGroup.Footer)).Routes.ShouldBe(["/SiteMap"]);
  }

  public static async Task Render_Exact_NavigationDestinations_For_Developer()
  {
    ClaimsPrincipal developerClaimsPrincipal = PrincipalWith(DeveloperPermissions);
    (RenderedSiteMap renderedSiteMap, IReadOnlyList<PageRegistryEntry> expected) = await RenderAndCompareAsync(developerClaimsPrincipal);

    renderedSiteMap.Entries.Select(static renderedEntry => renderedEntry.Route).ShouldBe([.. expected.Select(static pageRegistryEntry => pageRegistryEntry.Url)]);
    renderedSiteMap.Groups.Select(static renderedGroup => renderedGroup.Name).ShouldNotContain(nameof(NavGroup.Admin));
    renderedSiteMap.Groups.Select(static renderedGroup => renderedGroup.Name).ShouldNotContain(nameof(NavGroup.Account));
    renderedSiteMap.Groups.Select(static renderedGroup => renderedGroup.Name).ShouldContain(nameof(NavGroup.Demos));
    renderedSiteMap.Groups.Select(static renderedGroup => renderedGroup.Name).ShouldContain(nameof(NavGroup.Developer));
    renderedSiteMap.Groups.Select(static renderedGroup => renderedGroup.Name).ShouldContain(nameof(NavGroup.Footer));
  }

  public static async Task Render_Exact_NavigationDestinations_For_Anonymous()
  {
    (RenderedSiteMap renderedSiteMap, IReadOnlyList<PageRegistryEntry> expected) = await RenderAndCompareAsync(userClaimsPrincipal: null);

    expected.Select(static pageRegistryEntry => pageRegistryEntry.Url).ShouldBe(["/", "/SiteMap"]);
    renderedSiteMap.Groups.Select(static renderedGroup => renderedGroup.Name).ShouldBe([nameof(NavGroup.Main), nameof(NavGroup.Footer)]);
    renderedSiteMap.Groups.Select(static renderedGroup => renderedGroup.Heading).ShouldBe(["General", "Resources"]);
    renderedSiteMap.Groups[0].Routes.ShouldBe(["/"]);
    renderedSiteMap.Groups[1].Routes.ShouldBe(["/SiteMap"]);
  }

  public static Task Group_By_NavGroup_Order_Item_Order_First_Group_Only_And_Unplaced_Last()
  {
    PageRegistryEntry unplacedZPageRegistryEntry = new(typeof(object), "/Zeta", "/Zeta", "Zeta", null, "", "Hidden zeta page.");
    PageRegistryEntry unplacedAPageRegistryEntry = new(typeof(string), "/Alpha", "/Alpha", "Alpha", null, "", "Hidden alpha page.");
    PageRegistryEntry footerSecondPageRegistryEntry = new(typeof(int), "/SiteMap", "/SiteMap", "Site map", null, "", "Every page.")
    {
      NavPlacements = [new(NavPlacement.Footer, "Footer", "Resources", GroupOrder: 5, Order: 2)],
    };
    PageRegistryEntry multiGroupPageRegistryEntry = new(typeof(long), "/Feedback", "/Feedback", "Feedback", null, "", "File feedback.")
    {
      NavPlacements =
      [
        new(NavPlacement.Account, "Account", "Account", GroupOrder: 1, Order: 4),
        new(NavPlacement.Footer, "Footer", "Resources", GroupOrder: 5, Order: 1),
      ],
    };
    PageRegistryEntry accountFirstPageRegistryEntry = new(typeof(short), "/Profile", "/Profile", "Profile", null, "", "View profile.")
    {
      NavPlacements = [new(NavPlacement.Account, "Account", "Account", GroupOrder: 1, Order: 1)],
    };
    PageRegistryEntry flatMainPageRegistryEntry = new(typeof(byte), "/", "/", "Home", null, "", "Welcome.")
    {
      NavPlacements = [new(NavPlacement.Sidebar, "Main", "", GroupOrder: 0, Order: 1)],
    };

    IReadOnlyList<SiteMapGroup> groups = SiteMapGroups.Group(
      [unplacedZPageRegistryEntry, footerSecondPageRegistryEntry, multiGroupPageRegistryEntry, unplacedAPageRegistryEntry, accountFirstPageRegistryEntry, flatMainPageRegistryEntry, multiGroupPageRegistryEntry]);

    groups.Select(static siteMapGroup => siteMapGroup.Name).ShouldBe(["Main", "Account", "Footer", SiteMapGroups.UnplacedHeading]);
    groups.Select(static siteMapGroup => siteMapGroup.Heading).ShouldBe([SiteMapGroups.UntitledGroupHeading, "Account", "Resources", SiteMapGroups.UnplacedHeading]);
    groups[0].Pages.Select(static pageRegistryEntry => pageRegistryEntry.Url).ShouldBe(["/"]);
    groups[1].Pages.Select(static pageRegistryEntry => pageRegistryEntry.Url).ShouldBe(["/Profile", "/Feedback"]);
    groups[2].Pages.Select(static pageRegistryEntry => pageRegistryEntry.Url).ShouldBe(["/SiteMap"]);
    groups[3].Pages.Select(static pageRegistryEntry => pageRegistryEntry.Url).ShouldBe(["/Alpha", "/Zeta"]);

    groups.SelectMany(static siteMapGroup => siteMapGroup.Pages).Select(static pageRegistryEntry => pageRegistryEntry.Url).ShouldBeUnique();
    return Task.CompletedTask;
  }

  private static async Task<(RenderedSiteMap Rendered, IReadOnlyList<PageRegistryEntry> Expected)> RenderAndCompareAsync(ClaimsPrincipal? userClaimsPrincipal)
  {
    ClaimsPrincipal effectiveUserClaimsPrincipal = userClaimsPrincipal ?? new ClaimsPrincipal(new ClaimsIdentity());
    await using ServiceProvider serviceProvider = StaticRenderHost.CreateServices(userClaimsPrincipal: userClaimsPrincipal).BuildServiceProvider();
    IAuthorizationService authorizationService = serviceProvider.GetRequiredService<IAuthorizationService>();
    IReadOnlyList<PageRegistryEntry> expected = await NavigationDestinations.ForAsync(effectiveUserClaimsPrincipal, authorizationService);

    await using HtmlRenderer htmlRenderer = new(serviceProvider, serviceProvider.GetRequiredService<ILoggerFactory>());
    string html = await htmlRenderer.Dispatcher.InvokeAsync(async () =>
    {
      HtmlRootComponent htmlRootComponent = await htmlRenderer.RenderComponentAsync<SiteMapHost>();
      await htmlRootComponent.QuiescenceTask;
      return htmlRootComponent.ToHtmlString();
    });

    string decoded = WebUtility.HtmlDecode(html);
    RenderedSiteMap renderedSiteMap = ParseSiteMap(decoded);

    renderedSiteMap.Entries.Count.ShouldBe(expected.Count);
    renderedSiteMap.Entries.Select(static renderedEntry => renderedEntry.Route).ShouldBe([.. expected.Select(static pageRegistryEntry => pageRegistryEntry.Url)]);
    renderedSiteMap.Entries.Select(static renderedEntry => renderedEntry.Href).ShouldBe([.. expected.Select(static pageRegistryEntry => pageRegistryEntry.Url)]);
    renderedSiteMap.Entries.Select(static renderedEntry => renderedEntry.Title).ShouldBe([.. expected.Select(static pageRegistryEntry => pageRegistryEntry.Title)]);
    renderedSiteMap.Entries.Select(static renderedEntry => renderedEntry.Description).ShouldBe([.. expected.Select(static pageRegistryEntry => pageRegistryEntry.Description)]);

    return (renderedSiteMap, expected);
  }

  private static RenderedSiteMap ParseSiteMap(string html)
  {
    List<RenderedGroup> groups = [];
    List<RenderedEntry> allEntries = [];

    MatchCollection groupMatchCollection = GroupSection().Matches(html);
    for (int index = 0; index < groupMatchCollection.Count; index++)
    {
      Match match = groupMatchCollection[index];
      string name = match.Groups["name"].Value;
      int start = match.Index;
      int end = index + 1 < groupMatchCollection.Count ? groupMatchCollection[index + 1].Index : html.Length;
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
      builder.AddAttribute(1, "ChildContent", (RenderFragment)(childRenderTreeBuilder =>
      {
        childRenderTreeBuilder.OpenComponent<SiteMapPage>(0);
        childRenderTreeBuilder.CloseComponent();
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
