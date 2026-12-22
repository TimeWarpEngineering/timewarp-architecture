#region Purpose
// Admin → AI reloads site settings on open and keeps an unedited assistant draft current.
#endregion

#region Design
// HtmlRenderer's static host reports IsInteractive false, so it never runs the page's fetch.
// The shared InteractiveHtmlRenderer (infrastructure/) reports an interactive renderer and
// renders AiPage in the same scope that seeded the stale snapshot. The drafts are the form attributes
// data-assistant-version and data-ai-byok-version, not SiteSettings.Version: the bug was
// the form keeping the sign-in token after state could already have been refreshed. The page
// copies Command.From(SiteSettings) after the fetch. A later SiteSettingsState arrives through
// ShouldReRender, because OnParametersSet does not run for a state action. That call replaces
// a command that still matches the response it was copied from. A command that differs keeps its edit. When
// the stored field that edit changes is unchanged, the command takes the new version. When
// that field changed too, the command keeps the old version. The render block does not assign.
// SaveAssistantAsync and SaveByokAsync are the page's own save. ShouldReRender leaves the
// saved form on the old version, because that form's field changed. The handler then accepts
// the saved response with force. These tests edit a field and invoke that handler on the
// renderer dispatcher. The saved form shows the saved value and version. An unsaved edit in
// the other form stays. The save updates the command after the state notification, so the
// test asks the page to render again before reading the HTML.
// The Answer scope card tests (task 620) are the other part of this class, in
// ai-page-answer-scope-tests.cs, and share these helpers.
#endregion

namespace AiPageAssistantDraft_;

[TestTag("Unit")]
internal partial class AiPage_Should_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<AiPage_Should_>();

  public static async Task Replace_A_Stale_Snapshot_With_The_Server_Version()
  {
    ScriptedWebServer scriptedWebServer = new();
    scriptedWebServer.SettingsResponse = Settings("Akili", version: 1);
    using DraftSpa draftSpa = new(scriptedWebServer);
    using SpaTestScope spaTestScope = SpaTestScope.Create(draftSpa);

    await spaTestScope.Send(new SiteSettingsState.FetchSiteSettingsActionSet.Action());
    spaTestScope.Store.GetState<SiteSettingsState>().SiteSettingsResponse.ShouldNotBeNull().Version.ShouldBe(1);

    scriptedWebServer.SettingsResponse = Settings("Zawadi", version: 7, aiByokMode: AiByokMode.Required);
    string html = await RenderAsync(spaTestScope);

    spaTestScope.Store.GetState<SiteSettingsState>().SiteSettingsResponse.ShouldNotBeNull().Version.ShouldBe(7);
    html.ShouldContain("data-assistant-version=\"7\"");
    html.ShouldContain("data-assistant-name=\"Zawadi\"");
    html.ShouldNotContain("data-assistant-version=\"1\"");
    html.ShouldContain("data-ai-byok-version=\"7\"");
    html.ShouldContain("data-ai-byok-mode=\"Required\"");
    scriptedWebServer.SettingsReads.ShouldBe(2);
  }

  public static async Task Copy_An_Agent_Rename_Into_An_Unedited_Draft()
  {
    ScriptedWebServer scriptedWebServer = new();
    scriptedWebServer.SettingsResponse = Settings("Akili", version: 3);
    scriptedWebServer.RenamedResponse = new UpdateAssistantName.Response("Nia", 9);
    using DraftSpa draftSpa = new(scriptedWebServer);
    using SpaTestScope spaTestScope = SpaTestScope.Create(draftSpa);
    await spaTestScope.Send(new SiteSettingsState.FetchSiteSettingsActionSet.Action());

    string html = await RenderAsync(spaTestScope, async _ =>
    {
      await spaTestScope.Send
      (
        new SiteSettingsState.UpdateAssistantNameActionSet.Action
        (
          new UpdateAssistantName.Command { AssistantName = "Nia", Version = 3 }
        )
      );
    });

    html.ShouldContain("data-assistant-version=\"9\"");
    html.ShouldContain("data-assistant-name=\"Nia\"");
    html.ShouldContain("data-ai-byok-version=\"9\"");
    html.ShouldContain("data-ai-byok-mode=\"Allow\"");
  }

  public static async Task Copy_An_Agent_Byok_Update_Into_An_Unedited_Draft()
  {
    ScriptedWebServer scriptedWebServer = new();
    scriptedWebServer.SettingsResponse = Settings("Akili", version: 3);
    scriptedWebServer.ByokUpdatedResponse = new UpdateAiByokMode.Response(AiByokMode.Off, 11);
    using DraftSpa draftSpa = new(scriptedWebServer);
    using SpaTestScope spaTestScope = SpaTestScope.Create(draftSpa);
    await spaTestScope.Send(new SiteSettingsState.FetchSiteSettingsActionSet.Action());

    string html = await RenderAsync(spaTestScope, async _ =>
    {
      await spaTestScope.Send
      (
        new SiteSettingsState.UpdateAiByokModeActionSet.Action
        (
          new UpdateAiByokMode.Command { AiByokMode = AiByokMode.Off, Version = 3 }
        )
      );
    });

    html.ShouldContain("data-ai-byok-version=\"11\"");
    html.ShouldContain("data-ai-byok-mode=\"Off\"");
    html.ShouldContain("data-assistant-version=\"11\"");
    html.ShouldContain("data-assistant-name=\"Akili\"");
  }

  public static async Task Keep_A_Byok_Edit_When_The_Name_Save_Advances_The_Version()
  {
    ScriptedWebServer scriptedWebServer = new();
    scriptedWebServer.SettingsResponse = Settings("Akili", version: 3);
    scriptedWebServer.RenamedResponse = new UpdateAssistantName.Response("Nia", 9);
    using DraftSpa draftSpa = new(scriptedWebServer);
    using SpaTestScope spaTestScope = SpaTestScope.Create(draftSpa);
    await spaTestScope.Send(new SiteSettingsState.FetchSiteSettingsActionSet.Action());

    string html = await RenderAsync(spaTestScope, async aiPage =>
    {
      SetByokMode(aiPage, AiByokMode.Off);
      await spaTestScope.Send
      (
        new SiteSettingsState.UpdateAssistantNameActionSet.Action
        (
          new UpdateAssistantName.Command { AssistantName = "Nia", Version = 3 }
        )
      );
    });

    html.ShouldContain("data-ai-byok-version=\"9\"");
    html.ShouldContain("data-ai-byok-mode=\"Off\"");
    html.ShouldContain("data-assistant-version=\"9\"");
    html.ShouldContain("data-assistant-name=\"Nia\"");
  }

  public static async Task Keep_A_Name_Edit_When_The_Byok_Save_Advances_The_Version()
  {
    ScriptedWebServer scriptedWebServer = new();
    scriptedWebServer.SettingsResponse = Settings("Akili", version: 3);
    scriptedWebServer.ByokUpdatedResponse = new UpdateAiByokMode.Response(AiByokMode.Off, 11);
    using DraftSpa draftSpa = new(scriptedWebServer);
    using SpaTestScope spaTestScope = SpaTestScope.Create(draftSpa);
    await spaTestScope.Send(new SiteSettingsState.FetchSiteSettingsActionSet.Action());

    string html = await RenderAsync(spaTestScope, async aiPage =>
    {
      SetAssistantName(aiPage, "Local");
      await spaTestScope.Send
      (
        new SiteSettingsState.UpdateAiByokModeActionSet.Action
        (
          new UpdateAiByokMode.Command { AiByokMode = AiByokMode.Off, Version = 3 }
        )
      );
    });

    html.ShouldContain("data-assistant-name=\"Local\"");
    html.ShouldContain("data-assistant-version=\"11\"");
    html.ShouldContain("data-ai-byok-mode=\"Off\"");
    html.ShouldContain("data-ai-byok-version=\"11\"");
  }

  public static async Task Keep_The_Old_Byok_Version_When_The_Server_Mode_Changes()
  {
    ScriptedWebServer scriptedWebServer = new();
    scriptedWebServer.SettingsResponse = Settings("Akili", version: 3);
    scriptedWebServer.ByokUpdatedResponse = new UpdateAiByokMode.Response(AiByokMode.Required, 11);
    using DraftSpa draftSpa = new(scriptedWebServer);
    using SpaTestScope spaTestScope = SpaTestScope.Create(draftSpa);
    await spaTestScope.Send(new SiteSettingsState.FetchSiteSettingsActionSet.Action());

    string html = await RenderAsync(spaTestScope, async aiPage =>
    {
      SetByokMode(aiPage, AiByokMode.Off);
      await spaTestScope.Send
      (
        new SiteSettingsState.UpdateAiByokModeActionSet.Action
        (
          new UpdateAiByokMode.Command { AiByokMode = AiByokMode.Required, Version = 3 }
        )
      );
    });

    html.ShouldContain("data-ai-byok-version=\"3\"");
    html.ShouldContain("data-ai-byok-mode=\"Off\"");
    html.ShouldNotContain("data-ai-byok-version=\"11\"");
    html.ShouldNotContain("data-ai-byok-mode=\"Required\"");
    html.ShouldContain("data-assistant-version=\"11\"");
    html.ShouldContain("data-assistant-name=\"Akili\"");
  }

  public static async Task Keep_The_Old_Name_Version_When_The_Server_Name_Changes()
  {
    ScriptedWebServer scriptedWebServer = new();
    scriptedWebServer.SettingsResponse = Settings("Akili", version: 3);
    scriptedWebServer.RenamedResponse = new UpdateAssistantName.Response("Zawadi", 9);
    using DraftSpa draftSpa = new(scriptedWebServer);
    using SpaTestScope spaTestScope = SpaTestScope.Create(draftSpa);
    await spaTestScope.Send(new SiteSettingsState.FetchSiteSettingsActionSet.Action());

    string html = await RenderAsync(spaTestScope, async aiPage =>
    {
      SetAssistantName(aiPage, "Local");
      await spaTestScope.Send
      (
        new SiteSettingsState.UpdateAssistantNameActionSet.Action
        (
          new UpdateAssistantName.Command { AssistantName = "Zawadi", Version = 3 }
        )
      );
    });

    html.ShouldContain("data-assistant-name=\"Local\"");
    html.ShouldContain("data-assistant-version=\"3\"");
    html.ShouldNotContain("data-assistant-version=\"9\"");
    html.ShouldNotContain("data-assistant-name=\"Zawadi\"");
    html.ShouldContain("data-ai-byok-version=\"9\"");
    html.ShouldContain("data-ai-byok-mode=\"Allow\"");
  }

  public static async Task Move_The_Assistant_Form_To_The_Saved_Response_And_Keep_A_Byok_Edit()
  {
    ScriptedWebServer scriptedWebServer = new();
    scriptedWebServer.SettingsResponse = Settings("Akili", version: 3);
    scriptedWebServer.RenamedResponse = new UpdateAssistantName.Response("Nia", 9);
    using DraftSpa draftSpa = new(scriptedWebServer);
    using SpaTestScope spaTestScope = SpaTestScope.Create(draftSpa);
    await spaTestScope.Send(new SiteSettingsState.FetchSiteSettingsActionSet.Action());

    string html = await RenderAsync(spaTestScope, async aiPage =>
    {
      SetByokMode(aiPage, AiByokMode.Off);
      SetAssistantName(aiPage, "Nia");
      await InvokePageAsync(aiPage, "SaveAssistantAsync");
    });

    html.ShouldContain("data-assistant-name=\"Nia\"");
    html.ShouldContain("data-assistant-version=\"9\"");
    html.ShouldNotContain("data-assistant-version=\"3\"");
    html.ShouldContain("data-ai-byok-mode=\"Off\"");
    html.ShouldContain("data-ai-byok-version=\"9\"");
  }

  public static async Task Move_The_Byok_Form_To_The_Saved_Response_And_Keep_A_Name_Edit()
  {
    ScriptedWebServer scriptedWebServer = new();
    scriptedWebServer.SettingsResponse = Settings("Akili", version: 3);
    scriptedWebServer.ByokUpdatedResponse = new UpdateAiByokMode.Response(AiByokMode.Off, 11);
    using DraftSpa draftSpa = new(scriptedWebServer);
    using SpaTestScope spaTestScope = SpaTestScope.Create(draftSpa);
    await spaTestScope.Send(new SiteSettingsState.FetchSiteSettingsActionSet.Action());

    string html = await RenderAsync(spaTestScope, async aiPage =>
    {
      SetAssistantName(aiPage, "Local");
      SetByokMode(aiPage, AiByokMode.Off);
      await InvokePageAsync(aiPage, "SaveByokAsync");
    });

    html.ShouldContain("data-ai-byok-mode=\"Off\"");
    html.ShouldContain("data-ai-byok-version=\"11\"");
    html.ShouldNotContain("data-ai-byok-version=\"3\"");
    html.ShouldContain("data-assistant-name=\"Local\"");
    html.ShouldContain("data-assistant-version=\"11\"");
  }

  private static GetSiteSettings.Response Settings(
    string name,
    long version,
    AiByokMode aiByokMode = AiByokMode.Allow,
    string scopeInstructions = "") =>
    new(
      entraSignInEnabled: true,
      entraAllowBootstrap: false,
      passkeyPromptMode: PasskeyPromptMode.Soft,
      assistantName: name,
      version: version,
      aiByokMode: aiByokMode,
      scopeInstructions: scopeInstructions);

  private static async Task<string> RenderAsync(SpaTestScope spaTestScope, Func<AiPage, Task>? afterOpen = null)
  {
    IServiceProvider serviceProvider = spaTestScope.ServiceProvider;
    PageCapture pageCapture = new();
    await using InteractiveHtmlRenderer interactiveHtmlRenderer = new(serviceProvider, serviceProvider.GetRequiredService<ILoggerFactory>());
    string html = await interactiveHtmlRenderer.Dispatcher.InvokeAsync(async () =>
    {
      HtmlRootComponent htmlRootComponent = interactiveHtmlRenderer.BeginRenderingComponent(typeof(PageHost), ParameterView.FromDictionary(new Dictionary<string, object?>
      {
        [nameof(PageHost.PageCapture)] = pageCapture,
      }));
      await htmlRootComponent.QuiescenceTask;
      AiPage aiPage = pageCapture.AiPage ?? throw new InvalidOperationException("AiPage did not render.");
      if (afterOpen is not null)
      {
        await afterOpen(aiPage);
        await interactiveHtmlRenderer.Dispatcher.InvokeAsync(() => { });
      }

      return WebUtility.HtmlDecode(htmlRootComponent.ToHtmlString());
    });
    return html;
  }

  private static void SetByokMode(AiPage aiPage, AiByokMode aiByokMode)
  {
    UpdateAiByokMode.Command command = (UpdateAiByokMode.Command)Command(aiPage, "ByokCommand");
    command.AiByokMode = aiByokMode;
  }

  private static void SetAssistantName(AiPage aiPage, string name)
  {
    UpdateAssistantName.Command command = (UpdateAssistantName.Command)Command(aiPage, "AssistantCommand");
    command.AssistantName = name;
  }

  private static object Command(AiPage aiPage, string name)
  {
    PropertyInfo propertyInfo = typeof(AiPage).GetProperty(name, BindingFlags.Instance | BindingFlags.NonPublic)
      ?? throw new InvalidOperationException(name);
    return propertyInfo.GetValue(aiPage) ?? throw new InvalidOperationException(name);
  }

  private static async Task InvokePageAsync(AiPage aiPage, string methodName)
  {
    MethodInfo methodInfo = typeof(AiPage).GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic)
      ?? throw new InvalidOperationException(methodName);
    Task task = (Task?)methodInfo.Invoke(aiPage, null) ?? throw new InvalidOperationException(methodName);
    await task;
    MethodInfo renderMethodInfo = typeof(ComponentBase).GetMethod
    (
      "StateHasChanged",
      BindingFlags.Instance | BindingFlags.NonPublic
    ) ?? throw new InvalidOperationException("StateHasChanged");
    renderMethodInfo.Invoke(aiPage, null);
  }

  private sealed class PageCapture
  {
    public AiPage? AiPage { get; set; }
  }

  private sealed class PageHost : ComponentBase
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

  private sealed class DraftSpa(IWebServerApiService webServerApiService) : ISpaTestApplication, IDisposable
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
      ClaimsIdentity claimsIdentity = new([new Claim(ClaimTypes.Name, "admin")], authenticationType: "test");
      ServiceCollection serviceCollection = StaticRenderHost.CreateServices(userClaimsPrincipal: new ClaimsPrincipal(claimsIdentity));
      serviceCollection.AddScoped<IWebServerApiService>(_ => webServerApiService);
      return serviceCollection.BuildServiceProvider();
    }
  }

  private sealed class ScriptedWebServer : IWebServerApiService
  {
    public GetSiteSettings.Response? SettingsResponse { get; set; }

    public UpdateAssistantName.Response? RenamedResponse { get; set; }

    public UpdateAiByokMode.Response? ByokUpdatedResponse { get; set; }

    public UpdateAssistantScopeMode.Response? ScopeModeUpdatedResponse { get; set; }

    public UpdateAssistantScopeInstructions.Response? ScopeTextUpdatedResponse { get; set; }

    public UpdateAssistantScopeInstructions.Command? SentScopeTextCommand { get; private set; }

    public int SettingsReads { get; private set; }

    public Task<OneOf<TResponse, FileResponse, SharedProblemDetails>> GetResponse<TResponse>
    (
      IApiRequest apiRequest,
      CancellationToken cancellationToken
    ) where TResponse : class
    {
      _ = cancellationToken;
      object? outcome = null;
      if (typeof(TResponse) == typeof(GetSiteSettings.Response))
      {
        SettingsReads++;
        outcome = SettingsResponse;
      }
      else if (typeof(TResponse) == typeof(UpdateAssistantName.Response))
      {
        outcome = RenamedResponse;
      }
      else if (typeof(TResponse) == typeof(UpdateAiByokMode.Response))
      {
        outcome = ByokUpdatedResponse;
      }
      else if (typeof(TResponse) == typeof(UpdateAssistantScopeMode.Response))
      {
        outcome = ScopeModeUpdatedResponse;
      }
      else if (typeof(TResponse) == typeof(UpdateAssistantScopeInstructions.Response))
      {
        SentScopeTextCommand = apiRequest as UpdateAssistantScopeInstructions.Command;
        outcome = ScopeTextUpdatedResponse;
      }
      else if (typeof(TResponse) == typeof(GetChatTarget.Response))
      {
        outcome = new GetChatTarget.Response(
          managedByHost: false,
          configured: false,
          storageAvailable: true,
          canChange: true,
          needsReplacement: false,
          suffix: null,
          endpoint: null,
          model: null,
          setAt: null,
          setByPrincipalId: null,
          setupHint: AiChatDefaults.DeployedSetupHint);
      }
      else if (typeof(TResponse) == typeof(GetAssistantIdentity.Response))
      {
        outcome = new GetAssistantIdentity.Response(
          RenamedResponse?.AssistantName ?? SettingsResponse?.AssistantName ?? AssistantNameRules.Default,
          GetAssistantIdentity.MockAvatar);
      }

      OneOf<TResponse, FileResponse, SharedProblemDetails> result = outcome switch
      {
        TResponse response => response,
        _ => new SharedProblemDetails { Status = 500, Title = $"No scripted outcome for {typeof(TResponse).Name}." },
      };
      return Task.FromResult(result);
    }
  }
}
