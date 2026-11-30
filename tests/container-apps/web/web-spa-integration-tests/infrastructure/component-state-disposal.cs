#region Purpose
// Asserts that renderer disposal ran TimeWarpStateComponent.Dispose.
#endregion

#region Design
// Blazor calls IAsyncDisposable.DisposeAsync and does not also call IDisposable.Dispose.
// TimeWarpStateComponent.Dispose cancels the component CancellationTokenSource and then
// disposes it. IsCancellationRequested stays readable after Dispose and is true only after
// that cancel. A source left alive reports false.
#endregion

namespace TimeWarp.Architecture.Web.Spa.Integration.Tests.Infrastructure;

using System.Reflection;

/// <summary>Checks that a state component released its store subscription.</summary>
internal static class ComponentStateDisposal
{
  /// <summary>
  /// Fails when <paramref name="component"/> still holds a live cancellation source.
  /// </summary>
  public static void ShouldHaveReleasedStoreSubscription(object component)
  {
    ArgumentNullException.ThrowIfNull(component);
    PropertyInfo property = typeof(TimeWarpStateComponent).GetProperty
    (
      "CancellationTokenSource",
      BindingFlags.Instance | BindingFlags.NonPublic
    ) ?? throw new InvalidOperationException("TimeWarpStateComponent.CancellationTokenSource is missing.");
    CancellationTokenSource source = (CancellationTokenSource)(property.GetValue(component)
      ?? throw new InvalidOperationException("CancellationTokenSource was null."));
    source.IsCancellationRequested.ShouldBeTrue();
  }
}
