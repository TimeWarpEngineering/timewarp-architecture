#region Purpose
// The constants ask-ai.ts needs to stream a dictation, passed from the one C# copy.
#endregion

#region Design
// Built from TranscribeAgentAudio so the browser and the relay cannot disagree on the path, the
// sample rates, the cap, the finalize time, or the message names. Epoch is the insert epoch the
// preview and the final insert must match. JS interop serializes it camelCase.
// Epoch: Insert epoch the preview and the final insert must match.
#endregion

namespace TimeWarp.Architecture.Services;

internal sealed class AskVoiceStreamOptions
{
  public string Path { get; init; } = TranscribeAgentAudio.StreamPath;

  public string SampleRateQuery { get; init; } = TranscribeAgentAudio.SampleRateQuery;

  public IReadOnlyList<int> SampleRates { get; init; } = TranscribeAgentAudio.SampleRates;

  public int MaxSeconds { get; init; } = TranscribeAgentAudio.MaxSeconds;

  public int FinalizeSeconds { get; init; } = TranscribeAgentAudio.FinalizeSeconds;

  public string DoneMessage { get; init; } = TranscribeAgentAudio.ClientMessages.Done;

  public string ReadyType { get; init; } = TranscribeAgentAudio.MessageTypes.Ready;

  public string PartialType { get; init; } = TranscribeAgentAudio.MessageTypes.Partial;

  public string DoneType { get; init; } = TranscribeAgentAudio.MessageTypes.Done;

  public string ErrorType { get; init; } = TranscribeAgentAudio.MessageTypes.Error;

  public int Epoch { get; init; }
}
