#region Purpose
// Sentences the Ask microphone shows. The Playwright proof reads the same constants.
#endregion

#region Design
// The dictation socket reports a short code (TranscribeAgentAudio.ErrorCodes, or a browser code
// from ask-ai.ts), never a key or an upstream body. ForCode maps each code to one sentence here,
// so the composer never shows the host setup command. TimedOut is task 505's case: the final
// transcript did not arrive in time, which is not the same as a generic failure. The dictation
// cap (TranscribeAgentAudio.MaxSeconds) is not an error: the transcript so far is inserted.
// Unavailable: This browser cannot capture audio.
#endregion

namespace TimeWarp.Architecture.Features.Applications;

public static class AskVoiceCopy
{
  public const string Dictate = "Dictate a prompt";

  public const string Stop = "Stop recording";

  public const string Transcribing = "Transcribing";

  public const string Retry = "Try voice input again";

  public const string Denied = "Microphone access was denied.";

  public const string Unavailable = "This browser has no microphone.";

  public const string Empty = "The recording was empty.";

  public const string StartFailed = "The recording could not be started.";

  public const string Failed = "The recording could not be transcribed.";

  public const string InsertFailed = "The transcript could not be inserted.";

  public const string NeedsKey = "Voice input needs an API key.";

  public const string TimedOut = "The recording took too long to transcribe. Try a shorter one.";

  public const string NoSpeech = "The recording had no speech.";

  public const string Busy = "Too many voice requests. Wait a moment and try again.";

  public static string ForCode(string? code) => code switch
  {
    "denied" => Denied,
    "unavailable" => Unavailable,
    "empty" => Empty,
    TranscribeAgentAudio.ErrorCodes.NeedsKey => NeedsKey,
    TranscribeAgentAudio.ErrorCodes.Busy => Busy,
    TranscribeAgentAudio.ErrorCodes.NoSpeech => NoSpeech,
    TranscribeAgentAudio.ErrorCodes.TimedOut => TimedOut,
    _ => Failed
  };
}
