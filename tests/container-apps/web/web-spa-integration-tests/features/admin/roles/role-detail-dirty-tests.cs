#region Purpose
// RoleDetailPage reports permission and agent-scope dirty bits, then clears them on dispose.
#endregion

#region Design
// Task 543. The suite project is not a standalone Jaribu runfile. InteractiveHtmlRenderer
// loads the role. StaticHtmlRenderer never calls OnAfterRenderAsync, so the test does.
// An edit, an undo back to the copied set, and a successful save each flip one key.
// The other key stays as it was. A stored permission draft is rendered as checked after
// OnAfterRenderAsync and leaves that key dirty; the markup before that step is the server set.
// Disposal goes through the renderer, which calls
// DisposeAsync and not Dispose. That path clears both keys and releases the store
// subscription. No navigation is dispatched.
#endregion

namespace RoleDetailDirty_;

using System.Net;
using System.Reflection;
using System.Security.Claims;
using Microsoft.AspNetCore.Components;
using TimeWarp.Foundation.Features;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web.HtmlRendering;
using Microsoft.Extensions.Logging;
using TimeWarp.Architecture.Features;
using TimeWarp.Architecture.Features.Admin.Roles;
using TimeWarp.Identity;

[TestTag("Unit")]
internal class RoleDetailPage_Dirty_Should_
{
  private static readonly Guid RoleId = Guid.Parse("5b0c4a0e-7c6b-4d43-9a54-1f2d1c0a9e01");

  private static readonly string Permissions =
    FormSuggestionState.KeyFor(typeof(RoleState.SetRolePermissionsActionSet.Action));

  private static readonly string Scopes =
    FormSuggestionState.KeyFor(typeof(RoleState.SetRoleAgentScopesActionSet.Action));

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<RoleDetailPage_Dirty_Should_>();

  public static async Task Edit_Undo_Save_And_Dispose_Should_FlipEachKey()
  {
    ScriptedWebServer server = new();
    await using PageSession session = await PageSession.Open(server);
    RoleDetailPage page = session.Page;

    await session.AfterRender();
    session.Unsaved.IsDirty(Permissions).ShouldBeFalse();
    session.Unsaved.IsDirty(Scopes).ShouldBeFalse();

    await session.Call("OnPermissionsChanged", Set(PermissionIds.AdminRolesRead, PermissionIds.AdminRolesManage));
    await session.AfterRender();
    session.Unsaved.IsDirty(Permissions).ShouldBeTrue();
    session.Unsaved.IsDirty(Scopes).ShouldBeFalse();

    await session.Call("OnPermissionsChanged", Set(PermissionIds.AdminRolesRead));
    await session.AfterRender();
    session.Unsaved.IsDirty(Permissions).ShouldBeFalse();

    await session.Call("OnScopesChanged", Set(AgentScopes.IdentityRead, AgentScopes.DemoInvoke));
    await session.AfterRender();
    session.Unsaved.IsDirty(Scopes).ShouldBeTrue();
    session.Unsaved.IsDirty(Permissions).ShouldBeFalse();

    await session.Call("OnScopesChanged", Set(AgentScopes.IdentityRead));
    await session.AfterRender();
    session.Unsaved.IsDirty(Scopes).ShouldBeFalse();

    await session.Call("OnPermissionsChanged", Set(PermissionIds.AdminRolesRead, PermissionIds.AdminRolesManage));
    await session.Call("OnScopesChanged", Set(AgentScopes.DemoInvoke));
    await session.AfterRender();
    session.Unsaved.IsDirty(Permissions).ShouldBeTrue();
    session.Unsaved.IsDirty(Scopes).ShouldBeTrue();

    await session.Call("OnSave");
    await session.AfterRender();
    session.Unsaved.IsDirty(Permissions).ShouldBeFalse();
    session.Unsaved.IsDirty(Scopes).ShouldBeTrue();

    await session.Call("OnSaveAgentScopes");
    await session.AfterRender();
    session.Unsaved.IsDirty(Permissions).ShouldBeFalse();
    session.Unsaved.IsDirty(Scopes).ShouldBeFalse();

    await session.Call("OnPermissionsChanged", Set(PermissionIds.AdminRolesManage));
    await session.Call("OnScopesChanged", Set(AgentScopes.IdentityRead, AgentScopes.DemoInvoke));
    await session.AfterRender();
    session.Unsaved.IsDirty(Permissions).ShouldBeTrue();
    session.Unsaved.IsDirty(Scopes).ShouldBeTrue();

    await session.ReleaseComponents();
    session.Unsaved.IsDirty(Permissions).ShouldBeFalse();
    session.Unsaved.IsDirty(Scopes).ShouldBeFalse();
    ComponentStateDisposal.ShouldHaveReleasedStoreSubscription(page);
  }

  public static async Task RestoredPermissionDraft_Should_RenderCheckedAndStayDirty()
  {
    await using PageSession session = await PageSession.Open(new ScriptedWebServer(), restoreDraft: true);
    string before = await session.Markup();
    Checkbox(before, "Permission-" + PermissionIds.AdminRolesManage).ShouldNotContain("checked");

    await session.AfterRender();
    string after = await session.Markup();
    Checkbox(after, "Permission-" + PermissionIds.AdminRolesManage).ShouldContain("checked=\"true\"");
    Checkbox(after, "Permission-" + PermissionIds.AdminRolesRead).ShouldContain("checked=\"true\"");
    session.Unsaved.IsDirty(Permissions).ShouldBeTrue();
    session.Unsaved.IsDirty(Scopes).ShouldBeFalse();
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
    private readonly ServiceProvider Provider;
    private readonly IServiceScope Scope;
    private readonly InteractiveHtmlRenderer Renderer;
    private readonly HtmlRootComponent Root;

    private PageSession
    (
      ServiceProvider provider,
      IServiceScope scope,
      InteractiveHtmlRenderer renderer,
      HtmlRootComponent root,
      RoleDetailPage page
    )
    {
      Provider = provider;
      Scope = scope;
      Renderer = renderer;
      Root = root;
      Page = page;
      Store = scope.ServiceProvider.GetRequiredService<IStore>();
    }

    public RoleDetailPage Page { get; }

    private IStore Store { get; }

    public UnsavedChangesState Unsaved => Store.GetState<UnsavedChangesState>();

    public static async Task<PageSession> Open(ScriptedWebServer server, bool restoreDraft = false)
    {
      ClaimsPrincipal user = new(new ClaimsIdentity([new Claim(ClaimTypes.Name, "admin")], authenticationType: "test"));
      ServiceCollection services = StaticRenderHost.CreateServices(user: user);
      services.AddScoped<IWebServerApiService>(_ => server);
      if (restoreDraft)
      {
        services.AddScoped<FormDraftSession>();
      }

      ServiceProvider provider = services.BuildServiceProvider();
      IServiceScope scope = provider.CreateScope();
      if (restoreDraft)
      {
        await SeedPermissionDraft(scope.ServiceProvider, user);
      }

      InteractiveHtmlRenderer renderer = new(scope.ServiceProvider, scope.ServiceProvider.GetRequiredService<ILoggerFactory>());
      Capture capture = new();
      HtmlRootComponent root = default;
      await renderer.Dispatcher.InvokeAsync(async () =>
      {
        root = renderer.BeginRenderingComponent(
          typeof(PageHost),
          ParameterView.FromDictionary(new Dictionary<string, object?>
          {
            [nameof(PageHost.RoleId)] = RoleId,
            [nameof(PageHost.Capture)] = capture,
          }));
        await root.QuiescenceTask;
      });
      RoleDetailPage page = capture.Page ?? throw new InvalidOperationException("RoleDetailPage did not render.");
      return new PageSession(provider, scope, renderer, root, page);
    }

    public Task<string> Markup() =>
      Renderer.Dispatcher.InvokeAsync(() => WebUtility.HtmlDecode(Root.ToHtmlString()));

    private static async Task SeedPermissionDraft(IServiceProvider services, ClaimsPrincipal user)
    {
      IStore store = services.GetRequiredService<IStore>();
      await store.WaitForInitializationAsync<FormDraftState>();
      string principalId = AskReferenceState.PrincipalIdOf(user);
      FormDraftState state = store.GetState<FormDraftState>();
      await state.SessionChanged(principalId);
      string baseline = FormDraftJson.OfStrings([PermissionIds.AdminRolesRead]);
      string draft = FormDraftJson.OfStrings([PermissionIds.AdminRolesRead, PermissionIds.AdminRolesManage]);
      await state.SaveDraft(Permissions + ":" + RoleId.ToString("D"), principalId, draft, baseline);
    }

    public Task ReleaseComponents() => ((IAsyncDisposable)Renderer).DisposeAsync().AsTask();

    public Task AfterRender() =>
      Renderer.Dispatcher.InvokeAsync(() => InteractiveHtmlRenderer.InvokeAfterRenderAsync(Page));

    public Task Call(string name, params object?[] args) =>
      Renderer.Dispatcher.InvokeAsync(async () =>
      {
        MethodInfo method = typeof(RoleDetailPage).GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic)
          ?? throw new InvalidOperationException(name);
        object? result = method.Invoke(Page, args);
        if (result is Task task)
        {
          await task;
        }
      });

    public async ValueTask DisposeAsync()
    {
      await ((IAsyncDisposable)Renderer).DisposeAsync();
      Scope.Dispose();
      await Provider.DisposeAsync();
    }
  }

  private sealed class Capture
  {
    public RoleDetailPage? Page { get; set; }
  }

  private sealed class PageHost : ComponentBase
  {
    [Parameter] public Guid RoleId { get; set; }

    [Parameter] public Capture? Capture { get; set; }

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
      builder.OpenComponent<CascadingAuthenticationState>(0);
      builder.AddAttribute(1, "ChildContent", (RenderFragment)(child =>
      {
        child.OpenComponent<RoleDetailPage>(0);
        child.AddAttribute(1, "RoleId", RoleId);
        child.AddComponentReferenceCapture(2, instance =>
        {
          if (Capture is not null)
          {
            Capture.Page = (RoleDetailPage)instance;
          }
        });
        child.CloseComponent();
      }));
      builder.CloseComponent();
    }
  }

  private sealed class ScriptedWebServer : IWebServerApiService
  {
    public Task<OneOf<TResponse, FileResponse, SharedProblemDetails>> GetResponse<TResponse>
    (
      IApiRequest request,
      CancellationToken cancellationToken
    ) where TResponse : class
    {
      cancellationToken.ThrowIfCancellationRequested();
      object response = request switch
      {
        GetRole.Query => new GetRole.Response(
          RoleId,
          "Editor",
          "Edits things.",
          [PermissionIds.AdminRolesRead],
          [AgentScopes.IdentityRead]),
        SetRolePermissions.Command command => new SetRolePermissions.Response([.. command.PermissionIds]),
        SetRoleAgentScopes.Command command => new SetRoleAgentScopes.Response([.. command.Scopes]),
        _ => throw new InvalidOperationException("No scripted response for " + request.GetType().Name + "."),
      };
      return Task.FromResult<OneOf<TResponse, FileResponse, SharedProblemDetails>>((TResponse)response);
    }
  }
}
