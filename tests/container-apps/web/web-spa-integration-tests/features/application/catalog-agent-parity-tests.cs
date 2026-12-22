#region Purpose
// In-app and WebMCP tool lists match, and edit mode plus the conversation credential
// behave the same on both drivers.
#endregion

#region Design
// The parity loop is every known page route, two routes with no catalog tools, a feedback detail
// route, and /FeedbackExtra, crossed with four principals and both edit modes. Each pair compares
// name, description, input schema, and the approval bit, in order. Every name is a wire name
// (CatalogToolName.WirePattern) and equals the selected tool's WireName (task 614). A second parity case goes
// through the real publish path: the mode is set on AgentSurfaceState and WebMcpPublisher.PublishAsync
// runs against a recording model context. Listing does not take a credential. Invoke tests put one
// on AgentSurfaceState and drive WebMCP and the in-app function. Credentials meant to be valid are
// issued at a fixed mid-day time tomorrow (FutureNoon) and pure Denial checks take a fixed `now`,
// so the UTC-midnight cap cannot make a run near midnight flake.
#endregion

namespace CatalogAgent_;

internal partial class CatalogAgent_Should
{
  public static async Task In_App_And_WebMcp_Tool_Lists_Match_For_Every_Page_Principal_And_Edit_Mode()
  {
    using SpaTestScope spaTestScope = SpaTestScope.Create(AspireSpaTestApplication!);
    IActionCatalog actionCatalog = spaTestScope.ServiceProvider.GetRequiredService<IActionCatalog>();
    IAuthorizationService authorizationService = spaTestScope.ServiceProvider.GetRequiredService<IAuthorizationService>();
    List<string> routes =
    [
      .. PageAgentScope.KnownRoutes,
      "/",
      "/DesignSystem",
      "/DesignSystem/drawers",
      "/Nope",
      "/Feedback/item",
      "/FeedbackExtra",
    ];
    ClaimsPrincipal[] principals =
    [
      Principal([.. PermissionIds.All]),
      Principal(PermissionIds.DeveloperAccess),
      Principal(),
      new(new ClaimsIdentity()),
    ];
    AgentEditMode[] modes = [AgentEditMode.AskBeforeEditing, AgentEditMode.AutomaticallyEdit];

    foreach (string route in routes)
    {
      foreach (ClaimsPrincipal claimsPrincipal in principals)
      {
        foreach (AgentEditMode agentEditMode in modes)
        {
          await AssertSameSurfaceAsync(claimsPrincipal, authorizationService, actionCatalog, route, agentEditMode);
        }
      }
    }
  }

  public static Task Edit_Mode_Credential_And_Panel_State_Follow_The_Shared_Rules()
  {
    DateTimeOffset evening = new(2026, 10, 9, 20, 0, 0, TimeSpan.Zero);
    AgentConversationCredential cappedAgentConversationCredential = AgentConversationCredentialIssuer.Issue
    (
      PrincipalId.New(),
      ["a"],
      evening,
      TimeSpan.FromHours(12),
      new string('x', 200)
    );
    cappedAgentConversationCredential.ExpiresAt.ShouldBe(new DateTimeOffset(2026, 10, 10, 0, 0, 0, TimeSpan.Zero));
    cappedAgentConversationCredential.DisplayName.Length.ShouldBe(AgentConversationCredentialIssuer.MaxDisplayNameLength);
    cappedAgentConversationCredential.AgentConversationId.Value.Version.ShouldBe(7);

    DateTimeOffset morning = new(2026, 10, 9, 1, 0, 0, TimeSpan.Zero);
    AgentConversationCredential soonerAgentConversationCredential = AgentConversationCredentialIssuer.Issue
    (
      default,
      [],
      morning,
      TimeSpan.FromHours(2)
    );
    soonerAgentConversationCredential.ExpiresAt.ShouldBe(new DateTimeOffset(2026, 10, 9, 3, 0, 0, TimeSpan.Zero));
    soonerAgentConversationCredential.DisplayName.ShouldBe(AgentConversationCredentialIssuer.DefaultDisplayName);

    DateTimeOffset noon = new(2026, 10, 9, 12, 0, 0, TimeSpan.Zero);
    PrincipalId principalId = PrincipalId.New();
    ClaimsPrincipal userClaimsPrincipal = new(new ClaimsIdentity(
      [new Claim(ClaimTypes.NameIdentifier, principalId.ToString())],
      authenticationType: "Test"));
    AgentConversationCredential agentConversationCredential = AgentConversationCredentialIssuer.Issue
    (
      principalId,
      ["perm.a"],
      noon,
      TimeSpan.FromHours(1)
    );
    AgentConversationAuthority.Denial(null, userClaimsPrincipal, ["perm.a"], noon).ShouldBeNull();
    AgentConversationAuthority.Denial(null, null, ["perm.a"], noon).ShouldBeNull();
    AgentConversationAuthority.Denial(agentConversationCredential, userClaimsPrincipal, [], noon).ShouldBeNull();
    AgentConversationAuthority.Denial(agentConversationCredential, userClaimsPrincipal, ["perm.a"], noon).ShouldBeNull();
    AgentConversationAuthority.Denial(agentConversationCredential, userClaimsPrincipal, ["perm.missing"], noon)
      .ShouldBe(AgentConversationAuthority.ScopeError);
    ClaimsPrincipal otherClaimsPrincipal = new(new ClaimsIdentity(
      [new Claim(ClaimTypes.NameIdentifier, Guid.NewGuid().ToString())],
      authenticationType: "Test"));
    AgentConversationAuthority.Denial(agentConversationCredential, otherClaimsPrincipal, [], noon).ShouldBe(AgentConversationAuthority.PrincipalError);
    ClaimsPrincipal namelessClaimsPrincipal = new(new ClaimsIdentity([new Claim(ClaimTypes.Name, "n")], authenticationType: "Test"));
    AgentConversationAuthority.Denial(agentConversationCredential, namelessClaimsPrincipal, [], noon).ShouldBe(AgentConversationAuthority.PrincipalError);
    ClaimsPrincipal garbledClaimsPrincipal = new(new ClaimsIdentity(
      [new Claim(ClaimTypes.NameIdentifier, "not-a-guid")],
      authenticationType: "Test"));
    AgentConversationAuthority.Denial(agentConversationCredential, garbledClaimsPrincipal, [], noon).ShouldBe(AgentConversationAuthority.PrincipalError);
    AgentConversationAuthority.Denial(agentConversationCredential, null, [], noon).ShouldBe(AgentConversationAuthority.PrincipalError);
    AgentConversationAuthority.IsExpired(agentConversationCredential, noon).ShouldBeFalse();
    AgentConversationAuthority.IsExpired(agentConversationCredential, agentConversationCredential.ExpiresAt).ShouldBeTrue();
    AgentConversationAuthority.IsExpired(null, noon).ShouldBeFalse();
    AgentConversationAuthority.Denial(agentConversationCredential, userClaimsPrincipal, [], agentConversationCredential.ExpiresAt)
      .ShouldBe(AgentConversationAuthority.ExpiredError);
    AgentConversationCredential expiredAgentConversationCredential = AgentConversationCredentialIssuer.Issue
    (
      principalId,
      ["perm.a"],
      noon.AddDays(-2),
      TimeSpan.FromHours(1)
    );
    AgentConversationAuthority.Denial(expiredAgentConversationCredential, otherClaimsPrincipal, ["perm.missing"], noon)
      .ShouldBe(AgentConversationAuthority.ExpiredError);

    AskPrivacyNotice.ShouldShow(recordChats: true, dismissed: false, "Chats are recorded.").ShouldBeTrue();
    AskPrivacyNotice.ShouldShow(recordChats: false, dismissed: false, "Chats are recorded.").ShouldBeFalse();
    AskPrivacyNotice.ShouldShow(recordChats: true, dismissed: true, "Chats are recorded.").ShouldBeFalse();
    AskPrivacyNotice.ShouldShow(recordChats: true, dismissed: false, "  ").ShouldBeFalse();

    AskSupportLink.Normalize("/Help").ShouldBe("/Help");
    AskSupportLink.Normalize("https://example.com/help").ShouldBe("https://example.com/help");
    AskSupportLink.Normalize("http://example.com").ShouldBe("http://example.com");
    AskSupportLink.Normalize("javascript:alert(1)").ShouldBe(AiChatDefaults.SupportUrl);
    AskSupportLink.Normalize("data:text/html,x").ShouldBe(AiChatDefaults.SupportUrl);
    AskSupportLink.Normalize("//evil.example/x").ShouldBe(AiChatDefaults.SupportUrl);
    AskSupportLink.Normalize("/\\evil.example/x").ShouldBe(AiChatDefaults.SupportUrl);
    AskSupportLink.Normalize("help").ShouldBe(AiChatDefaults.SupportUrl);
    AskSupportLink.Normalize("  ").ShouldBe(AiChatDefaults.SupportUrl);
    AskSupportLink.Normalize(null).ShouldBe(AiChatDefaults.SupportUrl);
    return Task.CompletedTask;
  }

  public static async Task Panel_Actions_Open_Expand_And_Reset_The_Conversation()
  {
    using SpaTestScope spaTestScope = SpaTestScope.Create(AspireSpaTestApplication!);
    AgentSurfaceState agentSurfaceState = spaTestScope.Store.GetState<AgentSurfaceState>();
    await agentSurfaceState.OpenAskPanel();
    agentSurfaceState = spaTestScope.Store.GetState<AgentSurfaceState>();
    agentSurfaceState.IsPanelOpen.ShouldBeTrue();
    await agentSurfaceState.ToggleAskExpand();
    agentSurfaceState = spaTestScope.Store.GetState<AgentSurfaceState>();
    agentSurfaceState.IsPanelExpanded.ShouldBeTrue();
    await agentSurfaceState.SetEditMode(AgentEditMode.AutomaticallyEdit);
    agentSurfaceState = spaTestScope.Store.GetState<AgentSurfaceState>();
    agentSurfaceState.AgentEditMode.ShouldBe(AgentEditMode.AutomaticallyEdit);
    await agentSurfaceState.NewConversation();
    agentSurfaceState = spaTestScope.Store.GetState<AgentSurfaceState>();
    agentSurfaceState.AgentEditMode.ShouldBe(AgentEditMode.AskBeforeEditing);
    agentSurfaceState.AgentConversationCredential.ShouldBeNull();
    agentSurfaceState.ConversationGeneration.ShouldBe(1);
    await agentSurfaceState.CloseAskPanel();
    agentSurfaceState = spaTestScope.Store.GetState<AgentSurfaceState>();
    agentSurfaceState.IsPanelOpen.ShouldBeFalse();
    agentSurfaceState.IsPanelExpanded.ShouldBeFalse();
  }

  public static async Task Close_Resets_Edit_Mode_But_Keeps_The_Conversation()
  {
    using SpaTestScope spaTestScope = SpaTestScope.Create(AspireSpaTestApplication!);
    AgentSurfaceState agentSurfaceState = spaTestScope.Store.GetState<AgentSurfaceState>();
    await agentSurfaceState.OpenAskPanel();
    await RememberConversationAsync(spaTestScope, agentSurfaceState, [.. PermissionIds.All], expired: false);
    await agentSurfaceState.SetEditMode(AgentEditMode.AutomaticallyEdit);
    agentSurfaceState = spaTestScope.Store.GetState<AgentSurfaceState>();
    AgentConversationId? agentConversationId = agentSurfaceState.AgentConversationId;
    int generation = agentSurfaceState.ConversationGeneration;

    await agentSurfaceState.CloseAskPanel();

    agentSurfaceState = spaTestScope.Store.GetState<AgentSurfaceState>();
    agentSurfaceState.AgentEditMode.ShouldBe(AgentEditMode.AskBeforeEditing);
    agentSurfaceState.AgentConversationId.ShouldBe(agentConversationId);
    agentSurfaceState.ConversationGeneration.ShouldBe(generation);

    spaTestScope.ServiceProvider.GetRequiredService<NavigationManager>().NavigateTo("/Counter");
    spaTestScope.Store.GetState<CounterState>().Initialize(count: 10);
    WebMcpDispatcher webMcpDispatcher = spaTestScope.ServiceProvider.GetRequiredService<WebMcpDispatcher>();
    Task<string> asking = webMcpDispatcher.InvokeTool("Counter.IncrementCounter", """{"amount":5}""");
    WebMcpCallId webMcpCallId = await WaitForPendingAsync(spaTestScope, asking);
    await agentSurfaceState.ResolveApproval(webMcpCallId, approved: false);
    await asking.WaitAsync(Timeout);
    spaTestScope.Store.GetState<CounterState>().Count.ShouldBe(10);
  }

  public static async Task Dismiss_Privacy_Notice_Hides_It_Across_New_Conversations()
  {
    using SpaTestScope spaTestScope = SpaTestScope.Create(AspireSpaTestApplication!);
    AgentSurfaceState agentSurfaceState = spaTestScope.Store.GetState<AgentSurfaceState>();
    agentSurfaceState.PrivacyNoticeDismissed.ShouldBeFalse();

    await agentSurfaceState.DismissPrivacyNotice();

    agentSurfaceState = spaTestScope.Store.GetState<AgentSurfaceState>();
    agentSurfaceState.PrivacyNoticeDismissed.ShouldBeTrue();
    AskPrivacyNotice.ShouldShow(recordChats: true, agentSurfaceState.PrivacyNoticeDismissed, "Chats are recorded.")
      .ShouldBeFalse();
    await agentSurfaceState.NewConversation();
    spaTestScope.Store.GetState<AgentSurfaceState>().PrivacyNoticeDismissed.ShouldBeTrue();
  }

  public static async Task Published_WebMcp_List_Reads_The_Store_Edit_Mode_And_Matches_In_App()
  {
    using SpaTestScope spaTestScope = SpaTestScope.Create(AspireSpaTestApplication!);
    spaTestScope.ServiceProvider.GetRequiredService<NavigationManager>().NavigateTo("/Counter");
    AgentSurfaceState agentSurfaceState = spaTestScope.Store.GetState<AgentSurfaceState>();
    IServiceProvider serviceProvider = spaTestScope.ServiceProvider;
    await using JsWebMcpModelContext unusedJsWebMcpModelContext = new
    (
      serviceProvider.GetRequiredService<IJSRuntime>(),
      serviceProvider.GetRequiredService<WebMcpDispatcher>()
    );
    WebMcpPublisher webMcpPublisher = new
    (
      unusedJsWebMcpModelContext,
      serviceProvider.GetRequiredService<IActionCatalog>(),
      serviceProvider.GetRequiredService<IAuthorizationService>(),
      serviceProvider.GetRequiredService<AuthenticationStateProvider>(),
      serviceProvider.GetRequiredService<NavigationManager>(),
      serviceProvider.GetRequiredService<PageAgentRoute>(),
      spaTestScope.Store
    );

    foreach (AgentEditMode agentEditMode in new[] { AgentEditMode.AskBeforeEditing, AgentEditMode.AutomaticallyEdit })
    {
      await agentSurfaceState.SetEditMode(agentEditMode);
      RecordingModelContext recordingModelContext = new();
      await webMcpPublisher.PublishAsync(recordingModelContext, CancellationToken.None);

      using CatalogAgentFunctions catalogAgentFunctions = CatalogAgentFunctions.Create(await SelectForSessionAsync(spaTestScope, agentEditMode));
      recordingModelContext.Tools.Count.ShouldBe(catalogAgentFunctions.Tools.Count, $"{agentEditMode}");
      recordingModelContext.Tools.Count.ShouldBeGreaterThan(1, $"{agentEditMode}");
      for (int index = 0; index < recordingModelContext.Tools.Count; index++)
      {
        WebMcpToolDescriptor publishedWebMcpToolDescriptor = recordingModelContext.Tools[index];
        AITool inAppAITool = catalogAgentFunctions.Tools[index];
        publishedWebMcpToolDescriptor.Name.ShouldBe(inAppAITool.Name, $"{agentEditMode}");
        publishedWebMcpToolDescriptor.RequiresApproval.ShouldBe(inAppAITool is ApprovalRequiredAIFunction, $"{agentEditMode} {publishedWebMcpToolDescriptor.Name}");
      }

      recordingModelContext.Tools.Single(webMcpToolDescriptor => webMcpToolDescriptor.Name == "Counter_IncrementCounter").RequiresApproval
        .ShouldBe(agentEditMode == AgentEditMode.AskBeforeEditing);
    }
  }

  public static async Task In_App_Ask_Mode_Expired_Refuses_After_Approval_And_Automatic_Run_Completes()
  {
    using SpaTestScope spaTestScope = SpaTestScope.Create(AspireSpaTestApplication!);
    spaTestScope.ServiceProvider.GetRequiredService<NavigationManager>().NavigateTo("/Counter");
    spaTestScope.Store.GetState<CounterState>().Initialize(count: 10);
    AgentSurfaceState agentSurfaceState = spaTestScope.Store.GetState<AgentSurfaceState>();
    await RememberConversationAsync(spaTestScope, agentSurfaceState, [.. PermissionIds.All], expired: true);

    using (CatalogAgentFunctions askingCatalogAgentFunctions = CatalogAgentFunctions.Create
    (
      await SelectForSessionAsync(spaTestScope, AgentEditMode.AskBeforeEditing)
    ))
    {
      AIFunction incrementAIFunction = askingCatalogAgentFunctions.Tools.Single(aiTool => aiTool.Name == "Counter_IncrementCounter")
        .ShouldBeOfType<ApprovalRequiredAIFunction>();
      object? refused = await incrementAIFunction.InvokeAsync(Arguments(spaTestScope, """{"amount":5}"""));
      refused.ShouldNotBeNull().ToString()!.ShouldContain(AgentConversationAuthority.ExpiredError);
      spaTestScope.Store.GetState<CounterState>().Count.ShouldBe(10);
    }

    await RememberConversationAsync(spaTestScope, agentSurfaceState, [.. PermissionIds.All], expired: false);
    await agentSurfaceState.SetEditMode(AgentEditMode.AutomaticallyEdit);
    using CatalogAgentFunctions automaticCatalogAgentFunctions = CatalogAgentFunctions.Create
    (
      await SelectForSessionAsync(spaTestScope, AgentEditMode.AutomaticallyEdit)
    );
    AIFunction runAIFunction = automaticCatalogAgentFunctions.Tools.Single(aiTool => aiTool.Name == "Counter_IncrementCounter")
      .ShouldBeAssignableTo<AIFunction>();
    runAIFunction.ShouldNotBeOfType<ApprovalRequiredAIFunction>();
    object? completed = await runAIFunction.InvokeAsync(Arguments(spaTestScope, """{"amount":5}"""));
    completed.ShouldNotBeNull().ToString()!.ShouldContain("Completed = True");
    spaTestScope.Store.GetState<CounterState>().Count.ShouldBe(15);
  }

  public static async Task Unwrapped_Function_Refuses_When_The_Mode_Returns_To_Ask()
  {
    using SpaTestScope spaTestScope = SpaTestScope.Create(AspireSpaTestApplication!);
    spaTestScope.ServiceProvider.GetRequiredService<NavigationManager>().NavigateTo("/Counter");
    spaTestScope.Store.GetState<CounterState>().Initialize(count: 10);
    AgentSurfaceState agentSurfaceState = spaTestScope.Store.GetState<AgentSurfaceState>();
    await agentSurfaceState.SetEditMode(AgentEditMode.AutomaticallyEdit);
    using CatalogAgentFunctions catalogAgentFunctions = CatalogAgentFunctions.Create
    (
      await SelectForSessionAsync(spaTestScope, AgentEditMode.AutomaticallyEdit)
    );
    AIFunction incrementAIFunction = catalogAgentFunctions.Tools.Single(aiTool => aiTool.Name == "Counter_IncrementCounter")
      .ShouldBeAssignableTo<AIFunction>();
    incrementAIFunction.ShouldNotBeOfType<ApprovalRequiredAIFunction>();

    await agentSurfaceState.SetEditMode(AgentEditMode.AskBeforeEditing);
    object? refused = await incrementAIFunction.InvokeAsync(Arguments(spaTestScope, """{"amount":5}"""));

    refused.ShouldNotBeNull().ToString()!.ShouldContain(CatalogAgentFunctions.ApprovalRequiredError);
    spaTestScope.Store.GetState<CounterState>().Count.ShouldBe(10);

    AIFunction pageContextAIFunction = catalogAgentFunctions.Tools.Single(aiTool => aiTool.Name == PageAgentContext.ToolName)
      .ShouldBeAssignableTo<AIFunction>();
    (await pageContextAIFunction.InvokeAsync(Arguments(spaTestScope, "{}"))).ShouldNotBeNull().ToString()!
      .ShouldNotContain(CatalogAgentFunctions.ApprovalRequiredError);
  }

  public static async Task Automatically_Edit_Runs_Without_A_Prompt()
  {
    using SpaTestScope spaTestScope = SpaTestScope.Create(AspireSpaTestApplication!);
    spaTestScope.ServiceProvider.GetRequiredService<NavigationManager>().NavigateTo("/Counter");
    spaTestScope.Store.GetState<CounterState>().Initialize(count: 10);
    await spaTestScope.Store.GetState<AgentSurfaceState>().SetEditMode(AgentEditMode.AutomaticallyEdit);
    WebMcpDispatcher webMcpDispatcher = spaTestScope.ServiceProvider.GetRequiredService<WebMcpDispatcher>();

    string result = await webMcpDispatcher.InvokeTool("Counter_IncrementCounter", """{"amount":5}""")
      .WaitAsync(Timeout);

    result.ShouldContain("\"completed\":true");
    result.ShouldContain("\"Counter.IncrementCounter\"");
    spaTestScope.Store.GetState<CounterState>().Count.ShouldBe(15);
    spaTestScope.Store.GetState<AgentSurfaceState>().HasPendingApproval.ShouldBeFalse();
  }

  public static async Task Expired_Credential_Refuses_After_Approval_And_Without_A_Prompt_In_Auto_Mode()
  {
    using SpaTestScope spaTestScope = SpaTestScope.Create(AspireSpaTestApplication!);
    spaTestScope.ServiceProvider.GetRequiredService<NavigationManager>().NavigateTo("/Counter");
    spaTestScope.Store.GetState<CounterState>().Initialize(count: 10);
    AgentSurfaceState agentSurfaceState = spaTestScope.Store.GetState<AgentSurfaceState>();
    await RememberConversationAsync(spaTestScope, agentSurfaceState, [.. PermissionIds.All], expired: true);
    WebMcpDispatcher webMcpDispatcher = spaTestScope.ServiceProvider.GetRequiredService<WebMcpDispatcher>();

    Task<string> asking = webMcpDispatcher.InvokeTool("Counter.IncrementCounter", """{"amount":5}""");
    WebMcpCallId webMcpCallId = await WaitForPendingAsync(spaTestScope, asking);
    await agentSurfaceState.ResolveApproval(webMcpCallId, approved: true);
    string asked = await asking.WaitAsync(Timeout);
    ShouldReport(asked, AgentConversationAuthority.ExpiredError);
    spaTestScope.Store.GetState<CounterState>().Count.ShouldBe(10);

    await agentSurfaceState.SetEditMode(AgentEditMode.AutomaticallyEdit);
    string automatic = await webMcpDispatcher.InvokeTool("Counter.IncrementCounter", """{"amount":5}""")
      .WaitAsync(Timeout);
    ShouldReport(automatic, AgentConversationAuthority.ExpiredError);
    spaTestScope.Store.GetState<AgentSurfaceState>().HasPendingApproval.ShouldBeFalse();
    spaTestScope.Store.GetState<CounterState>().Count.ShouldBe(10);

    using CatalogAgentFunctions catalogAgentFunctions = CatalogAgentFunctions.Create
    (
      await SelectForSessionAsync(spaTestScope, AgentEditMode.AutomaticallyEdit)
    );
    AIFunction incrementAIFunction = catalogAgentFunctions.Tools.Single(aiTool => aiTool.Name == "Counter_IncrementCounter")
      .ShouldBeAssignableTo<AIFunction>();
    incrementAIFunction.ShouldNotBeOfType<ApprovalRequiredAIFunction>();
    object? chat = await incrementAIFunction.InvokeAsync(Arguments(spaTestScope, """{"amount":5}"""));
    string expiredText = chat.ShouldNotBeNull().ToString()!;
    expiredText.ShouldContain(AgentConversationAuthority.ExpiredError);
    spaTestScope.Store.GetState<CounterState>().Count.ShouldBe(10);
  }

  public static async Task Credential_Scope_And_Principal_Block_Both_Drivers()
  {
    using SpaTestScope spaTestScope = SpaTestScope.Create(AspireSpaTestApplication!);
    NavigationManager navigationManager = spaTestScope.ServiceProvider.GetRequiredService<NavigationManager>();
    navigationManager.NavigateTo("/Admin/Roles/New");
    AgentSurfaceState agentSurfaceState = spaTestScope.Store.GetState<AgentSurfaceState>();
    await agentSurfaceState.SetEditMode(AgentEditMode.AutomaticallyEdit);
    string[] scopes = [.. PermissionIds.All.Where(permission => permission != PermissionIds.AdminRolesManage)];
    await RememberConversationAsync(spaTestScope, agentSurfaceState, scopes, expired: false);
    WebMcpDispatcher webMcpDispatcher = spaTestScope.ServiceProvider.GetRequiredService<WebMcpDispatcher>();
    const string arguments = """{"command":{"name":"Denied","description":"no"}}""";

    using CatalogAgentFunctions catalogAgentFunctions = CatalogAgentFunctions.Create
    (
      await SelectForSessionAsync(spaTestScope, AgentEditMode.AutomaticallyEdit)
    );
    AIFunction createRoleAIFunction = catalogAgentFunctions.Tools.Single(aiTool => aiTool.Name == "Role_CreateRole")
      .ShouldBeAssignableTo<AIFunction>();
    object? chat = await createRoleAIFunction.InvokeAsync(Arguments(spaTestScope, arguments));
    string scopeText = chat.ShouldNotBeNull().ToString()!;
    scopeText.ShouldContain(AgentConversationAuthority.ScopeError);

    string web = await webMcpDispatcher.InvokeTool("Role.CreateRole", arguments).WaitAsync(Timeout);
    ShouldReport(web, AgentConversationAuthority.ScopeError);
    spaTestScope.Store.GetState<RoleState>().LastCreatedRoleId.ShouldBeNull();
    spaTestScope.Store.GetState<AgentSurfaceState>().HasPendingApproval.ShouldBeFalse();

    navigationManager.NavigateTo("/Counter");
    spaTestScope.Store.GetState<CounterState>().Initialize(count: 10);
    AgentConversationCredential foreignAgentConversationCredential = AgentConversationCredentialIssuer.Issue
    (
      PrincipalId.New(),
      [.. PermissionIds.All],
      FutureNoon(),
      TimeSpan.FromHours(1)
    );
    await agentSurfaceState.SetConversation
    (
      foreignAgentConversationCredential.AgentConversationId,
      foreignAgentConversationCredential.PrincipalId,
      [.. foreignAgentConversationCredential.Scopes],
      foreignAgentConversationCredential.ExpiresAt,
      foreignAgentConversationCredential.DisplayName
    );
    string mismatch = await webMcpDispatcher.InvokeTool("Counter.IncrementCounter", """{"amount":5}""")
      .WaitAsync(Timeout);
    ShouldReport(mismatch, AgentConversationAuthority.PrincipalError);
    spaTestScope.Store.GetState<CounterState>().Count.ShouldBe(10);
    spaTestScope.Store.GetState<AgentSurfaceState>().HasPendingApproval.ShouldBeFalse();
  }
}
