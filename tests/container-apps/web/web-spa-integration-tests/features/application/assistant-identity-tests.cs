#region Purpose
// The assistant name and avatar reach every SPA label from one state, AgentSurfaceState.
#endregion

#region Design
// The same anonymous shell fixture exercises the public footer through sign-out, failure and reset.
// Runs the real LoadAssistantIdentity handler in an in-proc SPA container with a scripted
// IWebServerApiService (same shape as the Ask readiness tests), then checks the state, the derived
// Ctrl-K row's runtime label (AskAssistantDisplayOverride, override), and the Ask panel
// markup rendered with HtmlRenderer. HtmlRenderer does not run OnAfterRenderAsync, so the agent is
// never built: the header and the signed-out state carry the name here, and the Playwright rename
// test proves the greeting and the top-bar button in a browser. The refresh tests dispatch the real
// UpdateAssistantName and ResetStore actions and check that AssistantIdentityRefreshHandler reloads
// the identity, so a rename by any caller (the admin page or the agent) reaches every label.
#endregion

namespace AssistantIdentity_;

[TestTag("Unit")]
internal class AssistantIdentity_Should_
{
  private const string ZawadiAvatar = "data:image/svg+xml;base64,PHN2Zy8+";

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<AssistantIdentity_Should_>();

  public static Task Default_To_Akili_Before_The_Server_Answers()
  {
    using AskSpa askSpa = new(new ScriptedWebServer(new SharedProblemDetails { Status = 500, Title = "Down" }));
    using SpaTestScope spaTestScope = SpaTestScope.Create(askSpa);

    AgentSurfaceState agentSurfaceState = spaTestScope.Store.GetState<AgentSurfaceState>();
    agentSurfaceState.AssistantName.ShouldBe("Akili");
    agentSurfaceState.AskLabel.ShouldBe("Ask Akili");
    agentSurfaceState.AssistantAvatar.ShouldBeNull();
    return Task.CompletedTask;
  }

  public static async Task Apply_The_Configured_Name_And_Avatar()
  {
    using AskSpa askSpa = new(new ScriptedWebServer(new GetAssistantIdentity.Response("Zawadi", ZawadiAvatar)));
    using SpaTestScope spaTestScope = SpaTestScope.Create(askSpa);

    await spaTestScope.Send(new AgentSurfaceState.LoadAssistantIdentityActionSet.Action());

    AgentSurfaceState agentSurfaceState = spaTestScope.Store.GetState<AgentSurfaceState>();
    agentSurfaceState.AssistantName.ShouldBe("Zawadi");
    agentSurfaceState.AskLabel.ShouldBe("Ask Zawadi");
    agentSurfaceState.AssistantAvatar.ShouldBe(ZawadiAvatar);
  }

  public static async Task Keep_The_Current_Name_When_The_Answer_Is_Invalid_Or_Fails()
  {
    ScriptedWebServer scriptedWebServer = new(new GetAssistantIdentity.Response("Zawadi", ZawadiAvatar));
    using AskSpa askSpa = new(scriptedWebServer);
    using SpaTestScope spaTestScope = SpaTestScope.Create(askSpa);
    await spaTestScope.Send(new AgentSurfaceState.LoadAssistantIdentityActionSet.Action());

    scriptedWebServer.Outcome = new GetAssistantIdentity.Response("<b>Bad</b>", ZawadiAvatar);
    await spaTestScope.Send(new AgentSurfaceState.LoadAssistantIdentityActionSet.Action());
    spaTestScope.Store.GetState<AgentSurfaceState>().AssistantName.ShouldBe("Zawadi");

    scriptedWebServer.Outcome = new SharedProblemDetails { Status = 503, Title = "Site settings unavailable" };
    await spaTestScope.Send(new AgentSurfaceState.LoadAssistantIdentityActionSet.Action());
    spaTestScope.Store.GetState<AgentSurfaceState>().AssistantName.ShouldBe("Zawadi");
    scriptedWebServer.Calls.ShouldBe(3);
  }

  public static async Task Label_The_Derived_Ctrl_K_Row_With_The_Name()
  {
    using AskSpa askSpa = new(new ScriptedWebServer(new GetAssistantIdentity.Response("Zawadi", ZawadiAvatar)));
    using SpaTestScope spaTestScope = SpaTestScope.Create(askSpa);
    ActionRosterEntry openAskActionRosterEntry = ActionRoster.All.Single(static actionRosterEntry => actionRosterEntry.Name == "AgentSurface.OpenAskPanel");
    ActionRosterEntry signOutActionRosterEntry = ActionRoster.All.Single(static actionRosterEntry => actionRosterEntry.Name == "Profile.SignOut");
    AskAssistantDisplayOverride askAssistantDisplayOverride = new(spaTestScope.Store);

    askAssistantDisplayOverride.Find(openAskActionRosterEntry).ShouldNotBeNull().Name.ShouldBe("Ask Akili");
    await spaTestScope.Send(new AgentSurfaceState.LoadAssistantIdentityActionSet.Action());

    askAssistantDisplayOverride.Find(openAskActionRosterEntry).ShouldNotBeNull().Name.ShouldBe("Ask Zawadi");
    askAssistantDisplayOverride.Find(signOutActionRosterEntry).ShouldBeNull();
  }

  public static async Task Name_The_Ask_Panel_Header_And_Show_The_Avatar()
  {
    ScriptedWebServer scriptedWebServer = new(new GetAssistantIdentity.Response("Zawadi", ZawadiAvatar));
    using AskSpa askSpa = new(scriptedWebServer);
    using SpaTestScope spaTestScope = SpaTestScope.Create(askSpa);
    await spaTestScope.Send(new AgentSurfaceState.LoadAssistantIdentityActionSet.Action());
    scriptedWebServer.Outcome = new SharedProblemDetails { Status = 401, Title = "Unauthorized" };
    await spaTestScope.Send(new AgentSurfaceState.LoadChatConfigurationActionSet.Action());
    await spaTestScope.Send(new AgentSurfaceState.OpenAskPanelActionSet.Action());

    IServiceProvider serviceProvider = spaTestScope.ServiceProvider;
    await using HtmlRenderer htmlRenderer = new(serviceProvider, serviceProvider.GetRequiredService<ILoggerFactory>());
    string html = await htmlRenderer.Dispatcher.InvokeAsync(async () => (await htmlRenderer.RenderComponentAsync<AgentAsk>()).ToHtmlString());

    html.ShouldContain("data-qa=\"AskTitle\"");
    html.ShouldContain(">Zawadi</h2>");
    html.ShouldContain("alt=\"Zawadi\"");
    html.ShouldContain("data-qa=\"AskAvatar\"");
    html.ShouldContain("PHN2Zy8");
    html.ShouldContain("Sign in to use Zawadi");
    html.ShouldNotContain("Akili");
    html.ShouldNotContain(">Ask<");
  }

  public static async Task Name_The_Settings_Button_And_Its_Status()
  {
    using AskSpa askSpa = new(new ScriptedWebServer(new GetAssistantIdentity.Response("Zawadi", ZawadiAvatar)));
    using SpaTestScope spaTestScope = SpaTestScope.Create(askSpa);
    await spaTestScope.Send(new AgentSurfaceState.LoadAssistantIdentityActionSet.Action());

    IServiceProvider serviceProvider = spaTestScope.ServiceProvider;
    await using HtmlRenderer htmlRenderer = new(serviceProvider, serviceProvider.GetRequiredService<ILoggerFactory>());
    string html = await htmlRenderer.Dispatcher.InvokeAsync(async () => (await htmlRenderer.RenderComponentAsync<AskSettingsMenu>()).ToHtmlString());

    html.ShouldContain("aria-label=\"Zawadi settings\"");
    html.ShouldContain("title=\"Zawadi settings\"");
    html.ShouldContain("Zawadi runs under your session without a conversation credential");
    html.ShouldNotContain("Ask settings");
    html.ShouldNotContain("Ask runs");
  }

  public static async Task Reload_The_Identity_After_An_Assistant_Rename()
  {
    ScriptedWebServer scriptedWebServer = new(new GetAssistantIdentity.Response("Zawadi", ZawadiAvatar));
    scriptedWebServer.Outcomes[typeof(UpdateAssistantName.Response)] = new UpdateAssistantName.Response("Zawadi", 1);
    using AskSpa askSpa = new(scriptedWebServer);
    using SpaTestScope spaTestScope = SpaTestScope.Create(askSpa);
    spaTestScope.Store.GetState<AgentSurfaceState>().AssistantName.ShouldBe("Akili");

    await spaTestScope.Send
    (
      new SiteSettingsState.UpdateAssistantNameActionSet.Action
      (
        new UpdateAssistantName.Command { AssistantName = "Zawadi", Version = 0 }
      )
    );

    AgentSurfaceState agentSurfaceState = spaTestScope.Store.GetState<AgentSurfaceState>();
    agentSurfaceState.AssistantName.ShouldBe("Zawadi");
    agentSurfaceState.AskLabel.ShouldBe("Ask Zawadi");
    agentSurfaceState.AssistantAvatar.ShouldBe(ZawadiAvatar);
  }

  public static async Task Skip_The_Reload_When_The_Rename_Fails()
  {
    ScriptedWebServer scriptedWebServer = new(new GetAssistantIdentity.Response("Zawadi", ZawadiAvatar));
    scriptedWebServer.Outcomes[typeof(UpdateAssistantName.Response)] = new SharedProblemDetails { Status = 409, Title = "Conflict" };
    using AskSpa askSpa = new(scriptedWebServer);
    using SpaTestScope spaTestScope = SpaTestScope.Create(askSpa);

    await spaTestScope.Send
    (
      new SiteSettingsState.UpdateAssistantNameActionSet.Action
      (
        new UpdateAssistantName.Command { AssistantName = "Zawadi", Version = 0 }
      )
    );

    spaTestScope.Store.GetState<SiteSettingsState>().AssistantNameSaveFailed.ShouldBeTrue();
    spaTestScope.Store.GetState<AgentSurfaceState>().AssistantName.ShouldBe("Akili");
    scriptedWebServer.Calls.ShouldBe(1);
  }

  public static async Task Reload_The_Identity_After_A_Store_Reset()
  {
    using AskSpa askSpa = new(new ScriptedWebServer(new GetAssistantIdentity.Response("Zawadi", ZawadiAvatar)));
    using SpaTestScope spaTestScope = SpaTestScope.Create(askSpa);
    await spaTestScope.Send(new AgentSurfaceState.LoadAssistantIdentityActionSet.Action());

    await spaTestScope.Send(new ApplicationState.ResetStoreActionSet.Action());

    AgentSurfaceState agentSurfaceState = spaTestScope.Store.GetState<AgentSurfaceState>();
    agentSurfaceState.AssistantName.ShouldBe("Zawadi");
    agentSurfaceState.AssistantAvatar.ShouldBe(ZawadiAvatar);
  }

  public static async Task Keep_Public_Footer_Links_After_Anonymous_Cleanup_And_Failed_Read()
  {
    FooterLink footerLink = new("Docs", "https://example.org", FooterIcon.Link);
    ScriptedWebServer scriptedWebServer = new(new GetFooterLinks.Response([footerLink]));
    using AskSpa askSpa = new(scriptedWebServer);
    using SpaTestScope spaTestScope = SpaTestScope.Create(askSpa);
    await spaTestScope.Send(new SiteSettingsState.FetchFooterLinksActionSet.Action());
    await spaTestScope.Send(new SiteSettingsState.ClearSiteSettingsActionSet.Action());
    spaTestScope.Store.GetState<SiteSettingsState>().PublishedFooterLinks.ShouldBe([footerLink]);

    scriptedWebServer.Outcome = new SharedProblemDetails { Status = 500, Title = "Down" };
    await spaTestScope.Send(new SiteSettingsState.FetchFooterLinksActionSet.Action());
    scriptedWebServer.Calls.ShouldBe(2);
    spaTestScope.Store.GetState<SiteSettingsState>().PublishedFooterLinks.ShouldBe([footerLink]);
    spaTestScope.Store.GetState<NotificationState>().Messages.ShouldBeEmpty();

    scriptedWebServer.Outcome = new HttpRequestException("Connection dropped");
    await spaTestScope.Send(new SiteSettingsState.FetchFooterLinksActionSet.Action());
    scriptedWebServer.Calls.ShouldBe(3);
    spaTestScope.Store.GetState<SiteSettingsState>().PublishedFooterLinks.ShouldBe([footerLink]);
    spaTestScope.Store.GetState<NotificationState>().Messages.ShouldBeEmpty();
  }

  public static async Task Reload_Public_Footer_Links_After_A_Store_Reset()
  {
    FooterLink footerLink = new("Docs", "https://example.org", FooterIcon.Link);
    using AskSpa askSpa = new(new ScriptedWebServer(new GetFooterLinks.Response([footerLink])));
    using SpaTestScope spaTestScope = SpaTestScope.Create(askSpa);
    await spaTestScope.Send(new ApplicationState.ResetStoreActionSet.Action());
    spaTestScope.Store.GetState<SiteSettingsState>().PublishedFooterLinks.ShouldBe([footerLink]);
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
        HttpRequestException httpRequestException => throw httpRequestException,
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

    public AskSpa(IWebServerApiService webServerApiService)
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
      serviceCollection.AddScoped<AuthenticationStateProvider>(_ => new AnonymousAuthenticationStateProvider());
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
}
