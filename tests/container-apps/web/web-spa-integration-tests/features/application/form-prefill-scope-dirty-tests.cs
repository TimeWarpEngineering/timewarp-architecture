#region Purpose
// FormPrefillScope reports its dirty bit on a flip, and clears that key when it disposes.
#endregion

#region Design
// The model is a CreateRole command so the snapshot uses the contract serializer.
// InteractiveHtmlRenderer reports an interactive renderer. StaticHtmlRenderer never runs
// OnAfterRenderAsync, so the test invokes it, and OnParametersSet the same way for a new
// model reference: the renderer cancels display updates, so a StateHasChanged does not
// deliver the new parameter. A new command reference is a model replacement. Typing back
// to the snapshotted JSON is an undo. An agent draft is applied by the scope itself and
// must leave the bit dirty. Disposal goes through the renderer. A dirty scope clears its
// key. A scope that never reported dirty still releases the store subscription. An
// overlapping after-render starts while a clean snapshot's drop is held in session
// storage. The edit made during that hold stays dirty and is the stored draft. The suite
// project is not a standalone Jaribu runfile.
#endregion

namespace FormPrefillScope_;

[TestTag("Unit")]
internal class ReportDirty_Should_
{
  private static readonly string Form =
    FormSuggestionState.KeyFor(typeof(RoleState.CreateRoleActionSet.Action));

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<ReportDirty_Should_>();

  public static async Task Edit_Should_ReportDirty_And_UndoOrReplacement_Should_ReportClean()
  {
    await using Fixture fixture = new();
    CreateRole.Command modelCommand = new() { Name = "Ada", Description = "Keeper" };
    FormPrefillScope<RoleState.CreateRoleActionSet.Action> formPrefillScope = await fixture.Render(modelCommand);

    await RenderAfter(formPrefillScope);
    fixture.Store.GetState<UnsavedChangesState>().IsDirty(Form).ShouldBeFalse();

    modelCommand.Name = "Ada Lovelace";
    await RenderAfter(formPrefillScope);
    fixture.Store.GetState<UnsavedChangesState>().IsDirty(Form).ShouldBeTrue();

    modelCommand.Name = "Ada";
    await RenderAfter(formPrefillScope);
    fixture.Store.GetState<UnsavedChangesState>().IsDirty(Form).ShouldBeFalse();

    modelCommand.Name = "Ada Lovelace";
    await RenderAfter(formPrefillScope);
    fixture.Store.GetState<UnsavedChangesState>().IsDirty(Form).ShouldBeTrue();

    PropertyInfo modelPropertyInfo = formPrefillScope.GetType().GetProperty(nameof(FormPrefillScope<>.Model))
      ?? throw new InvalidOperationException("Model");
    modelPropertyInfo.SetValue(formPrefillScope, new CreateRole.Command { Name = "Grace", Description = "Keeper" });
    SetParameters(formPrefillScope);
    await RenderAfter(formPrefillScope);
    fixture.Store.GetState<UnsavedChangesState>().IsDirty(Form).ShouldBeFalse();
  }

  public static async Task AppliedDraft_Should_LeaveTheFormDirty()
  {
    await using Fixture fixture = new();
    FormPrefillScope<RoleState.CreateRoleActionSet.Action> formPrefillScope = await fixture.Render
    (
      new CreateRole.Command { Name = "Ada", Description = "Keeper" }
    );
    await RenderAfter(formPrefillScope);

    await fixture.Store.GetState<FormSuggestionState>().SetFormSuggestion
    (
      Form,
      """{"name":"Auditor"}"""
    );
    await RenderAfter(formPrefillScope);
    await RenderAfter(formPrefillScope);

    fixture.Store.GetState<UnsavedChangesState>().IsDirty(Form).ShouldBeTrue();
  }

  public static async Task Dispose_Should_ClearItsKey()
  {
    await using Fixture fixture = new();
    CreateRole.Command modelCommand = new() { Name = "Ada", Description = "Keeper" };
    FormPrefillScope<RoleState.CreateRoleActionSet.Action> formPrefillScope = await fixture.Render(modelCommand);
    modelCommand.Name = "Changed";
    await RenderAfter(formPrefillScope);
    fixture.Store.GetState<UnsavedChangesState>().IsDirty(Form).ShouldBeTrue();

    await fixture.ReleaseComponents();

    fixture.Store.GetState<UnsavedChangesState>().IsDirty(Form).ShouldBeFalse();
    ComponentStateDisposal.ShouldHaveReleasedStoreSubscription(formPrefillScope);
  }

  public static async Task OverlappingRender_Should_KeepTheDirtyBitAndTheDraft()
  {
    await using OverlapFixture overlapFixture = new();
    CreateRole.Command modelCommand = new() { Name = "Ada", Description = "Keeper" };
    await overlapFixture.Render(modelCommand);

    await overlapFixture.AfterRender();
    modelCommand.Name = "Ada Lovelace";
    await overlapFixture.AfterRender();
    await overlapFixture.FormDraftSession.FlushAsync();
    overlapFixture.Drafts.ShouldContainKey(Form);

    modelCommand.Name = "Ada";
    TaskCompletionSource enteredTaskCompletionSource = new(TaskCreationOptions.RunContinuationsAsynchronously);
    TaskCompletionSource releaseTaskCompletionSource = new(TaskCreationOptions.RunContinuationsAsynchronously);
    overlapFixture.MemorySessionStorage.OnWrite = async () =>
    {
      enteredTaskCompletionSource.TrySetResult();
      await releaseTaskCompletionSource.Task.ConfigureAwait(true);
    };

    Task pass1 = overlapFixture.AfterRender();
    await enteredTaskCompletionSource.Task.WaitAsync(TimeSpan.FromSeconds(5));
    pass1.IsCompleted.ShouldBeFalse();

    modelCommand.Name = "Grace";
    Task pass2 = overlapFixture.AfterRender();
    await pass2.WaitAsync(TimeSpan.FromSeconds(5));
    pass1.IsCompleted.ShouldBeFalse();

    releaseTaskCompletionSource.TrySetResult();
    await pass1.WaitAsync(TimeSpan.FromSeconds(5));
    await overlapFixture.FormDraftSession.FlushAsync();

    overlapFixture.Store.GetState<UnsavedChangesState>().IsDirty(Form).ShouldBeTrue();
    overlapFixture.Drafts[Form].DraftJson.ShouldBe(FormDraftJson.Of(modelCommand));
  }

  public static async Task CleanDispose_Should_ReleaseTheStoreSubscription()
  {
    await using Fixture fixture = new();
    FormPrefillScope<RoleState.CreateRoleActionSet.Action> formPrefillScope = await fixture.Render
    (
      new CreateRole.Command { Name = "Ada", Description = "Keeper" }
    );
    await RenderAfter(formPrefillScope);
    fixture.Store.GetState<UnsavedChangesState>().IsDirty(Form).ShouldBeFalse();

    await fixture.ReleaseComponents();

    fixture.Store.GetState<UnsavedChangesState>().IsDirty(Form).ShouldBeFalse();
    ComponentStateDisposal.ShouldHaveReleasedStoreSubscription(formPrefillScope);
  }

  private static Task RenderAfter(ComponentBase scopeComponentBase) =>
    InteractiveHtmlRenderer.InvokeAfterRenderAsync(scopeComponentBase);

  private static void SetParameters(ComponentBase componentBase)
  {
    MethodInfo methodInfo = typeof(ComponentBase).GetMethod
    (
      "OnParametersSet",
      BindingFlags.Instance | BindingFlags.NonPublic
    ) ?? throw new InvalidOperationException("OnParametersSet");
    methodInfo.Invoke(componentBase, null);
  }

  private sealed class Fixture : IAsyncDisposable
  {
    private readonly ServiceProvider ServiceProvider;
    private readonly IServiceScope ServiceScope;
    private readonly InteractiveHtmlRenderer InteractiveHtmlRenderer;

    public Fixture()
    {
      ServiceCollection serviceCollection = StaticRenderHost.CreateServices();
      ServiceProvider = serviceCollection.BuildServiceProvider();
      ServiceScope = ServiceProvider.CreateScope();
      Store = ServiceScope.ServiceProvider.GetRequiredService<IStore>();
      InteractiveHtmlRenderer = new InteractiveHtmlRenderer
      (
        ServiceScope.ServiceProvider,
        ServiceScope.ServiceProvider.GetRequiredService<ILoggerFactory>()
      );
    }

    public IStore Store { get; }

    public Task ReleaseComponents() => ((IAsyncDisposable)InteractiveHtmlRenderer).DisposeAsync().AsTask();

    public async Task<FormPrefillScope<RoleState.CreateRoleActionSet.Action>> Render(CreateRole.Command modelCommand)
    {
      Capture capture = new();
      HtmlRootComponent htmlRootComponent = await InteractiveHtmlRenderer.Dispatcher.InvokeAsync(() =>
        InteractiveHtmlRenderer.BeginRenderingComponent(
          typeof(ScopeHost),
          ParameterView.FromDictionary(new Dictionary<string, object?>
          {
            [nameof(ScopeHost.ModelCommand)] = modelCommand,
            [nameof(ScopeHost.Capture)] = capture
          })));
      await htmlRootComponent.QuiescenceTask;
      return capture.FormPrefillScope ?? throw new InvalidOperationException("FormPrefillScope did not render.");
    }

    public async ValueTask DisposeAsync()
    {
      await using (InteractiveHtmlRenderer)
      {
      }

      ServiceScope.Dispose();
      ServiceProvider.Dispose();
    }
  }

  private sealed class Capture
  {
    public FormPrefillScope<RoleState.CreateRoleActionSet.Action>? FormPrefillScope { get; set; }
  }

  private sealed class ScopeHost : ComponentBase
  {
    [Parameter] public CreateRole.Command? ModelCommand { get; set; }

    [Parameter] public Capture? Capture { get; set; }

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
      builder.OpenComponent<FormPrefillScope<RoleState.CreateRoleActionSet.Action>>(0);
      builder.AddAttribute(1, "Model", ModelCommand);
      builder.AddAttribute(2, "Noun", "role");
      builder.AddComponentReferenceCapture(3, instance =>
      {
        if (Capture is not null)
        {
          Capture.FormPrefillScope = (FormPrefillScope<RoleState.CreateRoleActionSet.Action>)instance;
        }
      });
      builder.CloseComponent();
    }
  }

  private sealed class OverlapFixture : IAsyncDisposable
  {
    private readonly ServiceProvider ServiceProvider;
    private readonly IServiceScope ServiceScope;
    private readonly InteractiveHtmlRenderer InteractiveHtmlRenderer;

    public OverlapFixture()
    {
      MemorySessionStorage = new FormDraftState_.MemorySessionStorage();
      ClaimsPrincipal userClaimsPrincipal = new(new ClaimsIdentity([new Claim("sub", "ada")], authenticationType: "test"));
      ServiceCollection serviceCollection = StaticRenderHost.CreateServices(userClaimsPrincipal: userClaimsPrincipal);
      for (int index = serviceCollection.Count - 1; index >= 0; index--)
      {
        Type serviceType = serviceCollection[index].ServiceType;
        if (serviceType == typeof(TimeProvider) || serviceType == typeof(ISessionStorageService))
        {
          serviceCollection.RemoveAt(index);
        }
      }

      serviceCollection.AddSingleton<TimeProvider>(new FrozenTime());
      serviceCollection.AddSingleton<ISessionStorageService>(MemorySessionStorage);
      serviceCollection.AddScoped<FormDraftSession>();
      ServiceProvider = serviceCollection.BuildServiceProvider();
      ServiceScope = ServiceProvider.CreateScope();
      Store = ServiceScope.ServiceProvider.GetRequiredService<IStore>();
      InteractiveHtmlRenderer = new InteractiveHtmlRenderer(
        ServiceScope.ServiceProvider,
        ServiceScope.ServiceProvider.GetRequiredService<ILoggerFactory>());
    }

    public FormDraftState_.MemorySessionStorage MemorySessionStorage { get; }

    public IStore Store { get; }

    public FormDraftSession FormDraftSession => ServiceScope.ServiceProvider.GetRequiredService<FormDraftSession>();

    public Dictionary<string, FormDraftEntry> Drafts => Store.GetState<FormDraftState>().Drafts;

    public async Task<FormPrefillScope<RoleState.CreateRoleActionSet.Action>> Render(CreateRole.Command modelCommand)
    {
      await Store.WaitForInitializationAsync<FormDraftState>();
      await Store.GetState<FormDraftState>().SessionChanged("ada");
      Capture capture = new();
      HtmlRootComponent htmlRootComponent = await InteractiveHtmlRenderer.Dispatcher.InvokeAsync(() =>
        InteractiveHtmlRenderer.BeginRenderingComponent(
          typeof(ScopeHost),
          ParameterView.FromDictionary(new Dictionary<string, object?>
          {
            [nameof(ScopeHost.ModelCommand)] = modelCommand,
            [nameof(ScopeHost.Capture)] = capture
          })));
      await htmlRootComponent.QuiescenceTask;
      RenderedFormPrefillScope = capture.FormPrefillScope ?? throw new InvalidOperationException("FormPrefillScope did not render.");
      return RenderedFormPrefillScope;
    }

    private FormPrefillScope<RoleState.CreateRoleActionSet.Action>? RenderedFormPrefillScope { get; set; }

    public Task AfterRender()
    {
      FormPrefillScope<RoleState.CreateRoleActionSet.Action> formPrefillScope = RenderedFormPrefillScope
        ?? throw new InvalidOperationException("FormPrefillScope did not render.");
      return InteractiveHtmlRenderer.Dispatcher.InvokeAsync(() => InteractiveHtmlRenderer.InvokeAfterRenderAsync(formPrefillScope));
    }

    public async ValueTask DisposeAsync()
    {
      await using (InteractiveHtmlRenderer)
      {
      }

      ServiceScope.Dispose();
      await ServiceProvider.DisposeAsync();
    }

    private sealed class FrozenTime : TimeProvider
    {
      public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period) =>
        new IdleTimer();

      private sealed class IdleTimer : ITimer
      {
        public bool Change(TimeSpan dueTime, TimeSpan period) => false;

        public void Dispose()
        {
        }

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
      }
    }
  }
}
