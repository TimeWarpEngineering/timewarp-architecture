#region Purpose
// Shared private helpers, generated regexes, and the DestinationSpa double for the Destinations_Should_ partial class.
#endregion

namespace NavigationDestinations_;

[TestTag("Unit")]
internal partial class Destinations_Should_
{
  private static readonly string[] AccountRoutes =
  [
    "/Profile",
    "/Settings",
    "/AgentLinks",
#if postgres
    "/Feedback",
#endif
  ];

  private static string WebMcpSection(string markdown)
  {
    const string heading = "## WebMCP";
    int start = markdown.IndexOf(heading, StringComparison.Ordinal);
    start.ShouldBeGreaterThanOrEqualTo(0);
    int next = markdown.IndexOf("\n## ", start + heading.Length, StringComparison.Ordinal);
    return next < 0 ? markdown[start..] : markdown[start..next];
  }

  private static async Task<string[]> AssertSameDestinationsAsync(string[]? permissions, string because, bool directoryAvailable = false)
  {
    using DestinationSpa destinationSpa = new(permissions);
    using SpaTestScope spaTestScope = SpaTestScope.Create(destinationSpa);
    IServiceProvider serviceProvider = spaTestScope.ServiceProvider;
    IAuthorizationService authorizationService = serviceProvider.GetRequiredService<IAuthorizationService>();
    IActionCatalog actionCatalog = serviceProvider.GetRequiredService<IActionCatalog>();
    ClaimsPrincipal userClaimsPrincipal = destinationSpa.UserClaimsPrincipal;
    bool signedIn = permissions is not null;
    if (directoryAvailable)
    {
      typeof(SignInState).GetProperty(nameof(SignInState.DirectorySyncAvailable))!.SetValue(spaTestScope.Store.GetState<SignInState>(), true);
    }

    string[] destinations = [.. (await NavigationDestinations.ForAsync(userClaimsPrincipal, authorizationService)).Select(static pageRegistryEntry => pageRegistryEntry.Url)];
    destinations.ShouldContain("/", because);
    destinations.ShouldNotContain(
      static url => url.StartsWith("/DesignSystem/", StringComparison.OrdinalIgnoreCase),
      because);
    destinations.Count(static url => string.Equals(url, "/DesignSystem", StringComparison.OrdinalIgnoreCase))
      .ShouldBeLessThanOrEqualTo(1, because);

    string[] expectedSidebar =
    [
      .. (await NavigationDestinations.ForPlacementAsync(userClaimsPrincipal, authorizationService, NavPlacement.Sidebar)).Select(static pageRegistryEntry => pageRegistryEntry.Url),
      .. (await NavigationDestinations.ForPlacementAsync(userClaimsPrincipal, authorizationService, NavPlacement.SidebarBottom)).Select(static pageRegistryEntry => pageRegistryEntry.Url),
    ];
    string[] menu = await MenuHrefsAsync(serviceProvider, userClaimsPrincipal);
    menu.ShouldBe(expectedSidebar, because);
    foreach (string accountRoute in AccountRoutes)
    {
      menu.ShouldNotContain(accountRoute, $"{because} sidebar must not list account page {accountRoute}");
    }

    string[] expectedAccountMenu = signedIn
      ? [
          .. (await NavigationDestinations.ForPlacementAsync(userClaimsPrincipal, authorizationService, NavPlacement.Account)).Select(static pageRegistryEntry => pageRegistryEntry.Title),
          "Switch theme",
          "Sign out",
        ]
      : ["Switch theme", "Sign-in"];
    string[] accountMenu = await ProfileMenuItemsAsync(serviceProvider, userClaimsPrincipal);
    accountMenu.ShouldBe(expectedAccountMenu, because);

    string[] footerDestinations = [.. (await NavigationDestinations.ForPlacementAsync(userClaimsPrincipal, authorizationService, NavPlacement.Footer)).Select(static pageRegistryEntry => pageRegistryEntry.Url)];
    bool canFileFeedback = signedIn && permissions!.Contains(PermissionIds.FeedbackFileSelf, StringComparer.Ordinal);
#if postgres
    footerDestinations.ShouldBe(canFileFeedback ? ["/Feedback", "/SiteMap"] : ["/SiteMap"], because);
#else
    footerDestinations.ShouldBe(["/SiteMap"], because);
#endif

    IReadOnlyList<SiteMapGroup> siteMapGroups = await SiteMapGroups.ForAsync(userClaimsPrincipal, authorizationService);
    siteMapGroups.SelectMany(static siteMapGroup => siteMapGroup.Pages).Select(static pageRegistryEntry => pageRegistryEntry.Url)
      .ShouldBe(destinations, because);

    IReadOnlyList<CommandPaletteRow> rows = await CommandPaletteRoster.BuildAsync(userClaimsPrincipal, authorizationService, PageRegistry.All, actionCatalog.Entries, "/");
    string[] palette = [.. rows.Where(static commandPaletteRow => commandPaletteRow.CommandPaletteRowKind == CommandPaletteRowKind.Page).Select(static commandPaletteRow => commandPaletteRow.Target)];
    string signIn = CommandPaletteRoster.SignInRow("/").Target;
    string[] expected = signedIn ? destinations : [signIn, .. destinations];
    string[] partUrls = await NavigationDestinations.IsAuthorizedAsync(userClaimsPrincipal, authorizationService, PermissionIds.DeveloperAccess)
      ? [.. DesignSystemParts.PageOrder.Select(static part => DesignSystemPartLookup.Url(part))]
      : [];
    palette.ShouldBe([.. expected, .. partUrls], because);

    HashSet<string> alreadyListed = new([.. expected, .. partUrls], StringComparer.Ordinal);
    List<string> actionRoutes = [];
    foreach (PageActionScope pageActionScope in PageRegistry.ActionScopes)
    {
      if (!await NavigationDestinations.IsAuthorizedAsync(userClaimsPrincipal, authorizationService, pageActionScope.Policy))
      {
        continue;
      }

      foreach (string template in pageActionScope.RouteTemplates)
      {
        if (template.Contains('{', StringComparison.Ordinal) || !alreadyListed.Add(template))
        {
          continue;
        }

        actionRoutes.Add(template);
      }
    }

    string[] siteMap = [.. expected, .. actionRoutes, .. partUrls];
    IReadOnlyList<CatalogAgentTool> tools = await CatalogAgentToolSet.SelectAsync(userClaimsPrincipal, authorizationService, actionCatalog.Entries, "/", CancellationToken.None);
    CatalogAgentTool navigateCatalogAgentTool = tools.Single(catalogAgentTool => catalogAgentTool.Name == AgentNavigate.ToolName);
    JsonNode schemaJsonNode = JsonNode.Parse(navigateCatalogAgentTool.InputSchema).ShouldNotBeNull();
    string[] enumerated = [.. schemaJsonNode["properties"]!["url"]!["enum"]!.AsArray().Select(static jsonNode => jsonNode!.GetValue<string>())];
    enumerated.ShouldBe(siteMap, because);
    navigateCatalogAgentTool.Description.Length.ShouldBeLessThanOrEqualTo(CompleteAgentChat.MaxToolDescriptionLength, because);
    tools.ShouldContain(catalogAgentTool => catalogAgentTool.Name == AgentSiteMap.ToolName && !catalogAgentTool.RequiresApproval, because);

    AgentSiteMap.Result mapResult = await AgentSiteMap.InvokeAsync(userClaimsPrincipal, authorizationService, spaTestScope.Store, "/", CancellationToken.None);
    mapResult.Error.ShouldBeNull(because);
    mapResult.Destinations.Select(static destination => destination.Route).ShouldBe(siteMap, because);
    mapResult.Destinations.Where(static destination => destination.Parent is not null).Select(static destination => destination.Route)
      .ShouldBe(partUrls, because);
    mapResult.Destinations.Where(static destination => destination.Parent is not null)
      .ShouldAllBe(static destination => destination.Parent == "/DesignSystem", because);
    string summary = AgentSiteMap.Summary(mapResult.Destinations, AgentAskInstructions.SiteMapCap);
    if (partUrls.Length > 0)
    {
      summary.ShouldContain("/DesignSystem/<part> for Design System parts: brand,", customMessage: because);
      summary.ShouldContain(", filter-bar,", customMessage: because);
    }

    foreach (AgentSiteMap.Destination destination in mapResult.Destinations.Where(destination => destination.Route != signIn))
    {
      destination.Description.ShouldNotBeNullOrWhiteSpace($"{because} {destination.Route}");
    }

    List<string> refused = [.. PageRegistry.All.Select(static pageRegistryEntry => pageRegistryEntry.Url).Except(destinations), "/not-a-page"];
    if (partUrls.Length == 0)
    {
      refused.Add("/DesignSystem/drawers");
    }

    foreach (PageActionScope actionScopePageActionScope in PageRegistry.ActionScopes)
    {
      if (await NavigationDestinations.IsAuthorizedAsync(userClaimsPrincipal, authorizationService, actionScopePageActionScope.Policy))
      {
        continue;
      }

      foreach (string template in actionScopePageActionScope.RouteTemplates)
      {
        if (template.Contains('{', StringComparison.Ordinal) || refused.Contains(template))
        {
          continue;
        }

        refused.Add(template);
      }
    }

    if (signedIn)
    {
      refused.Add(signIn);
    }

    foreach (string url in refused)
    {
      AgentNavigate.Result result = await AgentNavigate.InvokeAsync
      (
        userClaimsPrincipal,
        authorizationService,
        spaTestScope.Store,
        "/",
        new Dictionary<string, object?> { ["url"] = url },
        CancellationToken.None
      );
      result.Navigated.ShouldBeFalse($"{because} {url}");
      result.Error.ShouldBe(AgentNavigate.Refusal, $"{because} {url}");
    }

    Console.WriteLine($"DESTINATIONS-PROOF {because} sidebar={string.Join(",", menu)} account={string.Join(",", accountMenu)}");
    return destinations;
  }

  private static async Task AssertNewRoleHiddenAsync(string[]? permissions, string because)
  {
    const string route = "/Admin/Roles/New";
    using DestinationSpa destinationSpa = new(permissions);
    using SpaTestScope spaTestScope = SpaTestScope.Create(destinationSpa);
    IAuthorizationService authorizationService = spaTestScope.ServiceProvider.GetRequiredService<IAuthorizationService>();
    IReadOnlyList<AgentSiteMap.Destination> map =
      await AgentSiteMap.DestinationsAsync(destinationSpa.UserClaimsPrincipal, authorizationService, "/");
    map.ShouldNotContain(destination => destination.Route == route, because);
    AgentNavigate.Result result = await AgentNavigate.InvokeAsync
    (
      destinationSpa.UserClaimsPrincipal,
      authorizationService,
      spaTestScope.Store,
      "/",
      new Dictionary<string, object?> { ["url"] = route },
      CancellationToken.None
    );
    result.Navigated.ShouldBeFalse(because);
    result.Error.ShouldBe(AgentNavigate.Refusal, because);
  }

  private static async Task<string[]> MenuHrefsAsync(IServiceProvider serviceProvider, ClaimsPrincipal userClaimsPrincipal)
  {
    string html = await MenuHtmlAsync(serviceProvider, userClaimsPrincipal);
    return [.. Href().Matches(html).Select(static match => match.Groups[1].Value).Where(static href => href.StartsWith('/', StringComparison.Ordinal))];
  }

  private static async Task<string> MenuHtmlAsync(IServiceProvider serviceProvider, ClaimsPrincipal userClaimsPrincipal)
  {
    await using HtmlRenderer htmlRenderer = new(serviceProvider, serviceProvider.GetRequiredService<ILoggerFactory>());
    RenderFragment menuRenderFragment = renderTreeBuilder =>
    {
      renderTreeBuilder.OpenComponent<NavMenu>(0);
      renderTreeBuilder.CloseComponent();
    };
    ParameterView parameterView = ParameterView.FromDictionary
    (
      new Dictionary<string, object?>
      {
        [nameof(CascadingValue<>.Value)] = Task.FromResult(new AuthenticationState(userClaimsPrincipal)),
        [nameof(CascadingValue<>.ChildContent)] = menuRenderFragment,
      }
    );
    return await htmlRenderer.Dispatcher.InvokeAsync(async () =>
    {
      HtmlRootComponent htmlRootComponent = await htmlRenderer.RenderComponentAsync<CascadingValue<Task<AuthenticationState>>>(parameterView);
      await htmlRootComponent.QuiescenceTask;
      return htmlRootComponent.ToHtmlString();
    });
  }

  private static async Task<string[]> ProfileMenuItemsAsync(IServiceProvider serviceProvider, ClaimsPrincipal userClaimsPrincipal)
  {
    string html = await ProfileHtmlAsync(serviceProvider, userClaimsPrincipal);
    List<string> labels = [];
    foreach (Match match in MenuItem().Matches(html))
    {
      string inner = SvgElement().Replace(match.Groups[1].Value, "");
      string text = WebUtility.HtmlDecode(HtmlTag().Replace(inner, "")).Trim();
      if (text.Length > 0)
      {
        labels.Add(text);
      }
    }

    return [.. labels];
  }

  private static async Task<string> ProfileHtmlAsync(IServiceProvider serviceProvider, ClaimsPrincipal userClaimsPrincipal)
  {
    await using HtmlRenderer htmlRenderer = new(serviceProvider, serviceProvider.GetRequiredService<ILoggerFactory>());
    RenderFragment profileRenderFragment = renderTreeBuilder =>
    {
      renderTreeBuilder.OpenComponent<Profile>(0);
      renderTreeBuilder.CloseComponent();
    };
    ParameterView parameterView = ParameterView.FromDictionary
    (
      new Dictionary<string, object?>
      {
        [nameof(CascadingValue<>.Value)] = Task.FromResult(new AuthenticationState(userClaimsPrincipal)),
        [nameof(CascadingValue<>.ChildContent)] = profileRenderFragment,
      }
    );
    return await htmlRenderer.Dispatcher.InvokeAsync(async () =>
    {
      HtmlRootComponent htmlRootComponent = await htmlRenderer.RenderComponentAsync<CascadingValue<Task<AuthenticationState>>>(parameterView);
      await htmlRootComponent.QuiescenceTask;
      return htmlRootComponent.ToHtmlString();
    });
  }

  private static void AssertExternalFollowsHome(string html)
  {
    string primary = PrimaryNav(html);
    primary.ShouldContain("href=\"/\"");
    primary.ShouldContain("https://thefreezeteam.com/");
    primary.ShouldContain("https://github.com/TimeWarpEngineering/timewarp-architecture");
    primary.IndexOf("href=\"/\"", StringComparison.Ordinal)
      .ShouldBeLessThan(primary.IndexOf("https://thefreezeteam.com/", StringComparison.Ordinal));
    html.ShouldNotContain("aria-label=\"Pinned\"");
    html.ShouldNotContain("twe-nav--pin");
  }

  private static string PrimaryNav(string html)
  {
    const string label = "aria-label=\"Primary\"";
    int start = html.IndexOf(label, StringComparison.Ordinal);
    start.ShouldBeGreaterThanOrEqualTo(0);
    int close = html.IndexOf("</nav>", start, StringComparison.Ordinal);
    close.ShouldBeGreaterThan(start);
    return html[start..close];
  }

  private static string RepoFile(params string[] parts)
  {
    string? directory = AppContext.BaseDirectory;
    while (directory is not null && !File.Exists(Path.Combine(directory, "timewarp-architecture.slnx")))
    {
      directory = Path.GetDirectoryName(directory);
    }

    directory.ShouldNotBeNull();
    return Path.Combine([directory, .. parts]);
  }

  [GeneratedRegex("href=\"([^\"]*)\"")]
  private static partial Regex Href();

  [GeneratedRegex("<fluent-menu-item\\b[^>]*>(.*?)</fluent-menu-item>", RegexOptions.Singleline)]
  private static partial Regex MenuItem();

  [GeneratedRegex("<svg\\b.*?</svg>", RegexOptions.Singleline)]
  private static partial Regex SvgElement();

  [GeneratedRegex("<[^>]+>")]
  private static partial Regex HtmlTag();

  [GeneratedRegex("""(?<![\w])"/[A-Za-z]""")]
  private static partial Regex RouteLiteral();

  [GeneratedRegex(@"typeof\(\s*[\w.]*Page\s*\)")]
  private static partial Regex PageTypeOf();

  [GeneratedRegex(@"nameof\(\s*[\w.]*Page\s*\)")]
  private static partial Regex PageNameOf();

  [GeneratedRegex(@"\b[A-Z]\w*Page\.(GetPageUrl|Title|NavIcon|Policy)\b")]
  private static partial Regex PageMember();

  [GeneratedRegex("`([A-Z][A-Za-z0-9]*[._][A-Z][A-Za-z0-9_.]*)`")]
  private static partial Regex CatalogToolCitation();

  [GeneratedRegex("`([a-z][a-z0-9_]*)`")]
  private static partial Regex ShortToolCitation();

  [GeneratedRegex(@"(?<![\w./])(/[A-Z][A-Za-z0-9]*)\b")]
  private static partial Regex PascalRouteCitation();

  private sealed class DestinationSpa : ISpaTestApplication, IDisposable
  {
    public IServiceProvider ServiceProvider { get; }

    public ClaimsPrincipal UserClaimsPrincipal { get; }

    public DestinationSpa(string[]? permissions, string baseUri = "http://localhost/")
    {
      UserClaimsPrincipal = permissions is null
        ? new ClaimsPrincipal(new ClaimsIdentity())
        : new ClaimsPrincipal(new ClaimsIdentity(
          [
            new Claim("sub", Guid.NewGuid().ToString()),
            .. permissions.Select(static permission => new Claim(PermissionIds.ClaimType, permission)),
          ],
          authenticationType: "test"));

      ServiceCollection serviceCollection = new();
      serviceCollection.AddLogging();
      serviceCollection.AddFluentUIComponents();
      serviceCollection.AddWebSpaGeneratedMediator();
      serviceCollection.AddTimeWarpState
      (
        timeWarpStateOptions =>
        {
          timeWarpStateOptions.Assemblies =
          [
            typeof(TimeWarp.Architecture.Web.Spa.IAssemblyMarker).Assembly,
            typeof(TimeWarp.State.Plus.AssemblyMarker).Assembly
          ];
        }
      );
      serviceCollection.AddTimeWarpStateBlazor();
      serviceCollection.AddActionCatalog(typeof(TimeWarp.Architecture.Web.Spa.IAssemblyMarker).Assembly);
      serviceCollection.AddTimeWarpStatePersistence();
      serviceCollection.AddAuthorizationCore(PolicyRegistration.AddPolicies);
      serviceCollection.AddScoped<IAuthorizationHandler, DirectoryAvailabilityHandler>();
      serviceCollection.AddScoped<AuthenticationStateProvider>(_ => new FixedAuthenticationStateProvider(UserClaimsPrincipal));
      serviceCollection.AddScoped(_ => A.Fake<IJSRuntime>());
      serviceCollection.AddScoped<NavigationManager>(_ => new TestNavigationManager(baseUri));

      ServiceProvider = serviceCollection.BuildServiceProvider();
    }

    public void Dispose()
    {
      if (ServiceProvider is IDisposable disposable)
      {
        disposable.Dispose();
      }
    }
  }

  private sealed class FixedAuthenticationStateProvider(ClaimsPrincipal userClaimsPrincipal) : AuthenticationStateProvider
  {
    public override Task<AuthenticationState> GetAuthenticationStateAsync() =>
      Task.FromResult(new AuthenticationState(userClaimsPrincipal));
  }
}
