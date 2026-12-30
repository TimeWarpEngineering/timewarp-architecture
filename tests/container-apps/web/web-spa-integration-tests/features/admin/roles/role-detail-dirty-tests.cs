#region Purpose
// RoleDetailPage hides editors for a missing role and reports permission and agent-scope dirty bits, then clears them on dispose.
#endregion

#region Design
// The suite project is not a standalone Jaribu runfile. InteractiveHtmlRenderer
// loads the role. StaticHtmlRenderer never calls OnAfterRenderAsync, so the test does.
// An edit, an undo back to the copied set, and a successful save each flip one key.
// The other key stays as it was. A stored permission draft is rendered as checked after
// OnAfterRenderAsync and leaves that key dirty; the markup before that step is the server set.
// Disposal goes through the renderer, which calls
// DisposeAsync and not Dispose. That path clears both keys and releases the store
// subscription. No navigation is dispatched.
#endregion

namespace RoleDetailDirty_;

[TestTag("Unit")]
internal class RoleDetailPage_Dirty_Should_
{
  private static readonly RoleId RoleId = RoleId.From(Guid.Parse("5b0c4a0e-7c6b-4d43-9a54-1f2d1c0a9e01"));

  private static readonly string Permissions =
    FormSuggestionState.KeyFor(typeof(RoleState.SetRolePermissionsActionSet.Action));

  private static readonly string Scopes =
    FormSuggestionState.KeyFor(typeof(RoleState.SetRoleAgentScopesActionSet.Action));

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<RoleDetailPage_Dirty_Should_>();

  public static async Task MissingRole_Should_ShowOnlyTheNotFoundCard()
  {
    await using PageSession pageSession = await PageSession.Open(new ScriptedWebServer { MissingRole = true });
    string markup = await pageSession.Markup();

    markup.ShouldContain("Role not found.");
    markup.ShouldNotContain(">Permissions</h2>");
    markup.ShouldNotContain(">Agent scopes</h2>");
  }

  public static async Task Edit_Undo_Save_And_Dispose_Should_FlipEachKey()
  {
    ScriptedWebServer scriptedWebServer = new();
    await using PageSession pageSession = await PageSession.Open(scriptedWebServer);
    RoleDetailPage roleDetailPage = pageSession.RoleDetailPage;

    await pageSession.AfterRender();
    pageSession.UnsavedChangesState.IsDirty(Permissions).ShouldBeFalse();
    pageSession.UnsavedChangesState.IsDirty(Scopes).ShouldBeFalse();

    await pageSession.Call("OnPermissionsChanged", Set(PermissionIds.AdminRolesRead, PermissionIds.AdminRolesManage));
    await pageSession.AfterRender();
    pageSession.UnsavedChangesState.IsDirty(Permissions).ShouldBeTrue();
    pageSession.UnsavedChangesState.IsDirty(Scopes).ShouldBeFalse();

    await pageSession.Call("OnPermissionsChanged", Set(PermissionIds.AdminRolesRead));
    await pageSession.AfterRender();
    pageSession.UnsavedChangesState.IsDirty(Permissions).ShouldBeFalse();

    await pageSession.Call("OnScopesChanged", Set(AgentScopes.IdentityRead, AgentScopes.DemoInvoke));
    await pageSession.AfterRender();
    pageSession.UnsavedChangesState.IsDirty(Scopes).ShouldBeTrue();
    pageSession.UnsavedChangesState.IsDirty(Permissions).ShouldBeFalse();

    await pageSession.Call("OnScopesChanged", Set(AgentScopes.IdentityRead));
    await pageSession.AfterRender();
    pageSession.UnsavedChangesState.IsDirty(Scopes).ShouldBeFalse();

    await pageSession.Call("OnPermissionsChanged", Set(PermissionIds.AdminRolesRead, PermissionIds.AdminRolesManage));
    await pageSession.Call("OnScopesChanged", Set(AgentScopes.DemoInvoke));
    await pageSession.AfterRender();
    pageSession.UnsavedChangesState.IsDirty(Permissions).ShouldBeTrue();
    pageSession.UnsavedChangesState.IsDirty(Scopes).ShouldBeTrue();

    await pageSession.Call("OnSave");
    await pageSession.AfterRender();
    pageSession.UnsavedChangesState.IsDirty(Permissions).ShouldBeFalse();
    pageSession.UnsavedChangesState.IsDirty(Scopes).ShouldBeTrue();

    await pageSession.Call("OnSaveAgentScopes");
    await pageSession.AfterRender();
    pageSession.UnsavedChangesState.IsDirty(Permissions).ShouldBeFalse();
    pageSession.UnsavedChangesState.IsDirty(Scopes).ShouldBeFalse();

    await pageSession.Call("OnPermissionsChanged", Set(PermissionIds.AdminRolesManage));
    await pageSession.Call("OnScopesChanged", Set(AgentScopes.IdentityRead, AgentScopes.DemoInvoke));
    await pageSession.AfterRender();
    pageSession.UnsavedChangesState.IsDirty(Permissions).ShouldBeTrue();
    pageSession.UnsavedChangesState.IsDirty(Scopes).ShouldBeTrue();

    await pageSession.ReleaseComponents();
    pageSession.UnsavedChangesState.IsDirty(Permissions).ShouldBeFalse();
    pageSession.UnsavedChangesState.IsDirty(Scopes).ShouldBeFalse();
    ComponentStateDisposal.ShouldHaveReleasedStoreSubscription(roleDetailPage);
  }

  public static async Task RestoredPermissionDraft_Should_RenderCheckedAndStayDirty()
  {
    await using PageSession pageSession = await PageSession.Open(new ScriptedWebServer(), restoreDraft: true);
    string before = await pageSession.Markup();
    Checkbox(before, "Permission-" + PermissionIds.AdminRolesManage).ShouldNotContain("checked");

    await pageSession.AfterRender();
    string after = await pageSession.Markup();
    Checkbox(after, "Permission-" + PermissionIds.AdminRolesManage).ShouldContain("checked=\"true\"");
    Checkbox(after, "Permission-" + PermissionIds.AdminRolesRead).ShouldContain("checked=\"true\"");
    pageSession.UnsavedChangesState.IsDirty(Permissions).ShouldBeTrue();
    pageSession.UnsavedChangesState.IsDirty(Scopes).ShouldBeFalse();
  }

  private static string Checkbox(string html, string itemQa)
  {
    int qa = html.IndexOf($"data-qa=\"{itemQa}\"", StringComparison.Ordinal);
    qa.ShouldBeGreaterThan(-1, itemQa);
    int start = html.LastIndexOf("<fluent-checkbox", qa, StringComparison.Ordinal);
    start.ShouldBeGreaterThan(-1, itemQa);
    int end = html.IndexOf('>', start, StringComparison.Ordinal);
    return html.Substring(start, end - start + 1);
  }

  private static HashSet<string> Set(params string[] values) => new(values, StringComparer.Ordinal);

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
      RoleDetailPage roleDetailPage
    )
    {
      ServiceProvider = serviceProvider;
      ServiceScope = serviceScope;
      InteractiveHtmlRenderer = interactiveHtmlRenderer;
      HtmlRootComponent = htmlRootComponent;
      RoleDetailPage = roleDetailPage;
      Store = serviceScope.ServiceProvider.GetRequiredService<IStore>();
    }

    public RoleDetailPage RoleDetailPage { get; }

    private IStore Store { get; }

    public UnsavedChangesState UnsavedChangesState => Store.GetState<UnsavedChangesState>();

    public static async Task<PageSession> Open(ScriptedWebServer scriptedWebServer, bool restoreDraft = false)
    {
      ClaimsPrincipal userClaimsPrincipal = new(new ClaimsIdentity([new Claim(ClaimTypes.Name, "admin")], authenticationType: "test"));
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
        await SeedPermissionDraft(serviceScope.ServiceProvider, userClaimsPrincipal);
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
            [nameof(PageHost.RoleId)] = RoleId,
            [nameof(PageHost.Capture)] = capture,
          }));
        await htmlRootComponent.QuiescenceTask;
      });
      RoleDetailPage roleDetailPage = capture.RoleDetailPage ?? throw new InvalidOperationException("RoleDetailPage did not render.");
      return new PageSession(serviceProvider, serviceScope, interactiveHtmlRenderer, htmlRootComponent, roleDetailPage);
    }

    public Task<string> Markup() =>
      InteractiveHtmlRenderer.Dispatcher.InvokeAsync(() => WebUtility.HtmlDecode(HtmlRootComponent.ToHtmlString()));

    private static async Task SeedPermissionDraft(IServiceProvider serviceProvider, ClaimsPrincipal userClaimsPrincipal)
    {
      IStore store = serviceProvider.GetRequiredService<IStore>();
      await store.WaitForInitializationAsync<FormDraftState>();
      string principalId = AskReferenceState.PrincipalIdOf(userClaimsPrincipal);
      FormDraftState formDraftState = store.GetState<FormDraftState>();
      await formDraftState.SessionChanged(principalId);
      string baseline = FormDraftJson.OfStrings([PermissionIds.AdminRolesRead]);
      string draft = FormDraftJson.OfStrings([PermissionIds.AdminRolesRead, PermissionIds.AdminRolesManage]);
      await formDraftState.SaveDraft(Permissions + ":" + RoleId.ToString(), principalId, draft, baseline);
    }

    public Task ReleaseComponents() => ((IAsyncDisposable)InteractiveHtmlRenderer).DisposeAsync().AsTask();

    public Task AfterRender() =>
      InteractiveHtmlRenderer.Dispatcher.InvokeAsync(() => InteractiveHtmlRenderer.InvokeAfterRenderAsync(RoleDetailPage));

    public Task Call(string name, params object?[] args) =>
      InteractiveHtmlRenderer.Dispatcher.InvokeAsync(async () =>
      {
        MethodInfo methodInfo = typeof(RoleDetailPage).GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic)
          ?? throw new InvalidOperationException(name);
        object? result = methodInfo.Invoke(RoleDetailPage, args);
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
    public RoleDetailPage? RoleDetailPage { get; set; }
  }

  private sealed class PageHost : ComponentBase
  {
    [Parameter] public RoleId RoleId { get; set; }

    [Parameter] public Capture? Capture { get; set; }

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
      builder.OpenComponent<CascadingAuthenticationState>(0);
      builder.AddAttribute(1, "ChildContent", (RenderFragment)(childRenderTreeBuilder =>
      {
        childRenderTreeBuilder.OpenComponent<RoleDetailPage>(0);
        childRenderTreeBuilder.AddAttribute(1, "RoleId", RoleId.Value);
        childRenderTreeBuilder.AddComponentReferenceCapture(2, instance =>
        {
          if (Capture is not null)
          {
            Capture.RoleDetailPage = (RoleDetailPage)instance;
          }
        });
        childRenderTreeBuilder.CloseComponent();
      }));
      builder.CloseComponent();
    }
  }

  private sealed class ScriptedWebServer : IWebServerApiService
  {
    public bool MissingRole { get; init; }

    public Task<OneOf<TResponse, FileResponse, SharedProblemDetails>> GetResponse<TResponse>
    (
      IApiRequest apiRequest,
      CancellationToken cancellationToken
    ) where TResponse : class
    {
      cancellationToken.ThrowIfCancellationRequested();
      if (MissingRole && apiRequest is GetRole.Query)
      {
        return Task.FromResult<OneOf<TResponse, FileResponse, SharedProblemDetails>>(
          new SharedProblemDetails { Status = 404, Title = "Role not found" });
      }

      object response = apiRequest switch
      {
        GetRole.Query => new GetRole.Response(
          RoleId,
          "Editor",
          "Edits things.",
          [PermissionIds.AdminRolesRead],
          [AgentScopes.IdentityRead]),
        SetRolePermissions.Command command => new SetRolePermissions.Response([.. command.PermissionIds]),
        SetRoleAgentScopes.Command command => new SetRoleAgentScopes.Response([.. command.Scopes]),
        _ => throw new InvalidOperationException("No scripted response for " + apiRequest.GetType().Name + "."),
      };
      return Task.FromResult<OneOf<TResponse, FileResponse, SharedProblemDetails>>((TResponse)response);
    }
  }
}
