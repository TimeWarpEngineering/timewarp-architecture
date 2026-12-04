#region Purpose
// On-demand import of ask-ai.js: insert an @ token, check an @ starts a word, refocus the
// composer, keep and restore the panel's opener, copy answer text, set the assistant avatar the
// turns show, and capture or insert a dictated prompt.
#endregion

#region Design
// Same import-a-named-export shape as CommandPaletteJsModule. The textarea belongs to the library
// chat control, so the insertion stays in the browser. Copy takes the text from C# (the last
// answer the thumbs also use) and only writes it to the clipboard.
// Callers opt out of TWA0026 with DirectComponentSideEffect. wwwroot/js is emitted by
// TypeScript.MSBuild and is not committed. StartVoiceCapture takes AskVoiceStreamOptions, the
// dictation constants from TranscribeAgentAudio (task 505). CommitComposerText takes the epoch
// Close publishes so a late transcript inserts nothing.
// FocusComposerInPanelAsync: Focuses the composer only when focus is in the panel or on nothing.
// SetVoiceInsertEpochAsync: Publishes the epoch a late insert must match. A mismatch inserts nothing.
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

  internal static Task<AskVoiceCaptureResult> StartVoiceCaptureAsync(IJSRuntime jsRuntime, AskVoiceStreamOptions askVoiceStreamOptions)
  {
    ArgumentNullException.ThrowIfNull(jsRuntime);
    ArgumentNullException.ThrowIfNull(askVoiceStreamOptions);
    return InvokeCaptureAsync(jsRuntime, "StartVoiceCapture", askVoiceStreamOptions);
  }

  internal static async Task<bool> VoiceCaptureEndedAsync(IJSRuntime jsRuntime)
  {
    ArgumentNullException.ThrowIfNull(jsRuntime);
    try
    {
      await using IJSObjectReference? moduleJSObjectReference = await ImportAsync(jsRuntime);
      if (moduleJSObjectReference is null)
      {
        return false;
      }

      return await moduleJSObjectReference.InvokeAsync<bool>("VoiceCaptureEnded");
    }
    catch (JSException)
    {
      return false;
    }
    catch (JSDisconnectedException)
    {
      return false;
    }
    catch (InvalidOperationException)
    {
      return false;
    }
  }

  internal static async Task SetVoiceInsertEpochAsync(IJSRuntime jsRuntime, int epoch)
  {
    ArgumentNullException.ThrowIfNull(jsRuntime);
    try
    {
      await using IJSObjectReference? moduleJSObjectReference = await ImportAsync(jsRuntime);
      if (moduleJSObjectReference is null)
      {
        return;
      }

      await moduleJSObjectReference.InvokeVoidAsync("SetVoiceInsertEpoch", epoch);
    }
    catch (JSException)
    {
    }
    catch (JSDisconnectedException)
    {
    }
    catch (InvalidOperationException)
    {
    }
  }

  internal static Task<AskVoiceCaptureResult> StopVoiceCaptureAsync(IJSRuntime jsRuntime)
  {
    ArgumentNullException.ThrowIfNull(jsRuntime);
    return InvokeCaptureAsync(jsRuntime, "StopVoiceCapture");
  }

  internal static async Task CancelVoiceCaptureAsync(IJSRuntime jsRuntime)
  {
    ArgumentNullException.ThrowIfNull(jsRuntime);
    try
    {
      await using IJSObjectReference? moduleJSObjectReference = await ImportAsync(jsRuntime);
      if (moduleJSObjectReference is null)
      {
        return;
      }

      await moduleJSObjectReference.InvokeVoidAsync("CancelVoiceCapture");
    }
    catch (JSException)
    {
    }
    catch (JSDisconnectedException)
    {
    }
    catch (InvalidOperationException)
    {
    }
  }

  internal static async Task<bool> CommitComposerTextAsync(IJSRuntime jsRuntime, string text, int epoch)
  {
    ArgumentNullException.ThrowIfNull(jsRuntime);
    ArgumentNullException.ThrowIfNull(text);
    try
    {
      await using IJSObjectReference? moduleJSObjectReference = await ImportAsync(jsRuntime);
      if (moduleJSObjectReference is null)
      {
        return false;
      }

      return await moduleJSObjectReference.InvokeAsync<bool>("CommitComposerText", text, epoch);
    }
    catch (JSException)
    {
      return false;
    }
    catch (JSDisconnectedException)
    {
      return false;
    }
    catch (InvalidOperationException)
    {
      return false;
    }
  }

  private static async Task<AskVoiceCaptureResult> InvokeCaptureAsync
  (
    IJSRuntime jsRuntime,
    string export,
    params object?[] arguments
  )
  {
    try
    {
      await using IJSObjectReference? moduleJSObjectReference = await ImportAsync(jsRuntime);
      if (moduleJSObjectReference is null)
      {
        return Unavailable();
      }

      AskVoiceCaptureResult? askVoiceCaptureResult = await moduleJSObjectReference.InvokeAsync<AskVoiceCaptureResult>(export, arguments);
      return askVoiceCaptureResult ?? Unavailable();
    }
    catch (JSException)
    {
      return new AskVoiceCaptureResult { Error = "failed" };
    }
    catch (JSDisconnectedException)
    {
      return Unavailable();
    }
    catch (InvalidOperationException)
    {
      return Unavailable();
    }
  }

  private static async Task<IJSObjectReference?> ImportAsync(IJSRuntime jsRuntime)
  {
    try
    {
      return await jsRuntime.InvokeAsync<IJSObjectReference>
      (
        "import",
        CancellationToken.None,
        Specifier
      );
    }
    catch (JSDisconnectedException)
    {
      return null;
    }
    catch (InvalidOperationException)
    {
      return null;
    }
    catch (JSException)
    {
      return null;
    }
  }

  private static AskVoiceCaptureResult Unavailable() => new() { Error = "unavailable" };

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
