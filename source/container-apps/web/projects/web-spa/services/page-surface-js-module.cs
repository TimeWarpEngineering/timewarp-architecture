#region Purpose
// On-demand import of page-surface.js: a bounded text summary of the page body.
#endregion

#region Design
// [SideEffectService]: components do not call this (TWA0026).
// The selector is PageAgentContext.SurfaceRootSelector, the shell's main column.
// The SyncWebMcp handler, the WebMCP dispatcher, and Ask's page_context function call this.
// TrySummarizeAsync returns null when there is no runtime, the JS call fails (no document, a
// disconnected circuit), or the call returns an empty string (a test host's fake runtime). A page
// with no body still returns JSON with empty arrays. With null, page_context still carries title,
// purpose, and route.
#endregion

namespace TimeWarp.Architecture.Services;

[SideEffectService]
internal static class PageSurfaceJsModule
{
  internal const string Specifier = "./js/features/page-surface.js";

  internal static async Task<string?> TrySummarizeAsync(IJSRuntime? jsRuntime, CancellationToken cancellationToken)
  {
    if (jsRuntime is null)
    {
      return null;
    }

    try
    {
      string? json = await SummarizeAsync(jsRuntime, cancellationToken);
      return string.IsNullOrWhiteSpace(json) ? null : json;
    }
    catch (Exception exception) when (exception is not OperationCanceledException)
    {
      return null;
    }
  }

  internal static async Task<string?> SummarizeAsync(IJSRuntime jsRuntime, CancellationToken cancellationToken)
  {
    ArgumentNullException.ThrowIfNull(jsRuntime);
    IJSObjectReference? moduleJSObjectReference = null;
    try
    {
      moduleJSObjectReference = await jsRuntime.InvokeAsync<IJSObjectReference>(
        "import",
        cancellationToken,
        Specifier);
      return await moduleJSObjectReference.InvokeAsync<string>(
        "summarizeJson",
        cancellationToken,
        PageAgentContext.SurfaceRootSelector);
    }
    catch (Exception exception) when (exception is JSException or JSDisconnectedException or InvalidOperationException)
    {
      return null;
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
}
