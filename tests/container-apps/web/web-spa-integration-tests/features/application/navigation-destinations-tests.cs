#region Purpose
// Tasks 300 / 537 / 556 / 557 / 558: the sidebar (NavMenu), the account menu (Profile), the shell
// footer (TimeWarpPage), the Site map page (SiteMapGroups / SiteMapPage), the Ctrl-K palette, and
// the agent's navigate and site_map tools agree for every principal from one generated
// PageRegistry, and no second hand-written page list reappears.
#endregion

#region Design
// C-create in-proc SPA ServiceProvider per principal (the palette tests' container shape), no
// Aspire. Four principals: administrator (every permission), plain user (the self-service
// permissions a signed-in person gets), developer, and anonymous. For each:
// - NavMenu is rendered with HtmlRenderer under the principal's cascaded authentication state and
//   its internal hrefs must equal NavigationDestinations.ForPlacementAsync(Sidebar + SidebarBottom)
//   and must exclude the four Account pages (/Profile, /Settings, /AgentLinks, /Feedback).
// - Profile is rendered with HtmlRenderer under the same auth state and its menu items must equal
//   NavigationDestinations.ForPlacementAsync(Account) above the hand-written Switch theme / Sign out
//   actions when signed in, and only Switch theme / Sign-in when signed out.
// - NavigationDestinations.ForPlacementAsync(Footer) returns /Feedback (for principals with
//   FeedbackFileSelf when postgres is enabled) and /SiteMap (anonymous).
// - SiteMapGroups.ForAsync groups the exact NavigationDestinations.ForAsync entries for the
//   same principal (task 558).
// - The Ctrl-K palette's Page rows (less Sign in) must equal NavigationDestinations.ForAsync (all
//   navigable pages across placements), in the same order.
// - The navigate enum and site_map rows on Home are that list, then every static
//   PageRegistry.ActionScopes route not already listed and permitted (task 537), then one row per
//   design-system part when permitted (task 446).
// Signed out, Sign in is the one extra row on the palette, navigate and site_map.
// Every registry page the principal may not open, unauthorized action page, unpermitted part url,
// Login while signed in, and unknown url are refused by navigate.
// Each principal's set is pinned: anonymous sees Home and Site map; plain user sees Home, Profile,
// Settings, AgentLinks, Feedback (when postgres), and Site map (with only Home in the sidebar and
// the account pages in the account menu); developer sees no Admin page and no Settings;
// administrator sees every registry page.
// The guard reads agent sources (agent/** and page-agent-context.cs) to ensure no hand-written
// route literals or page type/member references reappear.
// The registry test checks typed [Nav] rules: NavGroups match NavGroup enum declaration order and
// placements, Main renders flat (Title == "") with only HomePage, Account has Profile/Settings/
// AgentLinks/Feedback in that exact order, every group has strictly increasing unique Order values,
// no page repeats a group, and ActionScopes / WebMcpDiscoveryCatalog agree with the catalog.
#endregion

namespace NavigationDestinations_;

using System.Security.Claims;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using TimeWarp.Architecture;
using TimeWarp.Architecture.Components;
using TimeWarp.Architecture.Features;

[TestTag("Unit")]
internal partial class Destinations_Should_
{
  private static readonly string[] PlainUser =
  [
    PermissionIds.ProfileRead,
    PermissionIds.SettingsRead,
    PermissionIds.FeedbackFileSelf,
    PermissionIds.AgentLinkManageSelf,
  ];

  private static readonly string[] Developer = [PermissionIds.DeveloperAccess, PermissionIds.DeveloperClaimsRead];

  private static readonly HashSet<string> ProseBackticks = ["tools", "status", "stub"];

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Destinations_Should_>();

  public static async Task Match_Across_Menu_Palette_And_Agent_For_Administrator()
  {
    string[] destinations = await AssertSameDestinationsAsync([.. PermissionIds.All], "Administrator");
    destinations.ShouldBe([.. PageRegistry.All.Select(static page => page.Url)]);
  }

  public static async Task Match_Across_Menu_Palette_And_Agent_For_Plain_User()
  {
    string[] destinations = await AssertSameDestinationsAsync(PlainUser, "PlainUser");
#if postgres
    destinations.ShouldBe(["/", "/Profile", "/Settings", "/AgentLinks", "/Feedback", "/SiteMap"]);
#else
    destinations.ShouldBe(["/", "/Profile", "/Settings", "/AgentLinks", "/SiteMap"]);
#endif
  }

  public static async Task Match_Across_Menu_Palette_And_Agent_For_Developer()
  {
    string[] destinations = await AssertSameDestinationsAsync(Developer, "Developer");
    destinations.ShouldContain("/");
    destinations.ShouldNotContain("/Settings");
    destinations.ShouldAllBe(static url => !url.StartsWith("/Admin", StringComparison.OrdinalIgnoreCase));
  }

  public static async Task Keep_External_In_The_Primary_Nav()
  {
    PageRegistry.ForPlacement(NavPlacement.SidebarBottom).ShouldBeEmpty();

    using DestinationSpa anonymous = new(null);
    string signedOut = await MenuHtmlAsync(anonymous.ServiceProvider, anonymous.User);
    AssertExternalFollowsHome(signedOut);

    using DestinationSpa administrator = new([.. PermissionIds.All]);
    string signedIn = await MenuHtmlAsync(administrator.ServiceProvider, administrator.User);
    string primary = PrimaryNav(signedIn);
    primary.ShouldContain("/DesignSystem");
    primary.ShouldContain("https://thefreezeteam.com/");
    primary.IndexOf("/DesignSystem", StringComparison.Ordinal)
      .ShouldBeLessThan(primary.IndexOf("https://thefreezeteam.com/", StringComparison.Ordinal));
    signedIn.ShouldNotContain("aria-label=\"Pinned\"");
    signedIn.ShouldNotContain("twe-nav--pin");
  }

  public static async Task Match_Across_Menu_Palette_And_Agent_For_Anonymous()
  {
    string[] destinations = await AssertSameDestinationsAsync(null, "Anonymous");
    destinations.ShouldBe(["/", "/SiteMap"]);
  }

  public static async Task Include_Every_Off_Page_Offer_In_The_Site_Map_For_An_Administrator()
  {
    using DestinationSpa spa = new([.. PermissionIds.All]);
    using SpaTestScope scope = SpaTestScope.Create(spa);
    IAuthorizationService authorization = scope.ServiceProvider.GetRequiredService<IAuthorizationService>();
    IActionCatalog catalog = scope.ServiceProvider.GetRequiredService<IActionCatalog>();
    ClaimsPrincipal user = spa.User;

    PageRegistry.All.ShouldNotBeEmpty();
    PageRegistry.ActionScopes.ShouldNotBeEmpty();
    catalog.Entries.ShouldNotBeEmpty();

    IReadOnlyList<CatalogAgentTool> tools = await CatalogAgentToolSet.SelectAsync
    (
      user,
      authorization,
      catalog.Entries,
      "/",
      CancellationToken.None
    );
    IReadOnlyList<AgentSiteMap.Destination> destinations =
      await AgentSiteMap.DestinationsAsync(user, authorization, "/");
    HashSet<string> urls = new(destinations.Select(static destination => destination.Route), StringComparer.Ordinal);
    CatalogAgentTool navigate = tools.Single(tool => tool.Name == AgentNavigate.ToolName);
    JsonNode schema = JsonNode.Parse(navigate.InputSchema).ShouldNotBeNull();
    HashSet<string> enumerated = new
    (
      schema["properties"]!["url"]!["enum"]!.AsArray().Select(static node => node!.GetValue<string>()),
      StringComparer.Ordinal
    );

    bool sawCreateRole = false;
    int offers = 0;
    foreach (CatalogAgentTool tool in tools)
    {
      if (tool.OffPageRoute is not { } route)
      {
        continue;
      }

      offers++;
      urls.ShouldContain(route, tool.Name);
      enumerated.ShouldContain(route, tool.Name);
      (await AgentNavigate.FindAsync(user, authorization, "/", route)).ShouldNotBeNull(tool.Name);
      AgentNavigate.Result result = await AgentNavigate.InvokeAsync
      (
        user,
        authorization,
        scope.Store,
        "/",
        new Dictionary<string, object?> { ["url"] = route },
        CancellationToken.None
      );
      result.Navigated.ShouldBeTrue(tool.Name);
      result.Error.ShouldBeNull(tool.Name);
      result.Destination.ShouldBe(route, tool.Name);
      if (tool.Name == "Prefill.Role.CreateRole")
      {
        route.ShouldBe("/Admin/Roles/New");
        sawCreateRole = true;
      }
    }

    offers.ShouldBeGreaterThan(0);
    sawCreateRole.ShouldBeTrue();
    string summary = AgentSiteMap.Summary(destinations, AgentAskInstructions.SiteMapCap);
    summary.ShouldContain("/Admin/Roles/New");
    string instructions = AgentAskInstructions.For("Ask", summary, "Home");
    instructions.Length.ShouldBeLessThan(AgentAskInstructions.MaxLength);
    (AgentAskInstructions.MaxLength - instructions.Length).ShouldBeGreaterThan(1_000);
  }

  public static async Task Omit_New_Role_When_The_Principal_Cannot_Manage_Roles()
  {
    await AssertNewRoleHiddenAsync(null, "Anonymous");
    await AssertNewRoleHiddenAsync(PlainUser, "PlainUser");
  }

  public static Task Keep_Page_Knowledge_Out_Of_The_Agent_Sources()
  {
    string agent = RepoFile("source", "container-apps", "web", "projects", "web-spa", "features", "application", "agent");
    List<string> files = [.. Directory.GetFiles(agent, "*.cs", SearchOption.AllDirectories)];
    files.Add(RepoFile("source", "container-apps", "web", "projects", "web-spa", "components", "page-agent-context.cs"));
    files.Count.ShouldBeGreaterThan(10);
    List<string> offenders = [];
    foreach (string file in files)
    {
      int number = 0;
      foreach (string line in File.ReadAllLines(file))
      {
        number++;
        string code = line.TrimStart();
        if (code.StartsWith("//", StringComparison.Ordinal))
        {
          continue;
        }

        if (RouteLiteral().IsMatch(code) || PageTypeOf().IsMatch(code) || PageNameOf().IsMatch(code) || PageMember().IsMatch(code))
        {
          offenders.Add($"{Path.GetFileName(file)}:{number}: {code}");
        }
      }
    }

    offenders.ShouldBeEmpty("Page routes and page types belong on [Page] and [Nav], not in agent code.");
    return Task.CompletedTask;
  }

  public static async Task Arrange_NavGroups_By_Enum_Order_And_Item_Order_And_Name_Catalog_Actions()
  {
    PageRegistry.NavGroups.Select(static g => g.Name).ShouldBe(Enum.GetNames<NavGroup>());

    int previousGroupOrder = -1;
    foreach (PageNavGroup group in PageRegistry.NavGroups)
    {
      group.Order.ShouldBeGreaterThan(previousGroupOrder, group.Name);
      previousGroupOrder = group.Order;
      group.Pages.ShouldNotBeEmpty(group.Name);

      int previousItemOrder = int.MinValue;
      foreach (PageRegistryEntry entry in group.Pages)
      {
        PageNavPlacement placement = entry.NavPlacements.Single(p => p.GroupName == group.Name);
        placement.Placement.ShouldBe(group.Placement, entry.PageType.Name);
        placement.GroupTitle.ShouldBe(group.Title, entry.PageType.Name);
        placement.Order.ShouldBeGreaterThan(previousItemOrder, $"{group.Name}/{entry.PageType.Name}");
        previousItemOrder = placement.Order;
      }
    }

    PageNavGroup main = PageRegistry.NavGroups.Single(static g => g.Name == nameof(NavGroup.Main));
    main.Placement.ShouldBe(NavPlacement.Sidebar);
    main.Title.ShouldBe("");
    main.Pages.Select(static p => p.Url).ShouldBe(["/"]);

    PageNavGroup account = PageRegistry.NavGroups.Single(static g => g.Name == nameof(NavGroup.Account));
    account.Placement.ShouldBe(NavPlacement.Account);
    account.Title.ShouldBe("Account");
    account.Pages.Select(static p => p.Url).ShouldBe(AccountRoutes);
    account.Pages.ShouldAllBe(static p => p.NavIcon != null);

    PageNavGroup footer = PageRegistry.NavGroups.Single(static g => g.Name == nameof(NavGroup.Footer));
    footer.Placement.ShouldBe(NavPlacement.Footer);
    footer.Title.ShouldBe("Resources");
#if postgres
    footer.Pages.Select(static p => p.Url).ShouldBe(["/Feedback", "/SiteMap"]);
#else
    footer.Pages.Select(static p => p.Url).ShouldBe(["/SiteMap"]);
#endif

    PageRegistry.ForPlacement(NavPlacement.Sidebar).Select(static g => g.Name)
      .ShouldBe([nameof(NavGroup.Main), nameof(NavGroup.Admin), nameof(NavGroup.Demos), nameof(NavGroup.Developer)]);
    PageRegistry.ForPlacement(NavPlacement.Account).Select(static g => g.Name)
      .ShouldBe([nameof(NavGroup.Account)]);
    PageRegistry.ForPlacement(NavPlacement.Footer).Select(static g => g.Name)
      .ShouldBe([nameof(NavGroup.Footer)]);
    PageRegistry.ForPlacement(NavPlacement.SidebarBottom).ShouldBeEmpty();

    foreach (PageRegistryEntry entry in PageRegistry.All)
    {
      entry.NavPlacements.Select(static p => p.GroupName).ShouldBeUnique(entry.PageType.Name);
    }

    using DestinationSpa spa = new(null);
    IActionCatalog catalog = spa.ServiceProvider.GetRequiredService<IActionCatalog>();
    IAuthorizationService authorization = spa.ServiceProvider.GetRequiredService<IAuthorizationService>();
    PageRegistry.ActionScopes.ShouldNotBeEmpty();
    List<(string Route, string[] Tools)> expectedRoutes = [];
    foreach (PageActionScope scope in PageRegistry.ActionScopes)
    {
      scope.RouteTemplates.ShouldNotBeEmpty(scope.PageType.Name);
      List<string> tools = [];
      foreach (Type action in scope.ActionTypes)
      {
        ActionCatalogEntry entry = catalog.Entries.Single(candidate => candidate.ActionType == action);
        WebMcpDiscoveryCatalog.CatalogName(action).ShouldBe(entry.Name, action.FullName);
        if (entry.Visibility.HasFlag(ActionVisibility.Agent))
        {
          tools.Add(entry.Name);
        }
      }

      if (tools.Count == 0)
      {
        continue;
      }

      string[] published = [.. tools];
      foreach (string routeTemplate in scope.RouteTemplates)
      {
        expectedRoutes.Add((routeTemplate, published));
      }
    }

    PageAgentScope.ActionTypesFor("/Settings").ShouldNotBeEmpty();
    PageAgentScope.ActionTypesFor("/").ShouldBeEmpty();
#if postgres
    PageAgentScope.ActionTypesFor($"/Feedback/{Guid.NewGuid():D}").ShouldNotBeEmpty();
#endif
    PageAgentScope.ActionTypesFor("/Feedback/not-a-guid").ShouldBeEmpty();
    PageAgentScope.ActionTypesFor("/FeedbackExtra").ShouldBeEmpty();

    string json = await WebMcpDiscoveryCatalog.DocumentJsonAsync(spa.User, authorization, catalog.Entries, "/");
    JsonNode document = JsonNode.Parse(json).ShouldNotBeNull();
    document["transport"]!.GetValue<string>().ShouldBe(WebMcpDiscoveryCatalog.Transport);
    document["backendMcp"]!["capabilitiesTools"]!.GetValue<bool>().ShouldBeFalse();
    document["pageLoadTool"]!.GetValue<string>().ShouldBe(AgentNavigate.ToolName);
    string[] everyPage = [.. document["everyPageTools"]!.AsArray().Select(static node => node!.GetValue<string>())];
    everyPage.ShouldBe([AgentNavigate.ToolName, AgentSiteMap.ToolName, PageAgentContext.ToolName]);
    document["inspector"]!["featureDetect"]!.GetValue<string>().ShouldBe(WebMcpDiscoveryCatalog.FeatureDetect);
    document["inspector"]!["polyfill"]!.GetValue<string>().ShouldBe(WebMcpDiscoveryCatalog.Polyfill);
    document["inspector"]!["trace"]!.GetValue<string>().ShouldBe(WebMcpDiscoveryCatalog.Trace);

    JsonArray routes = document["routeScopedTools"]!.AsArray();
    routes.Count.ShouldBe(expectedRoutes.Count);
    for (int index = 0; index < expectedRoutes.Count; index++)
    {
      routes[index]!["routeTemplate"]!.GetValue<string>().ShouldBe(expectedRoutes[index].Route);
      string[] documented = [.. routes[index]!["tools"]!.AsArray().Select(static node => node!.GetValue<string>())];
      documented.ShouldBe(expectedRoutes[index].Tools, expectedRoutes[index].Route);
    }

    string[] publishedTools =
    [
      .. routes.SelectMany(static node => node!["tools"]!.AsArray().Select(static tool => tool!.GetValue<string>()))
    ];
    publishedTools.ShouldContain("Credentials.AddPasskey");
    publishedTools.ShouldNotContain("Credentials.AddExistingPasskey");
    publishedTools.ShouldNotContain("Credentials.LinkMicrosoft365");

    IReadOnlyList<AgentSiteMap.Destination> destinations =
      await AgentSiteMap.DestinationsAsync(spa.User, authorization, "/");
    string[] documentedDestinations =
      [.. document["anonymousDestinations"]!.AsArray().Select(static node => node!["url"]!.GetValue<string>())];
    documentedDestinations.ShouldBe(destinations.Select(static destination => destination.Route).ToArray());

    string pageLoad = await WebMcpDiscoveryCatalog.PageLoadJsonAsync(spa.User, authorization, "/");
    JsonNode load = JsonNode.Parse(pageLoad).ShouldNotBeNull();
    load["name"]!.GetValue<string>().ShouldBe(AgentNavigate.ToolName);
    load["requiresApproval"]!.GetValue<bool>().ShouldBeTrue();
    load["refusal"]!.GetValue<string>().ShouldBe(AgentNavigate.Refusal);
    string[] enumerated = [.. load["inputSchema"]!["properties"]!["url"]!["enum"]!.AsArray().Select(static node => node!.GetValue<string>())];
    enumerated.ShouldBe(documentedDestinations);
  }

  public static async Task WebMcp_Sections_Should_Cite_Only_Published_Tools_And_Routes()
  {
    using DestinationSpa spa = new(null);
    IActionCatalog catalog = spa.ServiceProvider.GetRequiredService<IActionCatalog>();
    IAuthorizationService authorization = spa.ServiceProvider.GetRequiredService<IAuthorizationService>();
    string json = await WebMcpDiscoveryCatalog.DocumentJsonAsync(spa.User, authorization, catalog.Entries, "/");
    JsonNode document = JsonNode.Parse(json).ShouldNotBeNull();
    HashSet<string> tools = [document["pageLoadTool"]!.GetValue<string>()];
    foreach (JsonNode? node in document["everyPageTools"]!.AsArray())
    {
      tools.Add(node!.GetValue<string>());
    }

    HashSet<string> routes = [];
    foreach (JsonNode? node in document["routeScopedTools"]!.AsArray())
    {
      routes.Add(node!["routeTemplate"]!.GetValue<string>());
      foreach (JsonNode? tool in node["tools"]!.AsArray())
      {
        tools.Add(tool!.GetValue<string>());
      }
    }

    string[] markdownFiles =
    [
      RepoFile("source", "container-apps", "web", "projects", "web-spa", "wwwroot", "llms.txt"),
      RepoFile("source", "container-apps", "web", "projects", "web-spa", "wwwroot", "auth.md"),
      RepoFile
      (
        "source",
        "container-apps",
        "web",
        "projects",
        "web-spa",
        "wwwroot",
        ".well-known",
        "agent-skills",
        "host-discovery",
        "SKILL.md"
      ),
    ];

    foreach (string markdownFile in markdownFiles)
    {
      string section = WebMcpSection(File.ReadAllText(markdownFile));
      int citations = 0;
      foreach (Match match in CatalogToolCitation().Matches(section))
      {
        citations++;
        tools.ShouldContain(match.Groups[1].Value, markdownFile);
      }

      foreach (Match match in ShortToolCitation().Matches(section))
      {
        string name = match.Groups[1].Value;
        if (ProseBackticks.Contains(name))
        {
          continue;
        }

        citations++;
        tools.ShouldContain(name, markdownFile);
      }

      foreach (Match match in PascalRouteCitation().Matches(section))
      {
        citations++;
        string cited = match.Groups[1].Value;
        routes.Any
        (
          template => template.Equals(cited, StringComparison.Ordinal)
            || template.StartsWith(cited + "/", StringComparison.Ordinal)
        ).ShouldBeTrue($"{markdownFile} names {cited}");
      }

      citations.ShouldBeGreaterThan(0, markdownFile);
    }
  }
}
