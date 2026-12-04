#region Purpose
// Runs one Ask dictation: admits the caller, opens the speech upstream, relays audio up and the
// transcript back, and ends with the final text or one error code.
#endregion

#region Design
// The endpoint policy already requires a principal. The relay checks again so a miswired endpoint
// is not an open proxy to the key. A missing key sends needs-key and does not dial the provider.
// BeginKeyResolution runs before that check so the open reuses the same read. Admission is the
// chat relay's cap and the lease is held for the whole dictation (two at once per principal, so a
// chat turn can still run while one person records).
// Two loops share one cancellation. The audio pump is the only writer to the upstream: binary
// frames go up until the browser sends Done, then Complete starts the finalize timer. Audio past
// TranscribeAgentAudio.MaxAudioBytes is dropped and the stream is completed, so a browser that
// ignores the cap cannot spend the key for longer. The event loop is the only writer to the
// browser: partial carries the whole text so far, done carries the final text. If the final
// events do not arrive within FinalizeSeconds the browser gets timed-out. An upstream close after
// Complete is the end of the transcript. An upstream close or error before it is failed. An
// empty final transcript is no-speech. A browser that closes its socket cancels both loops and
// gets nothing. No message carries an upstream body or the key. Failures that end without a
// transcript are logged with a fixed reason only (no key, audio, or text), so a stalled or refused
// upstream shows in the web-server log the way task 505's timeout did.
// constructor: Creates the relay. The logger is optional; it never receives the key, audio, or text.
#endregion

namespace TimeWarp.Architecture.Features.AgentChats.Application;

using static TimeWarp.Architecture.Features.AgentChats.TranscribeAgentAudio;

public enum DictationFrameKind
{
  Audio = 0,

  Done = 1,

  Closed = 2
}

public readonly record struct DictationFrame(DictationFrameKind DictationFrameKind, int Count);

public interface IDictationChannel
{
  ValueTask<DictationFrame> ReceiveAsync(Memory<byte> buffer, CancellationToken cancellationToken);

  ValueTask SendAsync(string json, CancellationToken cancellationToken);
}

public sealed class DictationRelay
{
  private const int FrameBytes = 64 * 1024;

  private static readonly Action<ILogger, string, Exception?> LogDictationFailed =
    LoggerMessage.Define<string>
    (
      LogLevel.Warning,
      new EventId(1, nameof(LogDictationFailed)),
      "Dictation ended without a transcript: {Reason}"
    );

  private readonly ICurrentPrincipalAccessor CurrentPrincipalAccessor;
  private readonly IAgentSpeechToText AgentSpeechToText;
  private readonly AgentChatAdmission AgentChatAdmission;
  private readonly ILogger<DictationRelay>? Logger;

  public DictationRelay
  (
    ICurrentPrincipalAccessor currentPrincipalAccessor,
    IAgentSpeechToText agentSpeechToText,
    AgentChatAdmission agentChatAdmission,
    ILogger<DictationRelay>? logger = null
  )
  {
    CurrentPrincipalAccessor = currentPrincipalAccessor;
    AgentSpeechToText = agentSpeechToText;
    AgentChatAdmission = agentChatAdmission;
    Logger = logger;
  }

  public TimeSpan FinalizeTimeout { get; init; } = TimeSpan.FromSeconds(FinalizeSeconds);

  public async Task RunAsync(IDictationChannel dictationChannel, int sampleRate, CancellationToken cancellationToken)
  {
    ArgumentNullException.ThrowIfNull(dictationChannel);
    PrincipalId? principalId = await CurrentPrincipalAccessor
      .GetCurrentPrincipalIdAsync(cancellationToken)
      .ConfigureAwait(false);
    if (principalId is null)
    {
      await SendQuietlyAsync(dictationChannel, DictationMessages.Error(ErrorCodes.Unauthenticated), cancellationToken)
        .ConfigureAwait(false);
      return;
    }

    if (!IsSupportedSampleRate(sampleRate))
    {
      await SendQuietlyAsync(dictationChannel, DictationMessages.Error(ErrorCodes.BadRequest), cancellationToken)
        .ConfigureAwait(false);
      return;
    }

    AgentSpeechToText.BeginKeyResolution();
    if (!await AgentSpeechToText.IsConfiguredAsync(cancellationToken).ConfigureAwait(false))
    {
      await SendQuietlyAsync(dictationChannel, DictationMessages.Error(ErrorCodes.NeedsKey), cancellationToken)
        .ConfigureAwait(false);
      return;
    }

    using AgentChatAdmission.AdmissionLease admissionLease = await AgentChatAdmission
      .TryAdmitAsync(principalId.Value.Value.ToString("D"), cancellationToken)
      .ConfigureAwait(false);
    if (!admissionLease.Admitted)
    {
      await SendQuietlyAsync(dictationChannel, DictationMessages.Error(ErrorCodes.Busy), cancellationToken)
        .ConfigureAwait(false);
      return;
    }

    OneOf<IAgentSpeechSession, SharedProblemDetails> opened = await AgentSpeechToText
      .OpenAsync(sampleRate, cancellationToken)
      .ConfigureAwait(false);
    if (opened.IsT1)
    {
      Log("upstream did not open");
      await SendQuietlyAsync(dictationChannel, DictationMessages.Error(CodeFor(opened.AsT1)), cancellationToken)
        .ConfigureAwait(false);
      return;
    }

    await using IAgentSpeechSession streamAgentSpeechSession = opened.AsT0;
    if (!await SendQuietlyAsync(dictationChannel, DictationMessages.Ready, cancellationToken).ConfigureAwait(false))
    {
      return;
    }

    await RelayAsync(dictationChannel, streamAgentSpeechSession, sampleRate, cancellationToken).ConfigureAwait(false);
  }

  private async Task RelayAsync
  (
    IDictationChannel dictationChannel,
    IAgentSpeechSession streamAgentSpeechSession,
    int sampleRate,
    CancellationToken cancellationToken
  )
  {
    var sessionCancellationTokenSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
    CancellationTokenSource finalizeCancellationTokenSource = new();
    Task pump = Task.CompletedTask;
    try
    {
      PumpState pumpState = new()
      {
        CancellationToken = sessionCancellationTokenSource.Token,
        CancelSession = sessionCancellationTokenSource.CancelAsync,
        StartFinalizeTimer = () => finalizeCancellationTokenSource.CancelAfter(FinalizeTimeout)
      };
      pump = PumpAudioAsync(dictationChannel, streamAgentSpeechSession, sampleRate, pumpState);
      await RelayEventsAsync(dictationChannel, streamAgentSpeechSession, pumpState, finalizeCancellationTokenSource.Token, sessionCancellationTokenSource.Token).ConfigureAwait(false);
    }
    finally
    {
      await sessionCancellationTokenSource.CancelAsync().ConfigureAwait(false);
      try
      {
        await pump.ConfigureAwait(false);
      }
      catch (OperationCanceledException)
      {
      }

      finalizeCancellationTokenSource.Dispose();
      sessionCancellationTokenSource.Dispose();
    }
  }

  private static async Task PumpAudioAsync
  (
    IDictationChannel dictationChannel,
    IAgentSpeechSession streamAgentSpeechSession,
    int sampleRate,
    PumpState pumpState
  )
  {
    CancellationToken cancellationToken = pumpState.CancellationToken;
    byte[] buffer = ArrayPool<byte>.Shared.Rent(FrameBytes);
    long limit = MaxAudioBytes(sampleRate);
    long sent = 0;
    try
    {
      while (!cancellationToken.IsCancellationRequested)
      {
        DictationFrame dictationFrame;
        try
        {
          dictationFrame = await dictationChannel.ReceiveAsync(buffer, cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
          return;
        }
        catch (Exception exception) when (IsTransport(exception))
        {
          dictationFrame = new DictationFrame(DictationFrameKind.Closed, 0);
        }

        if (dictationFrame.DictationFrameKind == DictationFrameKind.Closed)
        {
          await pumpState.CancelSession().ConfigureAwait(false);
          return;
        }

        if (pumpState.Completed)
        {
          continue;
        }

        if (dictationFrame.DictationFrameKind == DictationFrameKind.Audio && dictationFrame.Count <= 0)
        {
          continue;
        }

        if (dictationFrame.DictationFrameKind == DictationFrameKind.Audio && sent + dictationFrame.Count <= limit)
        {
          sent += dictationFrame.Count;
          if (!await TryUpstreamAsync(() => streamAgentSpeechSession.SendAudioAsync(buffer.AsMemory(0, dictationFrame.Count), cancellationToken))
            .ConfigureAwait(false))
          {
            return;
          }

          continue;
        }

        pumpState.Completed = true;
        pumpState.StartFinalizeTimer();
        if (!await TryUpstreamAsync(() => streamAgentSpeechSession.CompleteAsync(cancellationToken)).ConfigureAwait(false))
        {
          return;
        }
      }
    }
    finally
    {
      ArrayPool<byte>.Shared.Return(buffer);
    }
  }

  private static async Task<bool> TryUpstreamAsync(Func<ValueTask> send)
  {
    try
    {
      await send().ConfigureAwait(false);
      return true;
    }
    catch (OperationCanceledException)
    {
      return false;
    }
    catch (Exception exception) when (IsTransport(exception))
    {
      return false;
    }
  }

  private async Task RelayEventsAsync
  (
    IDictationChannel dictationChannel,
    IAgentSpeechSession streamAgentSpeechSession,
    PumpState pumpState,
    CancellationToken finalizeCancellationToken,
    CancellationToken cancellationToken
  )
  {
    DictationTranscript dictationTranscript = new();
    using var eventsCancellationTokenSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, finalizeCancellationToken);
    while (true)
    {
      SpeechEvent? nextSpeechEvent;
      try
      {
        nextSpeechEvent = await streamAgentSpeechSession.ReceiveAsync(eventsCancellationTokenSource.Token).ConfigureAwait(false);
      }
      catch (OperationCanceledException) when (finalizeCancellationToken.IsCancellationRequested && !cancellationToken.IsCancellationRequested)
      {
        Log(ErrorCodes.TimedOut);
        await SendQuietlyAsync(dictationChannel, DictationMessages.Error(ErrorCodes.TimedOut), cancellationToken).ConfigureAwait(false);
        return;
      }
      catch (OperationCanceledException)
      {
        return;
      }
      catch (Exception exception) when (IsTransport(exception))
      {
        nextSpeechEvent = pumpState.Completed ? null : new SpeechEvent(SpeechEventKind.Error, string.Empty);
      }

      if (nextSpeechEvent is null)
      {
        if (pumpState.Completed)
        {
          await FinishAsync(dictationChannel, dictationTranscript, cancellationToken).ConfigureAwait(false);
        }
        else
        {
          Log("upstream closed before done");
          await SendQuietlyAsync(dictationChannel, DictationMessages.Error(ErrorCodes.Failed), cancellationToken).ConfigureAwait(false);
        }

        return;
      }

      SpeechEvent speechEvent = nextSpeechEvent.Value;
      if (speechEvent.SpeechEventKind == SpeechEventKind.Error)
      {
        Log("upstream error event");
        await SendQuietlyAsync(dictationChannel, DictationMessages.Error(ErrorCodes.Failed), cancellationToken).ConfigureAwait(false);
        return;
      }

      bool changed = dictationTranscript.Apply(speechEvent);
      if (speechEvent.SpeechEventKind == SpeechEventKind.Done)
      {
        await FinishAsync(dictationChannel, dictationTranscript, cancellationToken).ConfigureAwait(false);
        return;
      }

      if (changed && !await SendQuietlyAsync(dictationChannel, DictationMessages.Partial(dictationTranscript.Text), cancellationToken)
        .ConfigureAwait(false))
      {
        return;
      }
    }
  }

  private void Log(string reason)
  {
    if (Logger is not null)
    {
      LogDictationFailed(Logger, reason, null);
    }
  }

  private static async Task FinishAsync(IDictationChannel dictationChannel, DictationTranscript dictationTranscript, CancellationToken cancellationToken)
  {
    string text = dictationTranscript.Text;
    string message = text.Length == 0
      ? DictationMessages.Error(ErrorCodes.NoSpeech)
      : DictationMessages.Done(text);
    await SendQuietlyAsync(dictationChannel, message, cancellationToken).ConfigureAwait(false);
  }

  private static async Task<bool> SendQuietlyAsync(IDictationChannel dictationChannel, string json, CancellationToken cancellationToken)
  {
    try
    {
      await dictationChannel.SendAsync(json, cancellationToken).ConfigureAwait(false);
      return true;
    }
    catch (OperationCanceledException)
    {
      return false;
    }
    catch (Exception exception) when (IsTransport(exception))
    {
      return false;
    }
  }

  private static string CodeFor(SharedProblemDetails sharedProblemDetails) => sharedProblemDetails.Status switch
  {
    503 => ErrorCodes.NeedsKey,
    429 => ErrorCodes.Busy,
    400 => ErrorCodes.BadRequest,
    _ => ErrorCodes.Failed
  };

  private static bool IsTransport(Exception exception) =>
    exception is WebSocketException or IOException or ObjectDisposedException or InvalidOperationException;

  private sealed class PumpState
  {
    private int CompletedFlag;

    public required CancellationToken CancellationToken { get; init; }

    public required Func<Task> CancelSession { get; init; }

    public required Action StartFinalizeTimer { get; init; }

    public bool Completed
    {
      get => Volatile.Read(ref CompletedFlag) == 1;
      set => Volatile.Write(ref CompletedFlag, value ? 1 : 0);
    }
  }
}

public static class DictationMessages
{
  public static string Ready { get; } = Write(MessageTypes.Ready, null, null);

  public static string Partial(string text) => Write(MessageTypes.Partial, "text", text);

  public static string Done(string text) => Write(MessageTypes.Done, "text", text);

  public static string Error(string code) => Write(MessageTypes.Error, "code", code);

  private static string Write(string type, string? name, string? value)
  {
    ArrayBufferWriter<byte> outputArrayBufferWriter = new();
    using (Utf8JsonWriter utf8JsonWriter = new(outputArrayBufferWriter))
    {
      utf8JsonWriter.WriteStartObject();
      utf8JsonWriter.WriteString("type", type);
      if (name is not null)
      {
        utf8JsonWriter.WriteString(name, value);
      }

      utf8JsonWriter.WriteEndObject();
    }

    return Encoding.UTF8.GetString(outputArrayBufferWriter.WrittenSpan);
  }
}
