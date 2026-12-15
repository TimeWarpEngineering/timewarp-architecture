#region Purpose
// On-demand import of ask-ai.js: insert an @ token, check an @ starts a word, refocus the
// composer, keep and restore the panel's opener, copy answer text, and set the assistant avatar
// the turns show.
#endregion

#region Design
// Same import-a-named-export shape as CommandPaletteJsModule. The textarea belongs to the library
// chat control, so the insertion stays in the browser. Copy takes the text from C# (the last
// answer the thumbs also use) and only writes it to the clipboard.
// Callers opt out of TWA0026 with DirectComponentSideEffect. wwwroot/js is emitted by
// TypeScript.MSBuild and is not committed.
// FocusComposerInPanelAsync: Focuses the composer only when focus is in the panel or on nothing.
#endregion

namespace TimeWarp.Architecture.Services;

[SideEffectService]
internal static class AskAiJsModule
{
  internal const string Specifier = "./js/features/ask-ai.js";

  internal static async Task InsertReferenceAsync(IJSRuntime jsRuntime, string token)
  {
    ArgumentNullException.ThrowIfNull(jsRuntime);
    ArgumentNullException.ThrowIfNull(token);
    await InvokeAsync(jsRuntime, "InsertReference", token);
  }

  internal static async Task<bool> AtStartsWordAsync(IJSRuntime jsRuntime)
  {
    ArgumentNullException.ThrowIfNull(jsRuntime);
    try
    {
      await using IJSObjectReference moduleJSObjectReference = await jsRuntime.InvokeAsync<IJSObjectReference>
      (
        "import",
        CancellationToken.None,
        Specifier
      );
      return await moduleJSObjectReference.InvokeAsync<bool>("AtStartsWord");
    }
    catch (JSDisconnectedException)
    {
      return false;
    }
  }

  internal static Task FocusComposerAsync(IJSRuntime jsRuntime)
  {
    ArgumentNullException.ThrowIfNull(jsRuntime);
    return InvokeAsync(jsRuntime, "FocusComposer");
  }

  internal static Task CaptureOpenerAsync(IJSRuntime jsRuntime)
  {
    ArgumentNullException.ThrowIfNull(jsRuntime);
    return InvokeAsync(jsRuntime, "CaptureOpener");
  }

  internal static Task FocusComposerOnOpenAsync(IJSRuntime jsRuntime)
  {
    ArgumentNullException.ThrowIfNull(jsRuntime);
    return InvokeAsync(jsRuntime, "FocusComposerOnOpen");
  }

  internal static Task FocusComposerInPanelAsync(IJSRuntime jsRuntime)
  {
    ArgumentNullException.ThrowIfNull(jsRuntime);
    return InvokeAsync(jsRuntime, "FocusComposerInPanel");
  }

  internal static Task RestoreOpenerAsync(IJSRuntime jsRuntime)
  {
    ArgumentNullException.ThrowIfNull(jsRuntime);
    return InvokeAsync(jsRuntime, "RestoreOpener");
  }

  internal static async Task CopyTextAsync(IJSRuntime jsRuntime, string text)
  {
    ArgumentNullException.ThrowIfNull(jsRuntime);
    ArgumentNullException.ThrowIfNull(text);
    await InvokeAsync(jsRuntime, "CopyText", text);
  }

  internal static Task SetAssistantAvatarAsync(IJSRuntime jsRuntime, string? dataUri)
  {
    ArgumentNullException.ThrowIfNull(jsRuntime);
    return InvokeAsync(jsRuntime, "SetAssistantAvatar", dataUri);
  }

  private static async Task InvokeAsync(IJSRuntime jsRuntime, string export, params object?[] arguments)
  {
    try
    {
      await using IJSObjectReference moduleJSObjectReference = await jsRuntime.InvokeAsync<IJSObjectReference>
      (
        "import",
        CancellationToken.None,
        Specifier
      );
      await moduleJSObjectReference.InvokeVoidAsync(export, arguments);
    }
    catch (JSDisconnectedException)
    {
    }
  }
}
