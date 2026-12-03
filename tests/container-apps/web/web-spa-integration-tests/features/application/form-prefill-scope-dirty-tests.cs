#region Purpose
// FormPrefillScope reports its dirty bit on a flip, and clears that key when it disposes.
#endregion

#region Design
// Task 542. The model is a CreateRole command so the snapshot uses the contract serializer.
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

using System.Reflection;
using System.Security.Claims;
using Blazored.SessionStorage;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web.HtmlRendering;
using Microsoft.Extensions.Logging;
using TimeWarp.Architecture.Features.Admin.Roles;
using TimeWarp.Architecture.Features.Applications;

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
    CreateRole.Command model = new() { Name = "Ada", Description = "Keeper" };
    FormPrefillScope<RoleState.CreateRoleActionSet.Action> scope = await fixture.Render(model);

    await RenderAfter(scope);
    fixture.Store.GetState<UnsavedChangesState>().IsDirty(Form).ShouldBeFalse();

    model.Name = "Ada Lovelace";
    await RenderAfter(scope);
    fixture.Store.GetState<UnsavedChangesState>().IsDirty(Form).ShouldBeTrue();

    model.Name = "Ada";
    await RenderAfter(scope);
    fixture.Store.GetState<UnsavedChangesState>().IsDirty(Form).ShouldBeFalse();

    model.Name = "Ada Lovelace";
    await RenderAfter(scope);
    fixture.Store.GetState<UnsavedChangesState>().IsDirty(Form).ShouldBeTrue();

    PropertyInfo modelProperty = scope.GetType().GetProperty(nameof(FormPrefillScope<>.Model))
      ?? throw new InvalidOperationException("Model");
    modelProperty.SetValue(scope, new CreateRole.Command { Name = "Grace", Description = "Keeper" });
    SetParameters(scope);
    await RenderAfter(scope);
    fixture.Store.GetState<UnsavedChangesState>().IsDirty(Form).ShouldBeFalse();
  }

  public static async Task AppliedDraft_Should_LeaveTheFormDirty()
  {
    await using Fixture fixture = new();
    FormPrefillScope<RoleState.CreateRoleActionSet.Action> scope = await fixture.Render
    (
      new CreateRole.Command { Name = "Ada", Description = "Keeper" }
    );
    await RenderAfter(scope);

    await fixture.Store.GetState<FormSuggestionState>().SetFormSuggestion
    (
      Form,
      """{"name":"Auditor"}"""
    );
    await RenderAfter(scope);
    await RenderAfter(scope);

    fixture.Store.GetState<UnsavedChangesState>().IsDirty(Form).ShouldBeTrue();
  }

  public static async Task Dispose_Should_ClearItsKey()
  {
    await using Fixture fixture = new();
    CreateRole.Command model = new() { Name = "Ada", Description = "Keeper" };
    FormPrefillScope<RoleState.CreateRoleActionSet.Action> scope = await fixture.Render(model);
    model.Name = "Changed";
    await RenderAfter(scope);
    fixture.Store.GetState<UnsavedChangesState>().IsDirty(Form).ShouldBeTrue();

    await fixture.ReleaseComponents();

    fixture.Store.GetState<UnsavedChangesState>().IsDirty(Form).ShouldBeFalse();
    ComponentStateDisposal.ShouldHaveReleasedStoreSubscription(scope);
  }

  public static async Task OverlappingRender_Should_KeepTheDirtyBitAndTheDraft()
  {
    await using OverlapFixture fixture = new();
    CreateRole.Command model = new() { Name = "Ada", Description = "Keeper" };
    await fixture.Render(model);

    await fixture.AfterRender();
    model.Name = "Ada Lovelace";
    await fixture.AfterRender();
    await fixture.Session.FlushAsync();
    fixture.Drafts.ShouldContainKey(Form);

    model.Name = "Ada";
    TaskCompletionSource entered = new(TaskCreationOptions.RunContinuationsAsynchronously);
    TaskCompletionSource release = new(TaskCreationOptions.RunContinuationsAsynchronously);
    fixture.Memory.OnWrite = async () =>
    {
      entered.TrySetResult();
      await release.Task.ConfigureAwait(true);
    };

    Task pass1 = fixture.AfterRender();
    await entered.Task.WaitAsync(TimeSpan.FromSeconds(5));
    pass1.IsCompleted.ShouldBeFalse();

    model.Name = "Grace";
    Task pass2 = fixture.AfterRender();
    await pass2.WaitAsync(TimeSpan.FromSeconds(5));
    pass1.IsCompleted.ShouldBeFalse();

    release.TrySetResult();
    await pass1.WaitAsync(TimeSpan.FromSeconds(5));
    await fixture.Session.FlushAsync();

    fixture.Store.GetState<UnsavedChangesState>().IsDirty(Form).ShouldBeTrue();
    fixture.Drafts[Form].DraftJson.ShouldBe(FormDraftJson.Of(model));
  }

  public static async Task CleanDispose_Should_ReleaseTheStoreSubscription()
  {
    await using Fixture fixture = new();
    FormPrefillScope<RoleState.CreateRoleActionSet.Action> scope = await fixture.Render
    (
      new CreateRole.Command { Name = "Ada", Description = "Keeper" }
    );
    await RenderAfter(scope);
    fixture.Store.GetState<UnsavedChangesState>().IsDirty(Form).ShouldBeFalse();

    await fixture.ReleaseComponents();

    fixture.Store.GetState<UnsavedChangesState>().IsDirty(Form).ShouldBeFalse();
    ComponentStateDisposal.ShouldHaveReleasedStoreSubscription(scope);
  }

  private static Task RenderAfter(ComponentBase scope) =>
    InteractiveHtmlRenderer.InvokeAfterRenderAsync(scope);

  private static void SetParameters(ComponentBase component)
  {
    MethodInfo method = typeof(ComponentBase).GetMethod
    (
      "OnParametersSet",
      BindingFlags.Instance | BindingFlags.NonPublic
    ) ?? throw new InvalidOperationException("OnParametersSet");
    method.Invoke(component, null);
  }

  private sealed class Fixture : IAsyncDisposable
  {
    private readonly ServiceProvider Provider;
    private readonly IServiceScope Scope;
    private readonly InteractiveHtmlRenderer Renderer;

    public Fixture()
    {
      ServiceCollection services = StaticRenderHost.CreateServices();
      Provider = services.BuildServiceProvider();
      Scope = Provider.CreateScope();
      Store = Scope.ServiceProvider.GetRequiredService<IStore>();
      Renderer = new InteractiveHtmlRenderer
      (
        Scope.ServiceProvider,
        Scope.ServiceProvider.GetRequiredService<ILoggerFactory>()
      );
    }

    public IStore Store { get; }

    public Task ReleaseComponents() => ((IAsyncDisposable)Renderer).DisposeAsync().AsTask();

    public async Task<FormPrefillScope<RoleState.CreateRoleActionSet.Action>> Render(CreateRole.Command model)
    {
      Capture capture = new();
      HtmlRootComponent root = await Renderer.Dispatcher.InvokeAsync(() =>
        Renderer.BeginRenderingComponent(
          typeof(ScopeHost),
          ParameterView.FromDictionary(new Dictionary<string, object?>
          {
            [nameof(ScopeHost.Model)] = model,
            [nameof(ScopeHost.Capture)] = capture
          })));
      await root.QuiescenceTask;
      return capture.Scope ?? throw new InvalidOperationException("FormPrefillScope did not render.");
    }

    public async ValueTask DisposeAsync()
    {
      await using (Renderer)
      {
      }

      Scope.Dispose();
      Provider.Dispose();
    }
  }

  private sealed class Capture
  {
    public FormPrefillScope<RoleState.CreateRoleActionSet.Action>? Scope { get; set; }
  }

  private sealed class ScopeHost : ComponentBase
  {
    [Parameter] public CreateRole.Command? Model { get; set; }

    [Parameter] public Capture? Capture { get; set; }

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
      builder.OpenComponent<FormPrefillScope<RoleState.CreateRoleActionSet.Action>>(0);
      builder.AddAttribute(1, "Model", Model);
      builder.AddAttribute(2, "Noun", "role");
      builder.AddComponentReferenceCapture(3, instance =>
      {
        if (Capture is not null)
        {
          Capture.Scope = (FormPrefillScope<RoleState.CreateRoleActionSet.Action>)instance;
        }
      });
      builder.CloseComponent();
    }
  }

  private sealed class OverlapFixture : IAsyncDisposable
  {
    private readonly ServiceProvider Provider;
    private readonly IServiceScope Scope;
    private readonly InteractiveHtmlRenderer Renderer;

    public OverlapFixture()
    {
      Memory = new FormDraftState_.MemorySessionStorage();
      ClaimsPrincipal user = new(new ClaimsIdentity([new Claim("sub", "ada")], authenticationType: "test"));
      ServiceCollection services = StaticRenderHost.CreateServices(user: user);
      for (int index = services.Count - 1; index >= 0; index--)
      {
        Type serviceType = services[index].ServiceType;
        if (serviceType == typeof(TimeProvider) || serviceType == typeof(ISessionStorageService))
        {
          services.RemoveAt(index);
        }
      }

      services.AddSingleton<TimeProvider>(new FrozenTime());
      services.AddSingleton<ISessionStorageService>(Memory);
      services.AddScoped<FormDraftSession>();
      Provider = services.BuildServiceProvider();
      Scope = Provider.CreateScope();
      Store = Scope.ServiceProvider.GetRequiredService<IStore>();
      Renderer = new InteractiveHtmlRenderer(
        Scope.ServiceProvider,
        Scope.ServiceProvider.GetRequiredService<ILoggerFactory>());
    }

    public FormDraftState_.MemorySessionStorage Memory { get; }

    public IStore Store { get; }

    public FormDraftSession Session => Scope.ServiceProvider.GetRequiredService<FormDraftSession>();

    public Dictionary<string, FormDraftEntry> Drafts => Store.GetState<FormDraftState>().Drafts;

    public async Task<FormPrefillScope<RoleState.CreateRoleActionSet.Action>> Render(CreateRole.Command model)
    {
      await Store.WaitForInitializationAsync<FormDraftState>();
      await Store.GetState<FormDraftState>().SessionChanged("ada");
      Capture capture = new();
      HtmlRootComponent root = await Renderer.Dispatcher.InvokeAsync(() =>
        Renderer.BeginRenderingComponent(
          typeof(ScopeHost),
          ParameterView.FromDictionary(new Dictionary<string, object?>
          {
            [nameof(ScopeHost.Model)] = model,
            [nameof(ScopeHost.Capture)] = capture
          })));
      await root.QuiescenceTask;
      Rendered = capture.Scope ?? throw new InvalidOperationException("FormPrefillScope did not render.");
      return Rendered;
    }

    private FormPrefillScope<RoleState.CreateRoleActionSet.Action>? Rendered { get; set; }

    public Task AfterRender()
    {
      FormPrefillScope<RoleState.CreateRoleActionSet.Action> scope = Rendered
        ?? throw new InvalidOperationException("FormPrefillScope did not render.");
      return Renderer.Dispatcher.InvokeAsync(() => InteractiveHtmlRenderer.InvokeAfterRenderAsync(scope));
    }

    public async ValueTask DisposeAsync()
    {
      await using (Renderer)
      {
      }

      Scope.Dispose();
      await Provider.DisposeAsync();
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
