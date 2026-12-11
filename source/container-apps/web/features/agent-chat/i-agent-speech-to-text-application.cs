#region Purpose
// Server port the dictation relay calls. The application layer does not dial the speech provider itself.
#endregion

#region Design
// Same key slot as IAgentChatUpstream: BeginKeyResolution opens it, IsConfiguredAsync fills it,
// and OpenAsync consumes it, so one dictation does not read the key twice. A missing
// implementation of BeginKeyResolution is a no-op. UseFakeUpstream in Development or Testing
// counts as configured and opens a stream that answers with TranscribeAgentAudio.FakeTranscript.
// OpenAsync returns once the upstream is ready for audio, or a problem. The stream is one
// dictation: audio in, SpeechEvents out, Complete when the person stops.
#endregion

namespace TimeWarp.Architecture.Features.AgentChats.Application;

public interface IAgentSpeechToText
{
  void BeginKeyResolution()
  {
  }

  Task<bool> IsConfiguredAsync(CancellationToken cancellationToken);

  string MissingKeyDetail(bool development) => AiChatDefaults.HostSetupText(development);

  Task<OneOf<IAgentSpeechSession, SharedProblemDetails>> OpenAsync
  (
    int sampleRate,
    CancellationToken cancellationToken
  );
}

public interface IAgentSpeechSession : IAsyncDisposable
{
  ValueTask SendAudioAsync(ReadOnlyMemory<byte> audio, CancellationToken cancellationToken);

  ValueTask CompleteAsync(CancellationToken cancellationToken);

  ValueTask<SpeechEvent?> ReceiveAsync(CancellationToken cancellationToken);
}

public enum SpeechEventKind
{
  Interim = 0,

  ChunkFinal = 1,

  UtteranceFinal = 2,

  Done = 3,

  Error = 4,

  Ignored = 5
}

public readonly record struct SpeechEvent(SpeechEventKind SpeechEventKind, string Text);
