#region Purpose
// Admin → Authentication edits a command copied from the stored site-settings response.
#endregion

#region Design
// HtmlRenderer's static host reports IsInteractive false, so it never runs the page's fetch.
// The shared InteractiveHtmlRenderer (infrastructure/) reports an interactive renderer and
// renders AuthenticationPage in the same scope that can seed or update the snapshot. The form attributes
// data-policy-version, data-entra-allow-bootstrap, and the accepted-tenant rows are the command.
// Command.From(SiteSettings) runs after the fetch, on Cancel, and after a successful save.
// A later SiteSettingsState arrives through ShouldReRender. An unedited command is replaced.
// An edited command stays and takes the new version when the policy fields are unchanged.
// Look up, Add, and Remove change the command. The stored response's tenant list stays put
// until Save. Save's own handler accepts the saved response with force, because ShouldReRender
// leaves a dirty command on the old version.
// The configured home tenant is a fixed first row (data-qa HomeTenant) with no Remove button; a
// stored entry with the same id folds into that row. AuthenticationPage.HomeTenantEntry builds it.
// The setup checklist is Admin → Setup (task 615): this page renders none of it, even when the
// stored response carries rows, and keeps the control element ids the rows link to.
#endregion

namespace AuthenticationPageDraft_;

[TestTag("Unit")]
internal class AuthenticationDraft_Should_
{
  [ExternalId("Microsoft Entra mints the tenant id.")]
  private static readonly Guid TenantId = Guid.Parse("11111111-2222-3333-4444-555555555555");

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<AuthenticationDraft_Should_>();

  public static async Task Copy_The_Response_Into_The_Command_On_Open()
  {
    ScriptedWebServer scriptedWebServer = new()
    {
      SettingsResponse = Settings(version: 4, tenants: [new EntraAcceptedTenant(TenantId, "contoso.com")]),
    };
    using DraftSpa draftSpa = new(scriptedWebServer);
    using SpaTestScope spaTestScope = SpaTestScope.Create(draftSpa);

    string html = await RenderAsync(spaTestScope);

    html.ShouldContain("data-policy-version=\"4\"");
    html.ShouldContain("data-entra-sign-in-enabled=\"true\"");
    html.ShouldContain("data-entra-allow-bootstrap=\"false\"");
    html.ShouldContain("data-qa=\"AuthenticationCancel\"");
    html.ShouldContain(AuthenticationPage.FormatAcceptedTenant(new EntraAcceptedTenant(TenantId, "contoso.com")));
    html.ShouldNotContain("data-qa=\"AuthenticationSetupChecklist\"");
    spaTestScope.Store.GetState<SiteSettingsState>().SiteSettingsResponse.ShouldNotBeNull().EntraAcceptedTenants
      .ShouldBe([new EntraAcceptedTenant(TenantId, "contoso.com")]);
  }

  public static async Task Cancel_Restores_The_Snapshot()
  {
    ScriptedWebServer scriptedWebServer = new() { SettingsResponse = Settings(version: 3) };
    using DraftSpa draftSpa = new(scriptedWebServer);
    using SpaTestScope spaTestScope = SpaTestScope.Create(draftSpa);

    string html = await RenderAsync(spaTestScope, authenticationPage =>
    {
      SetAllowBootstrap(authenticationPage, true);
      Invoke(authenticationPage, "HandleCancel");
      return Task.CompletedTask;
    });

    html.ShouldContain("data-entra-allow-bootstrap=\"false\"");
    html.ShouldContain("data-policy-version=\"3\"");
  }

  public static async Task Apply_A_Looked_Up_Tenant_To_The_Command()
  {
    ScriptedWebServer scriptedWebServer = new()
    {
      SettingsResponse = Settings(version: 2),
      Lookups = [new ResolveEntraTenant.Response(TenantId, "contoso.com")],
    };
    using DraftSpa draftSpa = new(scriptedWebServer);
    using SpaTestScope spaTestScope = SpaTestScope.Create(draftSpa);

    string html = await RenderAsync(spaTestScope, authenticationPage =>
    {
      SetText(authenticationPage, "DomainDraft", "contoso.com");
      return InvokeAsync(authenticationPage, "LookUpAsync");
    });

    html.ShouldContain(AuthenticationPage.FormatAcceptedTenant(new EntraAcceptedTenant(TenantId, "contoso.com")));
    SiteSettingsState siteSettingsState = spaTestScope.Store.GetState<SiteSettingsState>();
    siteSettingsState.ResolvedEntraAcceptedTenant.ShouldBe(new EntraAcceptedTenant(TenantId, "contoso.com"));
    siteSettingsState.SiteSettingsResponse.ShouldNotBeNull().EntraAcceptedTenants.ShouldBeEmpty();
    scriptedWebServer.LookupCalls.ShouldBe(1);
  }

  public static async Task Add_And_Remove_Edit_The_Command()
  {
    ScriptedWebServer scriptedWebServer = new() { SettingsResponse = Settings(version: 2) };
    using DraftSpa draftSpa = new(scriptedWebServer);
    using SpaTestScope spaTestScope = SpaTestScope.Create(draftSpa);
    string formatted = AuthenticationPage.FormatAcceptedTenant(EntraAcceptedTenant.IdOnly(TenantId));

    string added = await RenderAsync(spaTestScope, authenticationPage =>
    {
      SetText(authenticationPage, "GuidDraft", TenantId.ToString("D"));
      Invoke(authenticationPage, "AddTenant");
      return Task.CompletedTask;
    });
    added.ShouldContain(formatted);
    spaTestScope.Store.GetState<SiteSettingsState>().SiteSettingsResponse.ShouldNotBeNull().EntraAcceptedTenants.ShouldBeEmpty();

    string removed = await RenderAsync(spaTestScope, authenticationPage =>
    {
      SetText(authenticationPage, "GuidDraft", TenantId.ToString("D"));
      Invoke(authenticationPage, "AddTenant");
      Invoke(authenticationPage, "RemoveTenant", TenantId);
      return Task.CompletedTask;
    });
    removed.ShouldNotContain(formatted);
  }

  public static async Task Keep_An_Unsaved_Edit_And_Take_The_New_Version()
  {
    ScriptedWebServer scriptedWebServer = new()
    {
      SettingsResponse = Settings(version: 3),
      RenamedResponse = new UpdateAssistantName.Response("Nia", 9),
    };
    using DraftSpa draftSpa = new(scriptedWebServer);
    using SpaTestScope spaTestScope = SpaTestScope.Create(draftSpa);

    string html = await RenderAsync(spaTestScope, async authenticationPage =>
    {
      SetAllowBootstrap(authenticationPage, true);
      await spaTestScope.Send
      (
        new SiteSettingsState.UpdateAssistantNameActionSet.Action
        (
          new UpdateAssistantName.Command { AssistantName = "Nia", Version = 3 }
        )
      );
    });

    html.ShouldContain("data-entra-allow-bootstrap=\"true\"");
    html.ShouldContain("data-policy-version=\"9\"");
    html.ShouldContain("data-entra-sign-in-enabled=\"true\"");
  }

  public static async Task Keep_The_Old_Version_When_The_Stored_Policy_Changes()
  {
    ScriptedWebServer scriptedWebServer = new()
    {
      SettingsResponse = Settings(version: 3),
      SavedResponse = Saved(signIn: false, bootstrap: false, version: 8),
    };
    using DraftSpa draftSpa = new(scriptedWebServer);
    using SpaTestScope spaTestScope = SpaTestScope.Create(draftSpa);

    string html = await RenderAsync(spaTestScope, async authenticationPage =>
    {
      SetAllowBootstrap(authenticationPage, true);
      await spaTestScope.Send
      (
        new SiteSettingsState.UpdateSiteSettingsActionSet.Action(PolicyCommand(signIn: false, version: 3))
      );
    });

    html.ShouldContain("data-entra-allow-bootstrap=\"true\"");
    html.ShouldContain("data-entra-sign-in-enabled=\"true\"");
    html.ShouldContain("data-policy-version=\"3\"");
    html.ShouldNotContain("data-policy-version=\"8\"");
  }

  public static async Task Move_The_Form_To_The_Saved_Response()
  {
    ScriptedWebServer scriptedWebServer = new()
    {
      SettingsResponse = Settings(version: 3),
      SavedResponse = Saved(signIn: true, bootstrap: true, version: 8),
    };
    using DraftSpa draftSpa = new(scriptedWebServer);
    using SpaTestScope spaTestScope = SpaTestScope.Create(draftSpa);

    string html = await RenderAsync(spaTestScope, authenticationPage =>
    {
      SetAllowBootstrap(authenticationPage, true);
      return InvokeAsync(authenticationPage, "HandleValidSubmit");
    });

    html.ShouldContain("data-entra-allow-bootstrap=\"true\"");
    html.ShouldContain("data-policy-version=\"8\"");
    spaTestScope.Store.GetState<SiteSettingsState>().SiteSettingsResponse.ShouldNotBeNull().Version.ShouldBe(8);
  }

  public static async Task Never_Render_The_Setup_Checklist_And_Keep_The_Control_Anchors()
  {
    AuthenticationSetupChecklistItem authenticationSetupChecklistItem = new(
      "new-passkey-accounts-open",
      "Anyone can create an account with a passkey, without Microsoft 365.",
      "/Admin/Authentication",
      "setup-passkey-audience",
      dismissable: true);
    ScriptedWebServer scriptedWebServer = new()
    {
      SettingsResponse = Settings(version: 4, checklist: [authenticationSetupChecklistItem]),
    };
    using DraftSpa draftSpa = new(scriptedWebServer);
    using SpaTestScope spaTestScope = SpaTestScope.Create(draftSpa);

    string html = await RenderAsync(spaTestScope);

    html.ShouldNotContain("SetupChecklist");
    html.ShouldNotContain("AuthenticationSetupChecklist");
    html.ShouldNotContain("data-setup-item");
    html.ShouldNotContain("Anyone can create an account with a passkey, without Microsoft 365.");
    html.ShouldNotContain("This is intended");
    foreach (string anchor in new[]
    {
      "setup-passkey-audience", "setup-offer-microsoft-365", "setup-accepted-tenants", "setup-allow-bootstrap", "setup-tenant-mode",
    })
    {
      html.ShouldContain($"id=\"{anchor}\"");
    }
  }

  public static async Task Show_The_Home_Tenant_As_A_Fixed_Row_Without_Remove()
  {
    ScriptedWebServer scriptedWebServer = new() { SettingsResponse = Settings(version: 2, homeTenantId: TenantId) };
    using DraftSpa draftSpa = new(scriptedWebServer);
    using SpaTestScope spaTestScope = SpaTestScope.Create(draftSpa);

    string html = await RenderAsync(spaTestScope);

    html.ShouldContain("data-qa=\"HomeTenant\"");
    html.ShouldContain($"data-tenant-id=\"{TenantId:D}\"");
    html.ShouldContain("Home tenant from configuration. Always accepted.");
    html.ShouldMatch("""data-qa="TenantAcceptanceHelp"[^<]*RegistrationHomeTenantId""");
    html.ShouldNotContain("data-qa=\"AcceptedTenantRemove\"");
  }

  public static async Task Show_A_Stored_Entry_For_The_Home_Tenant_Once()
  {
    ScriptedWebServer scriptedWebServer = new()
    {
      SettingsResponse = Settings(version: 2, tenants: [new EntraAcceptedTenant(TenantId, "contoso.com")], homeTenantId: TenantId),
    };
    using DraftSpa draftSpa = new(scriptedWebServer);
    using SpaTestScope spaTestScope = SpaTestScope.Create(draftSpa);

    string html = await RenderAsync(spaTestScope);

    html.ShouldContain("data-qa=\"HomeTenant\"");
    html.ShouldNotContain("data-qa=\"AcceptedTenant\"");
    html.ShouldNotContain("data-qa=\"AcceptedTenantRemove\"");
    html.Split(AuthenticationPage.FormatAcceptedTenant(new EntraAcceptedTenant(TenantId, "contoso.com"))).Length.ShouldBe(2);
  }

  public static async Task Omit_The_Home_Tenant_Row_Without_A_Home_Tenant()
  {
    ScriptedWebServer scriptedWebServer = new()
    {
      SettingsResponse = Settings(version: 2, tenants: [new EntraAcceptedTenant(TenantId, "contoso.com")]),
    };
    using DraftSpa draftSpa = new(scriptedWebServer);
    using SpaTestScope spaTestScope = SpaTestScope.Create(draftSpa);

    string html = await RenderAsync(spaTestScope);

    html.ShouldNotContain("data-qa=\"HomeTenant\"");
    html.ShouldContain("data-qa=\"AcceptedTenant\"");
  }

  public static Task HomeTenantEntry_Should_Pick_Stored_Domain_Then_Configuration_Domain_Then_Bare_Id()
  {
    EntraAcceptedTenant storedEntraAcceptedTenant = new(TenantId, "stored.example.com");
    AuthenticationPage.HomeTenantEntry(null, "config.example.com", [storedEntraAcceptedTenant]).ShouldBeNull();
    AuthenticationPage.HomeTenantEntry(TenantId, "config.example.com", [storedEntraAcceptedTenant]).ShouldBe(storedEntraAcceptedTenant);
    AuthenticationPage.HomeTenantEntry(TenantId, "config.example.com", []).ShouldBe(new EntraAcceptedTenant(TenantId, "config.example.com"));
    AuthenticationPage.HomeTenantEntry(TenantId, null, [EntraAcceptedTenant.IdOnly(TenantId)]).ShouldBe(EntraAcceptedTenant.IdOnly(TenantId));
    AuthenticationPage.HomeTenantEntry(TenantId, "not a domain", []).ShouldBe(EntraAcceptedTenant.IdOnly(TenantId));
    return Task.CompletedTask;
  }

  private static GetSiteSettings.Response Settings
  (
    long version,
    List<EntraAcceptedTenant>? tenants = null,
    List<AuthenticationSetupChecklistItem>? checklist = null,
    [ExternalId("Microsoft Entra mints the tenant id.")] Guid? homeTenantId = null
  ) =>
    new(
      configurationHomeTenantId: homeTenantId,
      microsoft365Wired: homeTenantId is not null,
      entraSignInEnabled: true,
      entraAllowBootstrap: false,
      passkeyPromptMode: PasskeyPromptMode.Soft,
      assistantName: "Akili",
      version: version,
      entraAcceptedTenants: tenants,
      setupChecklist: checklist);

  private static UpdateSiteSettings.Response Saved(bool signIn, bool bootstrap, long version) =>
    new(
      entraSignInEnabled: signIn,
      entraAllowBootstrap: bootstrap,
      passkeyPromptMode: PasskeyPromptMode.Soft,
      assistantName: "Akili",
      version: version);

  private static UpdateSiteSettings.Command PolicyCommand(bool signIn, long version) =>
    new()
    {
      EntraSignInEnabled = signIn,
      EntraAllowBootstrap = false,
      PasskeyPromptMode = PasskeyPromptMode.Soft,
      EntraTenantAcceptanceMode = EntraTenantAcceptanceMode.Restricted,
      Version = version,
    };

  private static async Task<string> RenderAsync
  (
    SpaTestScope spaTestScope,
    Func<AuthenticationPage, Task>? afterOpen = null
  )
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
      AuthenticationPage authenticationPage = pageCapture.AuthenticationPage ?? throw new InvalidOperationException("AuthenticationPage did not render.");
      if (afterOpen is not null)
      {
        await afterOpen(authenticationPage);
        await interactiveHtmlRenderer.Dispatcher.InvokeAsync(() => { });
      }

      return WebUtility.HtmlDecode(htmlRootComponent.ToHtmlString());
    });
    return html;
  }

  private static void SetAllowBootstrap(AuthenticationPage authenticationPage, bool value)
  {
    UpdateSiteSettings.Command command = (UpdateSiteSettings.Command)Property(authenticationPage, "Command");
    command.EntraAllowBootstrap = value;
  }

  private static void SetText(AuthenticationPage authenticationPage, string propertyName, string value)
  {
    PropertyInfo propertyInfo = PropertyInfoOf(authenticationPage, propertyName);
    propertyInfo.SetValue(authenticationPage, value);
  }

  private static object Property(AuthenticationPage authenticationPage, string name)
  {
    PropertyInfo propertyInfo = PropertyInfoOf(authenticationPage, name);
    return propertyInfo.GetValue(authenticationPage) ?? throw new InvalidOperationException(name);
  }

  private static PropertyInfo PropertyInfoOf(AuthenticationPage authenticationPage, string name) =>
    authenticationPage.GetType().GetProperty(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)
      ?? throw new InvalidOperationException(name);

  private static void Invoke(AuthenticationPage authenticationPage, string methodName, params object?[] args)
  {
    MethodInfo methodInfo = Method(authenticationPage, methodName, args);
    methodInfo.Invoke(authenticationPage, args);
    StateHasChanged(authenticationPage);
  }

  private static async Task InvokeAsync(AuthenticationPage authenticationPage, string methodName)
  {
    MethodInfo methodInfo = Method(authenticationPage, methodName);
    Task task = (Task?)methodInfo.Invoke(authenticationPage, null) ?? throw new InvalidOperationException(methodName);
    await task;
    StateHasChanged(authenticationPage);
  }

  private static MethodInfo Method(AuthenticationPage authenticationPage, string methodName, object?[]? args = null)
  {
    Type[] types = args is null ? [] : args.Select(static arg => arg?.GetType() ?? typeof(object)).ToArray();
    MethodInfo? methodInfo = types.Length == 0
      ? authenticationPage.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic)
      : authenticationPage.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic, types);
    return methodInfo ?? throw new InvalidOperationException(methodName);
  }

  private static void StateHasChanged(AuthenticationPage authenticationPage)
  {
    MethodInfo renderMethodInfo = typeof(ComponentBase).GetMethod
    (
      "StateHasChanged",
      BindingFlags.Instance | BindingFlags.NonPublic
    ) ?? throw new InvalidOperationException("StateHasChanged");
    renderMethodInfo.Invoke(authenticationPage, null);
  }

  private sealed class PageCapture
  {
    public AuthenticationPage? AuthenticationPage { get; set; }
  }

  private sealed class PageHost : ComponentBase
  {
    [Parameter] public PageCapture? PageCapture { get; set; }

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
      builder.OpenComponent<CascadingAuthenticationState>(0);
      builder.AddAttribute(1, "ChildContent", (RenderFragment)(childRenderTreeBuilder =>
      {
        childRenderTreeBuilder.OpenComponent<AuthenticationPage>(0);
        childRenderTreeBuilder.AddComponentReferenceCapture(1, instance =>
        {
          if (PageCapture is not null)
          {
            PageCapture.AuthenticationPage = (AuthenticationPage)instance;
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

    public UpdateSiteSettings.Response? SavedResponse { get; set; }

    public IReadOnlyList<ResolveEntraTenant.Response> Lookups { get; set; } = [];

    public int LookupCalls { get; private set; }

    public Task<OneOf<TResponse, FileResponse, SharedProblemDetails>> GetResponse<TResponse>
    (
      IApiRequest apiRequest,
      CancellationToken cancellationToken
    ) where TResponse : class
    {
      _ = apiRequest;
      _ = cancellationToken;
      object? outcome = null;
      if (typeof(TResponse) == typeof(GetSiteSettings.Response))
      {
        outcome = SettingsResponse;
      }
      else if (typeof(TResponse) == typeof(UpdateAssistantName.Response))
      {
        outcome = RenamedResponse;
      }
      else if (typeof(TResponse) == typeof(UpdateSiteSettings.Response))
      {
        outcome = SavedResponse;
      }
      else if (typeof(TResponse) == typeof(ResolveEntraTenant.Response))
      {
        outcome = Lookups[LookupCalls];
        LookupCalls++;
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
