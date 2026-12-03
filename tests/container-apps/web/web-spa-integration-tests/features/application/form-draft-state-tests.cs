#region Purpose
// FormDraftState session storage: save, reload, restore, clear, and principal change.
#endregion

#region Design
// Task 544. The host is StaticRenderHost with an in-memory ISessionStorageService and
// AddTimeWarpStatePersistence, so PersistentStatePostProcessor writes real JSON and a second
// scope loads it. No Aspire boot. The suite project is not a standalone Jaribu runfile; CI runs it.
#endregion

namespace FormDraftState_;

using System.Security.Claims;
using Microsoft.JSInterop;
using Blazored.SessionStorage;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web.HtmlRendering;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.Extensions.Logging;
using TimeWarp.Architecture.Features.Admin.Roles;
using TimeWarp.Architecture.Features.Applications;
using TimeWarp.Architecture.Features.Profiles;
using TimeWarp.Architecture.Web.Spa.Integration.Tests.Infrastructure;

[TestTag("Unit")]
internal class Persist_Should_
{
  private const string Form = "draft-form";

  private static readonly string StorageKey = typeof(FormDraftState).FullName
    ?? throw new InvalidOperationException("FormDraftState has no full name.");

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Persist_Should_>();

  [Proves(typeof(FormDraftState.SaveDraftActionSet.Handler), nameof(FormDraftState.SaveDraftActionSet.Handler.Handle))]
  public static async Task Save_Should_RoundTripThroughSessionStorage()
  {
    MemorySessionStorage memory = new();
    await using Host first = new(memory, Ada());
    await first.Ready("ada");
    await first.State.SaveDraft(Form, "ada", Draft, Baseline);

    memory.Read(StorageKey).ShouldContain("Ada Lovelace");

    await using Host second = new(memory, Ada());
    await second.Store.WaitForInitializationAsync<FormDraftState>();

    second.State.PrincipalId.ShouldBe("ada");
    second.State.Drafts[Form].DraftJson.ShouldBe(Draft);
    second.State.Drafts[Form].BaselineJson.ShouldBe(Baseline);
  }

  [Proves(typeof(FormDraftState), nameof(FormDraftState.Initialize))]
  public static async Task InitializeInPlace_Should_LeaveTheStoredPayload()
  {
    MemorySessionStorage memory = new();
    await using Host host = new(memory, Ada());
    await host.Ready("ada");
    await host.State.SaveDraft(Form, "ada", Draft, Baseline);
    string stored = memory.Read(StorageKey);

    host.State.Initialize();

    memory.Read(StorageKey).ShouldBe(stored);
    host.State.Drafts.ShouldBeEmpty();
  }

  [Proves(typeof(FormDraftState.ClearDraftsActionSet.Handler), nameof(FormDraftState.ClearDraftsActionSet.Handler.Handle))]
  public static async Task ClearDrafts_Should_OverwriteSessionStorage()
  {
    MemorySessionStorage memory = new();
    await using Host host = new(memory, Ada());
    await host.Ready("ada");
    await host.State.SaveDraft(Form, "ada", Draft, Baseline);

    await host.State.ClearDrafts();

    host.State.Drafts.ShouldBeEmpty();
    host.State.PrincipalId.ShouldBe("");
    memory.Read(StorageKey).ShouldNotContain("Ada Lovelace");
  }

  [Proves(typeof(ProfileState.SignOutActionSet.Handler), nameof(ProfileState.SignOutActionSet.Handler.Handle))]
  public static async Task SignOut_Should_ClearTheStoredPayloadBeforeTheBrowserPost()
  {
    MemorySessionStorage memory = new();
    PostWatchingJsRuntime javascript = new(memory, StorageKey);
    await using Host host = new(memory, Ada(), javascript: javascript);
    await host.Ready("ada");
    await host.State.SaveDraft(Form, "ada", Draft, Baseline);

    await host.Store.GetState<ProfileState>().SignOut();

    javascript.AtPost.ShouldNotBeNull();
    javascript.AtPost.ShouldNotContain("Ada Lovelace");
    memory.Read(StorageKey).ShouldNotContain("Ada Lovelace");
    host.State.Drafts.ShouldBeEmpty();
  }

  [Proves(typeof(FormDraftState.SaveDraftActionSet.Handler), nameof(FormDraftState.SaveDraftActionSet.Handler.Handle))]
  public static async Task EmptyPrincipal_Should_NotStoreADraft()
  {
    MemorySessionStorage memory = new();
    await using Host host = new(memory, Ada(), session: true);
    await host.Ready("ada");
    await host.State.SaveDraft(Form, "ada", Draft, Baseline);
    await host.State.ClearDrafts();

    await host.State.SaveDraft(Form, "", Draft, Baseline);
    await host.Session.NoteAsync(Form, Baseline, Draft);
    await host.Session.FlushAsync();

    host.State.PrincipalId.ShouldBe("");
    host.State.Drafts.ShouldBeEmpty();
    memory.Read(StorageKey).ShouldNotContain("Ada Lovelace");
  }

  [Proves(typeof(FormDraftSession), nameof(FormDraftSession.RestoreAsync))]
  public static async Task RecordKey_Should_KeepTheOtherRecordsDraft()
  {
    Guid roleA = Guid.Parse("11111111-1111-1111-1111-111111111111");
    Guid roleB = Guid.Parse("22222222-2222-2222-2222-222222222222");
    CreateRole.Command serverA = new() { Name = "Ada", Description = "Keeper" };
    string baselineA = FormDraftJson.Of(serverA);
    string draftA = FormDraftJson.Of(new CreateRole.Command { Name = "Ada Lovelace", Description = "Keeper" });
    string form = FormSuggestionState.KeyFor(typeof(RoleState.CreateRoleActionSet.Action));
    string keyA = form + ":" + roleA.ToString("D");
    await using ScopeHost host = new(Ada());
    await host.Ready("ada");
    await host.State.SaveDraft(keyA, "ada", draftA, baselineA);

    FormPrefillScope<RoleState.CreateRoleActionSet.Action> scopeA = await host.Render(serverA, roleA.ToString("D"));
    await InteractiveHtmlRenderer.InvokeAfterRenderAsync(scopeA);
    serverA.Name.ShouldBe("Ada Lovelace");

    CreateRole.Command serverB = new() { Name = "Bea", Description = "Other" };
    FormPrefillScope<RoleState.CreateRoleActionSet.Action> scopeB = await host.Render(serverB, roleB.ToString("D"));
    await InteractiveHtmlRenderer.InvokeAfterRenderAsync(scopeB);

    serverB.Name.ShouldBe("Bea");
    host.State.Drafts[keyA].DraftJson.ShouldBe(draftA);
  }

  [Proves(typeof(FormDraftState.SessionChangedActionSet.Handler), nameof(FormDraftState.SessionChangedActionSet.Handler.Handle))]
  public static async Task SessionChanged_Should_DropThePreviousPrincipal()
  {
    MemorySessionStorage memory = new();
    await using Host host = new(memory, Ada());
    await host.Ready("ada");
    await host.State.SaveDraft(Form, "ada", Draft, Baseline);

    await host.State.SessionChanged("bee");

    host.State.PrincipalId.ShouldBe("bee");
    host.State.Drafts.ShouldBeEmpty();
    memory.Read(StorageKey).ShouldNotContain("Ada Lovelace");

    await host.State.SaveDraft(Form, "bee", Draft, Baseline);
    await host.State.SessionChanged("bee");
    host.State.Drafts.ShouldContainKey(Form);
  }

  [Proves(typeof(FormDraftState), nameof(FormDraftState.IsSecretForm))]
  public static async Task SecretForm_Should_NotBeStored()
  {
    typeof(FormDraftState).GetProperties().Any(property => property.Name.Contains("ApiKey", StringComparison.Ordinal))
      .ShouldBeFalse();
    MemorySessionStorage memory = new();
    await using Host host = new(memory, Ada());
    await host.Ready("ada");

    await host.State.SaveDraft("UserXaiApiKeyForm", "ada", "sk-live-secret", Baseline);

    host.State.Drafts.ShouldBeEmpty();
    string stored = memory.Read(StorageKey);
    stored.ShouldNotContain("sk-live-secret");
  }

  [Proves(typeof(FormDraftSession), nameof(FormDraftSession.RestoreAsync))]
  public static async Task MatchingBaseline_Should_RestoreAndLeaveTheFormDirty()
  {
    CreateRole.Command server = new() { Name = "Ada", Description = "Keeper" };
    string baseline = FormDraftJson.Of(server);
    string draft = FormDraftJson.Of(new CreateRole.Command { Name = "Ada Lovelace", Description = "Keeper" });
    await using ScopeHost host = new(Ada());
    await host.Ready("ada");
    string form = FormSuggestionState.KeyFor(typeof(RoleState.CreateRoleActionSet.Action));
    await host.State.SaveDraft(form, "ada", draft, baseline);

    FormPrefillScope<RoleState.CreateRoleActionSet.Action> scope = await host.Render(server);
    await InteractiveHtmlRenderer.InvokeAfterRenderAsync(scope);

    server.Name.ShouldBe("Ada Lovelace");
    host.Store.GetState<UnsavedChangesState>().IsDirty(form).ShouldBeTrue();
  }

  [Proves(typeof(FormDraftSession), nameof(FormDraftSession.RestoreAsync))]
  public static async Task MovedBaseline_Should_DropTheDraft()
  {
    string staleBaseline = FormDraftJson.Of(new CreateRole.Command { Name = "Old", Description = "Keeper" });
    string draft = FormDraftJson.Of(new CreateRole.Command { Name = "Ada Lovelace", Description = "Keeper" });
    CreateRole.Command server = new() { Name = "Ada", Description = "Keeper" };
    await using ScopeHost host = new(Ada());
    await host.Ready("ada");
    string form = FormSuggestionState.KeyFor(typeof(RoleState.CreateRoleActionSet.Action));
    await host.State.SaveDraft(form, "ada", draft, staleBaseline);

    FormPrefillScope<RoleState.CreateRoleActionSet.Action> scope = await host.Render(server);
    await InteractiveHtmlRenderer.InvokeAfterRenderAsync(scope);

    server.Name.ShouldBe("Ada");
    host.State.Drafts.ContainsKey(form).ShouldBeFalse();
    host.Store.GetState<UnsavedChangesState>().IsDirty(form).ShouldBeFalse();
  }

  [Proves(typeof(FormDraftSession), nameof(FormDraftSession.FlushAsync))]
  public static async Task Pause_Should_SaveOnFlushRatherThanOnTheKeystroke()
  {
    await using Host host = new(new MemorySessionStorage(), Ada(), session: true);
    await host.Ready("ada");

    await host.Session.NoteAsync(Form, Baseline, Draft);
    host.State.Drafts.ShouldBeEmpty();

    await host.Session.FlushAsync();

    host.State.Drafts[Form].DraftJson.ShouldBe(Draft);
  }

  [Proves(typeof(UnsavedChangesState.NavigationListener), nameof(UnsavedChangesState.NavigationListener.HandleLocationChangingAsync))]
  public static async Task LeavePrompt_Should_FlushThePausedDraftFirst()
  {
    await using Host host = new(new MemorySessionStorage(), Ada(), session: true, listener: true);
    await host.Ready("ada");
    await host.Store.GetState<UnsavedChangesState>().SetFormDirty(Form, true);
    await host.Session.NoteAsync(Form, Baseline, Draft);
    LocationChangingContext context = new()
    {
      TargetLocation = "http://localhost/other",
      IsNavigationIntercepted = true,
      CancellationToken = CancellationToken.None
    };

    Task handling = host.Listener.HandleLocationChangingAsync(context).AsTask();
    DateTime started = DateTime.UtcNow;
    while (!host.Store.GetState<UnsavedChangesState>().LeavePromptOpen)
    {
      if (handling.IsFaulted)
      {
        await handling;
      }

      if (DateTime.UtcNow - started > TimeSpan.FromSeconds(2))
      {
        throw new TimeoutException("Leave prompt did not open.");
      }

      await Task.Delay(10);
    }

    host.State.Drafts[Form].DraftJson.ShouldBe(Draft);
    await host.Store.GetState<UnsavedChangesState>().AnswerLeavePrompt
    (
      host.Store.GetState<UnsavedChangesState>().LeavePromptId,
      leave: true
    );
    await handling;
  }

  private const string Draft = """{"name":"Ada Lovelace"}""";

  private const string Baseline = """{"name":"Ada"}""";

  private static ClaimsPrincipal Ada() =>
    new(new ClaimsIdentity([new Claim("sub", "ada")], authenticationType: "test"));

  private sealed class Host : IAsyncDisposable
  {
    private readonly ServiceProvider Provider;
    private readonly IServiceScope Scope;

    public Host
    (
      MemorySessionStorage memory,
      ClaimsPrincipal user,
      bool session = false,
      bool listener = false,
      IJSRuntime? javascript = null
    )
    {
      ServiceCollection services = StaticRenderHost.CreateServices(user: user);
      for (int index = services.Count - 1; index >= 0; index--)
      {
        if (services[index].ServiceType == typeof(ISessionStorageService))
        {
          services.RemoveAt(index);
        }
      }

      services.AddSingleton<ISessionStorageService>(memory);
      if (javascript is not null)
      {
        for (int index = services.Count - 1; index >= 0; index--)
        {
          if (services[index].ServiceType == typeof(IJSRuntime))
          {
            services.RemoveAt(index);
          }
        }

        services.AddSingleton(javascript);
      }

      if (session || listener)
      {
        services.AddScoped<FormDraftSession>();
      }

      if (listener)
      {
        services.AddScoped<NavigationManager, LockingTestNavigationManager>();
        services.AddScoped<UnsavedChangesState.NavigationListener>();
      }

      Provider = services.BuildServiceProvider();
      Scope = Provider.CreateScope();
      Store = Scope.ServiceProvider.GetRequiredService<IStore>();
    }

    public IStore Store { get; }

    public IServiceProvider Services => Scope.ServiceProvider;

    public FormDraftState State => Store.GetState<FormDraftState>();

    public FormDraftSession Session => Scope.ServiceProvider.GetRequiredService<FormDraftSession>();

    public UnsavedChangesState.NavigationListener Listener =>
      Scope.ServiceProvider.GetRequiredService<UnsavedChangesState.NavigationListener>();

    public async Task Ready(string principalId)
    {
      await Store.WaitForInitializationAsync<FormDraftState>();
      await State.SessionChanged(principalId);
    }

    public async ValueTask DisposeAsync()
    {
      if (Scope.ServiceProvider.GetService<FormDraftSession>() is IDisposable drafts)
      {
        drafts.Dispose();
      }

      Scope.Dispose();
      await Provider.DisposeAsync();
    }
  }

  private sealed class ScopeHost : IAsyncDisposable
  {
    private readonly Host Inner;
    private readonly InteractiveHtmlRenderer Renderer;

    public ScopeHost(ClaimsPrincipal user)
    {
      Inner = new Host(new MemorySessionStorage(), user, session: true);
      Renderer = new InteractiveHtmlRenderer
      (
        InnerScope,
        InnerScope.GetRequiredService<ILoggerFactory>()
      );
    }

    private IServiceProvider InnerScope => Inner.Services;

    public IStore Store => Inner.Store;

    public FormDraftState State => Inner.State;

    public Task Ready(string principalId) => Inner.Ready(principalId);

    public async Task<FormPrefillScope<RoleState.CreateRoleActionSet.Action>> Render
    (
      CreateRole.Command model,
      string? recordKey = null
    )
    {
      Capture capture = new();
      HtmlRootComponent root = await Renderer.Dispatcher.InvokeAsync(() =>
        Renderer.BeginRenderingComponent(
          typeof(CaptureHost),
          ParameterView.FromDictionary(new Dictionary<string, object?>
          {
            [nameof(CaptureHost.Model)] = model,
            [nameof(CaptureHost.RecordKey)] = recordKey,
            [nameof(CaptureHost.Capture)] = capture
          })));
      await root.QuiescenceTask;
      return capture.Scope ?? throw new InvalidOperationException("FormPrefillScope did not render.");
    }

    public async ValueTask DisposeAsync()
    {
      await using (Renderer)
      {
      }

      await Inner.DisposeAsync();
    }

    private sealed class Capture
    {
      public FormPrefillScope<RoleState.CreateRoleActionSet.Action>? Scope { get; set; }
    }

    private sealed class CaptureHost : ComponentBase
    {
      [Parameter] public CreateRole.Command? Model { get; set; }

      [Parameter] public string? RecordKey { get; set; }

      [Parameter] public Capture? Capture { get; set; }

      protected override void BuildRenderTree(RenderTreeBuilder builder)
      {
        builder.OpenComponent<FormPrefillScope<RoleState.CreateRoleActionSet.Action>>(0);
        builder.AddAttribute(1, "Model", Model);
        builder.AddAttribute(2, "Noun", "role");
        builder.AddAttribute(3, "RecordKey", RecordKey);
        builder.AddComponentReferenceCapture(4, instance =>
        {
          if (Capture is not null)
          {
            Capture.Scope = (FormPrefillScope<RoleState.CreateRoleActionSet.Action>)instance;
          }
        });
        builder.CloseComponent();
      }
    }
  }
}
