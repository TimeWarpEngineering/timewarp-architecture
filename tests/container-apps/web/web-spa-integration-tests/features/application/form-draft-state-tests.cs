#region Purpose
// FormDraftState session storage: save, reload, restore, clear, and principal change.
#endregion

#region Design
// The host is StaticRenderHost with an in-memory ISessionStorageService and
// AddTimeWarpStatePersistence, so PersistentStatePostProcessor writes real JSON and a second
// scope loads it. No Aspire boot. The suite project is not a standalone Jaribu runfile; CI runs it.
#endregion

namespace FormDraftState_;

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
    MemorySessionStorage memorySessionStorage = new();
    await using Host firstHost = new(memorySessionStorage, Ada());
    await firstHost.Ready("ada");
    await firstHost.FormDraftState.SaveDraft(Form, "ada", Draft, Baseline);

    memorySessionStorage.Read(StorageKey).ShouldContain("Ada Lovelace");

    await using Host secondHost = new(memorySessionStorage, Ada());
    await secondHost.Store.WaitForInitializationAsync<FormDraftState>();

    secondHost.FormDraftState.PrincipalId.ShouldBe("ada");
    secondHost.FormDraftState.Drafts[Form].DraftJson.ShouldBe(Draft);
    secondHost.FormDraftState.Drafts[Form].BaselineJson.ShouldBe(Baseline);
  }

  [Proves(typeof(FormDraftState), nameof(FormDraftState.Initialize))]
  public static async Task InitializeInPlace_Should_LeaveTheStoredPayload()
  {
    MemorySessionStorage memorySessionStorage = new();
    await using Host host = new(memorySessionStorage, Ada());
    await host.Ready("ada");
    await host.FormDraftState.SaveDraft(Form, "ada", Draft, Baseline);
    string stored = memorySessionStorage.Read(StorageKey);

    host.FormDraftState.Initialize();

    memorySessionStorage.Read(StorageKey).ShouldBe(stored);
    host.FormDraftState.Drafts.ShouldBeEmpty();
  }

  [Proves(typeof(FormDraftState.ClearDraftsActionSet.Handler), nameof(FormDraftState.ClearDraftsActionSet.Handler.Handle))]
  public static async Task ClearDrafts_Should_OverwriteSessionStorage()
  {
    MemorySessionStorage memorySessionStorage = new();
    await using Host host = new(memorySessionStorage, Ada());
    await host.Ready("ada");
    await host.FormDraftState.SaveDraft(Form, "ada", Draft, Baseline);

    await host.FormDraftState.ClearDrafts();

    host.FormDraftState.Drafts.ShouldBeEmpty();
    host.FormDraftState.PrincipalId.ShouldBe("");
    memorySessionStorage.Read(StorageKey).ShouldNotContain("Ada Lovelace");
  }

  [Proves(typeof(ProfileState.SignOutActionSet.Handler), nameof(ProfileState.SignOutActionSet.Handler.Handle))]
  public static async Task SignOut_Should_ClearTheStoredPayloadBeforeTheBrowserPost()
  {
    MemorySessionStorage memorySessionStorage = new();
    PostWatchingJsRuntime javascriptPostWatchingJsRuntime = new(memorySessionStorage, StorageKey);
    await using Host host = new(memorySessionStorage, Ada(), javascriptJSRuntime: javascriptPostWatchingJsRuntime);
    await host.Ready("ada");
    await host.FormDraftState.SaveDraft(Form, "ada", Draft, Baseline);

    await host.Store.GetState<ProfileState>().SignOut();

    javascriptPostWatchingJsRuntime.AtPost.ShouldNotBeNull();
    javascriptPostWatchingJsRuntime.AtPost.ShouldNotContain("Ada Lovelace");
    memorySessionStorage.Read(StorageKey).ShouldNotContain("Ada Lovelace");
    host.FormDraftState.Drafts.ShouldBeEmpty();
  }

  [Proves(typeof(FormDraftState.SaveDraftActionSet.Handler), nameof(FormDraftState.SaveDraftActionSet.Handler.Handle))]
  public static async Task EmptyPrincipal_Should_NotStoreADraft()
  {
    MemorySessionStorage memorySessionStorage = new();
    await using Host host = new(memorySessionStorage, Ada(), session: true);
    await host.Ready("ada");
    await host.FormDraftState.SaveDraft(Form, "ada", Draft, Baseline);
    await host.FormDraftState.ClearDrafts();

    await host.FormDraftState.SaveDraft(Form, "", Draft, Baseline);
    await host.FormDraftSession.NoteAsync(Form, Baseline, Draft);
    await host.FormDraftSession.FlushAsync();

    host.FormDraftState.PrincipalId.ShouldBe("");
    host.FormDraftState.Drafts.ShouldBeEmpty();
    memorySessionStorage.Read(StorageKey).ShouldNotContain("Ada Lovelace");
  }

  [Proves(typeof(FormDraftSession), nameof(FormDraftSession.RestoreAsync))]
  public static async Task RecordKey_Should_KeepTheOtherRecordsDraft()
  {
    Guid roleA = Guid.Parse("11111111-1111-1111-1111-111111111111");
    Guid roleB = Guid.Parse("22222222-2222-2222-2222-222222222222");
    CreateRole.Command serverACommand = new() { Name = "Ada", Description = "Keeper" };
    string baselineA = FormDraftJson.Of(serverACommand);
    string draftA = FormDraftJson.Of(new CreateRole.Command { Name = "Ada Lovelace", Description = "Keeper" });
    string form = FormSuggestionState.KeyFor(typeof(RoleState.CreateRoleActionSet.Action));
    string keyA = form + ":" + roleA.ToString("D");
    await using ScopeHost scopeHost = new(Ada());
    await scopeHost.Ready("ada");
    await scopeHost.FormDraftState.SaveDraft(keyA, "ada", draftA, baselineA);

    FormPrefillScope<RoleState.CreateRoleActionSet.Action> scopeAFormPrefillScope = await scopeHost.Render(serverACommand, roleA.ToString("D"));
    await InteractiveHtmlRenderer.InvokeAfterRenderAsync(scopeAFormPrefillScope);
    serverACommand.Name.ShouldBe("Ada Lovelace");

    CreateRole.Command serverBCommand = new() { Name = "Bea", Description = "Other" };
    FormPrefillScope<RoleState.CreateRoleActionSet.Action> scopeBFormPrefillScope = await scopeHost.Render(serverBCommand, roleB.ToString("D"));
    await InteractiveHtmlRenderer.InvokeAfterRenderAsync(scopeBFormPrefillScope);

    serverBCommand.Name.ShouldBe("Bea");
    scopeHost.FormDraftState.Drafts[keyA].DraftJson.ShouldBe(draftA);
  }

  [Proves(typeof(FormDraftState.SessionChangedActionSet.Handler), nameof(FormDraftState.SessionChangedActionSet.Handler.Handle))]
  public static async Task SessionChanged_Should_DropThePreviousPrincipal()
  {
    MemorySessionStorage memorySessionStorage = new();
    await using Host host = new(memorySessionStorage, Ada());
    await host.Ready("ada");
    await host.FormDraftState.SaveDraft(Form, "ada", Draft, Baseline);

    await host.FormDraftState.SessionChanged("bee");

    host.FormDraftState.PrincipalId.ShouldBe("bee");
    host.FormDraftState.Drafts.ShouldBeEmpty();
    memorySessionStorage.Read(StorageKey).ShouldNotContain("Ada Lovelace");

    await host.FormDraftState.SaveDraft(Form, "bee", Draft, Baseline);
    await host.FormDraftState.SessionChanged("bee");
    host.FormDraftState.Drafts.ShouldContainKey(Form);
  }

  [Proves(typeof(FormDraftState), nameof(FormDraftState.IsSecretForm))]
  public static async Task SecretForm_Should_NotBeStored()
  {
    typeof(FormDraftState).GetProperties().Any(propertyInfo => propertyInfo.Name.Contains("ApiKey", StringComparison.Ordinal))
      .ShouldBeFalse();
    MemorySessionStorage memorySessionStorage = new();
    await using Host host = new(memorySessionStorage, Ada());
    await host.Ready("ada");

    await host.FormDraftState.SaveDraft("UserChatTargetForm", "ada", "sk-live-secret", Baseline);

    host.FormDraftState.Drafts.ShouldBeEmpty();
    string stored = memorySessionStorage.Read(StorageKey);
    stored.ShouldNotContain("sk-live-secret");
  }

  [Proves(typeof(FormDraftSession), nameof(FormDraftSession.RestoreAsync))]
  public static async Task MatchingBaseline_Should_RestoreAndLeaveTheFormDirty()
  {
    CreateRole.Command serverCommand = new() { Name = "Ada", Description = "Keeper" };
    string baseline = FormDraftJson.Of(serverCommand);
    string draft = FormDraftJson.Of(new CreateRole.Command { Name = "Ada Lovelace", Description = "Keeper" });
    await using ScopeHost scopeHost = new(Ada());
    await scopeHost.Ready("ada");
    string form = FormSuggestionState.KeyFor(typeof(RoleState.CreateRoleActionSet.Action));
    await scopeHost.FormDraftState.SaveDraft(form, "ada", draft, baseline);

    FormPrefillScope<RoleState.CreateRoleActionSet.Action> formPrefillScope = await scopeHost.Render(serverCommand);
    await InteractiveHtmlRenderer.InvokeAfterRenderAsync(formPrefillScope);

    serverCommand.Name.ShouldBe("Ada Lovelace");
    scopeHost.Store.GetState<UnsavedChangesState>().IsDirty(form).ShouldBeTrue();
  }

  [Proves(typeof(FormDraftSession), nameof(FormDraftSession.RestoreAsync))]
  public static async Task MovedBaseline_Should_DropTheDraft()
  {
    string staleBaseline = FormDraftJson.Of(new CreateRole.Command { Name = "Old", Description = "Keeper" });
    string draft = FormDraftJson.Of(new CreateRole.Command { Name = "Ada Lovelace", Description = "Keeper" });
    CreateRole.Command serverCommand = new() { Name = "Ada", Description = "Keeper" };
    await using ScopeHost scopeHost = new(Ada());
    await scopeHost.Ready("ada");
    string form = FormSuggestionState.KeyFor(typeof(RoleState.CreateRoleActionSet.Action));
    await scopeHost.FormDraftState.SaveDraft(form, "ada", draft, staleBaseline);

    FormPrefillScope<RoleState.CreateRoleActionSet.Action> formPrefillScope = await scopeHost.Render(serverCommand);
    await InteractiveHtmlRenderer.InvokeAfterRenderAsync(formPrefillScope);

    serverCommand.Name.ShouldBe("Ada");
    scopeHost.FormDraftState.Drafts.ContainsKey(form).ShouldBeFalse();
    scopeHost.Store.GetState<UnsavedChangesState>().IsDirty(form).ShouldBeFalse();
  }

  [Proves(typeof(FormDraftSession), nameof(FormDraftSession.FlushAsync))]
  public static async Task Pause_Should_SaveOnFlushRatherThanOnTheKeystroke()
  {
    await using Host host = new(new MemorySessionStorage(), Ada(), session: true);
    await host.Ready("ada");

    await host.FormDraftSession.NoteAsync(Form, Baseline, Draft);
    host.FormDraftState.Drafts.ShouldBeEmpty();

    await host.FormDraftSession.FlushAsync();

    host.FormDraftState.Drafts[Form].DraftJson.ShouldBe(Draft);
  }

  [Proves(typeof(UnsavedChangesState.NavigationListener), nameof(UnsavedChangesState.NavigationListener.HandleLocationChangingAsync))]
  public static async Task LeavePrompt_Should_FlushThePausedDraftFirst()
  {
    await using Host host = new(new MemorySessionStorage(), Ada(), session: true, listener: true);
    await host.Ready("ada");
    await host.Store.GetState<UnsavedChangesState>().SetFormDirty(Form, true);
    await host.FormDraftSession.NoteAsync(Form, Baseline, Draft);
    LocationChangingContext locationChangingContext = new()
    {
      TargetLocation = "http://localhost/other",
      IsNavigationIntercepted = true,
      CancellationToken = CancellationToken.None
    };

    Task handling = host.NavigationListener.HandleLocationChangingAsync(locationChangingContext).AsTask();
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

    host.FormDraftState.Drafts[Form].DraftJson.ShouldBe(Draft);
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
    private readonly ServiceProvider ServiceProvider;
    private readonly IServiceScope ServiceScope;

    public Host
    (
      MemorySessionStorage memorySessionStorage,
      ClaimsPrincipal userClaimsPrincipal,
      bool session = false,
      bool listener = false,
      IJSRuntime? javascriptJSRuntime = null
    )
    {
      ServiceCollection serviceCollection = StaticRenderHost.CreateServices(userClaimsPrincipal: userClaimsPrincipal);
      for (int index = serviceCollection.Count - 1; index >= 0; index--)
      {
        if (serviceCollection[index].ServiceType == typeof(ISessionStorageService))
        {
          serviceCollection.RemoveAt(index);
        }
      }

      serviceCollection.AddSingleton<ISessionStorageService>(memorySessionStorage);
      if (javascriptJSRuntime is not null)
      {
        for (int index = serviceCollection.Count - 1; index >= 0; index--)
        {
          if (serviceCollection[index].ServiceType == typeof(IJSRuntime))
          {
            serviceCollection.RemoveAt(index);
          }
        }

        serviceCollection.AddSingleton(javascriptJSRuntime);
      }

      if (session || listener)
      {
        serviceCollection.AddScoped<FormDraftSession>();
      }

      if (listener)
      {
        serviceCollection.AddScoped<NavigationManager, LockingTestNavigationManager>();
        serviceCollection.AddScoped<UnsavedChangesState.NavigationListener>();
      }

      ServiceProvider = serviceCollection.BuildServiceProvider();
      ServiceScope = ServiceProvider.CreateScope();
      Store = ServiceScope.ServiceProvider.GetRequiredService<IStore>();
    }

    public IStore Store { get; }

    public IServiceProvider ServicesServiceProvider => ServiceScope.ServiceProvider;

    public FormDraftState FormDraftState => Store.GetState<FormDraftState>();

    public FormDraftSession FormDraftSession => ServiceScope.ServiceProvider.GetRequiredService<FormDraftSession>();

    public UnsavedChangesState.NavigationListener NavigationListener =>
      ServiceScope.ServiceProvider.GetRequiredService<UnsavedChangesState.NavigationListener>();

    public async Task Ready(string principalId)
    {
      await Store.WaitForInitializationAsync<FormDraftState>();
      await FormDraftState.SessionChanged(principalId);
    }

    public async ValueTask DisposeAsync()
    {
      if (ServiceScope.ServiceProvider.GetService<FormDraftSession>() is IDisposable draftsDisposable)
      {
        draftsDisposable.Dispose();
      }

      ServiceScope.Dispose();
      await ServiceProvider.DisposeAsync();
    }
  }

  private sealed class ScopeHost : IAsyncDisposable
  {
    private readonly Host InnerHost;
    private readonly InteractiveHtmlRenderer InteractiveHtmlRenderer;

    public ScopeHost(ClaimsPrincipal userClaimsPrincipal)
    {
      InnerHost = new Host(new MemorySessionStorage(), userClaimsPrincipal, session: true);
      InteractiveHtmlRenderer = new InteractiveHtmlRenderer
      (
        InnerScopeServiceProvider,
        InnerScopeServiceProvider.GetRequiredService<ILoggerFactory>()
      );
    }

    private IServiceProvider InnerScopeServiceProvider => InnerHost.ServicesServiceProvider;

    public IStore Store => InnerHost.Store;

    public FormDraftState FormDraftState => InnerHost.FormDraftState;

    public Task Ready(string principalId) => InnerHost.Ready(principalId);

    public async Task<FormPrefillScope<RoleState.CreateRoleActionSet.Action>> Render
    (
      CreateRole.Command modelCommand,
      string? recordKey = null
    )
    {
      Capture capture = new();
      HtmlRootComponent htmlRootComponent = await InteractiveHtmlRenderer.Dispatcher.InvokeAsync(() =>
        InteractiveHtmlRenderer.BeginRenderingComponent(
          typeof(CaptureHost),
          ParameterView.FromDictionary(new Dictionary<string, object?>
          {
            [nameof(CaptureHost.ModelCommand)] = modelCommand,
            [nameof(CaptureHost.RecordKey)] = recordKey,
            [nameof(CaptureHost.Capture)] = capture
          })));
      await htmlRootComponent.QuiescenceTask;
      return capture.FormPrefillScope ?? throw new InvalidOperationException("FormPrefillScope did not render.");
    }

    public async ValueTask DisposeAsync()
    {
      await using (InteractiveHtmlRenderer)
      {
      }

      await InnerHost.DisposeAsync();
    }

    private sealed class Capture
    {
      public FormPrefillScope<RoleState.CreateRoleActionSet.Action>? FormPrefillScope { get; set; }
    }

    private sealed class CaptureHost : ComponentBase
    {
      [Parameter] public CreateRole.Command? ModelCommand { get; set; }

      [Parameter] public string? RecordKey { get; set; }

      [Parameter] public Capture? Capture { get; set; }

      protected override void BuildRenderTree(RenderTreeBuilder builder)
      {
        builder.OpenComponent<FormPrefillScope<RoleState.CreateRoleActionSet.Action>>(0);
        builder.AddAttribute(1, "Model", ModelCommand);
        builder.AddAttribute(2, "Noun", "role");
        builder.AddAttribute(3, "RecordKey", RecordKey);
        builder.AddComponentReferenceCapture(4, instance =>
        {
          if (Capture is not null)
          {
            Capture.FormPrefillScope = (FormPrefillScope<RoleState.CreateRoleActionSet.Action>)instance;
          }
        });
        builder.CloseComponent();
      }
    }
  }
}
