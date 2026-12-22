#region Purpose
// Catalog tools for the in-app model and WebMCP: schema, argument binding, selection, and the
// fake client that dispatches a real store action. Registers the CatalogAgent_Should partial class.
#endregion

#region Design
#region Design
// The host is the same Aspire SPA session the catalog roster uses. No live model and no secret:
// the scripted IChatClient returns one function call, then text. Approval is a ToolApprovalResponse
// the test's RunAsync loop writes before the store runs; that loop lives here, not in product code,
// over the product's CatalogAgentSession.CreateInvokingClient, and its tools come from the product
// selection (CatalogAgentToolSet.SelectAsync + CatalogAgentFunctions.Create). WebMCP registration is
// the same tool list applied to a stand-in model context; a null context registers nothing. WebMCP
// invoke tests drive WebMcpDispatcher with the per-test store and TestNavigationManager, read the
// call id from AgentSurfaceState, and bound every await so a hung approval fails instead of
// stalling the suite. The feedback submit receipt runs on an in-proc FeedbackSpa (C-create) whose
// scripted IWebServerApiService answers SubmitFeedback with a fresh id: the closed-box Aspire SPA
// registers no web-server BFF client and its mock session has no profile store to file against.
// That test drives the real path — dispatcher, approval, ActionSet handler, AgentCallOutcome, and
// the dispatcher's own result serialization — and asserts the JSON the agent receives.
// AddPasskey on Settings uses that same closed box. Mediator 15 activates the handler inside the
// pipeline, so the missing client becomes an ExceptionNotification error bar and the dispatcher
// returns completed. That bar is the proof the call executed rather than offering navigation.
// page_context on /Feedback is driven through CatalogAgentSession.CreateInvokingClient with the
// same scope the panel passes in. A wrapper that answers NavigationManager with a manager stuck
// at the base URI still returns the observed /Feedback route. RelayChatClient is asserted to send
// tool arguments and tool results as JSON, never a dictionary's CLR type name.
// site_map and navigate list the design-system parts Ctrl-K lists for a principal who may open the
// Design System page, and refuse them for one who may not.
#endregion
// Binds_UpdateSiteSettings_With_String_Enum_And_Schema_Lists_Enum_Members: The seam converter refuses integers, so the schema must advertise the member names.
// RevokeCredential_Schema_Is_Uuid_String_And_Binds_CredentialId: a typed id is the Guid string on the wire (task 571); an object schema with a value member would not bind.
// Fake_Client_Refuses_Tool_No_Longer_Offered_On_Current_Page: The person moves on after the modal selected its tools; the approved call must not run.
// ConfigureServices_Registers_Relay_Without_A_Key: Qualified: Microsoft.Extensions.Configuration is a global using only when the api flag is on.
#endregion

namespace CatalogAgent_;

[TestTag("Integration")]
internal partial class CatalogAgent_Should
{
  private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);
  private static SpaSessionFixture? SpaSessionFixture;
  private static AspireSpaTestApplication? AspireSpaTestApplication;

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<CatalogAgent_Should>();

  public static async Task SetupOnce()
  {
    SpaSessionFixture = await SessionFixture.GetAsync<SpaSessionFixture>();
    AspireSpaTestApplication = new AspireSpaTestApplication(SpaSessionFixture.Inner);
  }

  public static Task CleanUpOnce()
  {
    SpaSessionFixture = null;
    AspireSpaTestApplication = null;
    return Task.CompletedTask;
  }

  public static Task Schema_Names_Increment_Amount_And_Omits_CreateRole_UserId()
  {
    using SpaTestScope spaTestScope = SpaTestScope.Create(AspireSpaTestApplication!);
    IActionCatalog actionCatalog = spaTestScope.ServiceProvider.GetRequiredService<IActionCatalog>();

    string increment = CatalogAgentSchema.For(actionCatalog.Find("Counter.IncrementCounter").ShouldNotBeNull());
    increment.ShouldContain("amount");
    increment.ShouldContain("integer");

    string createRole = CatalogAgentSchema.For(actionCatalog.Find("Role.CreateRole").ShouldNotBeNull());
    createRole.ShouldContain("name");
    createRole.ShouldNotContain("userId");
    createRole.ShouldNotContain("UserId");
    return Task.CompletedTask;
  }

  public static Task Binds_Json_Amount_To_Int()
  {
    using SpaTestScope spaTestScope = SpaTestScope.Create(AspireSpaTestApplication!);
    IActionCatalog actionCatalog = spaTestScope.ServiceProvider.GetRequiredService<IActionCatalog>();
    ActionCatalogEntry incrementActionCatalogEntry = actionCatalog.Find("Counter.IncrementCounter").ShouldNotBeNull();
    JsonElement amount = JsonSerializer.SerializeToElement(5);

    object?[] bound = CatalogAgentArguments.Bind
    (
      incrementActionCatalogEntry,
      new Dictionary<string, object?> { ["Amount"] = amount }
    );

    bound.Length.ShouldBe(1);
    bound[0].ShouldBe(5);
    return Task.CompletedTask;
  }

  public static Task Binds_UpdateSiteSettings_With_String_Enum_And_Schema_Lists_Enum_Members()
  {
    using SpaTestScope spaTestScope = SpaTestScope.Create(AspireSpaTestApplication!);
    IActionCatalog actionCatalog = spaTestScope.ServiceProvider.GetRequiredService<IActionCatalog>();
    ActionCatalogEntry updateActionCatalogEntry = actionCatalog.Find("SiteSettings.UpdateSiteSettings").ShouldNotBeNull();
    string parameter = updateActionCatalogEntry.Parameters[0].Name;
    JsonElement command = JsonSerializer.Deserialize<JsonElement>
    (
      """{"entraSignInEnabled":true,"entraAllowBootstrap":false,"passkeyPromptMode":"Required","version":3}"""
    );

    object?[] bound = CatalogAgentArguments.Bind(updateActionCatalogEntry, new Dictionary<string, object?> { [parameter] = command });

    bound.Length.ShouldBe(1);
    UpdateSiteSettings.Command bindCommand = bound[0].ShouldBeOfType<UpdateSiteSettings.Command>();
    bindCommand.EntraSignInEnabled.ShouldBeTrue();
    bindCommand.PasskeyPromptMode.ShouldBe(PasskeyPromptMode.Required);
    bindCommand.EntraTenantAcceptanceMode.ShouldBe(EntraTenantAcceptanceMode.Restricted);
    bindCommand.EntraAcceptedTenants.ShouldBeEmpty();
    bindCommand.Version.ShouldBe(3);

    JsonElement integer = JsonSerializer.Deserialize<JsonElement>
    (
      """{"entraSignInEnabled":true,"entraAllowBootstrap":false,"passkeyPromptMode":1,"version":3}"""
    );
    Should.Throw<JsonException>
    (
      () => CatalogAgentArguments.Bind(updateActionCatalogEntry, new Dictionary<string, object?> { [parameter] = integer })
    );

    using JsonDocument schemaJsonDocument = JsonDocument.Parse(CatalogAgentSchema.For(updateActionCatalogEntry));
    JsonElement mode = schemaJsonDocument.RootElement
      .GetProperty("properties")
      .GetProperty(parameter)
      .GetProperty("properties")
      .GetProperty("passkeyPromptMode");
    mode.GetProperty("type").GetString().ShouldBe("string");
    string[] members = [.. mode.GetProperty("enum").EnumerateArray().Select(member => member.GetString() ?? "")];
    members.ShouldBe(Enum.GetNames<PasskeyPromptMode>());
    JsonElement acceptance = schemaJsonDocument.RootElement
      .GetProperty("properties")
      .GetProperty(parameter)
      .GetProperty("properties")
      .GetProperty("entraTenantAcceptanceMode");
    acceptance.GetProperty("type").GetString().ShouldBe("string");
    string[] acceptanceMembers = [.. acceptance.GetProperty("enum").EnumerateArray().Select(member => member.GetString() ?? "")];
    acceptanceMembers.ShouldBe(Enum.GetNames<EntraTenantAcceptanceMode>());
    schemaJsonDocument.RootElement
      .GetProperty("properties")
      .GetProperty(parameter)
      .GetProperty("properties")
      .TryGetProperty("assistantName", out _)
      .ShouldBeFalse();
    schemaJsonDocument.RootElement
      .GetProperty("properties")
      .GetProperty(parameter)
      .GetProperty("properties")
      .TryGetProperty("aiByokMode", out _)
      .ShouldBeFalse();
    return Task.CompletedTask;
  }

  public static Task Binds_UpdateAiByokMode_With_Mode_And_Version()
  {
    using SpaTestScope spaTestScope = SpaTestScope.Create(AspireSpaTestApplication!);
    IActionCatalog actionCatalog = spaTestScope.ServiceProvider.GetRequiredService<IActionCatalog>();
    ActionCatalogEntry updateActionCatalogEntry = actionCatalog.Find("SiteSettings.UpdateAiByokMode").ShouldNotBeNull();
    string parameter = updateActionCatalogEntry.Parameters[0].Name;
    JsonElement command = JsonSerializer.Deserialize<JsonElement>
    (
      """{"aiByokMode":"Required","version":2}"""
    );

    object?[] bound = CatalogAgentArguments.Bind(updateActionCatalogEntry, new Dictionary<string, object?> { [parameter] = command });

    bound.Length.ShouldBe(1);
    UpdateAiByokMode.Command bindCommand = bound[0].ShouldBeOfType<UpdateAiByokMode.Command>();
    bindCommand.AiByokMode.ShouldBe(AiByokMode.Required);
    bindCommand.Version.ShouldBe(2);

    using JsonDocument modeSchemaJsonDocument = JsonDocument.Parse(CatalogAgentSchema.For(updateActionCatalogEntry));
    JsonElement properties = modeSchemaJsonDocument.RootElement
      .GetProperty("properties")
      .GetProperty(parameter)
      .GetProperty("properties");
    JsonElement mode = properties.GetProperty("aiByokMode");
    mode.GetProperty("type").GetString().ShouldBe("string");
    string[] members = [.. mode.GetProperty("enum").EnumerateArray().Select(member => member.GetString() ?? "")];
    members.ShouldBe(Enum.GetNames<AiByokMode>());
    properties.GetProperty("version").GetProperty("type").GetString().ShouldBe("integer");
    return Task.CompletedTask;
  }

  public static Task Binds_UpdateAssistantScopeMode_With_Mode_And_Version()
  {
    using SpaTestScope spaTestScope = SpaTestScope.Create(AspireSpaTestApplication!);
    IActionCatalog actionCatalog = spaTestScope.ServiceProvider.GetRequiredService<IActionCatalog>();
    ActionCatalogEntry updateActionCatalogEntry = actionCatalog.Find("SiteSettings.UpdateAssistantScopeMode").ShouldNotBeNull();
    string parameter = updateActionCatalogEntry.Parameters[0].Name;
    JsonElement command = JsonSerializer.Deserialize<JsonElement>
    (
      """{"assistantScopeMode":"Off","version":3}"""
    );

    object?[] bound = CatalogAgentArguments.Bind(updateActionCatalogEntry, new Dictionary<string, object?> { [parameter] = command });

    bound.Length.ShouldBe(1);
    UpdateAssistantScopeMode.Command bindCommand = bound[0].ShouldBeOfType<UpdateAssistantScopeMode.Command>();
    bindCommand.AssistantScopeMode.ShouldBe(AssistantScopeMode.Off);
    bindCommand.Version.ShouldBe(3);

    using JsonDocument modeSchemaJsonDocument = JsonDocument.Parse(CatalogAgentSchema.For(updateActionCatalogEntry));
    JsonElement properties = modeSchemaJsonDocument.RootElement
      .GetProperty("properties")
      .GetProperty(parameter)
      .GetProperty("properties");
    JsonElement mode = properties.GetProperty("assistantScopeMode");
    mode.GetProperty("type").GetString().ShouldBe("string");
    string[] members = [.. mode.GetProperty("enum").EnumerateArray().Select(member => member.GetString() ?? "")];
    members.ShouldBe(Enum.GetNames<AssistantScopeMode>());
    properties.GetProperty("version").GetProperty("type").GetString().ShouldBe("integer");
    return Task.CompletedTask;
  }

  public static Task Binds_UpdateAssistantScopeInstructions_With_Text_And_Version()
  {
    using SpaTestScope spaTestScope = SpaTestScope.Create(AspireSpaTestApplication!);
    IActionCatalog actionCatalog = spaTestScope.ServiceProvider.GetRequiredService<IActionCatalog>();
    ActionCatalogEntry updateActionCatalogEntry = actionCatalog.Find("SiteSettings.UpdateAssistantScopeInstructions").ShouldNotBeNull();
    string parameter = updateActionCatalogEntry.Parameters[0].Name;
    JsonElement command = JsonSerializer.Deserialize<JsonElement>
    (
      """{"scopeInstructions":"Only the counter.","version":5}"""
    );

    object?[] bound = CatalogAgentArguments.Bind(updateActionCatalogEntry, new Dictionary<string, object?> { [parameter] = command });

    bound.Length.ShouldBe(1);
    UpdateAssistantScopeInstructions.Command bindCommand = bound[0].ShouldBeOfType<UpdateAssistantScopeInstructions.Command>();
    bindCommand.ScopeInstructions.ShouldBe("Only the counter.");
    bindCommand.Version.ShouldBe(5);
    return Task.CompletedTask;
  }

  public static Task RevokeCredential_Schema_Is_Uuid_String_And_Binds_CredentialId()
  {
    using SpaTestScope spaTestScope = SpaTestScope.Create(AspireSpaTestApplication!);
    IActionCatalog actionCatalog = spaTestScope.ServiceProvider.GetRequiredService<IActionCatalog>();
    ActionCatalogEntry revokeActionCatalogEntry = actionCatalog.Find("Credentials.RevokeCredential").ShouldNotBeNull();
    string parameter = revokeActionCatalogEntry.Parameters[0].Name;

    using JsonDocument schemaJsonDocument = JsonDocument.Parse(CatalogAgentSchema.For(revokeActionCatalogEntry));
    JsonElement credentialIdSchema = schemaJsonDocument.RootElement.GetProperty("properties").GetProperty(parameter);
    credentialIdSchema.GetProperty("type").GetString().ShouldBe("string");
    credentialIdSchema.GetProperty("format").GetString().ShouldBe("uuid");

    var credentialId = CredentialId.New();
    JsonElement argument = JsonSerializer.SerializeToElement(credentialId.Value.ToString("D"));
    object?[] bound = CatalogAgentArguments.Bind(revokeActionCatalogEntry, new Dictionary<string, object?> { [parameter] = argument });

    bound.Length.ShouldBe(1);
    bound[0].ShouldBe(credentialId);
    return Task.CompletedTask;
  }

  public static Task Binds_UpdateAssistantName_With_Name_And_Version()
  {
    using SpaTestScope spaTestScope = SpaTestScope.Create(AspireSpaTestApplication!);
    IActionCatalog actionCatalog = spaTestScope.ServiceProvider.GetRequiredService<IActionCatalog>();
    ActionCatalogEntry renameActionCatalogEntry = actionCatalog.Find("SiteSettings.UpdateAssistantName").ShouldNotBeNull();
    string parameter = renameActionCatalogEntry.Parameters[0].Name;
    JsonElement command = JsonSerializer.Deserialize<JsonElement>
    (
      """{"assistantName":"Zawadi","version":2}"""
    );

    object?[] bound = CatalogAgentArguments.Bind(renameActionCatalogEntry, new Dictionary<string, object?> { [parameter] = command });

    bound.Length.ShouldBe(1);
    UpdateAssistantName.Command bindCommand = bound[0].ShouldBeOfType<UpdateAssistantName.Command>();
    bindCommand.AssistantName.ShouldBe("Zawadi");
    bindCommand.Version.ShouldBe(2);

    using JsonDocument schemaJsonDocument = JsonDocument.Parse(CatalogAgentSchema.For(renameActionCatalogEntry));
    JsonElement properties = schemaJsonDocument.RootElement
      .GetProperty("properties")
      .GetProperty(parameter)
      .GetProperty("properties");
    properties.GetProperty("assistantName").GetProperty("type").GetString().ShouldBe("string");
    properties.GetProperty("version").GetProperty("type").GetString().ShouldBe("integer");
    return Task.CompletedTask;
  }

  public static async Task Select_Is_Page_Scoped_Permission_Filtered_And_Drops_Human()
  {
    using SpaTestScope spaTestScope = SpaTestScope.Create(AspireSpaTestApplication!);
    IActionCatalog actionCatalog = spaTestScope.ServiceProvider.GetRequiredService<IActionCatalog>();
    IAuthorizationService authorizationService = spaTestScope.ServiceProvider.GetRequiredService<IAuthorizationService>();
    ClaimsPrincipal everyoneClaimsPrincipal = Principal([.. PermissionIds.All]);
    ClaimsPrincipal developerClaimsPrincipal = Principal(PermissionIds.DeveloperAccess);
    ClaimsPrincipal anonymousClaimsPrincipal = new(new ClaimsIdentity());

    IReadOnlyList<CatalogAgentTool> counter = await CatalogAgentToolSet.SelectAsync
    (
      everyoneClaimsPrincipal, authorizationService, actionCatalog.Entries, "/Counter?from=palette", CancellationToken.None
    );
    Names(counter).ShouldBe(await ExpectedNamesAsync(everyoneClaimsPrincipal, authorizationService, actionCatalog, "/Counter?from=palette"));
    counter.Single(catalogAgentTool => catalogAgentTool.Name == "Counter.IncrementCounter").RequiresApproval.ShouldBeTrue();
    counter.ShouldContain(catalogAgentTool => catalogAgentTool.Name == AgentNavigate.ToolName && catalogAgentTool.RequiresApproval);
    counter.ShouldContain(catalogAgentTool => catalogAgentTool.Name == AgentSiteMap.ToolName && !catalogAgentTool.RequiresApproval);
    counter.Single(catalogAgentTool => catalogAgentTool.Name == "Credentials.AddPasskey").OffPageRoute.ShouldBe("/Settings");

    IReadOnlyList<CatalogAgentTool> settings = await CatalogAgentToolSet.SelectAsync
    (
      everyoneClaimsPrincipal, authorizationService, actionCatalog.Entries, "/Settings/", CancellationToken.None
    );
    Names(settings).ShouldBe(await ExpectedNamesAsync(everyoneClaimsPrincipal, authorizationService, actionCatalog, "/Settings/"));
    settings.Single(catalogAgentTool => catalogAgentTool.Name == "Credentials.FetchCredentials").RequiresApproval.ShouldBeFalse();
    settings.Single(catalogAgentTool => catalogAgentTool.Name == "Credentials.RevokeCredential").RequiresApproval.ShouldBeTrue();
    settings.Single(catalogAgentTool => catalogAgentTool.Name == "Credentials.AddPasskey").OffPageRoute.ShouldBeNull();
    settings.Single(catalogAgentTool => catalogAgentTool.Name == "Credentials.AddPasskey").RequiresApproval.ShouldBeTrue();

    settings.ShouldNotContain(catalogAgentTool => catalogAgentTool.Name == "Credentials.AddExistingPasskey");
    settings.ShouldNotContain(catalogAgentTool => catalogAgentTool.Name == "Credentials.LinkMicrosoft365");
    settings.ShouldNotContain(catalogAgentTool => catalogAgentTool.Name == "Profile.SignOut");

    IReadOnlyList<CatalogAgentTool> newRole = await CatalogAgentToolSet.SelectAsync
    (
      everyoneClaimsPrincipal, authorizationService, actionCatalog.Entries, "/Admin/Roles/New", CancellationToken.None
    );
    Names(newRole).ShouldBe(await ExpectedNamesAsync(everyoneClaimsPrincipal, authorizationService, actionCatalog, "/Admin/Roles/New"));
    newRole.ShouldContain(catalogAgentTool => catalogAgentTool.Name == "Role.CreateRole");

    IReadOnlyList<CatalogAgentTool> developerNewRole = await CatalogAgentToolSet.SelectAsync
    (
      developerClaimsPrincipal, authorizationService, actionCatalog.Entries, "/Admin/Roles/New", CancellationToken.None
    );
    Names(developerNewRole).ShouldBe(["Screenshot.CaptureScreenshot", AgentNavigate.ToolName, AgentSiteMap.ToolName]);
    developerNewRole.ShouldNotContain(catalogAgentTool => catalogAgentTool.Name == "Role.CreateRole");

    Names
    (
      await CatalogAgentToolSet.SelectAsync
      (
        everyoneClaimsPrincipal, authorizationService, actionCatalog.Entries, "/", CancellationToken.None
      )
    ).ShouldBe(await ExpectedNamesAsync(everyoneClaimsPrincipal, authorizationService, actionCatalog, "/"));

    (
      await CatalogAgentToolSet.SelectAsync
      (
        anonymousClaimsPrincipal, authorizationService, actionCatalog.Entries, "/", CancellationToken.None
      )
    ).Select(catalogAgentTool => catalogAgentTool.Name).ShouldBe([AgentNavigate.ToolName, AgentSiteMap.ToolName]);

    (
      await CatalogAgentToolSet.SelectAsync
      (
        anonymousClaimsPrincipal, authorizationService, actionCatalog.Entries, "/Counter", CancellationToken.None
      )
    ).Select(catalogAgentTool => catalogAgentTool.Name).ShouldBe([AgentNavigate.ToolName, AgentSiteMap.ToolName]);
  }

  public static async Task Fake_Client_Dispatches_Increment_Only_After_Approval()
  {
    using SpaTestScope spaTestScope = SpaTestScope.Create(AspireSpaTestApplication!);
    spaTestScope.ServiceProvider.GetRequiredService<NavigationManager>().NavigateTo("/Counter");
    spaTestScope.Store.GetState<CounterState>().Initialize(count: 10);
    using CatalogAgentFunctions catalogAgentFunctions = CatalogAgentFunctions.Create(await SelectForSessionAsync(spaTestScope));
    ChatOptions chatOptions = new() { Tools = [.. catalogAgentFunctions.Tools] };
    catalogAgentFunctions.Tools.Single(aiTool => aiTool.Name == "Counter_IncrementCounter").ShouldBeOfType<ApprovalRequiredAIFunction>();
    catalogAgentFunctions.Tools.ShouldNotContain(aiTool => aiTool.Name.Contains('.', StringComparison.Ordinal));
    catalogAgentFunctions.Tools.Single(aiTool => aiTool.Name == AgentNavigate.ToolName).ShouldBeOfType<ApprovalRequiredAIFunction>();
    catalogAgentFunctions.Tools.Single(aiTool => aiTool.Name == AgentSiteMap.ToolName).ShouldNotBeOfType<ApprovalRequiredAIFunction>();
    catalogAgentFunctions.Tools.Single(aiTool => aiTool.Name == PageAgentContext.ToolName).ShouldNotBeOfType<ApprovalRequiredAIFunction>();

    using ScriptedChatClient rejectingScriptedChatClient = new();
    string rejected = await RunAsync(rejectingScriptedChatClient, spaTestScope.ServiceProvider, chatOptions, static _ => false)
      .WaitAsync(Timeout);
    spaTestScope.Store.GetState<CounterState>().Count.ShouldBe(10);
    rejected.ShouldBe("Done.");

    using ScriptedChatClient approvingScriptedChatClient = new();
    string approved = await RunAsync(approvingScriptedChatClient, spaTestScope.ServiceProvider, chatOptions, static _ => true)
      .WaitAsync(Timeout);

    int count = spaTestScope.Store.GetState<CounterState>().Count;
    count.ShouldBe(15);
    approved.ShouldBe("Done.");
    Console.WriteLine
    (
      $"AGENT-PROOF action=Counter.IncrementCounter amount=5 approved count={count} reply={approved}"
    );
  }

  public static async Task Fake_Client_Refuses_Tool_No_Longer_Offered_On_Current_Page()
  {
    using SpaTestScope spaTestScope = SpaTestScope.Create(AspireSpaTestApplication!);
    NavigationManager navigationManager = spaTestScope.ServiceProvider.GetRequiredService<NavigationManager>();
    navigationManager.NavigateTo("/Counter");
    spaTestScope.Store.GetState<CounterState>().Initialize(count: 10);
    using CatalogAgentFunctions catalogAgentFunctions = CatalogAgentFunctions.Create(await SelectForSessionAsync(spaTestScope));
    ChatOptions chatOptions = new() { Tools = [.. catalogAgentFunctions.Tools] };

    navigationManager.NavigateTo("/Settings");
    using ScriptedChatClient approvingScriptedChatClient = new();
    string reply = await RunAsync(approvingScriptedChatClient, spaTestScope.ServiceProvider, chatOptions, static _ => true)
      .WaitAsync(Timeout);

    spaTestScope.Store.GetState<CounterState>().Count.ShouldBe(10);
    reply.ShouldBe("Done.");
  }

  public static Task ConfigureServices_Registers_Relay_Without_A_Key()
  {
    ServiceCollection serviceCollection = new();
    Microsoft.Extensions.Configuration.IConfiguration configuration =
      new Microsoft.Extensions.Configuration.ConfigurationBuilder().Build();
    Program.ConfigureServices(serviceCollection, configuration, "Testing");

    ServiceDescriptor relayServiceDescriptor = serviceCollection.Single(serviceDescriptor =>
      serviceDescriptor.ServiceType == typeof(IChatClient) && serviceDescriptor.ServiceKey is null);
    relayServiceDescriptor.ImplementationType.ShouldBe(typeof(RelayChatClient));
    serviceCollection.Any(serviceDescriptor => serviceDescriptor.ServiceKey is not null && serviceDescriptor.ServiceType == typeof(IChatClient))
      .ShouldBeFalse();
    typeof(RelayChatClient).GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
      .Any(fieldInfo => fieldInfo.Name.Contains("ApiKey", StringComparison.Ordinal) || fieldInfo.Name.Contains("Key", StringComparison.Ordinal))
      .ShouldBeFalse();
    Console.WriteLine("RELAY-PROOF IChatClient=RelayChatClient keyedAi=False");
    return Task.CompletedTask;
  }
}
