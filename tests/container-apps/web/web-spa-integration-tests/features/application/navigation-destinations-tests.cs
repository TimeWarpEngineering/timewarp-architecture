#region Purpose
// The sidebar (NavMenu), the account menu (Profile), the shell
// footer (TimeWarpPage), the Site map page (SiteMapGroups / SiteMapPage), the Ctrl-K palette, and
// the agent's navigate and site_map tools agree for every principal from one generated
// PageRegistry, and no second hand-written page list reappears.
#endregion

#region Design
// C-create in-proc SPA ServiceProvider per principal (the palette tests' container shape), no
// Aspire. Four principals: administrator (every permission), plain user (the self-service
// permissions a signed-in person gets), developer, and anonymous. For each:
// NavMenu is rendered with HtmlRenderer under the principal's cascaded authentication state and
// its internal hrefs must equal NavigationDestinations.ForPlacementAsync(Sidebar + SidebarBottom)
// and must exclude the four Account pages (/Profile, /Settings, /AgentLinks, /Feedback).
// Profile is rendered with HtmlRenderer under the same auth state and its menu items must equal
// NavigationDestinations.ForPlacementAsync(Account) above the hand-written Switch theme / Sign out
// actions when signed in, and only Switch theme / Sign-in when signed out.
// NavigationDestinations.ForPlacementAsync(Footer) returns /Feedback (for principals with
// FeedbackFileSelf when postgres is enabled) and /SiteMap (anonymous).
// SiteMapGroups.ForAsync groups the exact NavigationDestinations.ForAsync entries for the
// same principal.
// The Ctrl-K palette's Page rows (less Sign in) must equal NavigationDestinations.ForAsync (all
// navigable pages across placements), in the same order.
// The navigate enum and site_map rows on Home are that list, then every static
// PageRegistry.ActionScopes route not already listed and permitted, then one row per
// design-system part when permitted.
// Signed out, Sign in is the one extra row on the palette, navigate and site_map.
// Every registry page the principal may not open, unauthorized action page, unpermitted part url,
// Login while signed in, and unknown url are refused by navigate.
// Each principal's set is pinned: anonymous sees Home and Site map; plain user sees Home, Profile,
// Settings, AgentLinks, Feedback (when postgres), and Site map (with only Home in the sidebar and
// the account pages in the account menu); developer sees no Admin page and no Settings;
// administrator sees every available registry page.
// The guard reads agent sources (agent/** and page-agent-context.cs) to ensure no hand-written
// route literals or page type/member references reappear.
// The registry test checks typed [Nav] rules: NavGroups match NavGroup enum declaration order and
// placements, Main renders flat (Title == "") with only HomePage, Account has Profile/Settings/
// AgentLinks/Feedback in that exact order, every group has strictly increasing unique Order values,
// no page repeats a group, and ActionScopes / WebMcpDiscoveryCatalog agree with the catalog.
// The WebMCP sections of llms.txt and auth.md cite only published tools and routes. The
// host-discovery agent skill is generated from WebMcpDiscoveryCatalog.AgentToolRouteTemplates and
// the tool-name constants (task 628), so it is not a hand-written file here; the web-server
// readiness drift test checks the paths it serves.
#endregion

namespace NavigationDestinations_;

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
    destinations.ShouldNotContain(MicrosoftAdministration.DirectoryRoute);
    string[] configured = await AssertSameDestinationsAsync([.. PermissionIds.All], "Configured administrator", directoryAvailable: true);
    IEnumerable<PageRegistryEntry> productionPages = PageRegistry.All.Where(static pageRegistryEntry => pageRegistryEntry.Url != MailExplorer.Route);
    configured.ShouldBe([.. productionPages.Select(static pageRegistryEntry => pageRegistryEntry.Url)]);
    destinations.ShouldBe([.. productionPages.Where(pageRegistryEntry => pageRegistryEntry.Url != MicrosoftAdministration.DirectoryRoute).Select(static pageRegistryEntry => pageRegistryEntry.Url)]);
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

  public static async Task Keep_Document_Base_For_Menu_And_Route_Actions()
  {
    using DestinationSpa destinationSpa = new([.. PermissionIds.All], "http://localhost/o/alpha/");
    using SpaTestScope spaTestScope = SpaTestScope.Create(destinationSpa);
    NavigationManager navigationManager = spaTestScope.ServiceProvider.GetRequiredService<NavigationManager>();
    string menu = await MenuHtmlAsync(spaTestScope.ServiceProvider, destinationSpa.UserClaimsPrincipal);
    menu.ShouldContain("/o/alpha/DesignSystem");
    menu.ShouldContain("https://thefreezeteam.com/");
    await spaTestScope.Send(new RouteState.ChangeRouteActionSet.Action("/Counter?view=1#tab"));
    navigationManager.Uri.ShouldBe("http://localhost/o/alpha/Counter?view=1#tab");
    await spaTestScope.Send(new RouteState.ChangeRouteActionSet.Action("/o/alpha/Settings"));
    navigationManager.Uri.ShouldBe("http://localhost/o/alpha/Settings");
  }

  public static async Task Open_New_Role_Under_The_Document_Base()
  {
    using DestinationSpa destinationSpa = new([.. PermissionIds.All], "http://localhost/o/alpha/");
    using SpaTestScope spaTestScope = SpaTestScope.Create(destinationSpa);
    await spaTestScope.Send(new RoleState.OpenNewRoleActionSet.Action());
    spaTestScope.ServiceProvider.GetRequiredService<NavigationManager>().Uri.ShouldBe("http://localhost/o/alpha/Admin/Roles/New");
  }

  public static async Task Keep_External_In_The_Primary_Nav()
  {
    PageRegistry.ForPlacement(NavPlacement.SidebarBottom).ShouldBeEmpty();

    using DestinationSpa anonymousDestinationSpa = new(null);
    string signedOut = await MenuHtmlAsync(anonymousDestinationSpa.ServiceProvider, anonymousDestinationSpa.UserClaimsPrincipal);
    AssertExternalFollowsHome(signedOut);

    using DestinationSpa administratorDestinationSpa = new([.. PermissionIds.All]);
    string signedIn = await MenuHtmlAsync(administratorDestinationSpa.ServiceProvider, administratorDestinationSpa.UserClaimsPrincipal);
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
    using DestinationSpa destinationSpa = new([.. PermissionIds.All]);
    using SpaTestScope spaTestScope = SpaTestScope.Create(destinationSpa);
    IAuthorizationService authorizationService = spaTestScope.ServiceProvider.GetRequiredService<IAuthorizationService>();
    IActionCatalog actionCatalog = spaTestScope.ServiceProvider.GetRequiredService<IActionCatalog>();
    ClaimsPrincipal userClaimsPrincipal = destinationSpa.UserClaimsPrincipal;

    PageRegistry.All.ShouldNotBeEmpty();
    PageRegistry.ActionScopes.ShouldNotBeEmpty();
    actionCatalog.Entries.ShouldNotBeEmpty();

    IReadOnlyList<CatalogAgentTool> tools = await CatalogAgentToolSet.SelectAsync
    (
      userClaimsPrincipal,
      authorizationService,
      actionCatalog.Entries,
      "/",
      CancellationToken.None
    );
    IReadOnlyList<AgentSiteMap.Destination> destinations =
      await AgentSiteMap.DestinationsAsync(userClaimsPrincipal, authorizationService, "/");
    HashSet<string> urls = new(destinations.Select(static destination => destination.Route), StringComparer.Ordinal);
    CatalogAgentTool navigateCatalogAgentTool = tools.Single(catalogAgentTool => catalogAgentTool.Name == AgentNavigate.ToolName);
    JsonNode schemaJsonNode = JsonNode.Parse(navigateCatalogAgentTool.InputSchema).ShouldNotBeNull();
    HashSet<string> enumerated = new
    (
      schemaJsonNode["properties"]!["url"]!["enum"]!.AsArray().Select(static jsonNode => jsonNode!.GetValue<string>()),
      StringComparer.Ordinal
    );

    bool sawCreateRole = false;
    int offers = 0;
    foreach (CatalogAgentTool catalogAgentTool in tools)
    {
      if (catalogAgentTool.OffPageRoute is not { } route)
      {
        continue;
      }

      offers++;
      urls.ShouldContain(route, catalogAgentTool.Name);
      enumerated.ShouldContain(route, catalogAgentTool.Name);
      (await AgentNavigate.FindAsync(userClaimsPrincipal, authorizationService, "/", route)).ShouldNotBeNull(catalogAgentTool.Name);
      AgentNavigate.Result result = await AgentNavigate.InvokeAsync
      (
        userClaimsPrincipal,
        authorizationService,
        spaTestScope.Store,
        "/",
        new Dictionary<string, object?> { ["url"] = route },
        CancellationToken.None
      );
      result.Navigated.ShouldBeTrue(catalogAgentTool.Name);
      result.Error.ShouldBeNull(catalogAgentTool.Name);
      result.Destination.ShouldBe(route, catalogAgentTool.Name);
      if (catalogAgentTool.Name == "Prefill.Role.CreateRole")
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
    PageRegistry.NavGroups.Select(static pageNavGroup => pageNavGroup.Name).ShouldBe(Enum.GetNames<NavGroup>());

    int previousGroupOrder = -1;
    foreach (PageNavGroup pageNavGroup in PageRegistry.NavGroups)
    {
      pageNavGroup.Order.ShouldBeGreaterThan(previousGroupOrder, pageNavGroup.Name);
      previousGroupOrder = pageNavGroup.Order;
      pageNavGroup.Pages.ShouldNotBeEmpty(pageNavGroup.Name);

      int previousItemOrder = int.MinValue;
      foreach (PageRegistryEntry pageRegistryEntry in pageNavGroup.Pages)
      {
        PageNavPlacement pageNavPlacement = pageRegistryEntry.NavPlacements.Single(pageNavPlacement => pageNavPlacement.GroupName == pageNavGroup.Name);
        pageNavPlacement.Placement.ShouldBe(pageNavGroup.Placement, pageRegistryEntry.PageType.Name);
        pageNavPlacement.GroupTitle.ShouldBe(pageNavGroup.Title, pageRegistryEntry.PageType.Name);
        pageNavPlacement.Order.ShouldBeGreaterThan(previousItemOrder, $"{pageNavGroup.Name}/{pageRegistryEntry.PageType.Name}");
        previousItemOrder = pageNavPlacement.Order;
      }
    }

    PageNavGroup mainPageNavGroup = PageRegistry.NavGroups.Single(static pageNavGroup => pageNavGroup.Name == nameof(NavGroup.Main));
    mainPageNavGroup.Placement.ShouldBe(NavPlacement.Sidebar);
    mainPageNavGroup.Title.ShouldBe("");
    mainPageNavGroup.Pages.Select(static pageRegistryEntry => pageRegistryEntry.Url).ShouldBe(["/"]);

    PageNavGroup accountPageNavGroup = PageRegistry.NavGroups.Single(static pageNavGroup => pageNavGroup.Name == nameof(NavGroup.Account));
    accountPageNavGroup.Placement.ShouldBe(NavPlacement.Account);
    accountPageNavGroup.Title.ShouldBe("Account");
    accountPageNavGroup.Pages.Select(static pageRegistryEntry => pageRegistryEntry.Url).ShouldBe(AccountRoutes);
    accountPageNavGroup.Pages.ShouldAllBe(static pageRegistryEntry => pageRegistryEntry.NavIcon != null);

    PageNavGroup footerPageNavGroup = PageRegistry.NavGroups.Single(static pageNavGroup => pageNavGroup.Name == nameof(NavGroup.Footer));
    footerPageNavGroup.Placement.ShouldBe(NavPlacement.Footer);
    footerPageNavGroup.Title.ShouldBe("Resources");
#if postgres
    footerPageNavGroup.Pages.Select(static pageRegistryEntry => pageRegistryEntry.Url).ShouldBe(["/Feedback", "/SiteMap"]);
#else
    footerPageNavGroup.Pages.Select(static pageRegistryEntry => pageRegistryEntry.Url).ShouldBe(["/SiteMap"]);
#endif

    PageRegistry.ForPlacement(NavPlacement.Sidebar).Select(static pageNavGroup => pageNavGroup.Name)
      .ShouldBe([nameof(NavGroup.Main), nameof(NavGroup.Admin), nameof(NavGroup.Demos), nameof(NavGroup.Developer)]);
    PageRegistry.ForPlacement(NavPlacement.Account).Select(static pageNavGroup => pageNavGroup.Name)
      .ShouldBe([nameof(NavGroup.Account)]);
    PageRegistry.ForPlacement(NavPlacement.Footer).Select(static pageNavGroup => pageNavGroup.Name)
      .ShouldBe([nameof(NavGroup.Footer)]);
    PageRegistry.ForPlacement(NavPlacement.SidebarBottom).ShouldBeEmpty();

    foreach (PageRegistryEntry entryPageRegistryEntry in PageRegistry.All)
    {
      entryPageRegistryEntry.NavPlacements.Select(static pageNavPlacement => pageNavPlacement.GroupName).ShouldBeUnique(entryPageRegistryEntry.PageType.Name);
    }

    using DestinationSpa destinationSpa = new(null);
    IActionCatalog actionCatalog = destinationSpa.ServiceProvider.GetRequiredService<IActionCatalog>();
    IAuthorizationService authorizationService = destinationSpa.ServiceProvider.GetRequiredService<IAuthorizationService>();
    PageRegistry.ActionScopes.ShouldNotBeEmpty();
    List<(string Route, string[] Tools)> expectedRoutes = [];
    foreach (PageActionScope pageActionScope in PageRegistry.ActionScopes)
    {
      pageActionScope.RouteTemplates.ShouldNotBeEmpty(pageActionScope.PageType.Name);
      List<string> tools = [];
      foreach (Type actionType in pageActionScope.ActionTypes)
      {
        ActionCatalogEntry actionCatalogEntry = actionCatalog.Entries.Single(actionCatalogEntry => actionCatalogEntry.ActionType == actionType);
        WebMcpDiscoveryCatalog.CatalogName(actionType).ShouldBe(actionCatalogEntry.Name, actionType.FullName);
        if (actionCatalogEntry.Visibility.HasFlag(ActionVisibility.Agent))
        {
          tools.Add(CatalogToolName.ToWire(actionCatalogEntry.Name));
        }
      }

      if (tools.Count == 0)
      {
        continue;
      }

      string[] published = [.. tools];
      foreach (string routeTemplate in pageActionScope.RouteTemplates)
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

    string json = await WebMcpDiscoveryCatalog.DocumentJsonAsync(destinationSpa.UserClaimsPrincipal, authorizationService, actionCatalog.Entries, "/");
    JsonNode documentJsonNode = JsonNode.Parse(json).ShouldNotBeNull();
    documentJsonNode["transport"]!.GetValue<string>().ShouldBe(WebMcpDiscoveryCatalog.Transport);
    documentJsonNode["backendMcp"]!["capabilitiesTools"]!.GetValue<bool>().ShouldBeTrue();
    documentJsonNode["pageLoadTool"]!.GetValue<string>().ShouldBe(AgentNavigate.ToolName);
    string[] everyPage = [.. documentJsonNode["everyPageTools"]!.AsArray().Select(static jsonNode => jsonNode!.GetValue<string>())];
    everyPage.ShouldBe([AgentNavigate.ToolName, AgentSiteMap.ToolName, PageAgentContext.ToolName]);
    documentJsonNode["inspector"]!["featureDetect"]!.GetValue<string>().ShouldBe(WebMcpDiscoveryCatalog.FeatureDetect);
    documentJsonNode["inspector"]!["polyfill"]!.GetValue<string>().ShouldBe(WebMcpDiscoveryCatalog.Polyfill);
    documentJsonNode["inspector"]!["trace"]!.GetValue<string>().ShouldBe(WebMcpDiscoveryCatalog.Trace);

    JsonArray routesJsonArray = documentJsonNode["routeScopedTools"]!.AsArray();
    routesJsonArray.Count.ShouldBe(expectedRoutes.Count);
    for (int index = 0; index < expectedRoutes.Count; index++)
    {
      routesJsonArray[index]!["routeTemplate"]!.GetValue<string>().ShouldBe(expectedRoutes[index].Route);
      string[] documented = [.. routesJsonArray[index]!["tools"]!.AsArray().Select(static jsonNode => jsonNode!.GetValue<string>())];
      documented.ShouldBe(expectedRoutes[index].Tools, expectedRoutes[index].Route);
    }

    string[] publishedTools =
    [
      .. routesJsonArray.SelectMany(static jsonNode => jsonNode!["tools"]!.AsArray().Select(static toolJsonNode => toolJsonNode!.GetValue<string>()))
    ];
    publishedTools.ShouldContain("Credentials_AddPasskey");
    publishedTools.ShouldNotContain("Credentials.AddPasskey");
    publishedTools.ShouldNotContain("Credentials_AddExistingPasskey");
    publishedTools.ShouldNotContain("Credentials_LinkMicrosoft365");
    publishedTools.ShouldAllBe(static tool => CatalogToolName.IsWireName(tool));

    IReadOnlyList<AgentSiteMap.Destination> destinations =
      await AgentSiteMap.DestinationsAsync(destinationSpa.UserClaimsPrincipal, authorizationService, "/");
    string[] documentedDestinations =
      [.. documentJsonNode["anonymousDestinations"]!.AsArray().Select(static jsonNode => jsonNode!["url"]!.GetValue<string>())];
    documentedDestinations.ShouldBe(destinations.Select(static destination => destination.Route).ToArray());

    string pageLoad = await WebMcpDiscoveryCatalog.PageLoadJsonAsync(destinationSpa.UserClaimsPrincipal, authorizationService, "/");
    JsonNode loadJsonNode = JsonNode.Parse(pageLoad).ShouldNotBeNull();
    loadJsonNode["name"]!.GetValue<string>().ShouldBe(AgentNavigate.ToolName);
    loadJsonNode["requiresApproval"]!.GetValue<bool>().ShouldBeTrue();
    loadJsonNode["refusal"]!.GetValue<string>().ShouldBe(AgentNavigate.Refusal);
    string[] enumerated = [.. loadJsonNode["inputSchema"]!["properties"]!["url"]!["enum"]!.AsArray().Select(static jsonNode => jsonNode!.GetValue<string>())];
    enumerated.ShouldBe(documentedDestinations);
  }

  public static async Task WebMcp_Sections_Should_Cite_Only_Published_Tools_And_Routes()
  {
    using DestinationSpa destinationSpa = new(null);
    IActionCatalog actionCatalog = destinationSpa.ServiceProvider.GetRequiredService<IActionCatalog>();
    IAuthorizationService authorizationService = destinationSpa.ServiceProvider.GetRequiredService<IAuthorizationService>();
    string json = await WebMcpDiscoveryCatalog.DocumentJsonAsync(destinationSpa.UserClaimsPrincipal, authorizationService, actionCatalog.Entries, "/");
    JsonNode documentJsonNode = JsonNode.Parse(json).ShouldNotBeNull();
    HashSet<string> tools = [documentJsonNode["pageLoadTool"]!.GetValue<string>()];
    foreach (JsonNode? jsonNode in documentJsonNode["everyPageTools"]!.AsArray())
    {
      tools.Add(jsonNode!.GetValue<string>());
    }

    HashSet<string> routes = [];
    foreach (JsonNode? nodeJsonNode in documentJsonNode["routeScopedTools"]!.AsArray())
    {
      routes.Add(nodeJsonNode!["routeTemplate"]!.GetValue<string>());
      foreach (JsonNode? toolJsonNode in nodeJsonNode["tools"]!.AsArray())
      {
        tools.Add(toolJsonNode!.GetValue<string>());
      }
    }

    string[] markdownFiles =
    [
      RepoFile("source", "container-apps", "web", "projects", "web-spa", "wwwroot", "llms.txt"),
      RepoFile("source", "container-apps", "web", "projects", "web-spa", "wwwroot", "auth.md"),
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
