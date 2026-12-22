#region Purpose
// Admin → AI and Profile render the shared chat-target editor and load models without echoing a key.
#endregion

#region Design
// InteractiveHtmlRenderer so the pages fetch and bind. The scripted API returns a model list
// that does not include the pasted key. Load models is the page method the Load models button
// dispatches through. This file is not a standalone Jaribu runfile; CI runs the suite.
#endregion

namespace ChatTargetEditorUi_;

[TestTag("Unit")]
internal class ChatTargetEditor_Should_
{
  private const string Secret = "xai-test-key-601-zzzz";

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<ChatTargetEditor_Should_>();

  public static async Task Admin_Page_Should_Show_Provider_And_Load_Models()
  {
    ScriptedWebServer scriptedWebServer = new();
    using EditorSpa editorSpa = new(scriptedWebServer);
    using SpaTestScope spaTestScope = SpaTestScope.Create(editorSpa);

    string html = await RenderAiAsync(spaTestScope);

    html.ShouldContain("data-qa=\"ChatProvider\"");
    html.ShouldContain("data-qa=\"ChatLoadModels\"");
    html.ShouldContain("data-qa=\"ChatEndpointInput\"");
    html.ShouldContain("data-qa=\"ChatModelInput\"");
    html.ShouldContain("data-qa=\"ChatApiKeyInput\"");
    html.ShouldContain("xAI");
    html.ShouldContain("Other");
    html.ShouldNotContain(Secret);
  }

  public static async Task Admin_Load_Models_Should_Fill_The_Picker_Without_The_Key()
  {
    ScriptedWebServer scriptedWebServer = new();
    using EditorSpa editorSpa = new(scriptedWebServer);
    using SpaTestScope spaTestScope = SpaTestScope.Create(editorSpa);

    string html = await RenderAiAsync(spaTestScope, async aiPage =>
    {
      SetChatTarget.Command command = Command<SetChatTarget.Command>(aiPage, "Command");
      command.ApiKey = Secret;
      await InvokeAsync(aiPage, "LoadModelsAsync");
    });

    html.ShouldContain("data-qa=\"ChatModelPicker\"");
    html.ShouldContain("grok-4.7");
    scriptedWebServer.Listed.ShouldBeTrue();
    ChatTargetState chatTargetState = spaTestScope.Store.GetState<ChatTargetState>();
    chatTargetState.ListedModels.ShouldBe(["grok-4.7"]);
    chatTargetState.ListMessage.ShouldBeNull();
    System.Text.Json.JsonSerializer.Serialize(chatTargetState).ShouldNotContain(Secret);
  }

  public static async Task Profile_Page_Should_Show_The_Shared_Editor()
  {
    ScriptedWebServer scriptedWebServer = new();
    using EditorSpa editorSpa = new(scriptedWebServer);
    using SpaTestScope spaTestScope = SpaTestScope.Create(editorSpa);

    string html = await RenderProfileAsync(spaTestScope);

    html.ShouldContain("data-qa=\"UserChatProvider\"");
    html.ShouldContain("data-qa=\"UserChatLoadModels\"");
    html.ShouldContain("data-qa=\"UserChatEndpointInput\"");
    html.ShouldContain("data-qa=\"UserChatModelInput\"");
    html.ShouldContain("data-qa=\"UserChatApiKeyInput\"");
    html.ShouldNotContain(Secret);
  }

  private static async Task<string> RenderAiAsync(SpaTestScope spaTestScope, Func<AiPage, Task>? afterOpen = null)
  {
    IServiceProvider serviceProvider = spaTestScope.ServiceProvider;
    PageCapture pageCapture = new();
    await using InteractiveHtmlRenderer interactiveHtmlRenderer = new(serviceProvider, serviceProvider.GetRequiredService<ILoggerFactory>());
    return await interactiveHtmlRenderer.Dispatcher.InvokeAsync(async () =>
    {
      HtmlRootComponent htmlRootComponent = interactiveHtmlRenderer.BeginRenderingComponent(
        typeof(AiHost),
        ParameterView.FromDictionary(new Dictionary<string, object?> { [nameof(AiHost.PageCapture)] = pageCapture }));
      await htmlRootComponent.QuiescenceTask;
      AiPage aiPage = pageCapture.AiPage ?? throw new InvalidOperationException("AiPage did not render.");
      if (afterOpen is not null)
      {
        await afterOpen(aiPage);
      }

      return WebUtility.HtmlDecode(htmlRootComponent.ToHtmlString());
    });
  }

  private static async Task<string> RenderProfileAsync(SpaTestScope spaTestScope)
  {
    IServiceProvider serviceProvider = spaTestScope.ServiceProvider;
    await using InteractiveHtmlRenderer interactiveHtmlRenderer = new(serviceProvider, serviceProvider.GetRequiredService<ILoggerFactory>());
    return await interactiveHtmlRenderer.Dispatcher.InvokeAsync(async () =>
    {
      HtmlRootComponent htmlRootComponent = interactiveHtmlRenderer.BeginRenderingComponent(
        typeof(ProfileHost),
        ParameterView.Empty);
      await htmlRootComponent.QuiescenceTask;
      return WebUtility.HtmlDecode(htmlRootComponent.ToHtmlString());
    });
  }

  private static T Command<T>(object page, string name)
  {
    PropertyInfo propertyInfo = page.GetType().GetProperty(name, BindingFlags.Instance | BindingFlags.NonPublic)
      ?? throw new InvalidOperationException(name);
    return (T)(propertyInfo.GetValue(page) ?? throw new InvalidOperationException(name));
  }

  private static async Task InvokeAsync(object page, string methodName)
  {
    MethodInfo methodInfo = page.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic)
      ?? throw new InvalidOperationException(methodName);
    Task task = (Task?)methodInfo.Invoke(page, null) ?? throw new InvalidOperationException(methodName);
    await task;
    MethodInfo renderMethodInfo = typeof(ComponentBase).GetMethod("StateHasChanged", BindingFlags.Instance | BindingFlags.NonPublic)
      ?? throw new InvalidOperationException("StateHasChanged");
    renderMethodInfo.Invoke(page, null);
  }

  private sealed class PageCapture
  {
    public AiPage? AiPage { get; set; }
  }

  private sealed class AiHost : ComponentBase
  {
    [Parameter] public PageCapture? PageCapture { get; set; }

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
      builder.OpenComponent<CascadingAuthenticationState>(0);
      builder.AddAttribute(1, "ChildContent", (RenderFragment)(childRenderTreeBuilder =>
      {
        childRenderTreeBuilder.OpenComponent<AiPage>(0);
        childRenderTreeBuilder.AddComponentReferenceCapture(1, instance =>
        {
          if (PageCapture is not null)
          {
            PageCapture.AiPage = (AiPage)instance;
          }
        });
        childRenderTreeBuilder.CloseComponent();
      }));
      builder.CloseComponent();
    }
  }

  private sealed class ProfileHost : ComponentBase
  {
    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
      builder.OpenComponent<CascadingAuthenticationState>(0);
      builder.AddAttribute(1, "ChildContent", (RenderFragment)(childRenderTreeBuilder =>
      {
        childRenderTreeBuilder.OpenComponent<ProfilePage>(0);
        childRenderTreeBuilder.CloseComponent();
      }));
      builder.CloseComponent();
    }
  }

  private sealed class EditorSpa(IWebServerApiService webServerApiService) : ISpaTestApplication, IDisposable
  {
    public IServiceProvider ServiceProvider { get; } = Build(webServerApiService);

    public void Dispose()
    {
      if (ServiceProvider is IDisposable disposable)
      {
        disposable.Dispose();
      }
    }

    private static ServiceProvider Build(IWebServerApiService webServerApiService)
    {
      ClaimsIdentity claimsIdentity = new([new Claim(ClaimTypes.Name, "ada")], authenticationType: "test");
      ServiceCollection serviceCollection = StaticRenderHost.CreateServices(userClaimsPrincipal: new ClaimsPrincipal(claimsIdentity));
      serviceCollection.AddScoped<IWebServerApiService>(_ => webServerApiService);
      return serviceCollection.BuildServiceProvider();
    }
  }

  private sealed class ScriptedWebServer : IWebServerApiService
  {
    public bool Listed { get; private set; }

    public Task<OneOf<TResponse, FileResponse, SharedProblemDetails>> GetResponse<TResponse>(
      IApiRequest apiRequest,
      CancellationToken cancellationToken)
      where TResponse : class
    {
      cancellationToken.ThrowIfCancellationRequested();
      object outcome;
      if (typeof(TResponse) == typeof(GetSiteSettings.Response))
      {
        outcome = new GetSiteSettings.Response(
          entraSignInEnabled: true,
          entraAllowBootstrap: false,
          passkeyPromptMode: PasskeyPromptMode.Soft,
          assistantName: "Akili",
          version: 1,
          aiByokMode: AiByokMode.Allow);
      }
      else if (typeof(TResponse) == typeof(GetChatTarget.Response))
      {
        outcome = new GetChatTarget.Response(
          managedByHost: false,
          configured: true,
          storageAvailable: true,
          canChange: true,
          needsReplacement: false,
          suffix: "zzzz",
          endpoint: AiChatDefaults.DefaultEndpoint,
          model: AiChatDefaults.DefaultModel,
          setAt: null,
          setByPrincipalId: null,
          setupHint: AiChatDefaults.DeployedSetupHint);
      }
      else if (typeof(TResponse) == typeof(GetUserChatTarget.Response))
      {
        outcome = new GetUserChatTarget.Response(
          visible: true,
          aiByokMode: AiByokMode.Allow,
          configured: true,
          needsReplacement: false,
          canChange: true,
          storageAvailable: true,
          supersededByHost: false,
          suffix: "zzzz",
          endpoint: AiChatDefaults.DefaultEndpoint,
          model: AiChatDefaults.DefaultModel);
      }
      else if (typeof(TResponse) == typeof(GetProfile.Response))
      {
        outcome = new GetProfile.Response("Ada", null, "en-US", "US", "system", false, "data:image/svg+xml;base64,fetched");
      }
      else if (typeof(TResponse) == typeof(ListChatTargetModels.Response))
      {
        Listed = true;
        outcome = new ListChatTargetModels.Response(["grok-4.7"], null);
      }
      else if (typeof(TResponse) == typeof(GetAssistantIdentity.Response))
      {
        outcome = new GetAssistantIdentity.Response("Akili", GetAssistantIdentity.MockAvatar);
      }
      else if (typeof(TResponse) == typeof(TrackEvent.Response))
      {
        outcome = new TrackEvent.Response();
      }
      else
      {
        throw new InvalidOperationException("No scripted response for " + typeof(TResponse).Name + ".");
      }

      return Task.FromResult<OneOf<TResponse, FileResponse, SharedProblemDetails>>((TResponse)outcome);
    }
  }
}
