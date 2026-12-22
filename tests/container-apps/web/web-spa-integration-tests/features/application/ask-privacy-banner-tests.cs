#region Purpose
// The "Chats are recorded." notice above the Ask composer renders from configuration,
// hides on dismiss, and stays dismissed after a reload in the same browser.
#endregion

#region Design
// Same in-proc SPA container shape as the readiness tests: the real LoadChatConfiguration handler
// runs against a scripted IWebServerApiService, and AskPrivacyBanner renders with HtmlRenderer.
// Local storage is the real Blazored service over BrowserStorage, an IJSRuntime that answers
// localStorage.getItem / setItem from a dictionary. A "reload" is a second container (new store,
// new state) over the same BrowserStorage, then the LoadPrivacyNoticeDismissal action AgentAsk
// dispatches on its first render.
#endregion

namespace AskPrivacyBanner_;

[TestTag("Unit")]
internal class AskPrivacyBanner_Should_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<AskPrivacyBanner_Should_>();

  public static async Task Render_The_Configured_Notice_With_A_Privacy_Link_And_Dismiss()
  {
    using BannerSpa bannerSpa = new(Response(recordChats: true, privacyUrl: "/Privacy"), new BrowserStorage());
    using SpaTestScope spaTestScope = SpaTestScope.Create(bannerSpa);
    await spaTestScope.Send(new AgentSurfaceState.LoadChatConfigurationActionSet.Action());

    string html = await RenderAsync(spaTestScope);

    html.ShouldContain("data-qa=\"AskPrivacyNotice\"");
    html.ShouldContain(AiChatDefaults.PrivacyNotice);
    html.ShouldContain("href=\"/Privacy\"");
    html.ShouldContain("data-qa=\"AskPrivacyDismiss\"");
    html.ShouldContain("aria-label=\"Dismiss notice\"");
  }

  public static async Task Render_Nothing_When_The_App_Does_Not_Record_Chats()
  {
    using BannerSpa bannerSpa = new(Response(recordChats: false, privacyUrl: "/Privacy"), new BrowserStorage());
    using SpaTestScope spaTestScope = SpaTestScope.Create(bannerSpa);
    await spaTestScope.Send(new AgentSurfaceState.LoadChatConfigurationActionSet.Action());

    (await RenderAsync(spaTestScope)).ShouldNotContain("AskPrivacyNotice");
  }

  public static async Task Omit_The_Link_When_PrivacyUrl_Is_Blank_Or_Unsafe()
  {
    foreach (string? privacyUrl in new[] { null, "  ", "javascript:alert(1)", "//evil.example" })
    {
      using BannerSpa bannerSpa = new(Response(recordChats: true, privacyUrl), new BrowserStorage());
      using SpaTestScope spaTestScope = SpaTestScope.Create(bannerSpa);
      await spaTestScope.Send(new AgentSurfaceState.LoadChatConfigurationActionSet.Action());

      spaTestScope.Store.GetState<AgentSurfaceState>().PrivacyUrl.ShouldBeNull();
      string html = await RenderAsync(spaTestScope);
      html.ShouldContain("data-qa=\"AskPrivacyNotice\"");
      html.ShouldNotContain("data-qa=\"AskPrivacyLink\"");
    }
  }

  public static async Task Hide_On_Dismiss_And_Stay_Dismissed_After_Reload()
  {
    BrowserStorage browserStorage = new();
    using (BannerSpa bannerSpa = new(Response(recordChats: true, privacyUrl: null), browserStorage))
    using (SpaTestScope spaTestScope = SpaTestScope.Create(bannerSpa))
    {
      await spaTestScope.Send(new AgentSurfaceState.LoadChatConfigurationActionSet.Action());
      await spaTestScope.Send(new AgentSurfaceState.LoadPrivacyNoticeDismissalActionSet.Action());
      (await RenderAsync(spaTestScope)).ShouldContain("data-qa=\"AskPrivacyNotice\"");

      await spaTestScope.Send(new AgentSurfaceState.DismissPrivacyNoticeActionSet.Action());

      (await RenderAsync(spaTestScope)).ShouldNotContain("AskPrivacyNotice");
      browserStorage.Items.ShouldContainKey(AskPrivacyNotice.DismissedStorageKey);
    }

    using (BannerSpa reloadedBannerSpa = new(Response(recordChats: true, privacyUrl: null), browserStorage))
    using (SpaTestScope scopeSpaTestScope = SpaTestScope.Create(reloadedBannerSpa))
    {
      await scopeSpaTestScope.Send(new AgentSurfaceState.LoadChatConfigurationActionSet.Action());
      scopeSpaTestScope.Store.GetState<AgentSurfaceState>().PrivacyNoticeDismissed.ShouldBeFalse();

      await scopeSpaTestScope.Send(new AgentSurfaceState.LoadPrivacyNoticeDismissalActionSet.Action());

      scopeSpaTestScope.Store.GetState<AgentSurfaceState>().PrivacyNoticeDismissed.ShouldBeTrue();
      (await RenderAsync(scopeSpaTestScope)).ShouldNotContain("AskPrivacyNotice");
    }
  }

  private static GetAgentChatConfiguration.Response Response(bool recordChats, string? privacyUrl) =>
    new()
    {
      Configured = true,
      SetupCommand = AiChatDefaults.SetupCommand,
      Model = "grok-4.7",
      RecordChats = recordChats,
      PrivacyNotice = AiChatDefaults.PrivacyNotice,
      PrivacyUrl = privacyUrl,
    };

  private static async Task<string> RenderAsync(SpaTestScope spaTestScope)
  {
    IServiceProvider serviceProvider = spaTestScope.ServiceProvider;
    await using HtmlRenderer htmlRenderer = new(serviceProvider, serviceProvider.GetRequiredService<ILoggerFactory>());
    return await htmlRenderer.Dispatcher.InvokeAsync(async () => (await htmlRenderer.RenderComponentAsync<AskPrivacyBanner>()).ToHtmlString());
  }

  private sealed class ScriptedWebServer(GetAgentChatConfiguration.Response response) : IWebServerApiService
  {
    public Task<OneOf<TResponse, FileResponse, SharedProblemDetails>> GetResponse<TResponse>
    (
      IApiRequest apiRequest,
      CancellationToken cancellationToken
    ) where TResponse : class
    {
      OneOf<TResponse, FileResponse, SharedProblemDetails> result = response as TResponse
        ?? throw new InvalidOperationException($"No scripted outcome for {typeof(TResponse).Name}.");
      return Task.FromResult(result);
    }
  }

  private sealed class BrowserStorage : IJSRuntime
  {
    public Dictionary<string, string> Items { get; } = [];

#pragma warning disable BL0016
    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) =>
      InvokeAsync<TValue>(identifier, CancellationToken.None, args);
#pragma warning restore BL0016

    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args)
    {
      string key = (string)args![0]!;
      switch (identifier)
      {
        case "localStorage.getItem":
          return ValueTask.FromResult((TValue)(object?)Items.GetValueOrDefault(key)!);
        case "localStorage.setItem":
          Items[key] = (string)args[1]!;
          return ValueTask.FromResult(default(TValue)!);
        default:
          throw new NotSupportedException(identifier);
      }
    }
  }

  private sealed class BannerSpa : ISpaTestApplication, IDisposable
  {
    public IServiceProvider ServiceProvider { get; }

    public BannerSpa(GetAgentChatConfiguration.Response response, BrowserStorage browserStorage)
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
      serviceCollection.AddBlazoredLocalStorage();
      serviceCollection.AddAuthorizationCore(PolicyRegistration.AddPolicies);
      serviceCollection.AddScoped<AuthenticationStateProvider>(_ => new AnonymousAuthenticationStateProvider());
      serviceCollection.AddScoped<IJSRuntime>(_ => browserStorage);
      serviceCollection.AddScoped<NavigationManager, TestNavigationManager>();
      serviceCollection.AddScoped<IWebServerApiService>(_ => new ScriptedWebServer(response));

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
