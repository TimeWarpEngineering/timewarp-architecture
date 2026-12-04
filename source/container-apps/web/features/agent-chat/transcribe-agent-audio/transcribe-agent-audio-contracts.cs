#region Purpose
// The Ask dictation stream: the WebSocket path, the audio the browser sends, and the messages the
// web server sends back. Shared by the browser capture and the server relay.
#endregion

#region Design
// Task 505 replaced the batch upload (one base64 clip, POST multipart to xAI /v1/stt) with a
// stream. The browser opens a WebSocket on StreamPath with its session cookie, sends mono PCM16
// little-endian at the sample rate it names in the query string, and sends the text message Done
// when the person stops. The web server relays the audio to xAI's streaming speech-to-text
// (wss://api.x.ai/v1/stt) with the server key, so the key never reaches the browser.
// Server messages are JSON with a type: ready (start sending), partial (the whole transcript so
// far, for the live preview), done (the final transcript), error (one of the ErrorCodes; the
// socket closes after it). The text is the transcript only; an upstream body or key never appears.
// MaxSeconds caps one dictation. The browser stops at it and the server stops relaying audio past
// it. FinalizeSeconds is how long the server waits for the final transcript after Done: measured
// 0.23-0.47 s on 2026-11-24 for 3-20 s clips, so 10 s is a stall, not a slow answer.
// It is not an [ApiEndpoint] contract: a WebSocket is not a request/response operation.
// FakeTranscript is what the Development/Testing fake upstream returns, so a browser proof can look
// for one sentence without a key.
// BadRequest: The request was not a usable dictation (sample rate, not a WebSocket).
#endregion

namespace TimeWarp.Architecture.Features.AgentChats;

public static class TranscribeAgentAudio
{
  public const string StreamPath = "/api/agent-chat/transcriptions/stream";

  public const string SampleRateQuery = "sample_rate";

  public const int MaxSeconds = 300;

  public const int FinalizeSeconds = 10;

  public const string FakeTranscript = "Voice note.";

  public static readonly int[] SampleRates = [8000, 16000, 22050, 24000, 44100, 48000];

  public static bool IsSupportedSampleRate(int sampleRate) => Array.IndexOf(SampleRates, sampleRate) >= 0;

  public static long MaxAudioBytes(int sampleRate) => (long)sampleRate * 2 * MaxSeconds;

  [Description("Text messages the browser sends. Audio is binary frames.")]
  public static class ClientMessages
  {
    public const string Done = """{"type":"done"}""";
  }

  [Description("The type field of a server message.")]
  public static class MessageTypes
  {
    public const string Ready = "ready";

    public const string Partial = "partial";

    public const string Done = "done";

    public const string Error = "error";
  }

  [Description("Why a dictation failed. The browser maps each code to a sentence.")]
  public static class ErrorCodes
  {
    public const string NeedsKey = "needs-key";

    public const string Busy = "busy";

    public const string NoSpeech = "no-speech";

    public const string TimedOut = "timed-out";

    public const string Failed = "failed";

    public const string BadRequest = "bad-request";

    public const string Unauthenticated = "unauthenticated";
  }
}
