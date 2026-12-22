#region Purpose
// Wire aliases for catalog tool names: the pattern strict providers require, no collisions in the real catalog, resolution back to the catalog name, and both live page_context lists.
#endregion

#region Design
// Task 614. Anthropic rejected Ask because a tool name had a dot. The real-catalog case runs the
// collision rule over every entry name, every Prefill name and the built-ins, and fails on any
// collision instead of dropping a tool. It also crosses every known route with both edit modes and
// checks that each offered tool keeps its dotted Name while its WireName matches the pattern.
// The synthetic case builds two entries whose aliases collide (A_B.C and A.B_C) and a dispatcher
// over that catalog: the ambiguous alias is refused before any prompt and neither entry runs.
// The page_context case compares the in-app function's tools list and the WebMCP dispatcher's
// with the wire names actually selected for the same page, principal and edit mode.
#endregion

namespace CatalogAgent_;

internal partial class CatalogAgent_Should
{
  public static async Task Real_Catalog_Wire_Names_Match_The_Pattern_And_Do_Not_Collide()
  {
    using SpaTestScope spaTestScope = SpaTestScope.Create(AspireSpaTestApplication!);
    IActionCatalog actionCatalog = spaTestScope.ServiceProvider.GetRequiredService<IActionCatalog>();
    IAuthorizationService authorizationService = spaTestScope.ServiceProvider.GetRequiredService<IAuthorizationService>();

    CatalogToolName.ToWire("Profile.UpdateProfile").ShouldBe("Profile_UpdateProfile");
    CatalogToolName.ToWire("Prefill.Profile.UpdateProfile").ShouldBe("Prefill_Profile_UpdateProfile");
    foreach (string builtIn in CatalogToolName.BuiltInNames)
    {
      CatalogToolName.ToWire(builtIn).ShouldBe(builtIn);
    }

    IReadOnlyList<string> canonicalNames = CatalogToolName.CanonicalNames(actionCatalog.Entries);
    canonicalNames.ShouldContain("Prefill.Profile.UpdateProfile");
    canonicalNames.ShouldContain(AgentNavigate.ToolName);
    canonicalNames.ShouldContain(AgentSiteMap.ToolName);
    canonicalNames.ShouldContain(PageAgentContext.ToolName);
    CatalogToolName.Collisions(canonicalNames).ShouldBeEmpty();
    foreach (string canonicalName in canonicalNames)
    {
      CatalogToolName.IsWireName(CatalogToolName.ToWire(canonicalName)).ShouldBeTrue(canonicalName);
    }

    ClaimsPrincipal everyoneClaimsPrincipal = Principal([.. PermissionIds.All]);
    List<string> routes = [.. PageAgentScope.KnownRoutes, "/", "/DesignSystem"];
    foreach (string route in routes)
    {
      foreach (AgentEditMode agentEditMode in new[] { AgentEditMode.AskBeforeEditing, AgentEditMode.AutomaticallyEdit })
      {
        IReadOnlyList<CatalogAgentTool> selected = await CatalogAgentToolSet.SelectAsync
        (
          everyoneClaimsPrincipal, authorizationService, actionCatalog.Entries, route, agentEditMode, CancellationToken.None
        );
        selected.Select(static catalogAgentTool => catalogAgentTool.WireName).ShouldBeUnique($"{route} {agentEditMode}");
        foreach (CatalogAgentTool catalogAgentTool in selected)
        {
          CatalogToolName.IsWireName(catalogAgentTool.WireName).ShouldBeTrue($"{route} {catalogAgentTool.Name}");
          catalogAgentTool.WireName.ShouldBe(CatalogToolName.ToWire(catalogAgentTool.Name));
          if (catalogAgentTool.ActionCatalogEntry is not null)
          {
            catalogAgentTool.Name.Contains('.', StringComparison.Ordinal).ShouldBeTrue($"{route} {catalogAgentTool.Name} keeps the dotted catalog name");
          }
        }
      }
    }
  }

  public static Task Resolver_Prefers_Exact_Names_And_Resolves_Unique_Aliases()
  {
    using SpaTestScope spaTestScope = SpaTestScope.Create(AspireSpaTestApplication!);
    IActionCatalog actionCatalog = spaTestScope.ServiceProvider.GetRequiredService<IActionCatalog>();
    CatalogToolName.Resolver resolver = CatalogToolName.Resolver.For(actionCatalog.Entries);

    resolver.Resolve("Counter.IncrementCounter").ShouldBe("Counter.IncrementCounter");
    resolver.Resolve("Counter_IncrementCounter").ShouldBe("Counter.IncrementCounter");
    resolver.Resolve("Prefill_Profile_UpdateProfile").ShouldBe("Prefill.Profile.UpdateProfile");
    resolver.Resolve("Profile_UpdateProfile").ShouldBe("Profile.UpdateProfile");
    resolver.Resolve(AgentSiteMap.ToolName).ShouldBe(AgentSiteMap.ToolName);
    resolver.Resolve(PageAgentContext.ToolName).ShouldBe(PageAgentContext.ToolName);
    resolver.Resolve(AgentNavigate.ToolName).ShouldBe(AgentNavigate.ToolName);
    resolver.Resolve("site.map").ShouldBeNull();
    resolver.Resolve("Nope_Missing").ShouldBeNull();
    resolver.Resolve("").ShouldBeNull();
    resolver.Display("Prefill_Profile_UpdateProfile").ShouldBe("Prefill.Profile.UpdateProfile");
    resolver.Display("Nope_Missing").ShouldBe("Nope_Missing");

    CatalogToolName.IsWireName("Profile.UpdateProfile").ShouldBeFalse();
    CatalogToolName.IsWireName("").ShouldBeFalse();
    CatalogToolName.IsWireName(new string('a', CatalogToolName.MaxWireLength)).ShouldBeTrue();
    CatalogToolName.IsWireName(new string('a', CatalogToolName.MaxWireLength + 1)).ShouldBeFalse();
    CatalogToolName.IsWireName("a-b_C9").ShouldBeTrue();
    return Task.CompletedTask;
  }

  public static async Task Synthetic_Collision_Fails_Uniqueness_And_Dispatch_Neither_Prompts_Nor_Runs()
  {
    using SpaTestScope spaTestScope = SpaTestScope.Create(AspireSpaTestApplication!);
    IServiceProvider serviceProvider = spaTestScope.ServiceProvider;
    serviceProvider.GetRequiredService<NavigationManager>().NavigateTo("/Counter");
    List<string> executed = [];
    ActionCatalogEntry Entry(string name) => new
    (
      name,
      "Synthetic " + name,
      [],
      ActionVisibility.Both,
      typeof(CounterState),
      typeof(CounterState.IncrementCounterActionSet.Action),
      [],
      "{}",
      (_, _, _) =>
      {
        executed.Add(name);
        return Task.CompletedTask;
      }
    );
    ActionCatalogEntry[] entries = [Entry("A_B.C"), Entry("A.B_C"), Entry("site.map")];

    IReadOnlyList<string> collisions = CatalogToolName.Collisions(CatalogToolName.CanonicalNames(entries));
    collisions.ShouldBe([AgentSiteMap.ToolName, "A_B_C"], ignoreOrder: true);
    CatalogToolName.Resolver resolver = CatalogToolName.Resolver.For(entries);
    resolver.Resolve("A_B_C").ShouldBeNull();
    resolver.Resolve("A_B.C").ShouldBe("A_B.C");
    resolver.Resolve(AgentSiteMap.ToolName).ShouldBe(AgentSiteMap.ToolName);

    WebMcpDispatcher webMcpDispatcher = new
    (
      spaTestScope.Store,
      new SyntheticActionCatalog(entries),
      serviceProvider.GetRequiredService<IAuthorizationService>(),
      serviceProvider.GetRequiredService<AuthenticationStateProvider>(),
      serviceProvider.GetRequiredService<NavigationManager>(),
      serviceProvider.GetRequiredService<PageAgentRoute>(),
      serviceProvider.GetRequiredService<WebMcpApprovalGate>(),
      serviceProvider.GetRequiredService<AgentCallOutcome>(),
      serviceProvider.GetRequiredService<IJSRuntime>()
    );
    await spaTestScope.Store.GetState<AgentSurfaceState>().SetEditMode(AgentEditMode.AutomaticallyEdit);

    string ambiguous = await webMcpDispatcher.InvokeTool("A_B_C", "{}").WaitAsync(Timeout);
    ambiguous.ShouldContain(WebMcpDispatcher.UnavailableError);
    ambiguous.ShouldContain("\"A_B_C\"");
    string unknown = await webMcpDispatcher.InvokeTool("Nope_Missing", "{}").WaitAsync(Timeout);
    unknown.ShouldContain(WebMcpDispatcher.UnavailableError);

    spaTestScope.Store.GetState<AgentSurfaceState>().HasPendingApproval.ShouldBeFalse();
    executed.ShouldBeEmpty();
  }

  public static async Task Live_Page_Context_Lists_The_Offered_Wire_Names_On_Both_Drivers()
  {
    using SpaTestScope spaTestScope = SpaTestScope.Create(AspireSpaTestApplication!);
    NavigationManager navigationManager = spaTestScope.ServiceProvider.GetRequiredService<NavigationManager>();
    WebMcpDispatcher webMcpDispatcher = spaTestScope.ServiceProvider.GetRequiredService<WebMcpDispatcher>();
    foreach (string route in new[] { "/Counter", "/Settings", "/Profile" })
    {
      navigationManager.NavigateTo(route);
      IReadOnlyList<CatalogAgentTool> selected = await SelectForSessionAsync(spaTestScope);
      string[] expected = [.. selected.Select(static catalogAgentTool => catalogAgentTool.WireName), PageAgentContext.ToolName];
      using CatalogAgentFunctions catalogAgentFunctions = CatalogAgentFunctions.Create(selected);
      catalogAgentFunctions.Tools.Select(static aiTool => aiTool.Name).ShouldBe(expected, route);

      AIFunction pageContextAIFunction = catalogAgentFunctions.Tools.Single(aiTool => aiTool.Name == PageAgentContext.ToolName)
        .ShouldBeAssignableTo<AIFunction>();
      string inApp = (await pageContextAIFunction.InvokeAsync(Arguments(spaTestScope, "{}"))).ShouldNotBeNull().ToString()!;
      ToolsOf(inApp).ShouldBe(expected, $"{route} in-app page_context");

      string webMcp = await webMcpDispatcher.InvokeTool(PageAgentContext.ToolName, "{}").WaitAsync(Timeout);
      ToolsOf(webMcp).ShouldBe(expected, $"{route} WebMCP page_context");
      expected.ShouldAllBe(static name => CatalogToolName.IsWireName(name));
    }
  }

  private static string[] ToolsOf(string pageContextJson)
  {
    using JsonDocument jsonDocument = JsonDocument.Parse(pageContextJson);
    return [.. jsonDocument.RootElement.GetProperty("tools").EnumerateArray().Select(static tool => tool.GetString()!)];
  }

  private sealed class SyntheticActionCatalog(IReadOnlyList<ActionCatalogEntry> entries) : IActionCatalog
  {
    public IReadOnlyList<ActionCatalogEntry> Entries { get; } = entries;

    public ActionCatalogEntry? Find(string name) => Entries.FirstOrDefault(actionCatalogEntry => actionCatalogEntry.Name == name);
  }
}
