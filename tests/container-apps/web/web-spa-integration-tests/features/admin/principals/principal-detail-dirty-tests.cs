#region Purpose
// PrincipalDetailPage reports role and agent-scope dirty bits, then clears them on dispose.
#endregion

#region Design
// Task 543. The suite project is not a standalone Jaribu runfile. The page copies both
// sets from OpenPrincipal. Checkbox handlers mutate those sets. A successful save reopens
// the principal and recopies that one set. Disposal goes through the renderer, which
// calls DisposeAsync and not Dispose. That path clears both keys and releases the store
// subscription. No navigation. A stored role draft renders its checkbox checked after
// OnAfterRenderAsync and leaves that key dirty. The markup before that step does not.
#endregion

namespace PrincipalDetailDirty_;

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
using TimeWarp.Architecture.Features.Admin.Principals;
using TimeWarp.Identity;

[TestTag("Unit")]
internal class PrincipalDetailPage_Dirty_Should_
{
  private static readonly Guid Principal = Guid.Parse("6c1d5b1f-8d7c-4e54-8b65-203e2d1b0f12");

  private static readonly string Roles =
    FormSuggestionState.KeyFor(typeof(PrincipalState.SetPrincipalRolesActionSet.Action));

  private static readonly string Scopes =
    FormSuggestionState.KeyFor(typeof(PrincipalState.SetPrincipalAgentScopesActionSet.Action));

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<PrincipalDetailPage_Dirty_Should_>();

  public static async Task Edit_Undo_Save_And_Dispose_Should_FlipEachKey()
  {
    ScriptedWebServer server = new();
    await using PageSession session = await PageSession.Open(server);

    await session.AfterRender();
    session.Unsaved.IsDirty(Roles).ShouldBeFalse();
    session.Unsaved.IsDirty(Scopes).ShouldBeFalse();

    await session.Call("OnRoleSelected", RoleIds.Member, true);
    await session.AfterRender();
    session.Unsaved.IsDirty(Roles).ShouldBeTrue();
    session.Unsaved.IsDirty(Scopes).ShouldBeFalse();

    await session.Call("OnRoleSelected", RoleIds.Member, false);
    await session.AfterRender();
    session.Unsaved.IsDirty(Roles).ShouldBeFalse();

    await session.Call("OnAgentScopeSelected", AgentScopes.IdentityRead, true);
    await session.AfterRender();
    session.Unsaved.IsDirty(Scopes).ShouldBeTrue();
    session.Unsaved.IsDirty(Roles).ShouldBeFalse();

    await session.Call("OnAgentScopeSelected", AgentScopes.IdentityRead, false);
    await session.AfterRender();
    session.Unsaved.IsDirty(Scopes).ShouldBeFalse();

    await session.Call("OnRoleSelected", RoleIds.Member, true);
    await session.Call("OnAgentScopeSelected", AgentScopes.DemoInvoke, true);
    await session.AfterRender();
    session.Unsaved.IsDirty(Roles).ShouldBeTrue();
    session.Unsaved.IsDirty(Scopes).ShouldBeTrue();

    await session.Call("OnSave", Principal);
    await session.AfterRender();
    session.Unsaved.IsDirty(Roles).ShouldBeFalse();
    session.Unsaved.IsDirty(Scopes).ShouldBeTrue();

    await session.Call("OnSaveAgentScopes", Principal);
    await session.AfterRender();
    session.Unsaved.IsDirty(Roles).ShouldBeFalse();
    session.Unsaved.IsDirty(Scopes).ShouldBeFalse();

    await session.Call("OnRoleSelected", RoleIds.Administrator, true);
    await session.Call("OnAgentScopeSelected", AgentScopes.FeedbackRead, true);
    await session.AfterRender();
    session.Unsaved.IsDirty(Roles).ShouldBeTrue();
    session.Unsaved.IsDirty(Scopes).ShouldBeTrue();
    await session.ReleaseComponents();
    session.Unsaved.IsDirty(Roles).ShouldBeFalse();
    session.Unsaved.IsDirty(Scopes).ShouldBeFalse();
    ComponentStateDisposal.ShouldHaveReleasedStoreSubscription(session.Page);
  }

  public static async Task RestoredRoleDraft_Should_RenderCheckedAndStayDirty()
  {
    await using PageSession session = await PageSession.Open(new ScriptedWebServer(), restoreDraft: true);
    string before = await session.Markup();
    Checkbox(before, "Administrator").ShouldNotContain("checked");

    await session.AfterRender();
    string after = await session.Markup();
    Checkbox(after, "Administrator").ShouldContain("checked=\"true\"");
    session.Unsaved.IsDirty(Roles).ShouldBeTrue();
    session.Unsaved.IsDirty(Scopes).ShouldBeFalse();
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
      PrincipalDetailPage page
    )
    {
      Provider = provider;
      Scope = scope;
      Renderer = renderer;
      Root = root;
      Page = page;
      Store = scope.ServiceProvider.GetRequiredService<IStore>();
    }

    public PrincipalDetailPage Page { get; }

    private IStore Store { get; }

    public UnsavedChangesState Unsaved => Store.GetState<UnsavedChangesState>();

    public static async Task<PageSession> Open(ScriptedWebServer server, bool restoreDraft = false)
    {
      ClaimsIdentity identity = new([new Claim(ClaimTypes.Name, "admin")], authenticationType: "test");
      if (restoreDraft)
      {
        identity.AddClaim(new Claim(PermissionIds.ClaimType, PermissionIds.AdminPrincipalsManage));
      }

      ClaimsPrincipal user = new(identity);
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
        await SeedRoleDraft(scope.ServiceProvider, user);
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
            [nameof(PageHost.PrincipalId)] = Principal,
            [nameof(PageHost.Capture)] = capture,
          }));
        await root.QuiescenceTask;
      });
      PrincipalDetailPage page = capture.Page ?? throw new InvalidOperationException("PrincipalDetailPage did not render.");
      return new PageSession(provider, scope, renderer, root, page);
    }

    public Task<string> Markup() =>
      Renderer.Dispatcher.InvokeAsync(() => WebUtility.HtmlDecode(Root.ToHtmlString()));

    private static async Task SeedRoleDraft(IServiceProvider services, ClaimsPrincipal user)
    {
      IStore store = services.GetRequiredService<IStore>();
      await store.WaitForInitializationAsync<FormDraftState>();
      string principalId = AskReferenceState.PrincipalIdOf(user);
      FormDraftState state = store.GetState<FormDraftState>();
      await state.SessionChanged(principalId);
      string baseline = FormDraftJson.OfGuids([]);
      string draft = FormDraftJson.OfGuids([RoleIds.Administrator]);
      await state.SaveDraft(Roles + ":" + Principal.ToString("D"), principalId, draft, baseline);
    }

    public Task ReleaseComponents() => ((IAsyncDisposable)Renderer).DisposeAsync().AsTask();

    public Task AfterRender() =>
      Renderer.Dispatcher.InvokeAsync(() => InteractiveHtmlRenderer.InvokeAfterRenderAsync(Page));

    public Task Call(string name, params object?[] args) =>
      Renderer.Dispatcher.InvokeAsync(async () =>
      {
        MethodInfo method = typeof(PrincipalDetailPage).GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic)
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
    public PrincipalDetailPage? Page { get; set; }
  }

  private sealed class PageHost : ComponentBase
  {
    [Parameter] public Guid PrincipalId { get; set; }

    [Parameter] public Capture? Capture { get; set; }

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
      builder.OpenComponent<CascadingAuthenticationState>(0);
      builder.AddAttribute(1, "ChildContent", (RenderFragment)(child =>
      {
        child.OpenComponent<PrincipalDetailPage>(0);
        child.AddAttribute(1, "PrincipalId", PrincipalId);
        child.AddComponentReferenceCapture(2, instance =>
        {
          if (Capture is not null)
          {
            Capture.Page = (PrincipalDetailPage)instance;
          }
        });
        child.CloseComponent();
      }));
      builder.CloseComponent();
    }
  }

  private sealed class ScriptedWebServer : IWebServerApiService
  {
    private List<Guid> RoleIds { get; } = [];

    private List<string> Scopes { get; } = [];

    public Task<OneOf<TResponse, FileResponse, SharedProblemDetails>> GetResponse<TResponse>
    (
      IApiRequest request,
      CancellationToken cancellationToken
    ) where TResponse : class
    {
      cancellationToken.ThrowIfCancellationRequested();
      if (request is SetPrincipalRoles.Command roles)
      {
        RoleIds.Clear();
        RoleIds.AddRange(roles.RoleIds);
      }

      if (request is SetPrincipalAgentScopes.Command scopes)
      {
        Scopes.Clear();
        Scopes.AddRange(scopes.Scopes);
      }

      object response = request switch
      {
        GetPrincipal.Query => new GetPrincipal.Response(Detail()),
        SetPrincipalRoles.Command => new SetPrincipalRoles.Response([.. RoleIds]),
        SetPrincipalAgentScopes.Command => new SetPrincipalAgentScopes.Response([.. Scopes]),
        _ => throw new InvalidOperationException("No scripted response for " + request.GetType().Name + "."),
      };
      return Task.FromResult<OneOf<TResponse, FileResponse, SharedProblemDetails>>((TResponse)response);
    }

    private GetPrincipal.PrincipalDetailDto Detail() =>
      new(
        PrincipalId.From(Principal),
        PrincipalKind.Human,
        TrustTier.Keyed,
        isActive: true,
        isQuarantined: false,
        roleIds: [.. RoleIds],
        agentScopeGrants: [.. Scopes]);
  }
}
