#region Purpose
// On-demand import of approval-focus.js: moves keyboard focus onto the newest pending approval card.
#endregion

#region Design
// Same import-a-named-export shape as AskAiJsModule. The Ask panel and the WebMCP banner call it
// once per pending approval, and the module decides between Approve, the card, and leaving focus
// on a draft. Callers opt out of TWA0026 with DirectComponentSideEffect. A disconnected circuit or
// a failed import leaves focus where it is: focus is a convenience, never part of the approval.
#endregion

namespace TimeWarp.Architecture.Services;

[SideEffectService]
internal static class ApprovalFocusJsModule
{
  internal const string Specifier = "./js/features/approval-focus.js";

  internal static async Task FocusApprovalAsync(IJSRuntime jsRuntime, string cardSelector)
  {
    ArgumentNullException.ThrowIfNull(jsRuntime);
    ArgumentException.ThrowIfNullOrEmpty(cardSelector);
    try
    {
      await using IJSObjectReference moduleJSObjectReference = await jsRuntime.InvokeAsync<IJSObjectReference>
      (
        "import",
        CancellationToken.None,
        Specifier
      );
      await moduleJSObjectReference.InvokeVoidAsync("FocusApproval", cardSelector);
    }
    catch (JSDisconnectedException)
    {
    }
    catch (JSException)
    {
    }
  }
}
