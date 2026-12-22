#region Purpose
// PrincipalDetailPage reports role and agent-scope dirty bits, then clears them on dispose.
#endregion

#region Design
// The suite project is not a standalone Jaribu runfile. The page copies both
// sets from OpenPrincipal. Checkbox handlers mutate those sets. A successful save reopens
// the principal and recopies that one set. Disposal goes through the renderer, which
// calls DisposeAsync and not Dispose. That path clears both keys and releases the store
// subscription. No navigation. A stored role draft renders its checkbox checked after
// OnAfterRenderAsync and leaves that key dirty. The markup before that step does not.
#endregion

namespace PrincipalDetailDirty_;

[TestTag("Unit")]
internal class PrincipalDetailPage_Dirty_Should_
{
  private static readonly PrincipalId SamplePrincipalId = PrincipalId.From(Guid.Parse("6c1d5b1f-8d7c-4e54-8b65-203e2d1b0f12"));

  private static readonly string Roles =
    FormSuggestionState.KeyFor(typeof(PrincipalState.SetPrincipalRolesActionSet.Action));

  private static readonly string Scopes =
    FormSuggestionState.KeyFor(typeof(PrincipalState.SetPrincipalAgentScopesActionSet.Action));

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<PrincipalDetailPage_Dirty_Should_>();

  public static async Task Edit_Undo_Save_And_Dispose_Should_FlipEachKey()
  {
    ScriptedWebServer scriptedWebServer = new();
    await using PageSession pageSession = await PageSession.Open(scriptedWebServer);

    await pageSession.AfterRender();
    pageSession.UnsavedChangesState.IsDirty(Roles).ShouldBeFalse();
    pageSession.UnsavedChangesState.IsDirty(Scopes).ShouldBeFalse();

    await pageSession.Call("OnRoleSelected", RoleIds.MemberRoleId, true);
    await pageSession.AfterRender();
    pageSession.UnsavedChangesState.IsDirty(Roles).ShouldBeTrue();
    pageSession.UnsavedChangesState.IsDirty(Scopes).ShouldBeFalse();

    await pageSession.Call("OnRoleSelected", RoleIds.MemberRoleId, false);
    await pageSession.AfterRender();
    pageSession.UnsavedChangesState.IsDirty(Roles).ShouldBeFalse();

    await pageSession.Call("OnAgentScopeSelected", AgentScopes.IdentityRead, true);
    await pageSession.AfterRender();
    pageSession.UnsavedChangesState.IsDirty(Scopes).ShouldBeTrue();
    pageSession.UnsavedChangesState.IsDirty(Roles).ShouldBeFalse();

    await pageSession.Call("OnAgentScopeSelected", AgentScopes.IdentityRead, false);
    await pageSession.AfterRender();
    pageSession.UnsavedChangesState.IsDirty(Scopes).ShouldBeFalse();

    await pageSession.Call("OnRoleSelected", RoleIds.MemberRoleId, true);
    await pageSession.Call("OnAgentScopeSelected", AgentScopes.DemoInvoke, true);
    await pageSession.AfterRender();
    pageSession.UnsavedChangesState.IsDirty(Roles).ShouldBeTrue();
    pageSession.UnsavedChangesState.IsDirty(Scopes).ShouldBeTrue();

    await pageSession.Call("OnSave", SamplePrincipalId);
    await pageSession.AfterRender();
    pageSession.UnsavedChangesState.IsDirty(Roles).ShouldBeFalse();
    pageSession.UnsavedChangesState.IsDirty(Scopes).ShouldBeTrue();

    await pageSession.Call("OnSaveAgentScopes", SamplePrincipalId);
    await pageSession.AfterRender();
    pageSession.UnsavedChangesState.IsDirty(Roles).ShouldBeFalse();
    pageSession.UnsavedChangesState.IsDirty(Scopes).ShouldBeFalse();

    await pageSession.Call("OnRoleSelected", RoleIds.AdministratorRoleId, true);
    await pageSession.Call("OnAgentScopeSelected", AgentScopes.FeedbackRead, true);
    await pageSession.AfterRender();
    pageSession.UnsavedChangesState.IsDirty(Roles).ShouldBeTrue();
    pageSession.UnsavedChangesState.IsDirty(Scopes).ShouldBeTrue();
    await pageSession.ReleaseComponents();
    pageSession.UnsavedChangesState.IsDirty(Roles).ShouldBeFalse();
    pageSession.UnsavedChangesState.IsDirty(Scopes).ShouldBeFalse();
    ComponentStateDisposal.ShouldHaveReleasedStoreSubscription(pageSession.PrincipalDetailPage);
  }

  public static async Task RestoredRoleDraft_Should_RenderCheckedAndStayDirty()
  {
    await using PageSession pageSession = await PageSession.Open(new ScriptedWebServer(), restoreDraft: true);
    string before = await pageSession.Markup();
    Checkbox(before, "Administrator").ShouldNotContain("checked");

    await pageSession.AfterRender();
    string after = await pageSession.Markup();
    Checkbox(after, "Administrator").ShouldContain("checked=\"true\"");
    pageSession.UnsavedChangesState.IsDirty(Roles).ShouldBeTrue();
    pageSession.UnsavedChangesState.IsDirty(Scopes).ShouldBeFalse();
  }

  private static string Checkbox(string html, string label)
  {
    int text = html.IndexOf(">" + label + "<", StringComparison.Ordinal);
    text.ShouldBeGreaterThan(-1, label);
    int start = html.IndexOf("<fluent-checkbox", text, StringComparison.Ordinal);
    start.ShouldBeGreaterThan(-1, label);
    int end = html.IndexOf('>', start, StringComparison.Ordinal);
    return html.Substring(start, end - start + 1);
  }

  private sealed class PageSession : IAsyncDisposable
  {
    private readonly ServiceProvider ServiceProvider;
    private readonly IServiceScope ServiceScope;
    private readonly InteractiveHtmlRenderer InteractiveHtmlRenderer;
    private readonly HtmlRootComponent HtmlRootComponent;

    private PageSession
    (
      ServiceProvider serviceProvider,
      IServiceScope serviceScope,
      InteractiveHtmlRenderer interactiveHtmlRenderer,
      HtmlRootComponent htmlRootComponent,
      PrincipalDetailPage principalDetailPage
    )
    {
      ServiceProvider = serviceProvider;
      ServiceScope = serviceScope;
      InteractiveHtmlRenderer = interactiveHtmlRenderer;
      HtmlRootComponent = htmlRootComponent;
      PrincipalDetailPage = principalDetailPage;
      Store = serviceScope.ServiceProvider.GetRequiredService<IStore>();
    }

    public PrincipalDetailPage PrincipalDetailPage { get; }

    private IStore Store { get; }

    public UnsavedChangesState UnsavedChangesState => Store.GetState<UnsavedChangesState>();

    public static async Task<PageSession> Open(ScriptedWebServer scriptedWebServer, bool restoreDraft = false)
    {
      ClaimsIdentity claimsIdentity = new([new Claim(ClaimTypes.Name, "admin")], authenticationType: "test");
      if (restoreDraft)
      {
        claimsIdentity.AddClaim(new Claim(PermissionIds.ClaimType, PermissionIds.AdminPrincipalsManage));
      }

      ClaimsPrincipal userClaimsPrincipal = new(claimsIdentity);
      ServiceCollection serviceCollection = StaticRenderHost.CreateServices(userClaimsPrincipal: userClaimsPrincipal);
      serviceCollection.AddScoped<IWebServerApiService>(_ => scriptedWebServer);
      if (restoreDraft)
      {
        serviceCollection.AddScoped<FormDraftSession>();
      }

      ServiceProvider serviceProvider = serviceCollection.BuildServiceProvider();
      IServiceScope serviceScope = serviceProvider.CreateScope();
      if (restoreDraft)
      {
        await SeedRoleDraft(serviceScope.ServiceProvider, userClaimsPrincipal);
      }

      InteractiveHtmlRenderer interactiveHtmlRenderer = new(serviceScope.ServiceProvider, serviceScope.ServiceProvider.GetRequiredService<ILoggerFactory>());
      Capture capture = new();
      HtmlRootComponent htmlRootComponent = default;
      await interactiveHtmlRenderer.Dispatcher.InvokeAsync(async () =>
      {
        htmlRootComponent = interactiveHtmlRenderer.BeginRenderingComponent(
          typeof(PageHost),
          ParameterView.FromDictionary(new Dictionary<string, object?>
          {
            [nameof(PageHost.RouteGuid)] = SamplePrincipalId.Value,
            [nameof(PageHost.Capture)] = capture,
          }));
        await htmlRootComponent.QuiescenceTask;
      });
      PrincipalDetailPage principalDetailPage = capture.PrincipalDetailPage ?? throw new InvalidOperationException("PrincipalDetailPage did not render.");
      return new PageSession(serviceProvider, serviceScope, interactiveHtmlRenderer, htmlRootComponent, principalDetailPage);
    }

    public Task<string> Markup() =>
      InteractiveHtmlRenderer.Dispatcher.InvokeAsync(() => WebUtility.HtmlDecode(HtmlRootComponent.ToHtmlString()));

    private static async Task SeedRoleDraft(IServiceProvider serviceProvider, ClaimsPrincipal userClaimsPrincipal)
    {
      IStore store = serviceProvider.GetRequiredService<IStore>();
      await store.WaitForInitializationAsync<FormDraftState>();
      string principalId = AskReferenceState.PrincipalIdOf(userClaimsPrincipal);
      FormDraftState formDraftState = store.GetState<FormDraftState>();
      await formDraftState.SessionChanged(principalId);
      string baseline = FormDraftJson.OfGuids([]);
      string draft = FormDraftJson.OfGuids([RoleIds.AdministratorRoleId.Value]);
      await formDraftState.SaveDraft(Roles + ":" + SamplePrincipalId.ToString(), principalId, draft, baseline);
    }

    public Task ReleaseComponents() => ((IAsyncDisposable)InteractiveHtmlRenderer).DisposeAsync().AsTask();

    public Task AfterRender() =>
      InteractiveHtmlRenderer.Dispatcher.InvokeAsync(() => InteractiveHtmlRenderer.InvokeAfterRenderAsync(PrincipalDetailPage));

    public Task Call(string name, params object?[] args) =>
      InteractiveHtmlRenderer.Dispatcher.InvokeAsync(async () =>
      {
        MethodInfo methodInfo = typeof(PrincipalDetailPage).GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic)
          ?? throw new InvalidOperationException(name);
        object? result = methodInfo.Invoke(PrincipalDetailPage, args);
        if (result is Task task)
        {
          await task;
        }
      });

    public async ValueTask DisposeAsync()
    {
      await ((IAsyncDisposable)InteractiveHtmlRenderer).DisposeAsync();
      ServiceScope.Dispose();
      await ServiceProvider.DisposeAsync();
    }
  }

  private sealed class Capture
  {
    public PrincipalDetailPage? PrincipalDetailPage { get; set; }
  }

  private sealed class PageHost : ComponentBase
  {
    [Parameter] public Guid RouteGuid { get; set; }

    [Parameter] public Capture? Capture { get; set; }

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
      builder.OpenComponent<CascadingAuthenticationState>(0);
      builder.AddAttribute(1, "ChildContent", (RenderFragment)(childRenderTreeBuilder =>
      {
        childRenderTreeBuilder.OpenComponent<PrincipalDetailPage>(0);
        childRenderTreeBuilder.AddAttribute(1, "PrincipalId", RouteGuid);
        childRenderTreeBuilder.AddComponentReferenceCapture(2, instance =>
        {
          if (Capture is not null)
          {
            Capture.PrincipalDetailPage = (PrincipalDetailPage)instance;
          }
        });
        childRenderTreeBuilder.CloseComponent();
      }));
      builder.CloseComponent();
    }
  }

  private sealed class ScriptedWebServer : IWebServerApiService
  {
    private List<RoleId> RoleIds { get; } = [];

    private List<string> Scopes { get; } = [];

    public Task<OneOf<TResponse, FileResponse, SharedProblemDetails>> GetResponse<TResponse>
    (
      IApiRequest apiRequest,
      CancellationToken cancellationToken
    ) where TResponse : class
    {
      cancellationToken.ThrowIfCancellationRequested();
      if (apiRequest is SetPrincipalRoles.Command rolesCommand)
      {
        RoleIds.Clear();
        RoleIds.AddRange(rolesCommand.RoleIds);
      }

      if (apiRequest is SetPrincipalAgentScopes.Command scopesCommand)
      {
        Scopes.Clear();
        Scopes.AddRange(scopesCommand.Scopes);
      }

      object response = apiRequest switch
      {
        GetPrincipal.Query => new GetPrincipal.Response(Detail()),
        SetPrincipalRoles.Command => new SetPrincipalRoles.Response([.. RoleIds]),
        SetPrincipalAgentScopes.Command => new SetPrincipalAgentScopes.Response([.. Scopes]),
        _ => throw new InvalidOperationException("No scripted response for " + apiRequest.GetType().Name + "."),
      };
      return Task.FromResult<OneOf<TResponse, FileResponse, SharedProblemDetails>>((TResponse)response);
    }

    private GetPrincipal.PrincipalDetailDto Detail() =>
      new(
        SamplePrincipalId,
        PrincipalKind.Human,
        TrustTier.Keyed,
        isActive: true,
        isQuarantined: false,
        roleIds: [.. RoleIds],
        agentScopeGrants: [.. Scopes]);
  }
}
