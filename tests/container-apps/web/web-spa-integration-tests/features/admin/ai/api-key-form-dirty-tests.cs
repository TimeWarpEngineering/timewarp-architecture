#region Purpose
// The site and personal API-key fields report dirty without storing the secret.
#endregion

#region Design
// The suite project is not a standalone Jaribu runfile. Dirty means the password
// field is non-empty. Clearing it, or a successful save that clears it, reports clean.
// Disposal goes through the renderer, which calls DisposeAsync and not Dispose. That path
// clears the key and releases the store subscription. UnsavedChangesState, the key-status
// state, and session storage are checked for the secret string. No navigation is dispatched.
#endregion

namespace ApiKeyFormDirty_;

[TestTag("Unit")]
internal class ApiKeyForms_Dirty_Should_
{
  private const string Secret = "xai-test-secret";

  private static readonly string SiteForm =
    FormSuggestionState.KeyFor(typeof(ChatTargetState.SetChatTargetActionSet.Action));

  private static readonly string UserForm =
    FormSuggestionState.KeyFor(typeof(UserChatTargetState.SetUserChatTargetActionSet.Action));

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<ApiKeyForms_Dirty_Should_>();

  public static async Task SiteKey_Should_FlipWithoutStoringTheSecret()
  {
    await using KeySession<AiPage> keySession = await KeySession<AiPage>.Open(new SiteServer());
    SetChatTarget.Command command = Property<SetChatTarget.Command>(keySession.Page, "Command");
    await Exercise(
      keySession,
      command,
      SiteForm,
      "SaveAsync",
      () => keySession.Store.GetState<ChatTargetState>());
  }

  public static async Task UserKey_Should_FlipWithoutStoringTheSecret()
  {
    await using KeySession<ProfilePage> keySession = await KeySession<ProfilePage>.Open(new UserServer());
    SetUserChatTarget.Command command = Property<SetUserChatTarget.Command>(keySession.Page, "KeyCommand");
    await Exercise(
      keySession,
      command,
      UserForm,
      "SaveKeyAsync",
      () => keySession.Store.GetState<UserChatTargetState>());
  }

  private static async Task Exercise<TPage>(
    KeySession<TPage> keySession,
    object command,
    string form,
    string saveMethod,
    Func<object> keyState)
    where TPage : ComponentBase, IAsyncDisposable
  {
    await keySession.AfterRender();
    keySession.UnsavedChangesState.IsDirty(form).ShouldBeFalse();

    SetKey(command, Secret);
    await keySession.AfterRender();
    keySession.UnsavedChangesState.IsDirty(form).ShouldBeTrue();
    SecretIsAbsent(keySession, keyState());

    SetKey(command, "");
    await keySession.AfterRender();
    keySession.UnsavedChangesState.IsDirty(form).ShouldBeFalse();

    SetKey(command, Secret);
    await keySession.AfterRender();
    keySession.UnsavedChangesState.IsDirty(form).ShouldBeTrue();
    await keySession.Call(saveMethod);
    KeyOf(command).ShouldBeEmpty();
    await keySession.AfterRender();
    keySession.UnsavedChangesState.IsDirty(form).ShouldBeFalse();
    SecretIsAbsent(keySession, keyState());

    SetKey(command, Secret);
    await keySession.AfterRender();
    keySession.UnsavedChangesState.IsDirty(form).ShouldBeTrue();
    await keySession.ReleaseComponents();
    keySession.UnsavedChangesState.IsDirty(form).ShouldBeFalse();
    SecretIsAbsent(keySession, keyState());
    ComponentStateDisposal.ShouldHaveReleasedStoreSubscription(keySession.Page);
  }

  private static void SetKey(object command, string value) =>
    command.GetType().GetProperty("ApiKey")?.SetValue(command, value);

  private static string KeyOf(object command) =>
    (string)(command.GetType().GetProperty("ApiKey")?.GetValue(command) ?? "");

  private static void SecretIsAbsent<TPage>(KeySession<TPage> keySession, object keyState)
    where TPage : ComponentBase
  {
    foreach (string form in keySession.UnsavedChangesState.Forms.Keys)
    {
      form.ShouldNotContain(Secret);
    }

    foreach (object state in new[] { keySession.UnsavedChangesState, keyState })
    {
      foreach (PropertyInfo propertyInfo in state.GetType().GetProperties(BindingFlags.Instance | BindingFlags.Public))
      {
        if (propertyInfo.GetValue(state) is string text)
        {
          text.ShouldNotContain(Secret);
        }
      }
    }

    ISessionStorageService sessionStorageService = keySession.ServicesServiceProvider.GetRequiredService<ISessionStorageService>();
    foreach (ICompletedFakeObjectCall completedFakeObjectCall in Fake.GetCalls(sessionStorageService))
    {
      foreach (object? argument in completedFakeObjectCall.Arguments)
      {
        if (argument is string text)
        {
          text.ShouldNotContain(Secret);
        }
      }
    }
  }

  private static T Property<T>(object page, string name)
  {
    PropertyInfo propertyInfo = page.GetType().GetProperty(name, BindingFlags.Instance | BindingFlags.NonPublic)
      ?? throw new InvalidOperationException(name);
    return (T)(propertyInfo.GetValue(page) ?? throw new InvalidOperationException(name));
  }

  private sealed class KeySession<TPage> : IAsyncDisposable
    where TPage : ComponentBase
  {
    private readonly ServiceProvider ServiceProvider;
    private readonly IServiceScope ServiceScope;
    private readonly InteractiveHtmlRenderer InteractiveHtmlRenderer;

    private KeySession(ServiceProvider serviceProvider, IServiceScope serviceScope, InteractiveHtmlRenderer interactiveHtmlRenderer, TPage page)
    {
      ServiceProvider = serviceProvider;
      ServiceScope = serviceScope;
      InteractiveHtmlRenderer = interactiveHtmlRenderer;
      Page = page;
      ServicesServiceProvider = serviceScope.ServiceProvider;
      Store = ServicesServiceProvider.GetRequiredService<IStore>();
    }

    public TPage Page { get; }

    public IServiceProvider ServicesServiceProvider { get; }

    public IStore Store { get; }

    public UnsavedChangesState UnsavedChangesState => Store.GetState<UnsavedChangesState>();

    public static async Task<KeySession<TPage>> Open(IWebServerApiService webServerApiService)
    {
      ClaimsIdentity claimsIdentity = new([new Claim(ClaimTypes.Name, "ada")], authenticationType: "test");
      ServiceCollection serviceCollection = StaticRenderHost.CreateServices(userClaimsPrincipal: new ClaimsPrincipal(claimsIdentity));
      serviceCollection.AddScoped<IWebServerApiService>(_ => webServerApiService);
      ServiceProvider serviceProvider = serviceCollection.BuildServiceProvider();
      IServiceScope serviceScope = serviceProvider.CreateScope();
      InteractiveHtmlRenderer interactiveHtmlRenderer = new(serviceScope.ServiceProvider, serviceScope.ServiceProvider.GetRequiredService<ILoggerFactory>());
      Capture<TPage> capture = new();
      await interactiveHtmlRenderer.Dispatcher.InvokeAsync(async () =>
      {
        HtmlRootComponent htmlRootComponent = interactiveHtmlRenderer.BeginRenderingComponent(
          typeof(PageHost<TPage>),
          ParameterView.FromDictionary(new Dictionary<string, object?>
          {
            [nameof(PageHost<>.Capture)] = capture,
          }));
        await htmlRootComponent.QuiescenceTask;
      });
      TPage page = capture.Page ?? throw new InvalidOperationException(typeof(TPage).Name + " did not render.");
      return new KeySession<TPage>(serviceProvider, serviceScope, interactiveHtmlRenderer, page);
    }

    public Task ReleaseComponents() => ((IAsyncDisposable)InteractiveHtmlRenderer).DisposeAsync().AsTask();

    public Task AfterRender() =>
      InteractiveHtmlRenderer.Dispatcher.InvokeAsync(() => InteractiveHtmlRenderer.InvokeAfterRenderAsync(Page));

    public Task Call(string name) =>
      InteractiveHtmlRenderer.Dispatcher.InvokeAsync(async () =>
      {
        MethodInfo methodInfo = typeof(TPage).GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic)
          ?? throw new InvalidOperationException(name);
        Task task = (Task?)methodInfo.Invoke(Page, null) ?? throw new InvalidOperationException(name);
        await task;
      });

    public async ValueTask DisposeAsync()
    {
      await ((IAsyncDisposable)InteractiveHtmlRenderer).DisposeAsync();
      ServiceScope.Dispose();
      await ServiceProvider.DisposeAsync();
    }
  }

  private sealed class Capture<TPage>
    where TPage : class
  {
    public TPage? Page { get; set; }
  }

  private sealed class PageHost<TPage> : ComponentBase
    where TPage : ComponentBase
  {
    [Parameter] public Capture<TPage>? Capture { get; set; }

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
      builder.OpenComponent<CascadingAuthenticationState>(0);
      builder.AddAttribute(1, "ChildContent", (RenderFragment)(childRenderTreeBuilder =>
      {
        childRenderTreeBuilder.OpenComponent<TPage>(0);
        childRenderTreeBuilder.AddComponentReferenceCapture(1, instance =>
        {
          if (Capture is not null)
          {
            Capture.Page = (TPage)instance;
          }
        });
        childRenderTreeBuilder.CloseComponent();
      }));
      builder.CloseComponent();
    }
  }

  private sealed class SiteServer : IWebServerApiService
  {
    public Task<OneOf<TResponse, FileResponse, SharedProblemDetails>> GetResponse<TResponse>
    (
      IApiRequest apiRequest,
      CancellationToken cancellationToken
    ) where TResponse : class
    {
      _ = apiRequest;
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
      else if (typeof(TResponse) == typeof(SetChatTarget.Response))
      {
        outcome = new SetChatTarget.Response(
          managedByHost: false,
          configured: true,
          storageAvailable: true,
          canChange: true,
          needsReplacement: false,
          suffix: "tail",
          endpoint: null,
          model: null,
          setAt: null,
          setByPrincipalId: null,
          setupHint: AiChatDefaults.DeployedSetupHint);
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

  private sealed class UserServer : IWebServerApiService
  {
    public Task<OneOf<TResponse, FileResponse, SharedProblemDetails>> GetResponse<TResponse>
    (
      IApiRequest apiRequest,
      CancellationToken cancellationToken
    ) where TResponse : class
    {
      _ = apiRequest;
      cancellationToken.ThrowIfCancellationRequested();
      object outcome;
      if (typeof(TResponse) == typeof(GetProfile.Response))
      {
        outcome = new GetProfile.Response("Ada", null, "en-US", "US", "system", false, "data:image/svg+xml;base64,fetched");
      }
      else if (typeof(TResponse) == typeof(GetUserChatTarget.Response))
      {
        outcome = new GetUserChatTarget.Response(
          visible: true,
          aiByokMode: AiByokMode.Allow,
          configured: false,
          needsReplacement: false,
          canChange: true,
          storageAvailable: true,
          supersededByHost: false,
          suffix: null,
          endpoint: null,
          model: null);
      }
      else if (typeof(TResponse) == typeof(SetUserChatTarget.Response))
      {
        outcome = new SetUserChatTarget.Response(
          visible: true,
          aiByokMode: AiByokMode.Allow,
          configured: true,
          needsReplacement: false,
          canChange: true,
          storageAvailable: true,
          supersededByHost: false,
          suffix: "tail",
          endpoint: null,
          model: null);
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
