#region Purpose
// ProfilePage applies a prefill only after the loaded profile is the working copy.
#endregion

#region Design
// HtmlRenderer's static host reports IsInteractive false, so ProfilePage would skip its fetch.
// The shared InteractiveHtmlRenderer (infrastructure/) reports an interactive renderer, the
// same host AiPage_Should_ uses. StaticHtmlRenderer never calls OnAfterRenderAsync, so the test
// calls InteractiveHtmlRenderer.InvokeAfterRenderAsync after the load settles and after each
// draft, which is when an interactive circuit would. The profile read can wait on a gate, so the first call
// is before CopyCommandFromProfile and the one after the gate is after it. A scripted
// IConfirmationService records the replace question. The page's command is private, so the
// tests read it by name. No Aspire host: the store and the rendered command are the facts.
#endregion

namespace ProfilePagePrefill_;

[TestTag("Unit")]
internal class ProfilePage_Should_
{
  private const string Draft = """{"displayName":"Grace"}""";

  private static readonly string Form = FormSuggestionState.KeyFor(typeof(ProfileState.UpdateProfileActionSet.Action));

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<ProfilePage_Should_>();

  public static async Task Apply_A_Clean_Draft_Without_Asking()
  {
    using ProfileSpa profileSpa = new();
    using SpaTestScope spaTestScope = SpaTestScope.Create(profileSpa);

    PageView pageView = await RenderAsync(profileSpa, spaTestScope, afterOpen: profilePage =>
    {
      ArgumentNullException.ThrowIfNull(profilePage);
      return spaTestScope.Send(new FormSuggestionState.SetFormSuggestionActionSet.Action(Form, Draft)).AsTask();
    });

    pageView.DisplayName.ShouldBe("Grace");
    pageView.Confirmations.ShouldBe(0);
    pageView.SuggestionJson.ShouldBeNull();
    pageView.Html.ShouldContain("data-qa=\"ProfileDisplayName\"");
    pageView.Html.ShouldContain("data-qa=\"AgentFilled\"");
  }

  public static async Task Ask_Before_Replacing_A_Dirty_Form()
  {
    using ProfileSpa profileSpa = new();
    using SpaTestScope spaTestScope = SpaTestScope.Create(profileSpa);
    profileSpa.RecordingConfirmation.Answer = true;

    PageView pageView = await RenderAsync(profileSpa, spaTestScope, afterOpen: profilePage =>
    {
      CommandOf(profilePage).DisplayName = "Pat";
      return spaTestScope.Send(new FormSuggestionState.SetFormSuggestionActionSet.Action(Form, Draft)).AsTask();
    });

    pageView.DisplayName.ShouldBe("Grace");
    pageView.Confirmations.ShouldBe(1);
    pageView.Message.ShouldBe(
      "An agent drafted new profile values. Applying them replaces unsaved changes on this form.");
    pageView.SuggestionJson.ShouldBeNull();
    pageView.Html.ShouldContain("data-qa=\"AgentFilled\"");
  }

  public static async Task Keep_The_Typed_Value_When_The_Person_Declines()
  {
    using ProfileSpa profileSpa = new();
    using SpaTestScope spaTestScope = SpaTestScope.Create(profileSpa);
    profileSpa.RecordingConfirmation.Answer = false;

    PageView pageView = await RenderAsync(profileSpa, spaTestScope, afterOpen: profilePage =>
    {
      CommandOf(profilePage).DisplayName = "Pat";
      return spaTestScope.Send(new FormSuggestionState.SetFormSuggestionActionSet.Action(Form, Draft)).AsTask();
    });

    pageView.DisplayName.ShouldBe("Pat");
    pageView.Confirmations.ShouldBe(1);
    pageView.SuggestionJson.ShouldBeNull();
    pageView.Html.ShouldNotContain("data-qa=\"AgentFilled\"");
  }

  public static async Task Hide_The_Agent_Badge_When_The_Person_Changes_The_Field()
  {
    using ProfileSpa profileSpa = new();
    using SpaTestScope spaTestScope = SpaTestScope.Create(profileSpa);
    string? withBadge = null;

    PageView pageView = await RenderAsync(
      profileSpa,
      spaTestScope,
      afterOpen: profilePage =>
      {
        ArgumentNullException.ThrowIfNull(profilePage);
        return spaTestScope.Send(new FormSuggestionState.SetFormSuggestionActionSet.Action(Form, Draft)).AsTask();
      },
      afterSettled: (profilePage, html) =>
      {
        withBadge = html;
        CommandOf(profilePage).DisplayName = "Pat";
        return Task.CompletedTask;
      });

    withBadge.ShouldNotBeNull().ShouldContain("data-qa=\"AgentFilled\"");
    pageView.DisplayName.ShouldBe("Pat");
    pageView.Html.ShouldNotContain("data-qa=\"AgentFilled\"");
  }

  public static async Task Keep_A_Draft_That_Arrives_While_The_Profile_Is_Loading()
  {
    using ProfileSpa profileSpa = new();
    profileSpa.ScriptedProfileApi.HoldProfile = true;
    using SpaTestScope spaTestScope = SpaTestScope.Create(profileSpa);
    await spaTestScope.Send(new FormSuggestionState.SetFormSuggestionActionSet.Action(Form, Draft));

    PageView pageView = await RenderAsync(
      profileSpa,
      spaTestScope,
      duringHold: async (profilePage, afterRender) =>
      {
        CommandOf(profilePage).DisplayName.ShouldBeNull();
        spaTestScope.Store.GetState<FormSuggestionState>().For(Form)?.Json.ShouldNotBeNull().ShouldContain("Grace");
        profileSpa.RecordingConfirmation.Calls.ShouldBe(0);
        await afterRender();
        CommandOf(profilePage).DisplayName.ShouldBeNull();
        spaTestScope.Store.GetState<FormSuggestionState>().For(Form)?.Json.ShouldNotBeNull().ShouldContain("Grace");
        profileSpa.RecordingConfirmation.Calls.ShouldBe(0);
      });

    pageView.DisplayName.ShouldBe("Grace");
    pageView.Confirmations.ShouldBe(0);
    pageView.SuggestionJson.ShouldBeNull();
    pageView.Html.ShouldContain("data-qa=\"AgentFilled\"");
  }

  private static async Task<PageView> RenderAsync
  (
    ProfileSpa profileSpa,
    SpaTestScope spaTestScope,
    Func<ProfilePage, Func<Task>, Task>? duringHold = null,
    Func<ProfilePage, Task>? afterOpen = null,
    Func<ProfilePage, string, Task>? afterSettled = null
  )
  {
    IServiceProvider serviceProvider = spaTestScope.ServiceProvider;
    PageCapture pageCapture = new();
    await using InteractiveHtmlRenderer interactiveHtmlRenderer = new(serviceProvider, serviceProvider.GetRequiredService<ILoggerFactory>());
    HtmlRootComponent htmlRootComponent = await interactiveHtmlRenderer.Dispatcher.InvokeAsync(() =>
      interactiveHtmlRenderer.BeginRenderingComponent(
        typeof(PageHost),
        ParameterView.FromDictionary(new Dictionary<string, object?>
        {
          [nameof(PageHost.PageCapture)] = pageCapture,
        })));

    if (duringHold is not null)
    {
      ProfilePage loadingProfilePage = pageCapture.ProfilePage ?? throw new InvalidOperationException("ProfilePage did not render while loading.");
      string loadingHtml = await interactiveHtmlRenderer.Dispatcher.InvokeAsync(htmlRootComponent.ToHtmlString);
      loadingHtml.ShouldContain("twe-section__loading");
      loadingHtml.ShouldContain(">Profile</h2>");
      await duringHold(loadingProfilePage, () => AfterRenderAsync(profileSpa, loadingProfilePage));
      profileSpa.ScriptedProfileApi.ProfileGateTaskCompletionSource.TrySetResult();
    }

    await htmlRootComponent.QuiescenceTask;
    ProfilePage profilePage = pageCapture.ProfilePage ?? throw new InvalidOperationException("ProfilePage did not render.");
    await AfterRenderAsync(profileSpa, profilePage);
    if (afterOpen is not null)
    {
      await afterOpen(profilePage);
      await AfterRenderAsync(profileSpa, profilePage);
    }

    profilePage.ReRender();
    string html = await interactiveHtmlRenderer.Dispatcher.InvokeAsync(() => WebUtility.HtmlDecode(htmlRootComponent.ToHtmlString()));
    if (afterSettled is not null)
    {
      await afterSettled(profilePage, html);
      profilePage.ReRender();
      html = await interactiveHtmlRenderer.Dispatcher.InvokeAsync(() => WebUtility.HtmlDecode(htmlRootComponent.ToHtmlString()));
    }

    return new PageView(
      html,
      CommandOf(profilePage).DisplayName,
      profileSpa.RecordingConfirmation.Calls,
      profileSpa.RecordingConfirmation.Message,
      spaTestScope.Store.GetState<FormSuggestionState>().For(Form)?.Json);
  }

  private static async Task AfterRenderAsync(ProfileSpa profileSpa, ProfilePage profilePage)
  {
    await InteractiveHtmlRenderer.InvokeAfterRenderAsync(profilePage);
    foreach (ComponentBase scopeComponentBase in profileSpa.ScopeRecordingActivator.Scopes.ToArray())
    {
      await InteractiveHtmlRenderer.InvokeAfterRenderAsync(scopeComponentBase);
    }
  }

  private static UpdateProfile.Command CommandOf(ProfilePage profilePage)
  {
    PropertyInfo propertyInfo = typeof(ProfilePage).GetProperty(
      "Command",
      BindingFlags.Instance | BindingFlags.NonPublic)
      ?? throw new InvalidOperationException("Command");
    return (UpdateProfile.Command?)propertyInfo.GetValue(profilePage)
      ?? throw new InvalidOperationException("Command");
  }

  private sealed record PageView(
    string Html,
    string? DisplayName,
    int Confirmations,
    string? Message,
    string? SuggestionJson);

  private sealed class PageCapture
  {
    public ProfilePage? ProfilePage { get; set; }
  }

  private sealed class PageHost : ComponentBase
  {
    [Parameter] public PageCapture? PageCapture { get; set; }

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
      builder.OpenComponent<CascadingAuthenticationState>(0);
      builder.AddAttribute(1, "ChildContent", (RenderFragment)(childRenderTreeBuilder =>
      {
        childRenderTreeBuilder.OpenComponent<ProfilePage>(0);
        childRenderTreeBuilder.AddComponentReferenceCapture(1, instance =>
        {
          if (PageCapture is not null)
          {
            PageCapture.ProfilePage = (ProfilePage)instance;
          }
        });
        childRenderTreeBuilder.CloseComponent();
      }));
      builder.CloseComponent();
    }
  }

  private sealed class ProfileSpa : ISpaTestApplication, IDisposable
  {
    public ScriptedProfileApi ScriptedProfileApi { get; } = new();

    public RecordingConfirmation RecordingConfirmation { get; } = new();

    public ScopeRecordingActivator ScopeRecordingActivator { get; }

    public IServiceProvider ServiceProvider { get; }

    public ProfileSpa()
    {
      ClaimsIdentity claimsIdentity = new([new Claim(ClaimTypes.Name, "ada")], authenticationType: "test");
      ServiceCollection serviceCollection = StaticRenderHost.CreateServices(userClaimsPrincipal: new ClaimsPrincipal(claimsIdentity));
      serviceCollection.AddSingleton<IWebServerApiService>(ScriptedProfileApi);
      serviceCollection.AddSingleton<IConfirmationService>(RecordingConfirmation);
      serviceCollection.AddSingleton<IComponentActivator>(providerServiceProvider => new ScopeRecordingActivator(providerServiceProvider));
      ServiceProvider = serviceCollection.BuildServiceProvider();
      ScopeRecordingActivator = (ScopeRecordingActivator)ServiceProvider.GetRequiredService<IComponentActivator>();
    }

    public void Dispose()
    {
      if (ServiceProvider is IDisposable disposable)
      {
        disposable.Dispose();
      }
    }
  }

  private sealed class ScopeRecordingActivator(IServiceProvider serviceProvider) : IComponentActivator
  {
    public List<ComponentBase> Scopes { get; } = [];

    public IComponent CreateInstance(Type componentType)
    {
      ArgumentNullException.ThrowIfNull(componentType);
      var component = (IComponent)ActivatorUtilities.CreateInstance(serviceProvider, componentType);
      if (component is IAgentFilledFields and ComponentBase scopeComponentBase)
      {
        Scopes.Add(scopeComponentBase);
      }

      return component;
    }
  }

  private sealed class ScriptedProfileApi : IWebServerApiService
  {
    public bool HoldProfile { get; set; }

    public TaskCompletionSource ProfileGateTaskCompletionSource { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

    private static readonly GetProfile.Response FetchedResponse = new(
      displayName: "Ada",
      email: null,
      language: "en-US",
      region: "US",
      theme: "system",
      notifications: false,
      avatar: "data:image/svg+xml;base64,fetched");

    public async Task<OneOf<TResponse, FileResponse, SharedProblemDetails>> GetResponse<TResponse>
    (
      IApiRequest apiRequest,
      CancellationToken cancellationToken
    ) where TResponse : class
    {
      _ = apiRequest;
      cancellationToken.ThrowIfCancellationRequested();
      if (typeof(TResponse) == typeof(TrackEvent.Response))
      {
        return (TResponse)(object)new TrackEvent.Response();
      }

      if (typeof(TResponse) == typeof(GetProfile.Response))
      {
        if (HoldProfile)
        {
          await ProfileGateTaskCompletionSource.Task;
        }

        return (TResponse)(object)FetchedResponse;
      }

      if (typeof(TResponse) == typeof(GetUserChatTarget.Response))
      {
        return (TResponse)(object)new GetUserChatTarget.Response(
          visible: false,
          aiByokMode: AiByokMode.Off,
          configured: false,
          needsReplacement: false,
          canChange: false,
          storageAvailable: false,
          supersededByHost: false,
          suffix: null,
          endpoint: null,
          model: null);
      }

      throw new InvalidOperationException("No scripted response for " + typeof(TResponse).Name + ".");
    }
  }

  private sealed class RecordingConfirmation : IConfirmationService
  {
    public bool Answer { get; set; } = true;

    public int Calls { get; private set; }

    public string? Message { get; private set; }

    public Task<bool> ConfirmAsync
    (
      string title,
      string message,
      string confirmLabel,
      string cancelLabel,
      CancellationToken cancellationToken
    )
    {
      cancellationToken.ThrowIfCancellationRequested();
      Calls++;
      Message = message;
      _ = title;
      _ = confirmLabel;
      _ = cancelLabel;
      return Task.FromResult(Answer);
    }
  }
}
