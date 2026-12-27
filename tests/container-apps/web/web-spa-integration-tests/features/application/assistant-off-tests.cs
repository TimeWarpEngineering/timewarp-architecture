#region Purpose
// The SPA side of "the assistant is off" and of the member vs admin not-configured message (task 635).
#endregion

#region Design
// Runs the real LoadAssistantIdentity and LoadChatConfiguration handlers in an in-proc SPA container
// with a scripted IWebServerApiService (the shape of the Ask readiness and identity tests). Off is
// checked at each SPA entry point: the probe maps the named problem to Off, an identity answer with
// Enabled false closes the panel and OpenAskPanel then does nothing, the Ctrl-K Ask row is not
// offered, and page_context reports assistant.enabled false. Both off paths must restore the
// WebMCP approval prompt before the panel can reopen. The not-configured panel is rendered
// with HtmlRenderer once as a member (CanSetUp false: a plain sentence, no command, no secrets id)
// and once as an admin (the setup text plus the Admin → AI button). The TimeWarpPage Ask button
// is an @if on AssistantEnabled; its markup is covered by the evidence screenshots.
#endregion

namespace AssistantOff_;

[TestTag("Unit")]
internal class AssistantOff_Should_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<AssistantOff_Should_>();

  public static Task Map_The_Assistant_Off_Problem_To_Off()
  {
    ChatProbeResult chatProbeResult = ChatReadinessProbe.FromProblem(new SharedProblemDetails
    {
      Type = AiChatDefaults.AssistantOffProblemType,
      Status = 409,
      Title = "Assistant turned off",
    });

    chatProbeResult.CatalogAgentReadiness.ShouldBe(CatalogAgentReadiness.Off);
    chatProbeResult.Problem.ShouldBeNull();
    ChatReadinessProbe.FromProblem(new SharedProblemDetails { Status = 409, Title = "Conflict" })
      .CatalogAgentReadiness.ShouldBe(CatalogAgentReadiness.Error);
    return Task.CompletedTask;
  }

  public static Task Copy_CanSetUp_From_The_Configuration_Answer()
  {
    ChatReadinessProbe.FromResponse(new GetAgentChatConfiguration.Response { Configured = false, CanSetUp = true })
      .CanSetUp.ShouldBeTrue();
    ChatReadinessProbe.FromResponse(new GetAgentChatConfiguration.Response { Configured = false, CanSetUp = false })
      .CanSetUp.ShouldBeFalse();
    return Task.CompletedTask;
  }

  public static async Task Close_The_Panel_And_Ignore_Open_When_The_Identity_Says_Off()
  {
    ScriptedWebServer scriptedWebServer = new(new GetAssistantIdentity.Response("Akili", GetAssistantIdentity.MockAvatar, enabled: true));
    using AskSpa askSpa = new(scriptedWebServer, developer: true);
    using SpaTestScope spaTestScope = SpaTestScope.Create(askSpa);
    await spaTestScope.Send(new AgentSurfaceState.LoadAssistantIdentityActionSet.Action());
    await OpenForAutomaticEditingAsync(spaTestScope);

    scriptedWebServer.Outcome = new GetAssistantIdentity.Response("Akili", GetAssistantIdentity.MockAvatar, enabled: false);
    await spaTestScope.Send(new AgentSurfaceState.LoadAssistantIdentityActionSet.Action());
    await VerifyOffAndReopenAsync(spaTestScope, scriptedWebServer);
  }

  public static async Task Mark_The_Assistant_Off_When_The_Configuration_Probe_Says_Off()
  {
    ScriptedWebServer scriptedWebServer = new(new SharedProblemDetails
    {
      Type = AiChatDefaults.AssistantOffProblemType,
      Status = 409,
      Title = "Assistant turned off",
    });
    using AskSpa askSpa = new(scriptedWebServer, developer: true);
    using SpaTestScope spaTestScope = SpaTestScope.Create(askSpa);
    await OpenForAutomaticEditingAsync(spaTestScope);

    await spaTestScope.Send(new AgentSurfaceState.LoadChatConfigurationActionSet.Action());

    spaTestScope.Store.GetState<AgentSurfaceState>().ChatCatalogAgentReadiness.ShouldBe(CatalogAgentReadiness.Off);
    await VerifyOffAndReopenAsync(spaTestScope, scriptedWebServer);
  }

  private static async Task OpenForAutomaticEditingAsync(SpaTestScope spaTestScope)
  {
    AgentSurfaceState agentSurfaceState = spaTestScope.Store.GetState<AgentSurfaceState>();
    await agentSurfaceState.OpenAskPanel();
    await agentSurfaceState.ToggleAskExpand();
    await agentSurfaceState.SetEditMode(AgentEditMode.AutomaticallyEdit);
    agentSurfaceState = spaTestScope.Store.GetState<AgentSurfaceState>();
    agentSurfaceState.IsPanelOpen.ShouldBeTrue();
    agentSurfaceState.IsPanelExpanded.ShouldBeTrue();
    agentSurfaceState.ComposerFocusPending.ShouldBeTrue();
    agentSurfaceState.AgentEditMode.ShouldBe(AgentEditMode.AutomaticallyEdit);
  }

  private static async Task VerifyOffAndReopenAsync(SpaTestScope spaTestScope, ScriptedWebServer scriptedWebServer)
  {
    AgentSurfaceState agentSurfaceState = spaTestScope.Store.GetState<AgentSurfaceState>();
    agentSurfaceState.AssistantEnabled.ShouldBeFalse();
    agentSurfaceState.IsPanelOpen.ShouldBeFalse();
    agentSurfaceState.IsPanelExpanded.ShouldBeFalse();
    agentSurfaceState.ComposerFocusPending.ShouldBeFalse();
    agentSurfaceState.AgentEditMode.ShouldBe(AgentEditMode.AskBeforeEditing);

    await agentSurfaceState.OpenAskPanel();
    spaTestScope.Store.GetState<AgentSurfaceState>().IsPanelOpen.ShouldBeFalse();
    await VerifyWebMcpApprovalAsync(spaTestScope);

    scriptedWebServer.Outcome = new GetAssistantIdentity.Response("Akili", GetAssistantIdentity.MockAvatar, enabled: true);
    await spaTestScope.Send(new AgentSurfaceState.LoadAssistantIdentityActionSet.Action());
    spaTestScope.Store.GetState<AgentSurfaceState>().AgentEditMode.ShouldBe(AgentEditMode.AskBeforeEditing);
    await spaTestScope.Send(new AgentSurfaceState.OpenAskPanelActionSet.Action());
    spaTestScope.Store.GetState<AgentSurfaceState>().IsPanelOpen.ShouldBeTrue();
    spaTestScope.Store.GetState<AgentSurfaceState>().AgentEditMode.ShouldBe(AgentEditMode.AskBeforeEditing);
  }

  private static async Task VerifyWebMcpApprovalAsync(SpaTestScope spaTestScope)
  {
    spaTestScope.ServiceProvider.GetRequiredService<NavigationManager>().NavigateTo("/Counter");
    spaTestScope.Store.GetState<CounterState>().Initialize(count: 10);
    WebMcpDispatcher webMcpDispatcher = spaTestScope.ServiceProvider.GetRequiredService<WebMcpDispatcher>();
    Task<string> invoke = webMcpDispatcher.InvokeTool("Counter.IncrementCounter", """{"amount":5}""");
    using CancellationTokenSource cancellationTokenSource = new(TimeSpan.FromSeconds(5));
    while (!invoke.IsCompleted && !spaTestScope.Store.GetState<AgentSurfaceState>().HasPendingApproval)
    {
      await Task.Delay(20, cancellationTokenSource.Token);
    }

    AgentSurfaceState agentSurfaceState = spaTestScope.Store.GetState<AgentSurfaceState>();
    agentSurfaceState.PendingToolName.ShouldBe("Counter.IncrementCounter");
    await agentSurfaceState.ResolveApproval(agentSurfaceState.PendingWebMcpCallId.ShouldNotBeNull(), approved: false);
    (await invoke.WaitAsync(cancellationTokenSource.Token)).ShouldContain("\"approved\":false");
    spaTestScope.Store.GetState<CounterState>().Count.ShouldBe(10);
  }

  public static async Task Offer_The_Ctrl_K_Ask_Row_Only_While_On()
  {
    ScriptedWebServer scriptedWebServer = new(new GetAssistantIdentity.Response("Akili", GetAssistantIdentity.MockAvatar, enabled: true));
    using AskSpa askSpa = new(scriptedWebServer);
    using SpaTestScope spaTestScope = SpaTestScope.Create(askSpa);
    ActionRosterEntry openAskActionRosterEntry = ActionRoster.All.Single(static actionRosterEntry => actionRosterEntry.Name == "AgentSurface.OpenAskPanel");
    ActionRosterEntry signOutActionRosterEntry = ActionRoster.All.Single(static actionRosterEntry => actionRosterEntry.Name == "Profile.SignOut");

    await spaTestScope.Send(new AgentSurfaceState.LoadAssistantIdentityActionSet.Action());
    AskRow.Offered(openAskActionRosterEntry, spaTestScope.Store.GetState<AgentSurfaceState>()).ShouldBeTrue();

    scriptedWebServer.Outcome = new GetAssistantIdentity.Response("Akili", GetAssistantIdentity.MockAvatar, enabled: false);
    await spaTestScope.Send(new AgentSurfaceState.LoadAssistantIdentityActionSet.Action());
    AskRow.Offered(openAskActionRosterEntry, spaTestScope.Store.GetState<AgentSurfaceState>()).ShouldBeFalse();
    AskRow.Offered(signOutActionRosterEntry, spaTestScope.Store.GetState<AgentSurfaceState>()).ShouldBeTrue();
  }

  public static async Task Report_The_Assistant_State_In_Page_Context()
  {
    ScriptedWebServer scriptedWebServer = new(new GetAssistantIdentity.Response("Akili", GetAssistantIdentity.MockAvatar, enabled: true));
    using AskSpa askSpa = new(scriptedWebServer);
    using SpaTestScope spaTestScope = SpaTestScope.Create(askSpa);
    await spaTestScope.Send(new AgentSurfaceState.LoadAssistantIdentityActionSet.Action());

    using (JsonDocument onJsonDocument = JsonDocument.Parse(PageAgentContext.Describe(spaTestScope.Store, "/")))
    {
      JsonElement assistantJsonElement = onJsonDocument.RootElement.GetProperty("assistant");
      assistantJsonElement.GetProperty("name").GetString().ShouldBe("Akili");
      assistantJsonElement.GetProperty("enabled").GetBoolean().ShouldBeTrue();
    }

    scriptedWebServer.Outcome = new GetAssistantIdentity.Response("Akili", GetAssistantIdentity.MockAvatar, enabled: false);
    await spaTestScope.Send(new AgentSurfaceState.LoadAssistantIdentityActionSet.Action());

    using JsonDocument offJsonDocument = JsonDocument.Parse(PageAgentContext.Describe(spaTestScope.Store, "/"));
    JsonElement offAssistantJsonElement = offJsonDocument.RootElement.GetProperty("assistant");
    offAssistantJsonElement.GetProperty("enabled").GetBoolean().ShouldBeFalse();
    offAssistantJsonElement.GetProperty("readiness").GetString().ShouldBe("Off");
  }

  public static async Task Show_A_Member_A_Plain_Message_With_No_Setup_Text()
  {
    string html = await ProbeAndRenderAsync(new GetAgentChatConfiguration.Response
    {
      Configured = false,
      CanSetUp = false,
      SetupCommand = "",
      KeyHint = AiChatDefaults.MemberNotAvailable,
    });

    html.ShouldContain("data-qa=\"AgentAskNotAvailable\"");
    html.ShouldContain("available yet");
    html.ShouldNotContain("data-qa=\"AgentAskSetupCommand\"");
    html.ShouldNotContain("data-qa=\"AgentAskOpenAdminAi\"");
    html.ShouldNotContain("user-secrets");
    html.ShouldNotContain(AiChatDefaults.UserSecretsId);
    html.ShouldNotContain("AI__ApiKey");
    html.ShouldNotContain("AI:Endpoint");
  }

  public static async Task Show_An_Admin_The_Setup_Text_And_The_Admin_Ai_Link()
  {
    string html = await ProbeAndRenderAsync(new GetAgentChatConfiguration.Response
    {
      Configured = false,
      CanSetUp = true,
      SetupCommand = AiChatDefaults.DeployedSetupHint,
    });

    html.ShouldContain("data-qa=\"AgentAskNotConfigured\"");
    html.ShouldContain("data-qa=\"AgentAskSetupCommand\"");
    html.ShouldContain("data-qa=\"AgentAskOpenAdminAi\"");
    html.ShouldNotContain("data-qa=\"AgentAskNotAvailable\"");
  }

  private static async Task<string> ProbeAndRenderAsync(GetAgentChatConfiguration.Response response)
  {
    using AskSpa askSpa = new(new ScriptedWebServer(response));
    using SpaTestScope spaTestScope = SpaTestScope.Create(askSpa);
    await spaTestScope.Send(new AgentSurfaceState.LoadChatConfigurationActionSet.Action());
    spaTestScope.Store.GetState<AgentSurfaceState>().ChatCatalogAgentReadiness.ShouldBe(CatalogAgentReadiness.NotConfigured);
    await spaTestScope.Send(new AgentSurfaceState.OpenAskPanelActionSet.Action());

    IServiceProvider serviceProvider = spaTestScope.ServiceProvider;
    await using HtmlRenderer htmlRenderer = new(serviceProvider, serviceProvider.GetRequiredService<ILoggerFactory>());
    return await htmlRenderer.Dispatcher.InvokeAsync(async () => (await htmlRenderer.RenderComponentAsync<AgentAsk>()).ToHtmlString());
  }

  private sealed class ScriptedWebServer(object outcome) : IWebServerApiService
  {
    public object Outcome { get; set; } = outcome;

    public Task<OneOf<TResponse, FileResponse, SharedProblemDetails>> GetResponse<TResponse>
    (
      IApiRequest apiRequest,
      CancellationToken cancellationToken
    ) where TResponse : class
    {
      OneOf<TResponse, FileResponse, SharedProblemDetails> result = Outcome switch
      {
        TResponse response => response,
        SharedProblemDetails sharedProblemDetails => sharedProblemDetails,
        _ => new SharedProblemDetails { Status = 500, Title = $"No scripted outcome for {typeof(TResponse).Name}." },
      };
      return Task.FromResult(result);
    }
  }

  private sealed class AskSpa : ISpaTestApplication, IDisposable
  {
    public IServiceProvider ServiceProvider { get; }

    public AskSpa(IWebServerApiService webServerApiService, bool developer = false)
    {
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
      serviceCollection.AddScoped<AuthenticationStateProvider>(_ => new TestAuthenticationStateProvider(developer));
      serviceCollection.AddScoped(_ => A.Fake<IJSRuntime>());
      serviceCollection.AddScoped<NavigationManager, TestNavigationManager>();
      serviceCollection.AddScoped<PageAgentRoute>();
      serviceCollection.AddScoped<AgentCallOutcome>();
      serviceCollection.AddScoped<WebMcpApprovalGate>();
      serviceCollection.AddScoped<WebMcpDispatcher>();
      serviceCollection.AddScoped(_ => webServerApiService);
      serviceCollection.AddScoped<AskConversationThreads>();
      serviceCollection.AddScoped<AskAgentSession>();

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

  private sealed class TestAuthenticationStateProvider(bool developer) : AuthenticationStateProvider
  {
    public override Task<AuthenticationState> GetAuthenticationStateAsync() =>
      Task.FromResult(new AuthenticationState(new ClaimsPrincipal(developer
        ? new ClaimsIdentity([new Claim(PermissionIds.ClaimType, PermissionIds.DeveloperAccess)], "Test")
        : new ClaimsIdentity())));
  }
}
