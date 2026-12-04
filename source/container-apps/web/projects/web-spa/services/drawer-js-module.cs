#region Purpose
// On-demand IJSRuntime import of drawer.js: open and close one modal dialog.
#endregion

#region Design
// Same import-a-named-export shape as CommandPaletteJsModule. Bind attaches cancel,
// backdrop, and close listeners and returns a handle. The component keeps the handle, calls
// Show when IsOpen becomes true and Close when it becomes false, and disposes the handle
// with the component. The module reference is released after Bind; the handle object stays.
// [SideEffectService]: Drawer is the caller and opts out with [DirectComponentSideEffect].
// showModal, close, and the listeners are presentational. The page's OnClose callback is
// what dispatches the state action.
#endregion

namespace TimeWarp.Architecture.Services;

[SideEffectService]
internal static class DrawerJsModule
{
  internal const string Specifier = "./js/features/drawer.js";
  internal const string BindExport = "Bind";
  internal const string ShowExport = "Show";
  internal const string CloseExport = "Close";
  internal const string DisposeExport = "Dispose";

  internal static async Task<IJSObjectReference> BindAsync<THost>
  (
    IJSRuntime jsRuntime,
    ElementReference dialogElementReference,
    DotNetObjectReference<THost> hostDotNetObjectReference
  ) where THost : class
  {
    IJSObjectReference? moduleJSObjectReference = null;
    try
    {
      moduleJSObjectReference = await jsRuntime.InvokeAsync<IJSObjectReference>("import", CancellationToken.None, Specifier);
      return await moduleJSObjectReference.InvokeAsync<IJSObjectReference>(BindExport, CancellationToken.None, dialogElementReference, hostDotNetObjectReference);
    }
    catch (JSDisconnectedException jsDisconnectedException)
    {
      throw new InvalidOperationException("The browser circuit disconnected before the drawer could bind.", jsDisconnectedException);
    }
    finally
    {
      if (moduleJSObjectReference is not null)
      {
        try
        {
          await moduleJSObjectReference.DisposeAsync();
        }
        catch (JSDisconnectedException)
        {
        }
      }
    }
  }

  internal static async Task ShowAsync(IJSObjectReference handleJSObjectReference)
  {
    try
    {
      await handleJSObjectReference.InvokeVoidAsync(ShowExport);
    }
    catch (JSDisconnectedException)
    {
    }
  }

  internal static async Task CloseAsync(IJSObjectReference handleJSObjectReference)
  {
    try
    {
      await handleJSObjectReference.InvokeVoidAsync(CloseExport);
    }
    catch (JSDisconnectedException)
    {
    }
  }

  internal static async Task DisposeAsync(IJSObjectReference handleJSObjectReference)
  {
    try
    {
      await handleJSObjectReference.InvokeVoidAsync(DisposeExport);
      await handleJSObjectReference.DisposeAsync();
    }
    catch (JSDisconnectedException)
    {
    }
  }
}
