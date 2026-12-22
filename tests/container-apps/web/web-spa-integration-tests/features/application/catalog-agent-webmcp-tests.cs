#region Purpose
// WebMCP registration and invoke tests: approval, reject, refusals, pending and stale calls, navigation cancel.
#endregion

namespace CatalogAgent_;

[TestTag("Integration")]
internal partial class CatalogAgent_Should
{
  public static async Task WebMcp_Registers_Page_Tools_And_Absent_Api_Is_A_NoOp()
  {
    using SpaTestScope spaTestScope = SpaTestScope.Create(AspireSpaTestApplication!);
    IActionCatalog actionCatalog = spaTestScope.ServiceProvider.GetRequiredService<IActionCatalog>();
    IAuthorizationService authorizationService = spaTestScope.ServiceProvider.GetRequiredService<IAuthorizationService>();
    ClaimsPrincipal everyoneClaimsPrincipal = Principal([.. PermissionIds.All]);

    IReadOnlyList<WebMcpToolDescriptor> counter = await WebMcpPublisher.DescribeAsync
    (
      everyoneClaimsPrincipal, authorizationService, actionCatalog, "/Counter", CancellationToken.None
    );
    Names(counter).ShouldBe(await ExpectedWebMcpNamesAsync(everyoneClaimsPrincipal, authorizationService, actionCatalog, "/Counter"));

    IReadOnlyList<WebMcpToolDescriptor> home = await WebMcpPublisher.DescribeAsync
    (
      everyoneClaimsPrincipal, authorizationService, actionCatalog, "/", CancellationToken.None
    );
    Names(home).ShouldBe(await ExpectedWebMcpNamesAsync(everyoneClaimsPrincipal, authorizationService, actionCatalog, "/"));
    home.ShouldContain(webMcpToolDescriptor => webMcpToolDescriptor.Name == "Credentials_AddPasskey");
    home.ShouldContain(webMcpToolDescriptor => webMcpToolDescriptor.Name == AgentNavigate.ToolName);
    home.ShouldContain(webMcpToolDescriptor => webMcpToolDescriptor.Name == AgentSiteMap.ToolName);
    home.ShouldContain(webMcpToolDescriptor => webMcpToolDescriptor.Name == PageAgentContext.ToolName);
    home.ShouldNotContain(webMcpToolDescriptor => webMcpToolDescriptor.Name == "Profile_SignOut");
    home.ShouldNotContain(webMcpToolDescriptor => webMcpToolDescriptor.Name == "Credentials_AddExistingPasskey");
    Names(home).ShouldBe(
    [
      "Credentials_AddPasskey",
#if postgres
      "Feedback_ListMyFeedback",
#endif
      "Role_OpenNewRole",
      "Screenshot_CaptureScreenshot",
      "Prefill_Profile_UpdateProfile",
      "Prefill_Role_CreateRole",
      "Prefill_SiteSettings_UpdateAiByokMode",
      "Prefill_SiteSettings_UpdateAssistantName",
      "Prefill_SiteSettings_UpdateAssistantScopeInstructions",
      "Prefill_SiteSettings_UpdateAssistantScopeMode",
      "Prefill_SiteSettings_UpdateSiteSettings",
      AgentNavigate.ToolName,
      AgentSiteMap.ToolName,
      PageAgentContext.ToolName,
    ]);
    Console.WriteLine($"WEBMCP-PROOF path=/ tools={string.Join(",", Names(home))}");

    IReadOnlyList<WebMcpToolDescriptor> settings = await WebMcpPublisher.DescribeAsync
    (
      everyoneClaimsPrincipal, authorizationService, actionCatalog, "/Settings", CancellationToken.None
    );
    Names(settings).ShouldBe(await ExpectedWebMcpNamesAsync(everyoneClaimsPrincipal, authorizationService, actionCatalog, "/Settings"));
    settings.ShouldContain(webMcpToolDescriptor => webMcpToolDescriptor.Name == "Credentials_AddPasskey");
    settings.ShouldNotContain(webMcpToolDescriptor => webMcpToolDescriptor.Name == "Credentials_LinkMicrosoft365");

    IReadOnlyList<WebMcpToolDescriptor> designSystem = await WebMcpPublisher.DescribeAsync
    (
      Principal(PermissionIds.DeveloperAccess),
      authorizationService,
      actionCatalog,
      "/DesignSystem",
      CancellationToken.None
    );
    Names(designSystem).ShouldBe(["Screenshot_CaptureScreenshot", AgentNavigate.ToolName, AgentSiteMap.ToolName, PageAgentContext.ToolName]);
    Names
    (
      await WebMcpPublisher.DescribeAsync
      (
        Principal(PermissionIds.DeveloperAccess),
        authorizationService,
        actionCatalog,
        "/DesignSystem/drawers",
        CancellationToken.None
      )
    ).ShouldBe(Names(designSystem));

    Names
    (
      await WebMcpPublisher.DescribeAsync
      (
        everyoneClaimsPrincipal, authorizationService, actionCatalog, "/Admin/Roles/New", CancellationToken.None
      )
    ).ShouldBe(await ExpectedWebMcpNamesAsync(everyoneClaimsPrincipal, authorizationService, actionCatalog, "/Admin/Roles/New"));
    Names
    (
      await WebMcpPublisher.DescribeAsync
      (
        Principal(PermissionIds.DeveloperAccess), authorizationService, actionCatalog, "/Admin/Roles/New", CancellationToken.None
      )
    ).ShouldBe(["Screenshot_CaptureScreenshot", AgentNavigate.ToolName, AgentSiteMap.ToolName, PageAgentContext.ToolName]);
    Names
    (
      await WebMcpPublisher.DescribeAsync
      (
        Principal(), authorizationService, actionCatalog, "/Profile", CancellationToken.None
      )
    ).ShouldBe(["Screenshot_CaptureScreenshot", AgentNavigate.ToolName, AgentSiteMap.ToolName, PageAgentContext.ToolName]);

    WebMcpApplyResult absentWebMcpApplyResult = await WebMcpRegistration.ApplyAsync(null, counter, CancellationToken.None);
    absentWebMcpApplyResult.Available.ShouldBeFalse();
    absentWebMcpApplyResult.Registered.ShouldBe(0);

    RecordingModelContext recordingModelContext = new();
    WebMcpApplyResult appliedWebMcpApplyResult = await WebMcpRegistration.ApplyAsync(recordingModelContext, counter, CancellationToken.None);
    appliedWebMcpApplyResult.Available.ShouldBeTrue();
    appliedWebMcpApplyResult.Registered.ShouldBe(counter.Count);
    Names(recordingModelContext.Tools).ShouldBe(Names(counter));
    Console.WriteLine($"WEBMCP-PROOF path=/Counter tools={string.Join(",", Names(counter))} registered={appliedWebMcpApplyResult.Registered}");
    Console.WriteLine($"WEBMCP-PROOF path=/Settings tools={string.Join(",", Names(settings))}");
  }

  public static async Task WebMcp_Invoke_Dispatches_After_In_App_Approval()
  {
    using SpaTestScope spaTestScope = SpaTestScope.Create(AspireSpaTestApplication!);
    spaTestScope.ServiceProvider.GetRequiredService<NavigationManager>().NavigateTo("/Counter");
    spaTestScope.Store.GetState<CounterState>().Initialize(count: 10);
    WebMcpDispatcher webMcpDispatcher = spaTestScope.ServiceProvider.GetRequiredService<WebMcpDispatcher>();

    Task<string> invoke = webMcpDispatcher.InvokeTool("Counter_IncrementCounter", """{"amount":5,"extra":"ignored"}""");
    WebMcpCallId webMcpCallId = await WaitForPendingAsync(spaTestScope, invoke);

    AgentSurfaceState agentSurfaceState = spaTestScope.Store.GetState<AgentSurfaceState>();
    agentSurfaceState.PendingToolName.ShouldBe("Counter.IncrementCounter");
    agentSurfaceState.PendingArgumentsJson.ShouldNotBeNull().ShouldContain("\"amount\": 5");
    agentSurfaceState.PendingArgumentsJson.ShouldNotContain("extra");
    spaTestScope.Store.GetState<CounterState>().Count.ShouldBe(10);

    await agentSurfaceState.ResolveApproval(webMcpCallId, approved: true);
    string result = await invoke.WaitAsync(Timeout);
    int count = spaTestScope.Store.GetState<CounterState>().Count;
    count.ShouldBe(15);
    result.ShouldContain("\"completed\":true");
    result.ShouldContain("\"Counter.IncrementCounter\"");
    result.ShouldNotContain("Counter_IncrementCounter");
    spaTestScope.Store.GetState<AgentSurfaceState>().HasPendingApproval.ShouldBeFalse();
    Console.WriteLine($"WEBMCP-PROOF invoke Counter.IncrementCounter approved count={count} result={result}");
  }

  public static async Task WebMcp_Invoke_Reject_Leaves_Counter_Unchanged()
  {
    using SpaTestScope spaTestScope = SpaTestScope.Create(AspireSpaTestApplication!);
    spaTestScope.ServiceProvider.GetRequiredService<NavigationManager>().NavigateTo("/Counter");
    spaTestScope.Store.GetState<CounterState>().Initialize(count: 10);
    WebMcpDispatcher webMcpDispatcher = spaTestScope.ServiceProvider.GetRequiredService<WebMcpDispatcher>();

    Task<string> invoke = webMcpDispatcher.InvokeTool("Counter_IncrementCounter", """{"amount":5}""");
    WebMcpCallId webMcpCallId = await WaitForPendingAsync(spaTestScope, invoke);
    await spaTestScope.Store.GetState<AgentSurfaceState>().ResolveApproval(webMcpCallId, approved: false);
    string result = await invoke.WaitAsync(Timeout);

    result.ShouldContain("\"approved\":false");
    result.ShouldContain("\"Counter.IncrementCounter\"");
    spaTestScope.Store.GetState<CounterState>().Count.ShouldBe(10);
    spaTestScope.Store.GetState<AgentSurfaceState>().HasPendingApproval.ShouldBeFalse();
  }

  public static async Task WebMcp_Invoke_Refuses_Off_Page_Human_Only_Unknown_And_Unbindable_Calls()
  {
    using SpaTestScope spaTestScope = SpaTestScope.Create(AspireSpaTestApplication!);
    NavigationManager navigationManager = spaTestScope.ServiceProvider.GetRequiredService<NavigationManager>();
    spaTestScope.Store.GetState<CounterState>().Initialize(count: 10);
    WebMcpDispatcher webMcpDispatcher = spaTestScope.ServiceProvider.GetRequiredService<WebMcpDispatcher>();

    navigationManager.NavigateTo("/Counter");
    (await webMcpDispatcher.InvokeTool("Role.CreateRole", """{"command":{"name":"x"}}""").WaitAsync(Timeout))
      .ShouldContain(WebMcpDispatcher.UnavailableError);
    (await webMcpDispatcher.InvokeTool("Nope.Missing", null).WaitAsync(Timeout))
      .ShouldContain(WebMcpDispatcher.UnavailableError);
    (await webMcpDispatcher.InvokeTool("Counter.IncrementCounter", """{"amount":"many"}""").WaitAsync(Timeout))
      .ShouldContain("\"error\":");
    (await webMcpDispatcher.InvokeTool("Counter.IncrementCounter", "[1]").WaitAsync(Timeout))
      .ShouldContain("\"error\":");

    navigationManager.NavigateTo("/Settings");
    (await webMcpDispatcher.InvokeTool("Credentials.AddExistingPasskey", null).WaitAsync(Timeout))
      .ShouldContain(WebMcpDispatcher.UnavailableError);

    spaTestScope.Store.GetState<AgentSurfaceState>().HasPendingApproval.ShouldBeFalse();
    spaTestScope.Store.GetState<CounterState>().Count.ShouldBe(10);
  }

  public static async Task WebMcp_Second_Call_While_Pending_Is_Refused_And_Stale_Id_Is_A_NoOp()
  {
    using SpaTestScope spaTestScope = SpaTestScope.Create(AspireSpaTestApplication!);
    spaTestScope.ServiceProvider.GetRequiredService<NavigationManager>().NavigateTo("/Counter");
    spaTestScope.Store.GetState<CounterState>().Initialize(count: 10);
    WebMcpDispatcher webMcpDispatcher = spaTestScope.ServiceProvider.GetRequiredService<WebMcpDispatcher>();

    Task<string> first = webMcpDispatcher.InvokeTool("Counter.IncrementCounter", """{"amount":5}""");
    WebMcpCallId webMcpCallId = await WaitForPendingAsync(spaTestScope, first);

    string second = await webMcpDispatcher.InvokeTool("Counter.IncrementCounter", """{"amount":100}""")
      .WaitAsync(Timeout);
    second.ShouldContain(WebMcpDispatcher.BusyError);
    spaTestScope.Store.GetState<AgentSurfaceState>().PendingWebMcpCallId.ShouldBe(webMcpCallId);

    await spaTestScope.Store.GetState<AgentSurfaceState>().ResolveApproval(WebMcpCallId.New(), approved: true);
    first.IsCompleted.ShouldBeFalse();
    spaTestScope.Store.GetState<AgentSurfaceState>().PendingWebMcpCallId.ShouldBe(webMcpCallId);
    spaTestScope.Store.GetState<CounterState>().Count.ShouldBe(10);

    await spaTestScope.Store.GetState<AgentSurfaceState>().ResolveApproval(webMcpCallId, approved: true);
    (await first.WaitAsync(Timeout)).ShouldContain("\"completed\":true");
    spaTestScope.Store.GetState<CounterState>().Count.ShouldBe(15);
  }

  public static async Task WebMcp_Navigation_Cancels_Pending_Call_And_Late_Approval_Does_Not_Execute()
  {
    using SpaTestScope spaTestScope = SpaTestScope.Create(AspireSpaTestApplication!);
    NavigationManager navigationManager = spaTestScope.ServiceProvider.GetRequiredService<NavigationManager>();
    navigationManager.NavigateTo("/Counter");
    spaTestScope.Store.GetState<CounterState>().Initialize(count: 10);
    WebMcpDispatcher webMcpDispatcher = spaTestScope.ServiceProvider.GetRequiredService<WebMcpDispatcher>();

    Task<string> invoke = webMcpDispatcher.InvokeTool("Counter.IncrementCounter", """{"amount":5}""");
    WebMcpCallId webMcpCallId = await WaitForPendingAsync(spaTestScope, invoke);

    navigationManager.NavigateTo("/Settings");
    string result = await invoke.WaitAsync(Timeout);
    result.ShouldContain(WebMcpDispatcher.PageChangedError);
    spaTestScope.Store.GetState<AgentSurfaceState>().HasPendingApproval.ShouldBeFalse();

    navigationManager.NavigateTo("/Counter");
    await spaTestScope.Store.GetState<AgentSurfaceState>().ResolveApproval(webMcpCallId, approved: true);
    spaTestScope.Store.GetState<CounterState>().Count.ShouldBe(10);
  }

  public static async Task WebMcp_Same_Path_Navigation_Reports_Page_Changed_Not_Rejected()
  {
    using SpaTestScope spaTestScope = SpaTestScope.Create(AspireSpaTestApplication!);
    NavigationManager navigationManager = spaTestScope.ServiceProvider.GetRequiredService<NavigationManager>();
    navigationManager.NavigateTo("/Counter");
    spaTestScope.Store.GetState<CounterState>().Initialize(count: 10);
    WebMcpDispatcher webMcpDispatcher = spaTestScope.ServiceProvider.GetRequiredService<WebMcpDispatcher>();

    Task<string> invoke = webMcpDispatcher.InvokeTool("Counter.IncrementCounter", """{"amount":5}""");
    await WaitForPendingAsync(spaTestScope, invoke);

    navigationManager.NavigateTo("/Counter?tab=1");
    string result = await invoke.WaitAsync(Timeout);
    result.ShouldContain(WebMcpDispatcher.PageChangedError);
    result.ShouldNotContain("\"approved\":false");
    spaTestScope.Store.GetState<CounterState>().Count.ShouldBe(10);
  }

  public static async Task Prefill_Profile_Update_Is_Optional_And_Offered_Off_Page()
  {
    using SpaTestScope spaTestScope = SpaTestScope.Create(AspireSpaTestApplication!);
    IActionCatalog actionCatalog = spaTestScope.ServiceProvider.GetRequiredService<IActionCatalog>();
    IAuthorizationService authorizationService = spaTestScope.ServiceProvider.GetRequiredService<IAuthorizationService>();
    ClaimsPrincipal everyoneClaimsPrincipal = Principal([.. PermissionIds.All]);

    IReadOnlyList<CatalogAgentTool> home = await CatalogAgentToolSet.SelectAsync
    (
      everyoneClaimsPrincipal, authorizationService, actionCatalog.Entries, "/", AgentEditMode.AskBeforeEditing, CancellationToken.None
    );
    CatalogAgentTool offPageCatalogAgentTool = home.Single(catalogAgentTool => catalogAgentTool.Name == "Prefill.Profile.UpdateProfile");
    offPageCatalogAgentTool.Prefill.ShouldBeTrue();
    offPageCatalogAgentTool.OffPageRoute.ShouldBe("/Profile");
    offPageCatalogAgentTool.RequiresApproval.ShouldBeFalse();
    offPageCatalogAgentTool.ActionCatalogEntry.ShouldNotBeNull().Name.ShouldBe("Profile.UpdateProfile");
    home.ShouldNotContain(catalogAgentTool => catalogAgentTool.Name == "FormSuggestion.SetFormSuggestion");

    using JsonDocument schemaJsonDocument = JsonDocument.Parse(offPageCatalogAgentTool.InputSchema);
    schemaJsonDocument.RootElement.TryGetProperty("required", out _).ShouldBeFalse();
    schemaJsonDocument.RootElement.GetProperty("additionalProperties").GetBoolean().ShouldBeFalse();
    JsonElement properties = schemaJsonDocument.RootElement.GetProperty("properties");
    properties.GetProperty("displayName").GetProperty("type").GetString().ShouldBe("string");
    properties.GetProperty("email").GetProperty("type").GetString().ShouldBe("string");
    properties.GetProperty("notifications").GetProperty("type").GetString().ShouldBe("boolean");
    properties.TryGetProperty("userId", out _).ShouldBeFalse();

    IReadOnlyList<CatalogAgentTool> profile = await CatalogAgentToolSet.SelectAsync
    (
      everyoneClaimsPrincipal, authorizationService, actionCatalog.Entries, "/Profile", AgentEditMode.AskBeforeEditing, CancellationToken.None
    );
    CatalogAgentTool onPageCatalogAgentTool = profile.Single(catalogAgentTool => catalogAgentTool.Name == "Prefill.Profile.UpdateProfile");
    onPageCatalogAgentTool.OffPageRoute.ShouldBeNull();
    onPageCatalogAgentTool.RequiresApproval.ShouldBeTrue();
    profile.ShouldContain(catalogAgentTool => catalogAgentTool.Name == "Profile.UpdateProfile");

    IReadOnlyList<CatalogAgentTool> automatic = await CatalogAgentToolSet.SelectAsync
    (
      everyoneClaimsPrincipal, authorizationService, actionCatalog.Entries, "/Profile", AgentEditMode.AutomaticallyEdit, CancellationToken.None
    );
    automatic.Single(catalogAgentTool => catalogAgentTool.Name == "Prefill.Profile.UpdateProfile").RequiresApproval.ShouldBeFalse();

    (await CatalogAgentToolSet.SelectAsync
    (
      Principal(PermissionIds.ProfileRead),
      authorizationService,
      actionCatalog.Entries,
      "/Profile",
      AgentEditMode.AskBeforeEditing,
      CancellationToken.None
    )).ShouldNotContain(catalogAgentTool => catalogAgentTool.Name == "Prefill.Profile.UpdateProfile");

    (await CatalogAgentToolSet.SelectAsync
    (
      new ClaimsPrincipal(new ClaimsIdentity()),
      authorizationService,
      actionCatalog.Entries,
      "/",
      AgentEditMode.AskBeforeEditing,
      CancellationToken.None
    )).ShouldNotContain(catalogAgentTool => catalogAgentTool.Prefill);
  }

  public static async Task WebMcp_Prefill_On_Profile_Asks_Then_Stores_The_Draft()
  {
    using SpaTestScope spaTestScope = SpaTestScope.Create(AspireSpaTestApplication!);
    spaTestScope.ServiceProvider.GetRequiredService<NavigationManager>().NavigateTo("/Profile");
    WebMcpDispatcher webMcpDispatcher = spaTestScope.ServiceProvider.GetRequiredService<WebMcpDispatcher>();

    Task<string> invoke = webMcpDispatcher.InvokeTool(
      "Prefill_Profile_UpdateProfile",
      """{"displayName":"Ada","notifications":false,"extra":"ignored"}""");
    WebMcpCallId webMcpCallId = await WaitForPendingAsync(spaTestScope, invoke);
    AgentSurfaceState agentSurfaceState = spaTestScope.Store.GetState<AgentSurfaceState>();
    agentSurfaceState.PendingToolName.ShouldBe("Prefill.Profile.UpdateProfile");
    agentSurfaceState.PendingArgumentsJson.ShouldNotBeNull().ShouldContain("displayName");
    ProfileDraft(spaTestScope).ShouldBeNull();

    await agentSurfaceState.ResolveApproval(webMcpCallId, approved: true);
    string result = await invoke.WaitAsync(Timeout);
    result.ShouldContain("\"drafted\":true");
    FormSuggestion storedFormSuggestion = ProfileDraft(spaTestScope).ShouldNotBeNull();
    spaTestScope.Store.GetState<ProfileState>().ProfileResponse.ShouldBeNull();
    storedFormSuggestion.Json.ShouldContain("Ada");
    storedFormSuggestion.Json.ShouldNotContain("extra");
    storedFormSuggestion.Id.ShouldNotBeNullOrWhiteSpace();
    storedFormSuggestion.Accepted.ShouldBeFalse();
  }

  public static async Task WebMcp_Prefill_Reject_Leaves_No_Draft()
  {
    using SpaTestScope spaTestScope = SpaTestScope.Create(AspireSpaTestApplication!);
    spaTestScope.ServiceProvider.GetRequiredService<NavigationManager>().NavigateTo("/Profile");
    WebMcpDispatcher webMcpDispatcher = spaTestScope.ServiceProvider.GetRequiredService<WebMcpDispatcher>();

    Task<string> invoke = webMcpDispatcher.InvokeTool("Prefill_Profile_UpdateProfile", """{"displayName":"Ada"}""");
    WebMcpCallId webMcpCallId = await WaitForPendingAsync(spaTestScope, invoke);
    await spaTestScope.Store.GetState<AgentSurfaceState>().ResolveApproval(webMcpCallId, approved: false);
    string result = await invoke.WaitAsync(Timeout);

    result.ShouldContain("\"approved\":false");
    ProfileDraft(spaTestScope).ShouldBeNull();
    spaTestScope.Store.GetState<AgentSurfaceState>().HasPendingApproval.ShouldBeFalse();
  }

  public static async Task WebMcp_Prefill_Off_Page_Returns_Navigate_And_Automatic_Stores_Without_A_Prompt()
  {
    using SpaTestScope spaTestScope = SpaTestScope.Create(AspireSpaTestApplication!);
    NavigationManager navigationManager = spaTestScope.ServiceProvider.GetRequiredService<NavigationManager>();
    navigationManager.NavigateTo("/");
    WebMcpDispatcher webMcpDispatcher = spaTestScope.ServiceProvider.GetRequiredService<WebMcpDispatcher>();

    string offer = await webMcpDispatcher.InvokeTool("Prefill_Profile_UpdateProfile", """{"displayName":"Ada"}""")
      .WaitAsync(Timeout);
    offer.ShouldContain("\"navigateTo\":\"/Profile\"");
    offer.ShouldContain("\"executed\":false");
    spaTestScope.Store.GetState<AgentSurfaceState>().HasPendingApproval.ShouldBeFalse();
    ProfileDraft(spaTestScope).ShouldBeNull();

    await spaTestScope.Send(new AgentSurfaceState.SetEditModeActionSet.Action(AgentEditMode.AutomaticallyEdit));
    navigationManager.NavigateTo("/Profile");
    string drafted = await webMcpDispatcher.InvokeTool(
      "Prefill.Profile.UpdateProfile",
      """{"email":null,"displayName":"Grace"}""").WaitAsync(Timeout);
    drafted.ShouldContain("\"drafted\":true");
    spaTestScope.Store.GetState<AgentSurfaceState>().HasPendingApproval.ShouldBeFalse();
    string json = ProfileDraft(spaTestScope).ShouldNotBeNull().Json;
    json.ShouldContain("Grace");
    json.ShouldContain("null");
  }

  public static async Task Ask_Prefill_Automatic_Stores_The_Draft_And_Off_Page_Offers_Navigate()
  {
    using SpaTestScope spaTestScope = SpaTestScope.Create(AspireSpaTestApplication!);
    NavigationManager navigationManager = spaTestScope.ServiceProvider.GetRequiredService<NavigationManager>();
    AgentSurfaceState agentSurfaceState = spaTestScope.Store.GetState<AgentSurfaceState>();
    navigationManager.NavigateTo("/");
    await agentSurfaceState.SetEditMode(AgentEditMode.AskBeforeEditing);
    using (CatalogAgentFunctions homeCatalogAgentFunctions = CatalogAgentFunctions.Create
    (
      await SelectForSessionAsync(spaTestScope, AgentEditMode.AskBeforeEditing)
    ))
    {
      AIFunction offPageAIFunction = homeCatalogAgentFunctions.Tools.Single(aiTool => aiTool.Name == "Prefill_Profile_UpdateProfile")
        .ShouldBeAssignableTo<AIFunction>();
      offPageAIFunction.ShouldNotBeOfType<ApprovalRequiredAIFunction>();
      object? offer = await offPageAIFunction.InvokeAsync(Arguments(spaTestScope, """{"displayName":"Ada"}"""));
      offer.ShouldBeOfType<AgentNavigate.Offer>().NavigateTo.ShouldBe("/Profile");
    }

    navigationManager.NavigateTo("/Profile");
    await agentSurfaceState.SetEditMode(AgentEditMode.AutomaticallyEdit);
    using CatalogAgentFunctions catalogAgentFunctions = CatalogAgentFunctions.Create
    (
      await SelectForSessionAsync(spaTestScope, AgentEditMode.AutomaticallyEdit)
    );
    AIFunction prefillAIFunction = catalogAgentFunctions.Tools.Single(aiTool => aiTool.Name == "Prefill_Profile_UpdateProfile")
      .ShouldBeAssignableTo<AIFunction>();
    prefillAIFunction.ShouldNotBeOfType<ApprovalRequiredAIFunction>();
    object? drafted = await prefillAIFunction.InvokeAsync(Arguments(spaTestScope, """{"displayName":"Ada","notifications":true}"""));
    FormPrefill.Result result = drafted.ShouldBeOfType<FormPrefill.Result>();
    result.Drafted.ShouldBeTrue();
    result.Fields.ShouldBe(["displayName", "notifications"]);
    spaTestScope.Store.GetState<ProfileState>().ProfileResponse.ShouldBeNull();
    ProfileDraft(spaTestScope).ShouldNotBeNull().Json.ShouldContain("Ada");
  }

  public static async Task Prefill_With_No_Matching_Field_Does_Not_Store_A_Draft()
  {
    using SpaTestScope spaTestScope = SpaTestScope.Create(AspireSpaTestApplication!);
    NavigationManager navigationManager = spaTestScope.ServiceProvider.GetRequiredService<NavigationManager>();
    navigationManager.NavigateTo("/Profile");
    await spaTestScope.Store.GetState<AgentSurfaceState>().SetEditMode(AgentEditMode.AutomaticallyEdit);

    WebMcpDispatcher webMcpDispatcher = spaTestScope.ServiceProvider.GetRequiredService<WebMcpDispatcher>();
    string empty = await webMcpDispatcher.InvokeTool("Prefill.Profile.UpdateProfile", "").WaitAsync(Timeout);
    empty.ShouldContain("\"drafted\":false");
    empty.ShouldContain("displayName");
    empty.ShouldContain("notifications");
    ProfileDraft(spaTestScope).ShouldBeNull();

    string unknown = await webMcpDispatcher.InvokeTool(
      "Prefill.Profile.UpdateProfile",
      """{"nope":1}""").WaitAsync(Timeout);
    unknown.ShouldContain("\"drafted\":false");
    unknown.ShouldContain("Accepted keys");
    ProfileDraft(spaTestScope).ShouldBeNull();

    using CatalogAgentFunctions catalogAgentFunctions = CatalogAgentFunctions.Create
    (
      await SelectForSessionAsync(spaTestScope, AgentEditMode.AutomaticallyEdit)
    );
    AIFunction prefillAIFunction = catalogAgentFunctions.Tools.Single(aiTool => aiTool.Name == "Prefill_Profile_UpdateProfile")
      .ShouldBeAssignableTo<AIFunction>();
    object? drafted = await prefillAIFunction.InvokeAsync(Arguments(spaTestScope, "{}"));
    FormPrefill.Result result = drafted.ShouldBeOfType<FormPrefill.Result>();
    result.Drafted.ShouldBeFalse();
    result.Error.ShouldNotBeNull().ShouldContain("email");
    result.Fields.ShouldBeEmpty();
    ProfileDraft(spaTestScope).ShouldBeNull();
  }

  public static async Task WebMcp_Lists_A_Prefill_Tool_For_Every_Edit_Form()
  {
    using SpaTestScope spaTestScope = SpaTestScope.Create(AspireSpaTestApplication!);
    IActionCatalog actionCatalog = spaTestScope.ServiceProvider.GetRequiredService<IActionCatalog>();
    IAuthorizationService authorizationService = spaTestScope.ServiceProvider.GetRequiredService<IAuthorizationService>();
    ClaimsPrincipal everyoneClaimsPrincipal = Principal([.. PermissionIds.All]);
    (string Path, string[] OnPage)[] pages =
    [
      ("/Profile", ["Prefill_Profile_UpdateProfile"]),
      ("/Admin/Roles/New", ["Prefill_Role_CreateRole"]),
      ("/Admin/Roles/" + Guid.NewGuid().ToString("D"), ["Prefill_Role_UpdateRole"]),
      ("/Admin/AI", ["Prefill_SiteSettings_UpdateAssistantName", "Prefill_SiteSettings_UpdateAiByokMode", "Prefill_SiteSettings_UpdateAssistantScopeMode", "Prefill_SiteSettings_UpdateAssistantScopeInstructions"]),
      ("/Admin/Authentication", ["Prefill_SiteSettings_UpdateSiteSettings"]),
    ];

    foreach ((string path, string[] onPage) in pages)
    {
      IReadOnlyList<WebMcpToolDescriptor> tools = await WebMcpPublisher.DescribeAsync
      (
        everyoneClaimsPrincipal, authorizationService, actionCatalog, path, CancellationToken.None
      );
      string[] prefill = [.. Names(tools).Where(static name => name.StartsWith(CatalogToolName.ToWire(FormPrefill.Prefix), StringComparison.Ordinal))];
      foreach (string name in onPage)
      {
        prefill.ShouldContain(name);
      }

      Console.WriteLine($"PREFILL-PROOF path={path} tools={string.Join(",", prefill)}");
    }

    Names(await WebMcpPublisher.DescribeAsync(everyoneClaimsPrincipal, authorizationService, actionCatalog, "/", CancellationToken.None))
      .ShouldNotContain("Prefill_Role_UpdateRole");
  }

  private static FormSuggestion? ProfileDraft(SpaTestScope spaTestScope) =>
    spaTestScope.Store.GetState<FormSuggestionState>()
      .For(FormSuggestionState.KeyFor(typeof(ProfileState.UpdateProfileActionSet.Action)));
}
