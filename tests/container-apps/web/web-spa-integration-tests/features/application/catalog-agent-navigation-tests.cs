#region Purpose
// site_map and navigate destinations, and the AddPasskey navigate-versus-run behavior.
#endregion

#region Design
// AddPasskey_Off_Settings_Offers_Navigation_And_On_Settings_Runs: the closed-box Aspire SPA
// registers no web-server BFF client, so activation fails. StateTransactionBehavior publishes
// ExceptionNotification and the dispatcher returns completed. A navigate offer would not add that error bar.
#endregion

namespace CatalogAgent_;

[TestTag("Integration")]
internal partial class CatalogAgent_Should
{
  public static async Task Navigate_Matches_Menu_Destinations_And_Refuses_The_Rest()
  {
    using SpaTestScope spaTestScope = SpaTestScope.Create(AspireSpaTestApplication!);
    IActionCatalog actionCatalog = spaTestScope.ServiceProvider.GetRequiredService<IActionCatalog>();
    IAuthorizationService authorizationService = spaTestScope.ServiceProvider.GetRequiredService<IAuthorizationService>();
    ClaimsPrincipal memberClaimsPrincipal = Principal(PermissionIds.ProfileRead, PermissionIds.SettingsRead);
    IReadOnlyList<CatalogAgentTool> tools = await CatalogAgentToolSet.SelectAsync
    (
      memberClaimsPrincipal, authorizationService, actionCatalog.Entries, "/", CancellationToken.None
    );
    tools.ShouldNotContain(catalogAgentTool => catalogAgentTool.Name == "Credentials.AddPasskey");
    tools.ShouldNotContain(catalogAgentTool => catalogAgentTool.Name == "Feedback.ListMyFeedback");
    CatalogAgentTool navigateCatalogAgentTool = tools.Single(catalogAgentTool => catalogAgentTool.Name == AgentNavigate.ToolName);
    navigateCatalogAgentTool.RequiresApproval.ShouldBeTrue();
    navigateCatalogAgentTool.InputSchema.ShouldContain("\"/Settings\"");
    navigateCatalogAgentTool.InputSchema.ShouldContain("\"/Profile\"");
    navigateCatalogAgentTool.InputSchema.ShouldContain("\"/\"");
    navigateCatalogAgentTool.InputSchema.ShouldNotContain("\"/Admin/Roles\"");
    navigateCatalogAgentTool.InputSchema.ShouldNotContain("\"/Counter\"");
    navigateCatalogAgentTool.InputSchema.ShouldNotContain("\"/Feedback\"");

    NavigationManager navigationManager = spaTestScope.ServiceProvider.GetRequiredService<NavigationManager>();
    string before = navigationManager.Uri;
    AgentNavigate.Result refusedResult = await AgentNavigate.InvokeAsync
    (
      memberClaimsPrincipal,
      authorizationService,
      spaTestScope.Store,
      "/",
      new Dictionary<string, object?> { ["url"] = "/Admin/Roles" },
      CancellationToken.None
    );
    refusedResult.Navigated.ShouldBeFalse();
    refusedResult.Error.ShouldBe(AgentNavigate.Refusal);
    navigationManager.Uri.ShouldBe(before);

    AgentNavigate.Result allowedResult = await AgentNavigate.InvokeAsync
    (
      memberClaimsPrincipal,
      authorizationService,
      spaTestScope.Store,
      "/",
      new Dictionary<string, object?> { ["url"] = "/Settings" },
      CancellationToken.None
    );
    allowedResult.Navigated.ShouldBeTrue();
    allowedResult.Destination.ShouldBe("/Settings");
    allowedResult.Title.ShouldBe("Settings");
    navigationManager.Uri.ShouldContain("/Settings");

    navigationManager.NavigateTo("/");
    WebMcpDispatcher webMcpDispatcher = spaTestScope.ServiceProvider.GetRequiredService<WebMcpDispatcher>();
    string missing = await webMcpDispatcher.InvokeTool("navigate", """{"url":"/not-a-page"}""").WaitAsync(Timeout);
    missing.ShouldContain(AgentNavigate.Refusal);
    missing.ShouldContain("\"navigated\":false");
    spaTestScope.Store.GetState<AgentSurfaceState>().HasPendingApproval.ShouldBeFalse();

    Task<string> pending = webMcpDispatcher.InvokeTool("navigate", """{"url":"/Settings"}""");
    WebMcpCallId webMcpCallId = await WaitForPendingAsync(spaTestScope, pending);
    await spaTestScope.Store.GetState<AgentSurfaceState>().ResolveApproval(webMcpCallId, approved: false);
    (await pending.WaitAsync(Timeout)).ShouldContain("\"approved\":false");
    navigationManager.Uri.ShouldNotContain("/Settings");

    pending = webMcpDispatcher.InvokeTool("navigate", """{"url":"/Settings"}""");
    webMcpCallId = await WaitForPendingAsync(spaTestScope, pending);
    await spaTestScope.Store.GetState<AgentSurfaceState>().ResolveApproval(webMcpCallId, approved: true);
    (await pending.WaitAsync(Timeout)).ShouldContain("\"navigated\":true");
    navigationManager.Uri.ShouldContain("/Settings");

    navigationManager.NavigateTo("/");
    await spaTestScope.Send(new AgentSurfaceState.SetEditModeActionSet.Action(AgentEditMode.AutomaticallyEdit));
    (await webMcpDispatcher.InvokeTool("navigate", """{"url":"/Settings"}""").WaitAsync(Timeout))
      .ShouldContain("\"navigated\":true");
    spaTestScope.Store.GetState<AgentSurfaceState>().HasPendingApproval.ShouldBeFalse();
  }

  public static async Task Site_Map_And_Navigate_Include_Design_System_Parts()
  {
    using SpaTestScope spaTestScope = SpaTestScope.Create(AspireSpaTestApplication!);
    IActionCatalog actionCatalog = spaTestScope.ServiceProvider.GetRequiredService<IActionCatalog>();
    IAuthorizationService authorizationService = spaTestScope.ServiceProvider.GetRequiredService<IAuthorizationService>();
    ClaimsPrincipal developerClaimsPrincipal = Principal(PermissionIds.DeveloperAccess);

    AgentSiteMap.Result mapResult = await AgentSiteMap.InvokeAsync(developerClaimsPrincipal, authorizationService, spaTestScope.Store, "/", CancellationToken.None);
    mapResult.Error.ShouldBeNull();
    AgentSiteMap.Destination filterBarDestination = mapResult.Destinations.Single(destination => destination.Route == "/DesignSystem/filter-bar");
    filterBarDestination.Title.ShouldBe("Design System: Filter Bar");
    filterBarDestination.Parent.ShouldBe("/DesignSystem");
    filterBarDestination.Description.ShouldContain("Filter Bar");
    mapResult.Destinations.ShouldContain(destination => destination.Route == "/DesignSystem/buttons");

    IReadOnlyList<CatalogAgentTool> tools = await CatalogAgentToolSet.SelectAsync
    (
      developerClaimsPrincipal, authorizationService, actionCatalog.Entries, "/", CancellationToken.None
    );
    CatalogAgentTool navigateCatalogAgentTool = tools.Single(catalogAgentTool => catalogAgentTool.Name == AgentNavigate.ToolName);
    navigateCatalogAgentTool.InputSchema.ShouldContain("\"/DesignSystem/filter-bar\"");
    navigateCatalogAgentTool.Description.ShouldContain("/DesignSystem/<part> for Design System parts:");
    navigateCatalogAgentTool.Description.ShouldContain("filter-bar");

    string summary = AgentSiteMap.Summary(mapResult.Destinations, AgentAskInstructions.SiteMapCap);
    summary.ShouldContain("filter-bar");
    summary.ShouldContain("buttons");

    NavigationManager navigationManager = spaTestScope.ServiceProvider.GetRequiredService<NavigationManager>();
    AgentNavigate.Result movedResult = await AgentNavigate.InvokeAsync
    (
      developerClaimsPrincipal,
      authorizationService,
      spaTestScope.Store,
      "/",
      new Dictionary<string, object?> { ["url"] = "/DesignSystem/filter-bar" },
      CancellationToken.None
    );
    movedResult.Navigated.ShouldBeTrue();
    movedResult.Destination.ShouldBe("/DesignSystem/filter-bar");
    movedResult.Title.ShouldBe("Design System: Filter Bar");
    navigationManager.Uri.ShouldEndWith("/DesignSystem/filter-bar");

    ClaimsPrincipal memberClaimsPrincipal = Principal(PermissionIds.ProfileRead, PermissionIds.SettingsRead);
    AgentSiteMap.Result memberMapResult = await AgentSiteMap.InvokeAsync(memberClaimsPrincipal, authorizationService, spaTestScope.Store, "/", CancellationToken.None);
    memberMapResult.Destinations.ShouldNotContain(destination => destination.Parent != null);
    AgentNavigate.Result refusedResult = await AgentNavigate.InvokeAsync
    (
      memberClaimsPrincipal,
      authorizationService,
      spaTestScope.Store,
      "/",
      new Dictionary<string, object?> { ["url"] = "/DesignSystem/filter-bar" },
      CancellationToken.None
    );
    refusedResult.Navigated.ShouldBeFalse();
    refusedResult.Error.ShouldBe(AgentNavigate.Refusal);
  }

  public static async Task AddPasskey_Off_Settings_Offers_Navigation_And_On_Settings_Runs()
  {
    using SpaTestScope spaTestScope = SpaTestScope.Create(AspireSpaTestApplication!);
    NavigationManager navigationManager = spaTestScope.ServiceProvider.GetRequiredService<NavigationManager>();
    navigationManager.NavigateTo("/");
    int messages = spaTestScope.Store.GetState<NotificationState>().Messages.Count;
    using CatalogAgentFunctions homeCatalogAgentFunctions = CatalogAgentFunctions.Create(await SelectForSessionAsync(spaTestScope));
    AIFunction homeAddAIFunction = homeCatalogAgentFunctions.Tools.Single(aiTool => aiTool.Name == "Credentials_AddPasskey")
      .ShouldBeAssignableTo<AIFunction>();
    homeAddAIFunction.ShouldNotBeOfType<ApprovalRequiredAIFunction>();
    object? asked = await homeAddAIFunction.InvokeAsync
    (
      new AIFunctionArguments(new Dictionary<string, object?>()) { Services = spaTestScope.ServiceProvider }
    );
    AgentNavigate.Offer offer = asked.ShouldBeOfType<AgentNavigate.Offer>();
    offer.Executed.ShouldBeFalse();
    offer.NavigateTo.ShouldBe("/Settings");
    offer.Message.ShouldBe("Add passkey is on Settings; I can take you to the Settings page.");
    spaTestScope.Store.GetState<AgentSurfaceState>().HasPendingApproval.ShouldBeFalse();
    spaTestScope.Store.GetState<NotificationState>().Messages.Count.ShouldBe(messages);

    WebMcpDispatcher webMcpDispatcher = spaTestScope.ServiceProvider.GetRequiredService<WebMcpDispatcher>();
    string json = await webMcpDispatcher.InvokeTool("Credentials_AddPasskey", null).WaitAsync(Timeout);
    using (JsonDocument jsonDocument = JsonDocument.Parse(json))
    {
      jsonDocument.RootElement.GetProperty("executed").GetBoolean().ShouldBeFalse();
      jsonDocument.RootElement.GetProperty("navigateTo").GetString().ShouldBe("/Settings");
      jsonDocument.RootElement.GetProperty("message").GetString().ShouldBe(offer.Message);
    }

    spaTestScope.Store.GetState<AgentSurfaceState>().HasPendingApproval.ShouldBeFalse();
    spaTestScope.Store.GetState<NotificationState>().Messages.Count.ShouldBe(messages);

    navigationManager.NavigateTo("/Settings");
    using CatalogAgentFunctions settingsCatalogAgentFunctions = CatalogAgentFunctions.Create(await SelectForSessionAsync(spaTestScope));
    settingsCatalogAgentFunctions.Tools.Single(aiTool => aiTool.Name == "Credentials_AddPasskey")
      .ShouldBeOfType<ApprovalRequiredAIFunction>();
    bool askedApproval = false;
    using ScriptedChatClient scriptedChatClient = new("Credentials_AddPasskey", new Dictionary<string, object?>());
    await RunAsync
    (
      scriptedChatClient,
      spaTestScope.ServiceProvider,
      new ChatOptions { Tools = [.. settingsCatalogAgentFunctions.Tools] },
      _ =>
      {
        askedApproval = true;
        return false;
      }
    ).WaitAsync(Timeout);
    askedApproval.ShouldBeTrue();
    spaTestScope.Store.GetState<NotificationState>().Messages.Count.ShouldBe(messages);

    Task<string> pending = webMcpDispatcher.InvokeTool("Credentials.AddPasskey", null);
    WebMcpCallId webMcpCallId = await WaitForPendingAsync(spaTestScope, pending);
    await spaTestScope.Store.GetState<AgentSurfaceState>().ResolveApproval(webMcpCallId, approved: false);
    (await pending.WaitAsync(Timeout)).ShouldContain("\"approved\":false");

    await spaTestScope.Send(new AgentSurfaceState.SetEditModeActionSet.Action(AgentEditMode.AutomaticallyEdit));
    string executedJson = await webMcpDispatcher.InvokeTool("Credentials_AddPasskey", null).WaitAsync(Timeout);
    using (JsonDocument executedJsonDocument = JsonDocument.Parse(executedJson))
    {
      JsonElement root = executedJsonDocument.RootElement;
      root.GetProperty("completed").GetBoolean().ShouldBeTrue();
      root.GetProperty("action").GetString().ShouldBe("Credentials.AddPasskey");
      root.TryGetProperty("navigateTo", out _).ShouldBeFalse();
    }

    spaTestScope.Store.GetState<AgentSurfaceState>().HasPendingApproval.ShouldBeFalse();
    NotificationState notificationState = spaTestScope.Store.GetState<NotificationState>();
    notificationState.Messages.Count.ShouldBe(messages + 1);
    NotificationState.NotificationMessage activationNotificationMessage = notificationState.Messages[^1];
    activationNotificationMessage.MessageBarIntent.ShouldBe(MessageBarIntent.Error);
    activationNotificationMessage.Title.ShouldContain("IWebServerApiService");
  }
}
