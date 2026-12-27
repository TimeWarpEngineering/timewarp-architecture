#region Purpose
// PrincipalDetailPage reports role and agent-scope dirty bits, then clears them on dispose.
#endregion

#region Design
// The suite project is not a standalone Jaribu runfile. The page copies both
// sets from OpenPrincipal. Checkbox handlers mutate those sets. A successful save on the same route reopens
// the principal and recopies that one set. Disposal goes through the renderer, which
// calls DisposeAsync and not Dispose. That path clears both keys and releases the store
// subscription. Delayed loads and saves exercise route reuse. A stored role draft renders its checkbox checked after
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
    await using PageSession pageSession = await PageSession.Open(new ScriptedWebServer(), draftPrincipalId: SamplePrincipalId);
    string before = await pageSession.Markup();
    Checkbox(before, "Administrator").ShouldNotContain("checked");

    await pageSession.AfterRender();
    string after = await pageSession.Markup();
    Checkbox(after, "Administrator").ShouldContain("checked=\"true\"");
    pageSession.UnsavedChangesState.IsDirty(Roles).ShouldBeTrue();
    pageSession.UnsavedChangesState.IsDirty(Scopes).ShouldBeFalse();
  }

  public static async Task SwitchingPrincipal_Should_KeepTheSurvivorsStoredRoleDraft()
  {
    PrincipalId survivorPrincipalId = PrincipalId.New();
    ScriptedWebServer scriptedWebServer = new();
    await using PageSession pageSession = await PageSession.Open(scriptedWebServer, draftPrincipalId: survivorPrincipalId);
    await pageSession.AfterRender();
    await pageSession.Call("OnRoleSelected", RoleIds.MemberRoleId, true);
    await pageSession.Call("OnAgentScopeSelected", AgentScopes.IdentityRead, true);
    await pageSession.AfterRender();
    pageSession.UnsavedChangesState.IsDirty(Roles).ShouldBeTrue();

    TaskCompletionSource loadTaskCompletionSource = new(TaskCreationOptions.RunContinuationsAsynchronously);
    scriptedWebServer.Delay = loadTaskCompletionSource.Task;
    Task navigation = pageSession.Navigate(survivorPrincipalId);
    try
    {
      await pageSession.AfterRender();
      navigation.IsCompleted.ShouldBeFalse();
      await pageSession.FlushDrafts();
      pageSession.Drafts[Roles + ":" + survivorPrincipalId].DraftJson.ShouldBe(FormDraftJson.OfGuids([RoleIds.AdministratorRoleId.Value]));
      pageSession.Drafts.ContainsKey(Scopes + ":" + survivorPrincipalId).ShouldBeFalse();
    }
    finally
    {
      loadTaskCompletionSource.SetResult();
      await navigation;
    }

    await pageSession.AfterRender();
    string markup = await pageSession.Markup();
    Checkbox(markup, "Administrator").ShouldContain("checked=\"true\"");
    Checkbox(markup, "Member").ShouldNotContain("checked");
    pageSession.UnsavedChangesState.IsDirty(Roles).ShouldBeTrue();
    pageSession.UnsavedChangesState.IsDirty(Scopes).ShouldBeFalse();
  }

  public static Task SwitchingDuringRoleSave_Should_KeepTheSurvivorOpen() =>
    SwitchDuringSave("OnSave", "OnRoleSelected", RoleIds.MemberRoleId);

  public static Task SwitchingDuringScopeSave_Should_KeepTheSurvivorOpen() =>
    SwitchDuringSave("OnSaveAgentScopes", "OnAgentScopeSelected", AgentScopes.IdentityRead);

  public static Task ReturningDuringRoleSave_Should_WaitForDrafts() =>
    SwitchDuringSave("OnSave", "OnRoleSelected", RoleIds.MemberRoleId, returnToOriginal: true);

  public static Task ReturningDuringScopeSave_Should_WaitForDrafts() =>
    SwitchDuringSave("OnSaveAgentScopes", "OnAgentScopeSelected", AgentScopes.IdentityRead, returnToOriginal: true);

  public static async Task ReopeningCachedPrincipal_Should_WaitForDrafts()
  {
    ScriptedWebServer scriptedWebServer = new();
    await using PageSession pageSession = await PageSession.Open(scriptedWebServer);
    TaskCompletionSource reloadTaskCompletionSource = new(TaskCreationOptions.RunContinuationsAsynchronously);
    scriptedWebServer.Delay = reloadTaskCompletionSource.Task;
    HtmlRootComponent reopenedHtmlRootComponent = await pageSession.Reopen();
    try
    {
      reopenedHtmlRootComponent.QuiescenceTask.IsCompleted.ShouldBeFalse();
      pageSession.PrincipalState.CurrentPrincipalDetailDto.ShouldNotBeNull().PrincipalId.ShouldBe(SamplePrincipalId);
      ShouldHideEditors(await pageSession.Markup(reopenedHtmlRootComponent));
    }
    finally
    {
      reloadTaskCompletionSource.SetResult();
      await reopenedHtmlRootComponent.QuiescenceTask;
    }

    string loaded = await pageSession.Markup(reopenedHtmlRootComponent);
    loaded.ShouldContain("SavePrincipalRoles");
    loaded.ShouldContain("SavePrincipalAgentScopes");
  }

  private static void ShouldHideEditors(string markup)
  {
    markup.ShouldNotContain("<fluent-checkbox");
    markup.ShouldNotContain("SavePrincipalRoles");
    markup.ShouldNotContain("SavePrincipalAgentScopes");
  }

  private static async Task SwitchDuringSave(string saveMethod, string selectMethod, object selection, bool returnToOriginal = false)
  {
    PrincipalId survivorPrincipalId = PrincipalId.New();
    ScriptedWebServer scriptedWebServer = new();
    await using PageSession pageSession = await PageSession.Open(scriptedWebServer);
    string before = await pageSession.Markup();
    before.ShouldContain("SavePrincipalRoles");
    before.ShouldContain("SavePrincipalAgentScopes");
    await pageSession.Call(selectMethod, selection, true);
    TaskCompletionSource saveTaskCompletionSource = new(TaskCreationOptions.RunContinuationsAsynchronously);
    scriptedWebServer.Delay = saveTaskCompletionSource.Task;
    Task save = pageSession.Call(saveMethod, SamplePrincipalId);
    Task navigation = pageSession.Navigate(survivorPrincipalId);
    Task back = Task.CompletedTask;
    try
    {
      await pageSession.AfterRender();
      save.IsCompleted.ShouldBeFalse();
      pageSession.PrincipalDetailPage.PrincipalId.ShouldBe(survivorPrincipalId.Value);
      pageSession.PrincipalState.CurrentPrincipalDetailDto.ShouldNotBeNull().PrincipalId.ShouldBe(SamplePrincipalId);
      string pending = await pageSession.Markup();
      pending.ShouldNotContain("AdminPrincipalStatus");
      ShouldHideEditors(pending);
      if (returnToOriginal)
      {
        back = pageSession.Navigate(SamplePrincipalId);
        await pageSession.AfterRender();
        save.IsCompleted.ShouldBeFalse();
        pageSession.PrincipalDetailPage.PrincipalId.ShouldBe(SamplePrincipalId.Value);
        pageSession.PrincipalState.CurrentPrincipalDetailDto.ShouldNotBeNull().PrincipalId.ShouldBe(SamplePrincipalId);
        ShouldHideEditors(await pageSession.Markup());
      }
    }
    finally
    {
      saveTaskCompletionSource.SetResult();
      await Task.WhenAll(save, navigation, back);
    }

    pageSession.PrincipalState.CurrentPrincipalDetailDto.ShouldNotBeNull().PrincipalId.ShouldBe(returnToOriginal ? SamplePrincipalId : survivorPrincipalId);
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

    public PrincipalState PrincipalState => Store.GetState<PrincipalState>();

    public UnsavedChangesState UnsavedChangesState => Store.GetState<UnsavedChangesState>();

    public static async Task<PageSession> Open(ScriptedWebServer scriptedWebServer, PrincipalId? draftPrincipalId = null)
    {
      ClaimsIdentity claimsIdentity = new([new Claim(ClaimTypes.Name, "admin")], authenticationType: "test");
      claimsIdentity.AddClaim(new Claim(PermissionIds.ClaimType, PermissionIds.AdminPrincipalsManage));

      ClaimsPrincipal userClaimsPrincipal = new(claimsIdentity);
      ServiceCollection serviceCollection = StaticRenderHost.CreateServices(userClaimsPrincipal: userClaimsPrincipal);
      serviceCollection.AddScoped<IWebServerApiService>(_ => scriptedWebServer);
      if (draftPrincipalId.HasValue)
      {
        serviceCollection.AddScoped<FormDraftSession>();
      }

      ServiceProvider serviceProvider = serviceCollection.BuildServiceProvider();
      IServiceScope serviceScope = serviceProvider.CreateScope();
      if (draftPrincipalId.HasValue)
      {
        await SeedRoleDraft(serviceScope.ServiceProvider, userClaimsPrincipal, draftPrincipalId.Value);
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

    public IReadOnlyDictionary<string, FormDraftEntry> Drafts => Store.GetState<FormDraftState>().Drafts;

    public Task FlushDrafts() =>
      InteractiveHtmlRenderer.Dispatcher.InvokeAsync(() => ServiceScope.ServiceProvider.GetRequiredService<FormDraftSession>().FlushAsync());

    public Task Navigate(PrincipalId principalId) =>
      InteractiveHtmlRenderer.Dispatcher.InvokeAsync(() => PrincipalDetailPage.SetParametersAsync(
        ParameterView.FromDictionary(new Dictionary<string, object?> { ["PrincipalId"] = principalId.Value })));

    public Task<HtmlRootComponent> Reopen() =>
      InteractiveHtmlRenderer.Dispatcher.InvokeAsync(() => InteractiveHtmlRenderer.BeginRenderingComponent(
        typeof(PageHost),
        ParameterView.FromDictionary(new Dictionary<string, object?> { [nameof(PageHost.RouteGuid)] = SamplePrincipalId.Value })));

    public Task<string> Markup(HtmlRootComponent? htmlRootComponent = null) =>
      InteractiveHtmlRenderer.Dispatcher.InvokeAsync(() => WebUtility.HtmlDecode((htmlRootComponent ?? HtmlRootComponent).ToHtmlString()));

    private static async Task SeedRoleDraft(IServiceProvider serviceProvider, ClaimsPrincipal userClaimsPrincipal, PrincipalId draftPrincipalId)
    {
      IStore store = serviceProvider.GetRequiredService<IStore>();
      await store.WaitForInitializationAsync<FormDraftState>();
      string principalId = AskReferenceState.PrincipalIdOf(userClaimsPrincipal);
      FormDraftState formDraftState = store.GetState<FormDraftState>();
      await formDraftState.SessionChanged(principalId);
      string baseline = FormDraftJson.OfGuids([]);
      string draft = FormDraftJson.OfGuids([RoleIds.AdministratorRoleId.Value]);
      await formDraftState.SaveDraft(Roles + ":" + draftPrincipalId.ToString(), principalId, draft, baseline);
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

    public Task Delay { get; set; } = Task.CompletedTask;

    public async Task<OneOf<TResponse, FileResponse, SharedProblemDetails>> GetResponse<TResponse>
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

      await Delay.WaitAsync(cancellationToken);
      object response = apiRequest switch
      {
        GetPrincipal.Query query => new GetPrincipal.Response(Detail(query.PrincipalId)),
        SetPrincipalRoles.Command => new SetPrincipalRoles.Response([.. RoleIds]),
        SetPrincipalAgentScopes.Command => new SetPrincipalAgentScopes.Response([.. Scopes]),
        _ => throw new InvalidOperationException("No scripted response for " + apiRequest.GetType().Name + "."),
      };
      return (TResponse)response;
    }

    private GetPrincipal.PrincipalDetailDto Detail(PrincipalId principalId) =>
      new(
        principalId,
        PrincipalKind.Human,
        TrustTier.Keyed,
        isActive: true,
        isQuarantined: false,
        roleIds: [.. RoleIds],
        agentScopeGrants: [.. Scopes]);
  }
}
