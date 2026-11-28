#region Purpose
// UnsavedChangesState location-changing handler: clean, Stay, Leave, cancel, and a thrown prompt.
#endregion

#region Design
// Task 542. These call NavigationListener.HandleLocationChangingAsync with a
// LocationChangingContext. TestNavigationManager.NavigateToCore never notifies that handler,
// so a route change through the stub is not the proof. The host is StaticRenderHost: no
// Aspire boot. The suite project is not a standalone Jaribu runfile; CI runs it.
#endregion

namespace UnsavedChangesState_;

using System.Reflection;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;
using TimeWarp.Architecture.Features.Applications;

[TestTag("Unit")]
public class HandleLocationChanging_Given_
{
  private const string Form = "test-form";

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<HandleLocationChanging_Given_>();

  [Proves(typeof(UnsavedChangesState.NavigationListener), nameof(UnsavedChangesState.NavigationListener.HandleLocationChangingAsync))]
  public static async Task CleanRegistry_Should_AllowNavigationWithoutPrompting()
  {
    using Host host = new();
    LocationChangingContext context = Context();

    await host.Listener.HandleLocationChangingAsync(context);

    Prevented(context).ShouldBeFalse();
    host.State.LeavePromptOpen.ShouldBeFalse();
  }

  [Proves(typeof(UnsavedChangesState.NavigationListener), nameof(UnsavedChangesState.NavigationListener.HandleLocationChangingAsync))]
  public static async Task DirtyStay_Should_PreventNavigation()
  {
    using Host host = new();
    await host.State.SetFormDirty(Form, true);
    LocationChangingContext context = Context();

    Task handling = host.Listener.HandleLocationChangingAsync(context).AsTask();
    int promptId = await WaitForPrompt(host, handling);
    await host.State.AnswerLeavePrompt(promptId, leave: false);
    await handling;

    Prevented(context).ShouldBeTrue();
    host.State.LeavePromptOpen.ShouldBeFalse();
  }

  [Proves(typeof(UnsavedChangesState.NavigationListener), nameof(UnsavedChangesState.NavigationListener.HandleLocationChangingAsync))]
  public static async Task DirtyLeave_Should_AllowNavigation()
  {
    using Host host = new();
    await host.State.SetFormDirty(Form, true);
    LocationChangingContext context = Context();

    Task handling = host.Listener.HandleLocationChangingAsync(context).AsTask();
    int promptId = await WaitForPrompt(host, handling);
    await host.State.AnswerLeavePrompt(promptId, leave: true);
    await handling;

    Prevented(context).ShouldBeFalse();
    host.State.LeavePromptOpen.ShouldBeFalse();
    host.State.IsDirty(Form).ShouldBeTrue();
  }

  [Proves(typeof(UnsavedChangesState.NavigationListener), nameof(UnsavedChangesState.NavigationListener.HandleLocationChangingAsync))]
  public static async Task CancelledToken_Should_ClearThePromptAndPreventNavigation()
  {
    using Host host = new();
    await host.State.SetFormDirty(Form, true);
    using CancellationTokenSource cancellation = new();
    LocationChangingContext context = Context(cancellation.Token);

    Task handling = host.Listener.HandleLocationChangingAsync(context).AsTask();
    int promptId = await WaitForPrompt(host, handling);
    cancellation.Cancel();
    await handling;

    Prevented(context).ShouldBeTrue();
    host.State.LeavePromptOpen.ShouldBeFalse();

    await host.State.AnswerLeavePrompt(promptId, leave: true);
    host.State.LeavePromptOpen.ShouldBeFalse();
    Prevented(context).ShouldBeTrue();
  }

  [Proves(typeof(UnsavedChangesState.NavigationListener), nameof(UnsavedChangesState.NavigationListener.HandleLocationChangingAsync))]
  public static async Task AlreadyCancelledToken_Should_PreventNavigationWithoutPrompting()
  {
    using Host host = new();
    await host.State.SetFormDirty(Form, true);
    using CancellationTokenSource cancellation = new();
    cancellation.Cancel();
    LocationChangingContext context = Context(cancellation.Token);

    await host.Listener.HandleLocationChangingAsync(context);

    Prevented(context).ShouldBeTrue();
    host.State.LeavePromptOpen.ShouldBeFalse();
    host.State.LeavePromptId.ShouldBe(0);
  }

  [Proves(typeof(UnsavedChangesState.NavigationListener), nameof(UnsavedChangesState.NavigationListener.HandleLocationChangingAsync))]
  public static async Task PromptPathException_Should_PreventNavigation()
  {
    using Host host = new();
    await host.State.SetFormDirty(Form, true);
    FailNextPrompt(host.Listener, new InvalidOperationException("prompt failed"));
    LocationChangingContext context = Context();

    await host.Listener.HandleLocationChangingAsync(context);

    Prevented(context).ShouldBeTrue();
    host.State.LeavePromptOpen.ShouldBeFalse();
  }

  private static bool Prevented(LocationChangingContext context)
  {
    PropertyInfo property = typeof(LocationChangingContext).GetProperty
    (
      "DidPreventNavigation",
      BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic
    ) ?? throw new InvalidOperationException("DidPreventNavigation");
    return (bool)(property.GetValue(context) ?? false);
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
    while (!host.State.LeavePromptOpen)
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

    return host.State.LeavePromptId;
  }

  private static void FailNextPrompt(UnsavedChangesState.NavigationListener listener, Exception exception)
  {
    MethodInfo method = typeof(UnsavedChangesState.NavigationListener).GetMethod
    (
      "FailNextPrompt",
      BindingFlags.Instance | BindingFlags.NonPublic
    ) ?? throw new InvalidOperationException("FailNextPrompt");
    method.Invoke(listener, [exception]);
  }

  private sealed class Host : IDisposable
  {
    private readonly ServiceProvider Provider;
    private readonly IServiceScope Scope;

    public Host()
    {
      ServiceCollection services = StaticRenderHost.CreateServices();
      services.AddScoped<NavigationManager, LockingTestNavigationManager>();
      services.AddScoped<UnsavedChangesState.NavigationListener>();
      Provider = services.BuildServiceProvider();
      Scope = Provider.CreateScope();
      Store = Scope.ServiceProvider.GetRequiredService<IStore>();
      Listener = Scope.ServiceProvider.GetRequiredService<UnsavedChangesState.NavigationListener>();
    }

    public IStore Store { get; }

    public UnsavedChangesState.NavigationListener Listener { get; }

    public UnsavedChangesState State => Store.GetState<UnsavedChangesState>();

    public void Dispose()
    {
      Scope.Dispose();
      Provider.Dispose();
    }
  }
}
