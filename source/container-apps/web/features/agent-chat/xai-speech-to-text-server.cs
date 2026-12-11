#region Purpose
// Opens xAI streaming speech-to-text for one dictation, or the fake stream in tests.
#endregion

#region Design
// The key stays on the server. BeginKeyResolution opens the same one-read slot as the chat
// relay, IsConfiguredAsync fills it, and OpenAsync consumes it. UseFakeUpstream is honored only
// in Development or Testing, and then it wins over a real key and does not dial xAI.
// The upstream is a ClientWebSocket to XaiSpeech.StreamUri with Authorization: Bearer. The URL is
// the AiChatDefaults.SpeechEndpoint constant and never AI:Endpoint; the Bearer value is the key of
// the resolved chat target (task 454), so a chat target on another provider still dictates on xAI. OpenAsync
// waits for transcript.created (the docs say audio sent before it is not ready to be taken) under
// ConnectTimeout. Measured 0.75-0.95 s from connect to created on 2026-11-24, so 10 s is a
// stall. A failed or timed-out open is logged without the exception message (a refused handshake
// could carry the request) and returns a generic 502.
// No HttpClient: the batch POST and its named client are gone (task 505). That client inherited
// the Aspire standard resilience handler (10 s per attempt, retries), which cut real clips at 10 s
// and resent the POST until the 30 s HttpClient timeout. A WebSocket does not go through it.
// The fake stream answers the first audio frame with an interim "Voice", and Complete with the
// utterance FakeTranscript followed by done, so browser proofs see a partial then the final text.
// XaiSpeechToText: xAI streaming speech-to-text, or the deterministic fake stream.
#endregion

namespace TimeWarp.Architecture.Features.AgentChats;

internal sealed class XaiSpeechToText : IAgentSpeechToText
{
  internal static readonly TimeSpan ConnectTimeout = TimeSpan.FromSeconds(10);

  private static readonly Action<ILogger, string, Exception?> LogOpenFailed =
    LoggerMessage.Define<string>
    (
      LogLevel.Error,
      new EventId(1, nameof(LogOpenFailed)),
      "xAI speech-to-text stream did not open: {Reason}"
    );

  private static readonly AsyncLocal<KeySlot?> OpenTurnAsyncLocal = new();

  private readonly IOptionsMonitor<AiChatOptions> OptionsOptionsMonitor;
  private readonly IHostEnvironment HostEnvironment;
  private readonly IServiceScopeFactory ServiceScopeFactory;
  private readonly ILogger<XaiSpeechToText> Logger;

  public XaiSpeechToText
  (
    IOptionsMonitor<AiChatOptions> optionsMonitor,
    IHostEnvironment hostEnvironment,
    IServiceScopeFactory serviceScopeFactory,
    ILogger<XaiSpeechToText> logger
  )
  {
    OptionsOptionsMonitor = optionsMonitor;
    HostEnvironment = hostEnvironment;
    ServiceScopeFactory = serviceScopeFactory;
    Logger = logger;
  }

  private bool AllowFake =>
    HostEnvironment.IsDevelopment() || HostEnvironment.IsEnvironment("Testing");

  public void BeginKeyResolution()
  {
    OpenTurnAsyncLocal.Value = new KeySlot();
  }

  public async Task<bool> IsConfiguredAsync(CancellationToken cancellationToken)
  {
    AiChatOptions aiChatOptions = OptionsOptionsMonitor.CurrentValue;
    if (AllowFake && aiChatOptions.UseFakeUpstream)
    {
      return true;
    }

    ResolvedKey resolvedKey = await ResolveApiKeyAsync(cancellationToken).ConfigureAwait(false);
    if (OpenTurnAsyncLocal.Value is { } keySlot)
    {
      keySlot.Key = resolvedKey.ApiKey;
      keySlot.AiByokMode = resolvedKey.AiByokMode;
      keySlot.Filled = true;
    }

    return !string.IsNullOrWhiteSpace(resolvedKey.ApiKey);
  }

  public string MissingKeyDetail(bool development) =>
    AiByokCopy.MissingKeyDetail(OpenTurnAsyncLocal.Value?.AiByokMode ?? AiByokMode.Allow, development);

  public async Task<OneOf<IAgentSpeechSession, SharedProblemDetails>> OpenAsync
  (
    int sampleRate,
    CancellationToken cancellationToken
  )
  {
    AiChatOptions aiChatOptions = OptionsOptionsMonitor.CurrentValue;
    if (AllowFake && aiChatOptions.UseFakeUpstream)
    {
      return new FakeSpeechSession();
    }

    string? apiKey;
    AiByokMode aiByokMode;
    if (OpenTurnAsyncLocal.Value is { Filled: true } keySlot)
    {
      apiKey = keySlot.Key;
      aiByokMode = keySlot.AiByokMode;
      OpenTurnAsyncLocal.Value = null;
    }
    else
    {
      ResolvedKey resolvedKey = await ResolveApiKeyAsync(cancellationToken).ConfigureAwait(false);
      apiKey = resolvedKey.ApiKey;
      aiByokMode = resolvedKey.AiByokMode;
    }

    if (string.IsNullOrWhiteSpace(apiKey))
    {
      return AgentChatProblems.NotConfigured(AiByokCopy.MissingKeyDetail(aiByokMode, HostEnvironment.IsDevelopment()));
    }

    Uri uri = XaiSpeech.StreamUri(sampleRate);
    ClientWebSocket? clientWebSocket = new();
    try
    {
      clientWebSocket.Options.SetRequestHeader("Authorization", "Bearer " + apiKey);
      using var timeoutCancellationTokenSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
      timeoutCancellationTokenSource.CancelAfter(ConnectTimeout);
      try
      {
        await clientWebSocket.ConnectAsync(uri, timeoutCancellationTokenSource.Token).ConfigureAwait(false);
        string? first = await XaiSpeechSession.ReceiveTextAsync(clientWebSocket, timeoutCancellationTokenSource.Token).ConfigureAwait(false);
        if (first is null || !XaiSpeech.IsCreated(first))
        {
          LogOpenFailed(Logger, "no transcript.created", null);
          return AgentChatProblems.UpstreamFailed();
        }
      }
      catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
      {
        throw;
      }
      catch (OperationCanceledException)
      {
        LogOpenFailed(Logger, "timed out", null);
        return AgentChatProblems.UpstreamFailed();
      }
      catch (WebSocketException webSocketException)
      {
        LogOpenFailed(Logger, webSocketException.WebSocketErrorCode.ToString(), null);
        return AgentChatProblems.UpstreamFailed();
      }

      XaiSpeechSession openedXaiSpeechSession = new(clientWebSocket);
      clientWebSocket = null;
      return openedXaiSpeechSession;
    }
    finally
    {
      clientWebSocket?.Dispose();
    }
  }

  private async Task<ResolvedKey> ResolveApiKeyAsync(CancellationToken cancellationToken)
  {
    await using AsyncServiceScope asyncServiceScope = ServiceScopeFactory.CreateAsyncScope();
    IChatTargetResolver? chatTargetResolver = asyncServiceScope.ServiceProvider.GetService<IChatTargetResolver>();
    if (chatTargetResolver is not null)
    {
      ResolvedChatTarget resolvedChatTarget = await chatTargetResolver.ResolveAsync(cancellationToken).ConfigureAwait(false);
      return new ResolvedKey(resolvedChatTarget.ApiKey, resolvedChatTarget.AiByokMode);
    }

    ISiteChatTarget siteChatTarget = asyncServiceScope.ServiceProvider.GetRequiredService<ISiteChatTarget>();
    ChatTarget? chatTarget = await siteChatTarget.ResolveAsync(cancellationToken).ConfigureAwait(false);
    return new ResolvedKey(chatTarget?.ApiKey, AiByokMode.Allow);
  }

  private readonly record struct ResolvedKey(string? ApiKey, AiByokMode AiByokMode);

  private sealed class KeySlot
  {
    public bool Filled { get; set; }

    public string? Key { get; set; }

    public AiByokMode AiByokMode { get; set; }
  }

  private sealed class FakeSpeechSession : IAgentSpeechSession
  {
    private readonly Channel<SpeechEvent> EventsChannel = Channel.CreateUnbounded<SpeechEvent>();
    private bool SentInterim;

    public ValueTask SendAudioAsync(ReadOnlyMemory<byte> audio, CancellationToken cancellationToken)
    {
      if (!SentInterim)
      {
        SentInterim = true;
        EventsChannel.Writer.TryWrite(new SpeechEvent(SpeechEventKind.Interim, "Voice"));
      }

      return ValueTask.CompletedTask;
    }

    public ValueTask CompleteAsync(CancellationToken cancellationToken)
    {
      EventsChannel.Writer.TryWrite
      (
        new SpeechEvent(SpeechEventKind.UtteranceFinal, TranscribeAgentAudio.FakeTranscript)
      );
      EventsChannel.Writer.TryWrite(new SpeechEvent(SpeechEventKind.Done, string.Empty));
      EventsChannel.Writer.TryComplete();
      return ValueTask.CompletedTask;
    }

    public async ValueTask<SpeechEvent?> ReceiveAsync(CancellationToken cancellationToken)
    {
      if (await EventsChannel.Reader.WaitToReadAsync(cancellationToken).ConfigureAwait(false)
        && EventsChannel.Reader.TryRead(out SpeechEvent speechEvent))
      {
        return speechEvent;
      }

      return null;
    }

    public ValueTask DisposeAsync()
    {
      EventsChannel.Writer.TryComplete();
      return ValueTask.CompletedTask;
    }
  }
}

internal sealed class XaiSpeechSession : IAgentSpeechSession
{
  private const int MaxMessageBytes = 1024 * 1024;

  private readonly ClientWebSocket ClientWebSocket;

  internal XaiSpeechSession(ClientWebSocket clientWebSocket)
  {
    ClientWebSocket = clientWebSocket;
  }

  public ValueTask SendAudioAsync(ReadOnlyMemory<byte> audio, CancellationToken cancellationToken) =>
    ClientWebSocket.SendAsync(audio, WebSocketMessageType.Binary, endOfMessage: true, cancellationToken);

  public ValueTask CompleteAsync(CancellationToken cancellationToken) =>
    ClientWebSocket.SendAsync
    (
      Encoding.UTF8.GetBytes(XaiSpeech.AudioDoneMessage).AsMemory(),
      WebSocketMessageType.Text,
      endOfMessage: true,
      cancellationToken
    );

  public async ValueTask<SpeechEvent?> ReceiveAsync(CancellationToken cancellationToken)
  {
    while (true)
    {
      string? text = await ReceiveTextAsync(ClientWebSocket, cancellationToken).ConfigureAwait(false);
      if (text is null)
      {
        return null;
      }

      SpeechEvent speechEvent = XaiSpeech.Parse(text);
      if (speechEvent.SpeechEventKind != SpeechEventKind.Ignored)
      {
        return speechEvent;
      }
    }
  }

  public async ValueTask DisposeAsync()
  {
    if (ClientWebSocket.State == WebSocketState.Open)
    {
      using CancellationTokenSource timeoutCancellationTokenSource = new(TimeSpan.FromSeconds(2));
      try
      {
        await ClientWebSocket.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, null, timeoutCancellationTokenSource.Token).ConfigureAwait(false);
      }
      catch (Exception exception) when (exception is WebSocketException or OperationCanceledException)
      {
      }
    }

    ClientWebSocket.Dispose();
  }

  internal static async Task<string?> ReceiveTextAsync(WebSocket webSocket, CancellationToken cancellationToken)
  {
    ArrayBufferWriter<byte> messageArrayBufferWriter = new();
    while (true)
    {
      Memory<byte> target = messageArrayBufferWriter.GetMemory(16 * 1024);
      ValueWebSocketReceiveResult valueWebSocketReceiveResult = await webSocket.ReceiveAsync(target, cancellationToken).ConfigureAwait(false);
      if (valueWebSocketReceiveResult.MessageType == WebSocketMessageType.Close)
      {
        return null;
      }

      messageArrayBufferWriter.Advance(valueWebSocketReceiveResult.Count);
      if (messageArrayBufferWriter.WrittenCount > MaxMessageBytes)
      {
        return null;
      }

      if (!valueWebSocketReceiveResult.EndOfMessage)
      {
        continue;
      }

      if (valueWebSocketReceiveResult.MessageType == WebSocketMessageType.Text)
      {
        return Encoding.UTF8.GetString(messageArrayBufferWriter.WrittenSpan);
      }

      messageArrayBufferWriter.ResetWrittenCount();
    }
  }
}
