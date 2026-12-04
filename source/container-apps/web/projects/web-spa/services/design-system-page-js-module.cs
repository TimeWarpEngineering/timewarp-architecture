#region Purpose
// On-demand import of design-system-page.js: scroll the shell content to the top,
// and read the resolved color of design-system token chips.
#endregion

#region Design
// [SideEffectService]: DesignSystemPage and ColorTokensSample are the callers and opt
// out with [DirectComponentSideEffect]. Scroll position and computed colors are DOM
// state. TryImportAsync returns null when the runtime cannot load the module (a static
// host, or a disconnected circuit). The module stays loaded after the proxy is
// released, so a theme watch started on one proxy keeps running until stopThemeWatch.
#endregion

namespace TimeWarp.Architecture.Services;

[SideEffectService]
internal static class DesignSystemPageJsModule
{
  internal const string Specifier = "./js/features/design-system-page.js";

  internal static async Task ScrollContentToTopAsync(IJSRuntime jsRuntime)
  {
    ArgumentNullException.ThrowIfNull(jsRuntime);
    IJSObjectReference? moduleJSObjectReference = await TryImportAsync(jsRuntime);
    if (moduleJSObjectReference is null)
    {
      return;
    }

    try
    {
      await moduleJSObjectReference.InvokeVoidAsync("scrollContentToTop", CancellationToken.None);
    }
    catch (Exception exception) when (exception is JSException or JSDisconnectedException or InvalidOperationException)
    {
    }
    finally
    {
      await ReleaseAsync(moduleJSObjectReference);
    }
  }

  internal static async Task<IJSObjectReference?> TryImportAsync(IJSRuntime jsRuntime)
  {
    ArgumentNullException.ThrowIfNull(jsRuntime);
    try
    {
      return await jsRuntime.InvokeAsync<IJSObjectReference>("import", CancellationToken.None, Specifier);
    }
    catch (Exception exception) when (exception is JSException or JSDisconnectedException or InvalidOperationException)
    {
      return null;
    }
  }

  internal static async Task<string[]?> ReadTokenColorsAsync(IJSObjectReference moduleJSObjectReference, string[] names)
  {
    ArgumentNullException.ThrowIfNull(moduleJSObjectReference);
    ArgumentNullException.ThrowIfNull(names);
    try
    {
      return await moduleJSObjectReference.InvokeAsync<string[]>("readTokenColors", CancellationToken.None, [names]);
    }
    catch (Exception exception) when (exception is JSException or JSDisconnectedException or InvalidOperationException)
    {
      return null;
    }
  }

  internal static async Task WatchThemeAsync<THost>(IJSObjectReference moduleJSObjectReference, DotNetObjectReference<THost> hostDotNetObjectReference)
    where THost : class
  {
    ArgumentNullException.ThrowIfNull(moduleJSObjectReference);
    ArgumentNullException.ThrowIfNull(hostDotNetObjectReference);
    try
    {
      await moduleJSObjectReference.InvokeVoidAsync("watchTheme", CancellationToken.None, hostDotNetObjectReference);
    }
    catch (Exception exception) when (exception is JSException or JSDisconnectedException or InvalidOperationException)
    {
    }
  }

  internal static async Task StopThemeWatchAsync(IJSObjectReference moduleJSObjectReference)
  {
    ArgumentNullException.ThrowIfNull(moduleJSObjectReference);
    try
    {
      await moduleJSObjectReference.InvokeVoidAsync("stopThemeWatch", CancellationToken.None);
    }
    catch (Exception exception) when (exception is JSException or JSDisconnectedException or InvalidOperationException)
    {
    }
  }

  internal static async Task ReleaseAsync(IJSObjectReference moduleJSObjectReference)
  {
    ArgumentNullException.ThrowIfNull(moduleJSObjectReference);
    try
    {
      await moduleJSObjectReference.DisposeAsync();
    }
    catch (JSDisconnectedException)
    {
    }
  }
}
