#region Purpose
// What ask-ai.ts returns from a microphone start or stop.
#endregion

#region Design
// JS interop deserializes this from { error, text }. Error is a short code, not a sentence: a
// browser code (denied, unavailable, empty, failed, timed-out) or one of
// TranscribeAgentAudio.ErrorCodes the server sent. Text is the final transcript on a stop that
// worked; start returns no text. The key never travels with it. The server is the only caller of the speech provider.
// Error: Null when the call worked. Otherwise a browser code or a server error code.
#endregion

namespace TimeWarp.Architecture.Services;

internal sealed class AskVoiceCaptureResult
{
  public string? Error { get; set; }

  public string? Text { get; set; }
}
