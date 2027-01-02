#region Purpose
// Exercise the administrator walkthrough, its decision controls and the saved review.
#endregion

#region Design
// A settings writer uses fake browser storage across scopes. Recreate the page to check resume
// after Skip and reopening the affected step after Finish. Script changed versions, required rows
// and failed reads to exercise the review guards and Retry. Inspect the shell outcome after a mark.
// Task 615. Same host as authentication-page-draft-tests: the shared InteractiveHtmlRenderer reports an
// interactive renderer, so SetupPage runs its fetch against a scripted IWebServerApiService. The
// rows are built here, not by the server catalog, so a row that is not dismissable can be shown
// without shipping one. The href is the item's page path with the leading slash trimmed plus the
// fragment. Marking a row sends MarkAuthenticationSetupIntended; the scripted response is the list
// that is still showing, so the marked row leaves the page. That the row returns when its state
// returns is the application runfile's proof (mark-authentication-setup-intended-tests.cs).
#endregion

namespace SetupPageRender_;

[TestTag("Unit")]
internal class SetupPage_Should_
{
  private static readonly AuthenticationSetupChecklistItem PasskeyAuthenticationSetupChecklistItem = new(
    "new-passkey-accounts-open",
    "Anyone can create an account with a passkey, without Microsoft 365.",
    "/Admin/Authentication",
    "setup-passkey-audience",
    dismissable: true);

  private static readonly AuthenticationSetupChecklistItem ValidationAuthenticationSetupChecklistItem = new(
    "public-origin-unreachable",
    "Nobody outside this server can reach the sign-in page yet.",
    "/Admin/AI",
    "setup-public-origin",
    dismissable: false);

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<SetupPage_Should_>();

  public static Task Use_Admin_Setup_Route_SettingsWrite_And_Come_First_Under_Admin()
  {
    SetupPage.GetPageUrl().ShouldBe("/Admin/Setup");
    SetupPage.Policy.ShouldBe(PermissionIds.SettingsWrite);
    SetupPage.Title.ShouldBe("Setup");
    PageRegistry.NavGroups.Single(static pageNavGroup => pageNavGroup.Name == nameof(NavGroup.Admin)).Pages[0].Url.ShouldBe("/Admin/Setup");

    PageRegistry.ActionScopes.Single(static pageActionScope => pageActionScope.PageType == typeof(SetupPage)).ActionTypes
      .ShouldBe([typeof(SiteSettingsState.MarkAuthenticationSetupIntendedActionSet.Action)]);
    PageRegistry.ActionScopes.Single(static pageActionScope => pageActionScope.PageType == typeof(AuthenticationPage)).ActionTypes
      .ShouldNotContain(typeof(SiteSettingsState.MarkAuthenticationSetupIntendedActionSet.Action));
    return Task.CompletedTask;
  }

  public static async Task Show_Only_Registered_And_Permitted_Steps()
  {
    ScriptedWebServer scriptedWebServer = new()
    {
      SettingsResponse = Settings(4, [],
      [
        new("local", "Local feature", "Ready to check", "Check this instance.", "/Admin/Authentication", "Open local editor", Optional: true),
        new("email", "Email delivery", "Manual", "Test mail.", "/Admin/Mail", "Test delivery"),
        new("directory", "Directory sync", "Ready", "Check sync.", "/admin/directory-sync", "Open directory"),
        new("roles", "Roles", "Manual", "Check roles.", "/Admin/Roles", "Manage roles"),
        new("absent", "Missing feature", "Unavailable", "No such editor.", "/Admin/Absent", "Open missing editor")
      ])
    };
    using SetupSpa setupSpa = new(scriptedWebServer);
    using SpaTestScope spaTestScope = SpaTestScope.Create(setupSpa);

    string html = await RenderAsync(spaTestScope);

    html.ShouldContain("Step 1 of 3");
    html.ShouldContain("<h2 class=\"twe-type-section-title\"");
    html.ShouldContain("Local feature");
    html.ShouldContain("Ready to check");
    html.ShouldContain("Open local editor");
    html.ShouldContain("Skip");
    html.ShouldNotContain("Test delivery");
    html.ShouldNotContain("Open missing editor");
    string directory = await RenderAsync(spaTestScope, setupPage => InvokeAsync(setupPage, "MoveAsync", 1, false, false));
    directory.ShouldContain("Open directory");
  }

  private static List<SetupStep> Walkthrough =>
  [
    new("access", "Access", "Ready", "Check access.", "/Admin/Authentication", "Manage access", Optional: true),
    new("ai", "Assistant", "Ready", "Check Ask.", "/Admin/AI", "Manage Ask")
  ];

  public static async Task Resume_After_Skip_And_Remove_The_Skip_After_Back_And_Next()
  {
    ScriptedWebServer scriptedWebServer = new() { SettingsResponse = Settings(1, [], Walkthrough) };
    using SetupSpa setupSpa = new(scriptedWebServer);
    using (SpaTestScope firstSpaTestScope = SpaTestScope.Create(setupSpa))
    {
      await RenderAsync(firstSpaTestScope, setupPage => InvokeAsync(setupPage, "MoveAsync", 1, true, false));
    }

    using SpaTestScope resumedSpaTestScope = SpaTestScope.Create(setupSpa);
    (await RenderAsync(resumedSpaTestScope)).ShouldContain("Step 2 of 3");
    resumedSpaTestScope.Store.GetState<SiteSettingsState>().SetupBookmark!.Skipped.ShouldBe(["access"]);
    (await RenderAsync(resumedSpaTestScope, setupPage => InvokeAsync(setupPage, "MoveAsync", 0, false, false))).ShouldContain("Step 1 of 3");
    (await RenderAsync(resumedSpaTestScope, setupPage => InvokeAsync(setupPage, "MoveAsync", 1, false, false))).ShouldContain("Step 2 of 3");
    resumedSpaTestScope.Store.GetState<SiteSettingsState>().SetupBookmark!.Skipped.ShouldBeEmpty();
    scriptedWebServer.MarkedItemIds.ShouldBeEmpty();
  }

  public static async Task Refuse_Finish_With_An_Open_Requirement()
  {
    ScriptedWebServer scriptedWebServer = new() { SettingsResponse = Settings(1, [ValidationAuthenticationSetupChecklistItem]) };
    using SetupSpa setupSpa = new(scriptedWebServer);
    using SpaTestScope spaTestScope = SpaTestScope.Create(setupSpa);
    string html = await RenderAsync(spaTestScope, setupPage => InvokeAsync(setupPage, "FinishAsync"));
    html.ShouldContain("1 required action remaining");
    html.ShouldContain("Fix before finishing");
    html.ShouldNotContain("Setup finished");
    spaTestScope.Store.GetState<SiteSettingsState>().SetupBookmark?.Finished.ShouldBeNull();
  }

  public static async Task Require_A_Fresh_Review_And_Reopen_The_Affected_Step_After_Finish()
  {
    ScriptedWebServer scriptedWebServer = new() { SettingsResponse = Settings(1, [], Walkthrough) };
    using SetupSpa setupSpa = new(scriptedWebServer);
    using SpaTestScope spaTestScope = SpaTestScope.Create(setupSpa);
    await RenderAsync(spaTestScope, setupPage => InvokeAsync(setupPage, "MoveAsync", 2, false, false));
    string changed = await RenderAsync(spaTestScope, setupPage =>
    {
      scriptedWebServer.SettingsResponse = Settings(2, [], Walkthrough);
      return InvokeAsync(setupPage, "FinishAsync");
    });
    changed.ShouldContain("Settings changed during review");
    spaTestScope.Store.GetState<SiteSettingsState>().SetupBookmark!.Finished.ShouldBeNull();
    (await RenderAsync(spaTestScope, setupPage => InvokeAsync(setupPage, "FinishAsync"))).ShouldContain("Setup finished");
    (await RenderAsync(spaTestScope)).ShouldContain("Setup finished");

    scriptedWebServer.SettingsResponse = Settings(2, [ValidationAuthenticationSetupChecklistItem], Walkthrough);
    string reopened = await RenderAsync(spaTestScope);
    reopened.ShouldContain("Step 2 of 3");
    reopened.ShouldContain("Manage Ask");
    spaTestScope.Store.GetState<SiteSettingsState>().SetupBookmark!.Finished.ShouldBeNull();
  }

  public static async Task Offer_Retry_When_The_Settings_Read_Fails()
  {
    ScriptedWebServer scriptedWebServer = new();
    using SetupSpa setupSpa = new(scriptedWebServer);
    using SpaTestScope spaTestScope = SpaTestScope.Create(setupSpa);
    string html = await RenderAsync(spaTestScope);
    html.ShouldContain("Could not verify the current site settings.");
    html.ShouldContain("Retry");
    html.ShouldNotContain("Finish");
    string retried = await RenderAsync(spaTestScope, setupPage =>
    {
      scriptedWebServer.SettingsResponse = Settings(1, [], Walkthrough);
      return InvokeAsync(setupPage, "RefreshAsync");
    });
    retried.ShouldContain("Step 1 of 3");
  }

  public static async Task Report_Only_The_Passkey_Choice_When_Ask_Was_Already_Off()
  {
    ScriptedWebServer scriptedWebServer = new()
    {
      SettingsResponse = Settings(1, [PasskeyAuthenticationSetupChecklistItem], assistantEnabled: false),
      MarkedResponse = new MarkAuthenticationSetupIntended.Response(2, [], assistantEnabled: false)
    };
    using SetupSpa setupSpa = new(scriptedWebServer);
    using SpaTestScope spaTestScope = SpaTestScope.Create(setupSpa);
    await RenderAsync(spaTestScope, setupPage => InvokeAsync(setupPage, "MarkIntendedAsync", PasskeyAuthenticationSetupChecklistItem.Id));
    spaTestScope.Store.GetState<NotificationState>().Messages.ShouldContain(notificationMessage => notificationMessage.Title == "Choice recorded.");
  }

  public static async Task Render_Each_Row_With_A_Link_To_Its_Control()
  {
    ScriptedWebServer scriptedWebServer = new() { SettingsResponse = Settings(version: 4, checklist: [PasskeyAuthenticationSetupChecklistItem]) };
    using SetupSpa setupSpa = new(scriptedWebServer);
    using SpaTestScope spaTestScope = SpaTestScope.Create(setupSpa);

    string html = await RenderAsync(spaTestScope);

    html.ShouldContain("data-qa=\"SetupChecklist\"");
    html.ShouldContain("data-qa=\"SetupChecklistItem\"");
    html.ShouldContain("data-setup-item=\"new-passkey-accounts-open\"");
    html.ShouldContain("Anyone can create an account with a passkey, without Microsoft 365.");
    html.ShouldContain("href=\"Admin/Authentication#setup-passkey-audience\"");
    html.ShouldContain("data-qa=\"SetupChecklistIntended\"");
    html.ShouldContain("This is intended");
    html.ShouldNotContain("Nothing is waiting.");
  }

  public static async Task Show_No_Button_On_A_Row_That_Is_Not_Dismissable()
  {
    ScriptedWebServer scriptedWebServer = new() { SettingsResponse = Settings(version: 4, checklist: [ValidationAuthenticationSetupChecklistItem]) };
    using SetupSpa setupSpa = new(scriptedWebServer);
    using SpaTestScope spaTestScope = SpaTestScope.Create(setupSpa);

    string html = await RenderAsync(spaTestScope);

    html.ShouldContain("data-setup-item=\"public-origin-unreachable\"");
    html.ShouldContain("href=\"Admin/AI#setup-public-origin\"");
    html.ShouldNotContain("data-qa=\"SetupChecklistIntended\"");
    html.ShouldNotContain("This is intended");
  }

  public static async Task Say_Nothing_Is_Waiting_When_The_List_Is_Empty()
  {
    ScriptedWebServer scriptedWebServer = new() { SettingsResponse = Settings(version: 4, checklist: []) };
    using SetupSpa setupSpa = new(scriptedWebServer);
    using SpaTestScope spaTestScope = SpaTestScope.Create(setupSpa);

    string html = await RenderAsync(spaTestScope);

    html.ShouldContain("data-qa=\"SetupChecklist\"");
    html.ShouldContain("data-qa=\"OpenEntraGuide\"");
    html.ShouldContain("Nothing is waiting.");
    html.ShouldNotContain("data-qa=\"SetupChecklistItem\"");
    html.ShouldNotContain("This is intended");
  }

  public static async Task Hide_A_Row_Once_It_Is_Marked_Intended()
  {
    ScriptedWebServer scriptedWebServer = new()
    {
      SettingsResponse = Settings(version: 4, checklist: [PasskeyAuthenticationSetupChecklistItem]),
      MarkedResponse = new MarkAuthenticationSetupIntended.Response(version: 5, setupChecklist: []),
    };
    using SetupSpa setupSpa = new(scriptedWebServer);
    using SpaTestScope spaTestScope = SpaTestScope.Create(setupSpa);

    string html = await RenderAsync(spaTestScope, setupPage => InvokeAsync(setupPage, "MarkIntendedAsync", PasskeyAuthenticationSetupChecklistItem.Id));

    scriptedWebServer.MarkedItemIds.ShouldBe([PasskeyAuthenticationSetupChecklistItem.Id]);
    html.ShouldNotContain("data-setup-item=\"new-passkey-accounts-open\"");
    html.ShouldContain("data-qa=\"OpenEntraGuide\"");
    html.ShouldContain("Nothing is waiting.");
    GetSiteSettings.Response storedResponse = spaTestScope.Store.GetState<SiteSettingsState>().SiteSettingsResponse.ShouldNotBeNull();
    storedResponse.Version.ShouldBe(5);
    storedResponse.SetupChecklist.ShouldBeEmpty();
  }

  private static GetSiteSettings.Response Settings(long version, List<AuthenticationSetupChecklistItem> checklist, List<SetupStep>? steps = null, bool assistantEnabled = true) =>
    new(
      configurationHomeTenantId: null,
      microsoft365Wired: false,
      entraSignInEnabled: true,
      entraAllowBootstrap: false,
      passkeyPromptMode: PasskeyPromptMode.Soft,
      assistantName: "Akili",
      assistantEnabled: assistantEnabled,
      version: version,
      setupChecklist: checklist) { SetupSteps = steps ?? [] };

  private static async Task InvokeAsync(SetupPage setupPage, string method, params object[] arguments)
  {
    MethodInfo methodInfo = setupPage.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic)
      ?? throw new InvalidOperationException(method);
    Task task = (Task?)methodInfo.Invoke(setupPage, arguments) ?? throw new InvalidOperationException(method);
    await task;
    MethodInfo renderMethodInfo = typeof(ComponentBase).GetMethod("StateHasChanged", BindingFlags.Instance | BindingFlags.NonPublic)
      ?? throw new InvalidOperationException("StateHasChanged");
    renderMethodInfo.Invoke(setupPage, null);
  }

  private static async Task<string> RenderAsync(SpaTestScope spaTestScope, Func<SetupPage, Task>? afterOpen = null)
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
      SetupPage setupPage = pageCapture.SetupPage ?? throw new InvalidOperationException("SetupPage did not render.");
      if (afterOpen is not null)
      {
        await afterOpen(setupPage);
        await interactiveHtmlRenderer.Dispatcher.InvokeAsync(() => { });
      }

      return WebUtility.HtmlDecode(htmlRootComponent.ToHtmlString());
    });
    return html;
  }

  private sealed class PageCapture
  {
    public SetupPage? SetupPage { get; set; }
  }

  private sealed class PageHost : ComponentBase
  {
    [Parameter] public PageCapture? PageCapture { get; set; }

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
      builder.OpenComponent<CascadingAuthenticationState>(0);
      builder.AddAttribute(1, "ChildContent", (RenderFragment)(childRenderTreeBuilder =>
      {
        childRenderTreeBuilder.OpenComponent<SetupPage>(0);
        childRenderTreeBuilder.AddComponentReferenceCapture(1, instance =>
        {
          if (PageCapture is not null)
          {
            PageCapture.SetupPage = (SetupPage)instance;
          }
        });
        childRenderTreeBuilder.CloseComponent();
      }));
      builder.CloseComponent();
    }
  }

  private sealed class SetupSpa(IWebServerApiService webServerApiService) : ISpaTestApplication, IDisposable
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
      ClaimsIdentity claimsIdentity = new(
      [
        new Claim(ClaimTypes.Name, "admin"),
        new Claim(IdentitySessionAuthenticationStateProvider.PrincipalIdClaimType, "admin-id"),
        new Claim(PermissionIds.ClaimType, PermissionIds.SettingsWrite)
      ], authenticationType: "test");
      ServiceCollection serviceCollection = StaticRenderHost.CreateServices(userClaimsPrincipal: new ClaimsPrincipal(claimsIdentity));
      ILocalStorageService localStorageService = A.Fake<ILocalStorageService>();
      SiteSettingsState.Bookmark? savedBookmark = null;
      A.CallTo(() => localStorageService.SetItemAsync("setup.v1.admin-id", A<SiteSettingsState.Bookmark>._, A<CancellationToken>._))
        .Invokes(fakeObjectCall => savedBookmark = fakeObjectCall.GetArgument<SiteSettingsState.Bookmark>(1));
      A.CallTo(() => localStorageService.GetItemAsync<SiteSettingsState.Bookmark>("setup.v1.admin-id", A<CancellationToken>._))
        .ReturnsLazily(() => ValueTask.FromResult(savedBookmark));
      serviceCollection.AddSingleton(localStorageService);
      serviceCollection.AddScoped<IWebServerApiService>(_ => webServerApiService);
      return serviceCollection.BuildServiceProvider();
    }
  }

  private sealed class ScriptedWebServer : IWebServerApiService
  {
    public GetSiteSettings.Response? SettingsResponse { get; set; }

    public MarkAuthenticationSetupIntended.Response? MarkedResponse { get; set; }

    public List<string> MarkedItemIds { get; } = [];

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
        outcome = SettingsResponse;
      }
      else if (apiRequest is MarkAuthenticationSetupIntended.Command command)
      {
        MarkedItemIds.Add(command.ItemId);
        outcome = MarkedResponse;
        if (MarkedResponse is not null) SettingsResponse = Settings(MarkedResponse.Version, MarkedResponse.SetupChecklist, assistantEnabled: MarkedResponse.AssistantEnabled);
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
