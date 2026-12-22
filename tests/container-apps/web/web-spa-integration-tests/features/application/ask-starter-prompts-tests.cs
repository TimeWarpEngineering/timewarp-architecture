#region Purpose
// Ask's empty-state starter prompts bind from AI:StarterPrompts, normalize to at most six
// usable cards, fall back to the template defaults, and render icon, title, subtitle, and prompt.
#endregion

#region Design
// Binding is the real configuration binder over an in-memory AI section, the shape an app puts in
// appsettings. The SPA side is the banner tests' container shape: the real LoadChatConfiguration
// handler against a scripted IWebServerApiService, then AskStarterPrompts rendered with
// HtmlRenderer. The renderer has no AgentContext, so a click would do nothing; the prompt text
// each card sends is asserted through its data-prompt attribute. The server hop is the real
// GetAgentChatConfiguration handler with fake principal and upstream ports.
#endregion

namespace AskStarterPrompts_;

using Handler = TimeWarp.Architecture.Features.AgentChats.Application.GetAgentChatConfiguration.Handler;
using IAgentChatUpstream = TimeWarp.Architecture.Features.AgentChats.Application.IAgentChatUpstream;
using ISiteChatTarget = TimeWarp.Architecture.Features.AgentChats.Application.ISiteChatTarget;
using SiteChatTargetStatus = TimeWarp.Architecture.Features.AgentChats.Application.SiteChatTargetStatus;
using Icons = Microsoft.FluentUI.AspNetCore.Components.Icons;

[TestTag("Unit")]
internal class AskStarterPrompts_Should_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<AskStarterPrompts_Should_>();

  public static Task Ship_Four_To_Six_Complete_Defaults_With_Known_Icons()
  {
    IReadOnlyList<AgentChatStarterPrompt> defaults = AgentChatStarterPrompts.Defaults;

    defaults.Count.ShouldBeInRange(4, AgentChatStarterPrompts.MaxCount);
    foreach (AgentChatStarterPrompt agentChatStarterPrompt in defaults)
    {
      agentChatStarterPrompt.Title.ShouldNotBeNullOrWhiteSpace();
      agentChatStarterPrompt.Subtitle.ShouldNotBeNullOrWhiteSpace();
      agentChatStarterPrompt.Prompt.ShouldNotBeNullOrWhiteSpace();
      AskStarterPromptIcons.Names.ShouldContain(agentChatStarterPrompt.Icon);
    }

    AgentChatStarterPrompts.Normalize(defaults).ShouldBe(defaults);
    return Task.CompletedTask;
  }

  public static Task Bind_StarterPrompts_From_The_AI_Section()
  {
    IConfiguration configuration = new ConfigurationBuilder()
      .AddInMemoryCollection
      (
        new Dictionary<string, string?>
        {
          ["AI:StarterPrompts:0:Icon"] = "Search",
          ["AI:StarterPrompts:0:Title"] = "Find an order",
          ["AI:StarterPrompts:0:Subtitle"] = "Look one up by number",
          ["AI:StarterPrompts:0:Prompt"] = "Help me find an order.",
          ["AI:StarterPrompts:1:Title"] = "Draft a refund",
          ["AI:StarterPrompts:1:Prompt"] = "Start a refund for me.",
        }
      )
      .Build();
    AiChatOptions aiChatOptions = new();
    configuration.GetSection(AiChatOptions.SectionName).Bind(aiChatOptions);

    IReadOnlyList<AgentChatStarterPrompt> prompts = AgentChatStarterPrompts.Normalize(aiChatOptions.StarterPrompts);

    prompts.Count.ShouldBe(2);
    prompts[0].Icon.ShouldBe("Search");
    prompts[0].Title.ShouldBe("Find an order");
    prompts[0].Subtitle.ShouldBe("Look one up by number");
    prompts[0].Prompt.ShouldBe("Help me find an order.");
    prompts[1].Icon.ShouldBeNull();
    prompts[1].Subtitle.ShouldBeNull();
    AgentChatStarterPrompts.Normalize(new AiChatOptions().StarterPrompts).ShouldBe(AgentChatStarterPrompts.Defaults);
    return Task.CompletedTask;
  }

  public static Task Drop_Incomplete_Entries_Trim_And_Cap_At_Six()
  {
    List<AgentChatStarterPrompt?> configured =
    [
      null,
      new() { Title = "  ", Prompt = "No title" },
      new() { Title = "No prompt", Prompt = " " },
    ];
    for (int index = 0; index < 8; index++)
    {
      configured.Add(new() { Icon = "  ", Title = $"  Card {index} ", Subtitle = " ", Prompt = $" Prompt {index} " });
    }

    IReadOnlyList<AgentChatStarterPrompt> prompts = AgentChatStarterPrompts.Normalize(configured);

    prompts.Count.ShouldBe(AgentChatStarterPrompts.MaxCount);
    prompts[0].Title.ShouldBe("Card 0");
    prompts[0].Prompt.ShouldBe("Prompt 0");
    prompts[0].Icon.ShouldBeNull();
    prompts[0].Subtitle.ShouldBeNull();
    prompts[^1].Title.ShouldBe("Card 5");
    AgentChatStarterPrompts.Normalize([null, new() { Title = "x" }]).ShouldBe(AgentChatStarterPrompts.Defaults);
    AgentChatStarterPrompts.Normalize(null).ShouldBe(AgentChatStarterPrompts.Defaults);
    return Task.CompletedTask;
  }

  public static Task Map_Icon_Names_Case_Insensitively_With_A_Default()
  {
    AskStarterPromptIcons.For("navigation").GetType().ShouldBe(typeof(Icons.Regular.Size20.Navigation));
    AskStarterPromptIcons.For(" ShieldCheckmark ").GetType().ShouldBe(typeof(Icons.Regular.Size20.ShieldCheckmark));
    AskStarterPromptIcons.For(null).GetType().ShouldBe(typeof(Icons.Regular.Size20.Sparkle));
    AskStarterPromptIcons.For("NoSuchIcon").GetType().ShouldBe(typeof(Icons.Regular.Size20.Sparkle));
    foreach (string name in AskStarterPromptIcons.Names)
    {
      bool isDefault = name == AskStarterPromptIcons.DefaultName;
      (AskStarterPromptIcons.For(name).GetType() == typeof(Icons.Regular.Size20.Sparkle)).ShouldBe(isDefault, name);
    }

    return Task.CompletedTask;
  }

  public static async Task Render_The_Configured_Prompts_From_The_Server()
  {
    GetAgentChatConfiguration.Response response = Response();
    response.StarterPrompts =
    [
      new() { Icon = "Search", Title = "Find an order", Subtitle = "Look one up by number", Prompt = "Help me find an order." },
      new() { Title = "Draft a refund", Prompt = "Start a refund for me." },
    ];
    using StarterSpa starterSpa = new(response);
    using SpaTestScope spaTestScope = SpaTestScope.Create(starterSpa);
    await spaTestScope.Send(new AgentSurfaceState.LoadChatConfigurationActionSet.Action());

    string html = await RenderAsync(spaTestScope);

    CountOf(html, "data-qa=\"AskStarterPrompt\"").ShouldBe(2);
    html.ShouldContain("Find an order");
    html.ShouldContain("Look one up by number");
    html.ShouldContain("data-prompt=\"Help me find an order.\"");
    html.ShouldContain("data-prompt=\"Start a refund for me.\"");
    CountOf(html, "data-qa=\"AskStarterPromptSubtitle\"").ShouldBe(1);
    CountOf(html, "<svg").ShouldBe(2);
  }

  public static async Task Render_The_Defaults_When_The_Server_Sends_None_Or_Fails()
  {
    GetAgentChatConfiguration.Response emptyResponse = Response();
    emptyResponse.StarterPrompts = [];
    foreach (StarterSpa starterSpa in new[] { new StarterSpa(emptyResponse), new StarterSpa(response: null) })
    {
      using (starterSpa)
      using (SpaTestScope spaTestScope = SpaTestScope.Create(starterSpa))
      {
        await spaTestScope.Send(new AgentSurfaceState.LoadChatConfigurationActionSet.Action());

        spaTestScope.Store.GetState<AgentSurfaceState>().StarterPrompts.ShouldBe(AgentChatStarterPrompts.Defaults);
        string html = await RenderAsync(spaTestScope);
        CountOf(html, "data-qa=\"AskStarterPrompt\"").ShouldBe(AgentChatStarterPrompts.Defaults.Count);
        foreach (AgentChatStarterPrompt agentChatStarterPrompt in AgentChatStarterPrompts.Defaults)
        {
          html.ShouldContain(agentChatStarterPrompt.Title);
          html.ShouldContain(agentChatStarterPrompt.Subtitle!);
        }
      }
    }
  }

  public static async Task Send_Normalized_Configured_Prompts_From_The_Handler()
  {
    AiChatOptions aiChatOptions = new();
    aiChatOptions.StarterPrompts.Add(new() { Icon = " Search ", Title = " Find an order ", Prompt = " Help me find an order. " });
    Handler handler = new(new FixedPrincipalAccessor(), new UnconfiguredUpstream(), Options.Create(aiChatOptions), new NamedHostEnvironment("Development"), new NoStorageKeys(), new InMemorySiteSettingsStore(), Member());

    GetAgentChatConfiguration.Response configuredResponse = (await handler.Handle(new(), CancellationToken.None)).AsT0;

    configuredResponse.StarterPrompts.Count.ShouldBe(1);
    configuredResponse.StarterPrompts[0].Icon.ShouldBe("Search");
    configuredResponse.StarterPrompts[0].Title.ShouldBe("Find an order");
    configuredResponse.StarterPrompts[0].Prompt.ShouldBe("Help me find an order.");

    Handler unsetHandler = new(new FixedPrincipalAccessor(), new UnconfiguredUpstream(), Options.Create(new AiChatOptions()), new NamedHostEnvironment("Development"), new NoStorageKeys(), new InMemorySiteSettingsStore(), Member());
    (await unsetHandler.Handle(new(), CancellationToken.None)).AsT0.StarterPrompts.ShouldBe(AgentChatStarterPrompts.Defaults);
  }

  private static TimeWarp.Architecture.Authorization.CallerPermissionCheck Member() =>
    TimeWarp.Architecture.Authorization.CallerPermissionCheckFactory.DenyingAll(new FixedPrincipalAccessor());

  private static int CountOf(string html, string fragment) =>
    html.Split(fragment).Length - 1;

  private static GetAgentChatConfiguration.Response Response() =>
    new()
    {
      Configured = true,
      SetupCommand = AiChatDefaults.SetupCommand,
      Model = "grok-4.7",
    };

  private static async Task<string> RenderAsync(SpaTestScope spaTestScope)
  {
    IServiceProvider serviceProvider = spaTestScope.ServiceProvider;
    await using HtmlRenderer htmlRenderer = new(serviceProvider, serviceProvider.GetRequiredService<ILoggerFactory>());
    return await htmlRenderer.Dispatcher.InvokeAsync(async () => (await htmlRenderer.RenderComponentAsync<AskStarterPrompts>()).ToHtmlString());
  }

  private sealed class ScriptedWebServer(GetAgentChatConfiguration.Response? response) : IWebServerApiService
  {
    public Task<OneOf<TResponse, FileResponse, SharedProblemDetails>> GetResponse<TResponse>
    (
      IApiRequest apiRequest,
      CancellationToken cancellationToken
    ) where TResponse : class
    {
      if (response is null)
      {
        return Task.FromResult<OneOf<TResponse, FileResponse, SharedProblemDetails>>
        (
          new SharedProblemDetails { Status = 500, Title = "Server error" }
        );
      }

      OneOf<TResponse, FileResponse, SharedProblemDetails> result = response as TResponse
        ?? throw new InvalidOperationException($"No scripted outcome for {typeof(TResponse).Name}.");
      return Task.FromResult(result);
    }
  }

  private sealed class StarterSpa : ISpaTestApplication, IDisposable
  {
    public IServiceProvider ServiceProvider { get; }

    public StarterSpa(GetAgentChatConfiguration.Response? response)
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
      serviceCollection.AddScoped<IJSRuntime, NoJsRuntime>();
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

  private sealed class NoJsRuntime : IJSRuntime
  {
#pragma warning disable BL0016
    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) =>
      InvokeAsync<TValue>(identifier, CancellationToken.None, args);
#pragma warning restore BL0016

    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args) =>
      throw new NotSupportedException(identifier);
  }

  private sealed class NamedHostEnvironment(string environmentName) : IHostEnvironment
  {
    public string EnvironmentName { get; set; } = environmentName;

    public string ApplicationName { get; set; } = "tests";

    public string ContentRootPath { get; set; } = AppContext.BaseDirectory;

    public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
  }

  private sealed class FixedPrincipalAccessor : ICurrentPrincipalAccessor
  {
    public Task<PrincipalId?> GetCurrentPrincipalIdAsync(CancellationToken cancellationToken) =>
      Task.FromResult<PrincipalId?>(PrincipalId.New());
  }

  private sealed class NoStorageKeys : ISiteChatTarget
  {
    public bool StorageAvailable => false;

    public Task<OneOf<SiteChatTargetStatus, SharedProblemDetails>> GetStatusAsync(CancellationToken cancellationToken) =>
      throw new NotSupportedException();

    public Task<TimeWarp.Architecture.Features.AgentChats.Application.ChatTarget?> ResolveAsync(CancellationToken cancellationToken) =>
      throw new NotSupportedException();

    public Task<TimeWarp.Architecture.Features.AgentChats.Application.ChatTarget?> ReadStoredAsync(CancellationToken cancellationToken) =>
      throw new NotSupportedException();

    public Task<OneOf<SiteChatTargetStatus, SharedProblemDetails>> SetAsync(
      string endpoint,
      string model,
      string apiKey,
      PrincipalId setByPrincipalId,
      CancellationToken cancellationToken) =>
      throw new NotSupportedException();

    public Task<OneOf<SiteChatTargetStatus, SharedProblemDetails>> ClearAsync(
      PrincipalId setByPrincipalId,
      CancellationToken cancellationToken) =>
      throw new NotSupportedException();
  }

  private sealed class UnconfiguredUpstream : IAgentChatUpstream
  {
    public Task<bool> IsConfiguredAsync(CancellationToken cancellationToken)
    {
      _ = cancellationToken;
      return Task.FromResult(false);
    }

    public string? Model => null;

    public Task<OneOf<CompleteAgentChat.Response, SharedProblemDetails>> CompleteAsync
    (
      CompleteAgentChat.Command command,
      CancellationToken cancellationToken
    ) => throw new NotSupportedException(nameof(CompleteAsync));
  }

  private sealed class AnonymousAuthenticationStateProvider : AuthenticationStateProvider
  {
    public override Task<AuthenticationState> GetAuthenticationStateAsync() =>
      Task.FromResult(new AuthenticationState(new ClaimsPrincipal(new ClaimsIdentity())));
  }
}
