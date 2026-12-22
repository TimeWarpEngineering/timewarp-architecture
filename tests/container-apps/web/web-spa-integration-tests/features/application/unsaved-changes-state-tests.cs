#region Purpose
// UnsavedChangesState location-changing handler: clean, Stay, Leave, cancel, and a thrown prompt.
#endregion

#region Design
// These call NavigationListener.HandleLocationChangingAsync with a
// LocationChangingContext. TestNavigationManager.NavigateToCore never notifies that handler,
// so a route change through the stub is not the proof. The host is StaticRenderHost: no
// Aspire boot. The thrown-prompt case replaces the OpenLeavePrompt handler with one that
// throws. The state transaction rolls that back and does not rethrow, so the listener must
// not wait on a prompt that never opened. The suite project is not a standalone Jaribu
// runfile; CI runs it.
#endregion

namespace UnsavedChangesState_;

[TestTag("Unit")]
internal class HandleLocationChanging_Given_
{
  private const string Form = "test-form";

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<HandleLocationChanging_Given_>();

  [Proves(typeof(UnsavedChangesState.NavigationListener), nameof(UnsavedChangesState.NavigationListener.HandleLocationChangingAsync))]
  public static async Task CleanRegistry_Should_AllowNavigationWithoutPrompting()
  {
    using Host host = new();
    LocationChangingContext locationChangingContext = Context();

    await host.NavigationListener.HandleLocationChangingAsync(locationChangingContext);

    Prevented(locationChangingContext).ShouldBeFalse();
    host.UnsavedChangesState.LeavePromptOpen.ShouldBeFalse();
  }

  [Proves(typeof(UnsavedChangesState.NavigationListener), nameof(UnsavedChangesState.NavigationListener.HandleLocationChangingAsync))]
  public static async Task DirtyStay_Should_PreventNavigation()
  {
    using Host host = new();
    await host.UnsavedChangesState.SetFormDirty(Form, true);
    LocationChangingContext locationChangingContext = Context();

    Task handling = host.NavigationListener.HandleLocationChangingAsync(locationChangingContext).AsTask();
    int promptId = await WaitForPrompt(host, handling);
    await host.UnsavedChangesState.AnswerLeavePrompt(promptId, leave: false);
    await handling;

    Prevented(locationChangingContext).ShouldBeTrue();
    host.UnsavedChangesState.LeavePromptOpen.ShouldBeFalse();
  }

  [Proves(typeof(UnsavedChangesState.NavigationListener), nameof(UnsavedChangesState.NavigationListener.HandleLocationChangingAsync))]
  public static async Task DirtyLeave_Should_AllowNavigation()
  {
    using Host host = new();
    await host.UnsavedChangesState.SetFormDirty(Form, true);
    LocationChangingContext locationChangingContext = Context();

    Task handling = host.NavigationListener.HandleLocationChangingAsync(locationChangingContext).AsTask();
    int promptId = await WaitForPrompt(host, handling);
    await host.UnsavedChangesState.AnswerLeavePrompt(promptId, leave: true);
    await handling;

    Prevented(locationChangingContext).ShouldBeFalse();
    host.UnsavedChangesState.LeavePromptOpen.ShouldBeFalse();
    host.UnsavedChangesState.IsDirty(Form).ShouldBeTrue();
  }

  [Proves(typeof(UnsavedChangesState.NavigationListener), nameof(UnsavedChangesState.NavigationListener.HandleLocationChangingAsync))]
  public static async Task CancelledToken_Should_ClearThePromptAndPreventNavigation()
  {
    using Host host = new();
    await host.UnsavedChangesState.SetFormDirty(Form, true);
    using CancellationTokenSource cancellationTokenSource = new();
    LocationChangingContext locationChangingContext = Context(cancellationTokenSource.Token);

    Task handling = host.NavigationListener.HandleLocationChangingAsync(locationChangingContext).AsTask();
    int promptId = await WaitForPrompt(host, handling);
    cancellationTokenSource.Cancel();
    await handling;

    Prevented(locationChangingContext).ShouldBeTrue();
    host.UnsavedChangesState.LeavePromptOpen.ShouldBeFalse();

    await host.UnsavedChangesState.AnswerLeavePrompt(promptId, leave: true);
    host.UnsavedChangesState.LeavePromptOpen.ShouldBeFalse();
    Prevented(locationChangingContext).ShouldBeTrue();
  }

  [Proves(typeof(UnsavedChangesState.NavigationListener), nameof(UnsavedChangesState.NavigationListener.HandleLocationChangingAsync))]
  public static async Task AlreadyCancelledToken_Should_PreventNavigationWithoutPrompting()
  {
    using Host host = new();
    await host.UnsavedChangesState.SetFormDirty(Form, true);
    using CancellationTokenSource cancellationTokenSource = new();
    cancellationTokenSource.Cancel();
    LocationChangingContext locationChangingContext = Context(cancellationTokenSource.Token);

    await host.NavigationListener.HandleLocationChangingAsync(locationChangingContext);

    Prevented(locationChangingContext).ShouldBeTrue();
    host.UnsavedChangesState.LeavePromptOpen.ShouldBeFalse();
    host.UnsavedChangesState.LeavePromptId.ShouldBe(0);
  }

  [Proves(typeof(UnsavedChangesState.NavigationListener), nameof(UnsavedChangesState.NavigationListener.HandleLocationChangingAsync))]
  public static async Task PromptPathException_Should_PreventNavigation()
  {
    using Host host = new(throwOnOpen: true);
    await host.UnsavedChangesState.SetFormDirty(Form, true);
    LocationChangingContext locationChangingContext = Context();

    await host.NavigationListener.HandleLocationChangingAsync(locationChangingContext);

    Prevented(locationChangingContext).ShouldBeTrue();
    host.UnsavedChangesState.LeavePromptOpen.ShouldBeFalse();
  }

  private static bool Prevented(LocationChangingContext locationChangingContext)
  {
    PropertyInfo propertyInfo = typeof(LocationChangingContext).GetProperty
    (
      "DidPreventNavigation",
      BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic
    ) ?? throw new InvalidOperationException("DidPreventNavigation");
    return (bool)(propertyInfo.GetValue(locationChangingContext) ?? false);
  }

  private static LocationChangingContext Context(CancellationToken cancellationToken = default) =>
    new()
    {
      TargetLocation = "http://localhost/other",
      IsNavigationIntercepted = true,
      CancellationToken = cancellationToken
    };

  private static async Task<int> WaitForPrompt(Host host, Task handling)
  {
    DateTime started = DateTime.UtcNow;
    while (!host.UnsavedChangesState.LeavePromptOpen)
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

    return host.UnsavedChangesState.LeavePromptId;
  }

  private sealed class Host : IDisposable
  {
    private readonly ServiceProvider ServiceProvider;
    private readonly IServiceScope ServiceScope;

    public Host(bool throwOnOpen = false)
    {
      ServiceCollection serviceCollection = StaticRenderHost.CreateServices();
      serviceCollection.AddScoped<NavigationManager, LockingTestNavigationManager>();
      serviceCollection.AddScoped<UnsavedChangesState.NavigationListener>();
      if (throwOnOpen)
      {
        ReplaceOpenHandler(serviceCollection);
      }

      ServiceProvider = serviceCollection.BuildServiceProvider();
      ServiceScope = ServiceProvider.CreateScope();
      Store = ServiceScope.ServiceProvider.GetRequiredService<IStore>();
      NavigationListener = ServiceScope.ServiceProvider.GetRequiredService<UnsavedChangesState.NavigationListener>();
    }

    private static void ReplaceOpenHandler(ServiceCollection serviceCollection)
    {
      Type handlerType = typeof(UnsavedChangesState.OpenLeavePromptActionSet.Handler);
      bool removed = false;
      for (int index = serviceCollection.Count - 1; index >= 0; index--)
      {
        if (serviceCollection[index].ServiceType == handlerType)
        {
          serviceCollection.RemoveAt(index);
          removed = true;
        }
      }

      if (!removed)
      {
        throw new InvalidOperationException("OpenLeavePrompt handler is not registered.");
      }

      serviceCollection.AddScoped<UnsavedChangesState.OpenLeavePromptActionSet.Handler>(
        serviceProvider => new ThrowingOpenLeavePromptHandler(serviceProvider.GetRequiredService<IStore>())
      );
    }

    public IStore Store { get; }

    public UnsavedChangesState.NavigationListener NavigationListener { get; }

    public UnsavedChangesState UnsavedChangesState => Store.GetState<UnsavedChangesState>();

    public void Dispose()
    {
      ServiceScope.Dispose();
      ServiceProvider.Dispose();
    }
  }

  private sealed class ThrowingOpenLeavePromptHandler : UnsavedChangesState.OpenLeavePromptActionSet.Handler
  {
    public ThrowingOpenLeavePromptHandler(IStore store)
      : base(store)
    {
    }

    public override ValueTask Handle
    (
      UnsavedChangesState.OpenLeavePromptActionSet.Action action,
      CancellationToken cancellationToken
    )
    {
      _ = action;
      _ = cancellationToken;
      throw new InvalidOperationException("prompt failed");
    }
  }
}
