#region Purpose
// On-demand IJSRuntime import of feedback-paste.js for the details box.
#endregion

#region Design
// Same import-a-named-export shape as CommandPaletteJsModule. Register binds paste on the
// details host the page passes. That host is the fluent-textarea or a wrapper around it.
// The byte limit comes from FeedbackAttachmentRules so the browser refuses an oversize
// image before reading it. The page keeps the handle and disposes it with the page.
// [SideEffectService]: the only caller is FeedbackListPage, which opts out with
// [DirectComponentSideEffect]. The upload itself is a state action.
#endregion

namespace TimeWarp.Architecture.Services;

[SideEffectService]
internal static class FeedbackPasteJsModule
{
  internal const string Specifier = "./js/features/feedback-paste.js";
  internal const string RegisterExport = "Register";
  internal const string DisposeExport = "Dispose";

  internal static async Task<IJSObjectReference> RegisterAsync<THost>(
    IJSRuntime jsRuntime,
    DotNetObjectReference<THost> hostDotNetObjectReference,
    ElementReference detailsHostElementReference,
    int maxBytes,
    CancellationToken cancellationToken) where THost : class
  {
    IJSObjectReference? moduleJSObjectReference = null;
    try
    {
      moduleJSObjectReference = await jsRuntime.InvokeAsync<IJSObjectReference>("import", cancellationToken, Specifier);
      return await moduleJSObjectReference.InvokeAsync<IJSObjectReference>(
        RegisterExport,
        cancellationToken,
        hostDotNetObjectReference,
        detailsHostElementReference,
        maxBytes);
    }
    catch (JSDisconnectedException jsDisconnectedException)
    {
      throw new InvalidOperationException(
        "The browser circuit disconnected before feedback paste could register.",
        jsDisconnectedException);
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
