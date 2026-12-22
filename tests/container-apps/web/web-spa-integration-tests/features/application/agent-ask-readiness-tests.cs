#region Purpose
// The Ask readiness mapping and what the Ask panel renders for each probe outcome.
#endregion

#region Design
// Two layers. ChatReadinessProbe is pure, so its mapping is pinned outcome by outcome: a 200 with a
// key, a 200 without one, a 401, and the failures that used to read as "AI not configured" (403, 500,
// the transport's synthetic 499, a file body). The second layer runs the real
// LoadChatConfiguration handler in an in-proc SPA container (no Aspire, same shape as the command
// palette tests) with a scripted IWebServerApiService, opens the docked panel ( moved Ask
// off ModalController) and renders AgentAsk with HtmlRenderer, then checks the markup: the
// user-secrets command appears only when the server said there is no key, a 401 asks the user to
// sign in, and an error shows its status and detail with Retry. A server answer copies the panel
// settings (RecordChats, notice, PrivacyUrl, normalized SupportUrl, credential lifetime) and a failure puts
// those back to AiChatDefaults. HtmlRenderer does not run OnAfterRenderAsync, so a configured probe
// renders "Starting Akili…" here (the default assistant name); the Playwright test
// proves the chat itself.
#endregion

namespace AgentAskReadiness_;

[TestTag("Unit")]
internal class AgentAskReadiness_Should_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<AgentAskReadiness_Should_>();

  public static Task Map_Configured_Response_To_Configured_With_Model()
  {
    ChatProbeResult chatProbeResult = ChatReadinessProbe.FromResponse(new GetAgentChatConfiguration.Response
    {
      Configured = true,
      SetupCommand = AiChatDefaults.SetupCommand,
      Model = "grok-4.7",
    });

    chatProbeResult.CatalogAgentReadiness.ShouldBe(CatalogAgentReadiness.Configured);
    chatProbeResult.Model.ShouldBe("grok-4.7");
    chatProbeResult.Problem.ShouldBeNull();
    return Task.CompletedTask;
  }

  public static Task Map_Host_Response_To_Endpoint_And_ManagedByHost()
  {
    ChatProbeResult chatProbeResult = ChatReadinessProbe.FromResponse(new GetAgentChatConfiguration.Response
    {
      Configured = true,
      SetupCommand = AiChatDefaults.SetupCommand,
      Model = "example-host-model",
      Endpoint = "https://llm.example.test/v1",
      ManagedByHost = true,
    });

    chatProbeResult.CatalogAgentReadiness.ShouldBe(CatalogAgentReadiness.Configured);
    chatProbeResult.Model.ShouldBe("example-host-model");
    chatProbeResult.Endpoint.ShouldBe("https://llm.example.test/v1");
    chatProbeResult.ManagedByHost.ShouldBeTrue();
    return Task.CompletedTask;
  }

  public static Task Map_NoKey_Response_To_NotConfigured_With_Command()
  {
    ChatProbeResult chatProbeResult = ChatReadinessProbe.FromResponse(new GetAgentChatConfiguration.Response
    {
      Configured = false,
      SetupCommand = "",
      Model = "ignored",
    });

    chatProbeResult.CatalogAgentReadiness.ShouldBe(CatalogAgentReadiness.NotConfigured);
    chatProbeResult.SetupCommand.ShouldBe(AiChatDefaults.DeployedSetupHint);
    chatProbeResult.Model.ShouldBeNull();
    chatProbeResult.Problem.ShouldBeNull();
    return Task.CompletedTask;
  }

  public static Task Map_401_To_Unauthenticated_Not_NotConfigured()
  {
    ChatProbeResult chatProbeResult = ChatReadinessProbe.FromProblem(new SharedProblemDetails { Status = 401, Title = "Unauthorized" });

    chatProbeResult.CatalogAgentReadiness.ShouldBe(CatalogAgentReadiness.Unauthenticated);
    chatProbeResult.Problem.ShouldBeNull();
    return Task.CompletedTask;
  }

  public static Task Map_Other_Failures_To_Error_With_Status_And_Detail()
  {
    ChatReadinessProbe.FromProblem(new SharedProblemDetails { Status = 403, Title = "Forbidden" })
      .ShouldBe(new ChatProbeResult(CatalogAgentReadiness.Error, AiChatDefaults.DeployedSetupHint, null, "403 Forbidden"));

    ChatReadinessProbe.FromProblem(new SharedProblemDetails { Status = 500, Title = "Internal Server Error", Detail = "boom" })
      .Problem.ShouldBe("500 Internal Server Error: boom");

    ChatReadinessProbe.FromProblem(new SharedProblemDetails { Status = 499, Title = "Operation Cancelled", Detail = "The request was cancelled." })
      .CatalogAgentReadiness.ShouldBe(CatalogAgentReadiness.Error);

    ChatReadinessProbe.FromProblem(new SharedProblemDetails())
      .Problem.ShouldBe("No status Request failed");

    ChatProbeResult fileChatProbeResult = ChatReadinessProbe.FromFileResponse();
    fileChatProbeResult.CatalogAgentReadiness.ShouldBe(CatalogAgentReadiness.Error);
    fileChatProbeResult.Problem.ShouldNotBeNullOrWhiteSpace();
    return Task.CompletedTask;
  }

  public static async Task Render_SetupCommand_Only_When_Server_Says_NoKey()
  {
    string html = await ProbeAndRenderAsync(new GetAgentChatConfiguration.Response
    {
      Configured = false,
      CanSetUp = true,
      SetupCommand = AiChatDefaults.SetupCommand,
    }, CatalogAgentReadiness.NotConfigured);

    html.ShouldContain("data-qa=\"AgentAskNotConfigured\"");
    html.ShouldContain("data-qa=\"AgentAskSetupCommand\"");
    html.ShouldContain("--id " + AiChatDefaults.UserSecretsId);
    html.ShouldNotContain("data-qa=\"AgentAskAdminHint\"");
    html.ShouldNotContain("data-qa=\"AgentAskSignIn\"");
    html.ShouldNotContain("data-qa=\"AgentAskError\"");
  }

  public static async Task Render_Deployed_Hint_Without_The_User_Secrets_Id()
  {
    string html = await ProbeAndRenderAsync(new GetAgentChatConfiguration.Response
    {
      Configured = false,
      CanSetUp = true,
      SetupCommand = AiChatDefaults.DeployedSetupHint,
    }, CatalogAgentReadiness.NotConfigured);

    html.ShouldContain("data-qa=\"AgentAskSetupCommand\"");
    html.ShouldContain("AI__ApiKey");
    html.ShouldContain("AI__Endpoint");
    html.ShouldContain("Set AI:Endpoint, AI:Model, and AI:ApiKey this way, then reload:");
    html.ShouldNotContain(AiChatDefaults.UserSecretsId);
    html.ShouldNotContain("user-secrets");
  }

  public static async Task Render_The_Admin_Sentence_Outside_The_Copy_Block()
  {
    string html = await ProbeAndRenderAsync(new GetAgentChatConfiguration.Response
    {
      Configured = false,
      CanSetUp = true,
      SetupCommand = AiChatDefaults.SetupCommand,
      AdminHint = AiChatDefaults.AdminAiSentence,
    }, CatalogAgentReadiness.NotConfigured);

    int command = html.IndexOf("data-qa=\"AgentAskSetupCommand\"", StringComparison.Ordinal);
    int hint = html.IndexOf("data-qa=\"AgentAskAdminHint\"", StringComparison.Ordinal);
    int commandClose = html.IndexOf("</pre>", command, StringComparison.Ordinal);
    command.ShouldBeGreaterThanOrEqualTo(0);
    hint.ShouldBeGreaterThan(commandClose);
    string commandText = System.Net.WebUtility.HtmlDecode(html[command..commandClose]);
    commandText.ShouldContain(AiChatDefaults.SetupCommand);
    commandText.ShouldNotContain("Admin");
    System.Net.WebUtility.HtmlDecode(html).ShouldContain(AiChatDefaults.AdminAiSentence);
  }

  public static async Task Render_Host_Target_Notice_When_Managed_By_Host()
  {
    string html = await ProbeAndRenderAsync(new GetAgentChatConfiguration.Response
    {
      Configured = true,
      SetupCommand = AiChatDefaults.SetupCommand,
      Model = "example-host-model",
      Endpoint = "https://llm.example.test/v1",
      ManagedByHost = true,
    }, CatalogAgentReadiness.Configured);

    html.ShouldContain("data-qa=\"AgentAskHostTarget\"");
    html.ShouldContain("https://llm.example.test/v1");
    html.ShouldContain("example-host-model");
    html.ShouldContain("overrides site and personal targets");
    html.ShouldNotContain("xai-");
    html.ShouldContain("twe-agent-ask__host-target");
    int status = html.IndexOf("\"twe-agent-ask__status\"", StringComparison.Ordinal);
    status.ShouldBeGreaterThanOrEqualTo(0);
    int statusClose = html.IndexOf("</div>", status, StringComparison.Ordinal);
    html.IndexOf("data-qa=\"AgentAskHostTarget\"", StringComparison.Ordinal).ShouldBeGreaterThan(statusClose);
  }

  public static async Task Reload_Ask_After_The_Admin_Key_Is_Saved()
  {
    ScriptedWebServer scriptedWebServer = new(new SharedProblemDetails { Status = 500, Title = "missing" });
    scriptedWebServer.Outcomes[typeof(SetChatTarget.Response)] = SavedStatus();
    scriptedWebServer.Outcomes[typeof(GetAgentChatConfiguration.Response)] = new GetAgentChatConfiguration.Response
    {
      Configured = true,
      SetupCommand = AiChatDefaults.SetupCommand,
      Model = "grok-4.7",
    };
    using AskSpa askSpa = new(scriptedWebServer, signedIn: true);
    using SpaTestScope spaTestScope = SpaTestScope.Create(askSpa);

    await spaTestScope.Send(new ChatTargetState.SetChatTargetActionSet.Action(AiChatDefaults.DefaultEndpoint, AiChatDefaults.DefaultModel, "xai-test-key-398"));

    spaTestScope.Store.GetState<ChatTargetState>().SaveFailed.ShouldBeFalse();
    spaTestScope.Store.GetState<AgentSurfaceState>().ChatCatalogAgentReadiness.ShouldBe(CatalogAgentReadiness.Configured);
    scriptedWebServer.Calls.ShouldBe(2);
  }

  public static async Task Skip_The_Ask_Reload_When_The_Key_Save_Fails()
  {
    ScriptedWebServer scriptedWebServer = new(new SharedProblemDetails { Status = 503, Title = "Chat target storage unavailable" });
    using AskSpa askSpa = new(scriptedWebServer, signedIn: true);
    using SpaTestScope spaTestScope = SpaTestScope.Create(askSpa);

    await spaTestScope.Send(new ChatTargetState.SetChatTargetActionSet.Action(AiChatDefaults.DefaultEndpoint, AiChatDefaults.DefaultModel, "xai-test-key-398"));

    spaTestScope.Store.GetState<ChatTargetState>().SaveFailed.ShouldBeTrue();
    spaTestScope.Store.GetState<AgentSurfaceState>().ChatCatalogAgentReadiness.ShouldBe(CatalogAgentReadiness.Unknown);
    scriptedWebServer.Calls.ShouldBe(1);
  }

  private static SetChatTarget.Response SavedStatus() =>
    new(
      managedByHost: false,
      configured: true,
      storageAvailable: true,
      canChange: true,
      needsReplacement: false,
      suffix: "8398",
      endpoint: null,
      model: null,
      setAt: null,
      setByPrincipalId: null,
      setupHint: AiChatDefaults.DeployedSetupHint);

  public static async Task Render_SignIn_For_401_Without_The_Key_Hint()
  {
    string html = await ProbeAndRenderAsync(new SharedProblemDetails { Status = 401, Title = "Unauthorized" }, CatalogAgentReadiness.Unauthenticated);

    html.ShouldContain("Sign in to use Akili");
    html.ShouldContain("data-qa=\"AgentAskSignInButton\"");
    html.ShouldNotContain("AI not configured");
    html.ShouldNotContain("user-secrets");
  }

  public static async Task Render_Error_Status_And_Retry_Without_The_Key_Hint()
  {
    string html = await ProbeAndRenderAsync
    (
      new SharedProblemDetails { Status = 500, Title = "Internal Server Error", Detail = "upstream exploded" },
      CatalogAgentReadiness.Error
    );

    html.ShouldContain("data-qa=\"AgentAskError\"");
    html.ShouldContain("500 Internal Server Error: upstream exploded");
    html.ShouldContain("data-qa=\"AgentAskRetry\"");
    html.ShouldNotContain("AI not configured");
    html.ShouldNotContain("user-secrets");
  }

  public static async Task Render_Configured_Without_Any_Warning()
  {
    string html = await ProbeAndRenderAsync(new GetAgentChatConfiguration.Response
    {
      Configured = true,
      SetupCommand = AiChatDefaults.SetupCommand,
      Model = "grok-4.7",
    }, CatalogAgentReadiness.Configured);

    html.ShouldContain("data-qa=\"AgentAskStarting\"");
    html.ShouldNotContain("AI not configured");
    html.ShouldNotContain("Sign in to use Akili");
    html.ShouldNotContain("data-qa=\"AgentAskError\"");
  }

  public static async Task Reprobe_Replaces_A_Signed_Out_Answer()
  {
    ScriptedWebServer scriptedWebServer = new(new SharedProblemDetails { Status = 401, Title = "Unauthorized" });
    using AskSpa askSpa = new(scriptedWebServer);
    using SpaTestScope spaTestScope = SpaTestScope.Create(askSpa);

    await spaTestScope.Send(new AgentSurfaceState.LoadChatConfigurationActionSet.Action());
    spaTestScope.Store.GetState<AgentSurfaceState>().ChatCatalogAgentReadiness.ShouldBe(CatalogAgentReadiness.Unauthenticated);

    scriptedWebServer.Outcome = new GetAgentChatConfiguration.Response { Configured = true, SetupCommand = AiChatDefaults.SetupCommand, Model = "grok-4.7" };
    await spaTestScope.Send(new AgentSurfaceState.LoadChatConfigurationActionSet.Action());

    AgentSurfaceState agentSurfaceState = spaTestScope.Store.GetState<AgentSurfaceState>();
    agentSurfaceState.ChatCatalogAgentReadiness.ShouldBe(CatalogAgentReadiness.Configured);
    agentSurfaceState.ChatModel.ShouldBe("grok-4.7");
    agentSurfaceState.ChatProblem.ShouldBeNull();
    scriptedWebServer.Calls.ShouldBe(2);
  }

  public static async Task Probe_Applies_Panel_Settings_And_Resets_Them_On_Failure()
  {
    ScriptedWebServer scriptedWebServer = new(PanelResponse(recordChats: true, supportUrl: "javascript:alert(1)", lifetimeMinutes: 15));
    using AskSpa askSpa = new(scriptedWebServer);
    using SpaTestScope spaTestScope = SpaTestScope.Create(askSpa);

    await spaTestScope.Send(new AgentSurfaceState.LoadChatConfigurationActionSet.Action());
    AgentSurfaceState appliedAgentSurfaceState = spaTestScope.Store.GetState<AgentSurfaceState>();
    appliedAgentSurfaceState.ChatCatalogAgentReadiness.ShouldBe(CatalogAgentReadiness.Configured);
    appliedAgentSurfaceState.RecordChats.ShouldBeTrue();
    appliedAgentSurfaceState.PrivacyNotice.ShouldBe("Kept for this deployment.");
    appliedAgentSurfaceState.PrivacyUrl.ShouldBe("/Privacy");
    appliedAgentSurfaceState.SupportUrl.ShouldBe(AiChatDefaults.SupportUrl);
    appliedAgentSurfaceState.CredentialLifetimeMinutes.ShouldBe(15);

    scriptedWebServer.Outcome = new SharedProblemDetails { Status = 401, Title = "Unauthorized" };
    await spaTestScope.Send(new AgentSurfaceState.LoadChatConfigurationActionSet.Action());
    AgentSurfaceState resetAgentSurfaceState = spaTestScope.Store.GetState<AgentSurfaceState>();
    resetAgentSurfaceState.ChatCatalogAgentReadiness.ShouldBe(CatalogAgentReadiness.Unauthenticated);
    resetAgentSurfaceState.RecordChats.ShouldBe(AiChatDefaults.RecordChats);
    resetAgentSurfaceState.PrivacyNotice.ShouldBe(AiChatDefaults.PrivacyNotice);
    resetAgentSurfaceState.PrivacyUrl.ShouldBeNull();
    resetAgentSurfaceState.SupportUrl.ShouldBe(AiChatDefaults.SupportUrl);
    resetAgentSurfaceState.CredentialLifetimeMinutes.ShouldBe(AiChatDefaults.CredentialLifetimeMinutes);

    scriptedWebServer.Outcome = PanelResponse(recordChats: true, supportUrl: "https://support.example/ask", lifetimeMinutes: 0);
    await spaTestScope.Send(new AgentSurfaceState.LoadChatConfigurationActionSet.Action());
    AgentSurfaceState restoredAgentSurfaceState = spaTestScope.Store.GetState<AgentSurfaceState>();
    restoredAgentSurfaceState.ChatCatalogAgentReadiness.ShouldBe(CatalogAgentReadiness.Configured);
    restoredAgentSurfaceState.RecordChats.ShouldBeTrue();
    restoredAgentSurfaceState.PrivacyNotice.ShouldBe("Kept for this deployment.");
    restoredAgentSurfaceState.SupportUrl.ShouldBe("https://support.example/ask");
    restoredAgentSurfaceState.CredentialLifetimeMinutes.ShouldBe(AiChatDefaults.CredentialLifetimeMinutes);
    scriptedWebServer.Calls.ShouldBe(3);
  }

  private static GetAgentChatConfiguration.Response PanelResponse
  (
    bool recordChats,
    string supportUrl,
    int lifetimeMinutes
  )
  {
    return new()
    {
      Configured = true,
      SetupCommand = AiChatDefaults.SetupCommand,
      Model = "grok-4.7",
      RecordChats = recordChats,
      PrivacyNotice = "Kept for this deployment.",
      PrivacyUrl = "/Privacy",
      SupportUrl = supportUrl,
      CredentialLifetimeMinutes = lifetimeMinutes,
    };
  }

  private static async Task<string> ProbeAndRenderAsync(object outcome, CatalogAgentReadiness expectedCatalogAgentReadiness)
  {
    using AskSpa askSpa = new(new ScriptedWebServer(outcome));
    using SpaTestScope spaTestScope = SpaTestScope.Create(askSpa);
    await spaTestScope.Send(new AgentSurfaceState.LoadChatConfigurationActionSet.Action());
    spaTestScope.Store.GetState<AgentSurfaceState>().ChatCatalogAgentReadiness.ShouldBe(expectedCatalogAgentReadiness);
    await spaTestScope.Send(new AgentSurfaceState.OpenAskPanelActionSet.Action());

    IServiceProvider serviceProvider = spaTestScope.ServiceProvider;
    await using HtmlRenderer htmlRenderer = new(serviceProvider, serviceProvider.GetRequiredService<ILoggerFactory>());
    return await htmlRenderer.Dispatcher.InvokeAsync(async () => (await htmlRenderer.RenderComponentAsync<AgentAsk>()).ToHtmlString());
  }

  private sealed class ScriptedWebServer(object outcome) : IWebServerApiService
  {
    public object Outcome { get; set; } = outcome;

    public Dictionary<Type, object> Outcomes { get; } = [];

    public int Calls { get; private set; }

    public Task<OneOf<TResponse, FileResponse, SharedProblemDetails>> GetResponse<TResponse>
    (
      IApiRequest apiRequest,
      CancellationToken cancellationToken
    ) where TResponse : class
    {
      Calls++;
      object outcome = Outcomes.TryGetValue(typeof(TResponse), out object? byType) ? byType : Outcome;
      OneOf<TResponse, FileResponse, SharedProblemDetails> result = outcome switch
      {
        TResponse response => response,
        FileResponse fileResponse => fileResponse,
        SharedProblemDetails sharedProblemDetails => sharedProblemDetails,
        _ => throw new InvalidOperationException($"No scripted outcome for {typeof(TResponse).Name}."),
      };
      return Task.FromResult(result);
    }
  }

  private sealed class AskSpa : ISpaTestApplication, IDisposable
  {
    public IServiceProvider ServiceProvider { get; }

    public AskSpa(IWebServerApiService webServerApiService, bool signedIn = false)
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
      serviceCollection.AddScoped<AuthenticationStateProvider>(_ =>
        signedIn ? new SignedInAuthenticationStateProvider() : new AnonymousAuthenticationStateProvider());
      serviceCollection.AddScoped(_ => A.Fake<IJSRuntime>());
      serviceCollection.AddScoped<NavigationManager, TestNavigationManager>();
      serviceCollection.AddScoped<PageAgentRoute>();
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

  private sealed class AnonymousAuthenticationStateProvider : AuthenticationStateProvider
  {
    public override Task<AuthenticationState> GetAuthenticationStateAsync() =>
      Task.FromResult(new AuthenticationState(new ClaimsPrincipal(new ClaimsIdentity())));
  }

  private sealed class SignedInAuthenticationStateProvider : AuthenticationStateProvider
  {
    public override Task<AuthenticationState> GetAuthenticationStateAsync()
    {
      ClaimsIdentity claimsIdentity = new([new Claim("sub", Guid.NewGuid().ToString())], authenticationType: "test");
      return Task.FromResult(new AuthenticationState(new ClaimsPrincipal(claimsIdentity)));
    }
  }
}
