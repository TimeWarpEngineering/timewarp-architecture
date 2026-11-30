#region Purpose
// Root partial of the shared component base: TimeWarp.State access.
#endregion

#region Design
// Inherits TimeWarpStateComponent (Redux DevTools and its dev component were removed in
// TimeWarp.State 12.0.0-beta.11; observe state through the telemetry package instead).
// The class is split into partials by concern (auth, css, state accessors) so each aspect can
// be read and maintained in isolation; this file carries only cross-cutting members.
// No Send wrapper: components dispatch through the generated ActionSet methods, which wire
// cancellation tokens automatically. TWA0022 enforces that — a wrapper could not, because the
// inherited protected Mediator member stays reachable regardless.
// DisposeAsync is the path Blazor takes for an IAsyncDisposable component. It calls Dispose
// so store subscriptions and the cancellation source are released. A page DisposeAsync calls
// this hook on every path, including an early return. The hook runs Dispose once.
#endregion

namespace TimeWarp.Architecture.Features;

/// <summary>
/// Makes access to the State a little easier by inheriting from TimeWarpStateComponent.
/// </summary>
/// <remarks>
/// One is not required to use this base component, but would then have to implement the
/// required interfaces.
/// </remarks>
public abstract partial class BaseComponent : TimeWarpStateComponent, IAttributeComponent, IAsyncDisposable
{
  private bool StateDisposed;

  protected bool IsAnyActive(params Type[] actions) => ActionTrackingState.IsAnyActive(actions);

  /// <summary>
  /// Releases store subscriptions. Blazor calls this and does not also call <see cref="Dispose"/>.
  /// </summary>
  public virtual ValueTask DisposeAsync()
  {
    if (StateDisposed)
    {
      return ValueTask.CompletedTask;
    }

    StateDisposed = true;
    Dispose();
    GC.SuppressFinalize(this);
    return ValueTask.CompletedTask;
  }
}
