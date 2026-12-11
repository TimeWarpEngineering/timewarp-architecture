#region Purpose
// Forwards one completion to xAI, or to the in-process fake when tests ask for it.
#endregion

#region Design
// Chat completions only (GetChatClient.AsIChatClient). The Responses API on adapter 10.10.0
// TypeLoadExceptions when a tool call meets OpenAI 2.14. The real client is created on first
// use so startup never dials xAI and a PostConfigure in tests wins over the key.
// UseFakeUpstream is honored only in Development or Testing, and then it wins over a real key
// (AiFakeChatClient scripts the reply).
// BeginKeyResolution opens a slot on the caller's async flow. IsConfiguredAsync fills that slot
// with the key and the mode, and GetClientAsync consumes the key, so a completion that already
// checked configuration reads the database once. The slot has to be opened by the caller: a value
// stored inside IsConfiguredAsync does not flow back. The mode is a field on that slot, so
// MissingKeyDetail and ResolvedMode read the same resolution. A call that did not open a slot
// resolves on its own, and CompleteAsync uses the mode returned with the client.
// Real clients are rented from AiChatClientCache and released in CompleteAsync's finally, so a
// client evicted mid-call is disposed only after that call returns. Dispose of this upstream
// disposes the cache and the fake.
// ResolveApiKeyAsync asks IChatTargetResolver when it is registered and otherwise the site key.
// Relay-to-chat mapping is AiChatMapping. Failures are logged and replaced with a problem built
// from our own copy, so the client never sees exception text. A ClientResultException from the
// completion goes to AiUpstreamFailure with its status and body and the origin and mode of the key
// that turn used (task 581), so a billing, key, or rate-limit refusal reads as one actionable
// sentence for the person's own key or the site's. The resolved key travels with the client in a
// ClientLease (the slot stores the whole ResolvedKey) so the origin is the one the call used.
// Any other exception, and a failure before the client exists, stays AgentChatProblems.UpstreamFailed.
// ClientResultException also logs the HTTP status and a whitespace-normalized content snippet
// of at most 512 characters. Request headers are not read, so Authorization is not logged.
// Rent passes EnableSensitiveTelemetry so the cached pipeline matches that call.
// AiChatUpstream: xAI chat completions, or the deterministic fake.
// ResponseBodySnippet: Response content only. Headers stay unread so an Authorization value cannot reach the log.
#endregion

namespace TimeWarp.Architecture.Features.AgentChats;

using static TimeWarp.Architecture.Features.AgentChats.CompleteAgentChat;

internal sealed class AiChatUpstream : IAgentChatUpstream, IDisposable
{
  internal const int UpstreamErrorBodyLimit = 512;

  private static readonly Action<ILogger, Exception?> LogUpstreamFailed =
    LoggerMessage.Define
    (
      LogLevel.Error,
      new EventId(1, nameof(LogUpstreamFailed)),
      "xAI chat completion failed"
    );

  private static readonly Action<ILogger, int, string, Exception?> LogClientResult =
    LoggerMessage.Define<int, string>
    (
      LogLevel.Error,
      new EventId(2, nameof(LogClientResult)),
      "xAI chat completion failed with status {Status} body {ResponseBody}"
    );

  private readonly IOptionsMonitor<AiChatOptions> OptionsOptionsMonitor;
  private readonly IHostEnvironment HostEnvironment;
  private readonly IServiceScopeFactory ServiceScopeFactory;
  private readonly ILogger<AiChatUpstream> Logger;
  internal const int MaxCachedClients = AiChatClientCache.MaxCachedClients;

  private static readonly AsyncLocal<KeySlot?> OpenTurnAsyncLocal = new();
  private readonly AiFakeChatClient AiFakeChatClient = new();
  private readonly AiChatClientCache AiChatClientCache;

  public AiChatUpstream
  (
    IOptionsMonitor<AiChatOptions> optionsMonitor,
    IHostEnvironment hostEnvironment,
    IServiceScopeFactory serviceScopeFactory,
    IAiChatClientFactory aiChatClientFactory,
    ILogger<AiChatUpstream> logger
  )
  {
    OptionsOptionsMonitor = optionsMonitor;
    HostEnvironment = hostEnvironment;
    ServiceScopeFactory = serviceScopeFactory;
    AiChatClientCache = new AiChatClientCache(aiChatClientFactory);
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
      keySlot.ResolvedKey = resolvedKey;
      keySlot.Filled = true;
    }

    return !string.IsNullOrWhiteSpace(resolvedKey.ApiKey);
  }

  public string? Model
  {
    get
    {
      AiChatOptions aiChatOptions = OptionsOptionsMonitor.CurrentValue;
      bool hostOrFake = (AllowFake && aiChatOptions.UseFakeUpstream) || !string.IsNullOrWhiteSpace(aiChatOptions.ApiKey);
      if (!hostOrFake)
      {
        return null;
      }

      return string.IsNullOrWhiteSpace(aiChatOptions.Model) ? AiChatDefaults.DefaultModel : aiChatOptions.Model;
    }
  }

  public async Task<OneOf<Response, SharedProblemDetails>> CompleteAsync
  (
    Command command,
    CancellationToken cancellationToken
  )
  {
    AiChatOptions aiChatOptions = OptionsOptionsMonitor.CurrentValue;
    ClientLease clientLease;
    try
    {
      clientLease = await GetClientAsync(aiChatOptions, cancellationToken).ConfigureAwait(false);
    }
    catch (Exception exception) when (exception is not OperationCanceledException)
    {
      LogFailure(exception);
      return AgentChatProblems.UpstreamFailed();
    }

    if (clientLease.ChatClient is not { } chatClient)
    {
      return AgentChatProblems.NotConfigured(
        AiByokCopy.MissingKeyDetail(clientLease.ResolvedKey.AiByokMode, HostEnvironment.IsDevelopment()));
    }

    try
    {
      ChatOptions chatOptions;
      List<ChatMessage> messages;
      try
      {
        chatOptions = AiChatMapping.ToChatOptions(command);
        messages = AiChatMapping.ToMessages(command);
      }
      catch (JsonException jsonException)
      {
        LogUpstreamFailed(Logger, jsonException);
        return new SharedProblemDetails
        {
          Title = "Invalid tool schema",
          Status = 400,
          Detail = "A tool schema or argument payload was not valid JSON."
        };
      }

      ChatResponse chatResponse;
      try
      {
        chatResponse = await chatClient.GetResponseAsync(messages, chatOptions, cancellationToken)
          .ConfigureAwait(false);
      }
      catch (Exception exception) when (exception is not OperationCanceledException)
      {
        LogFailure(exception);
        return ToProblem(exception, clientLease.ResolvedKey);
      }

      var mappedResponse = AiChatMapping.ToResponse(chatResponse);
      if (string.IsNullOrWhiteSpace(mappedResponse.Text) && mappedResponse.ToolCalls.Count == 0)
      {
        return AgentChatProblems.EmptyModelResponse();
      }

      return mappedResponse;
    }
    finally
    {
      Release(chatClient);
    }
  }

  public void Dispose()
  {
    AiChatClientCache.Dispose();
    AiFakeChatClient.Dispose();
  }

  public AiByokMode ResolvedAiByokMode => OpenTurnAsyncLocal.Value?.ResolvedKey.AiByokMode ?? AiByokMode.Allow;

  public string MissingKeyDetail(bool development) =>
    AiByokCopy.MissingKeyDetail(ResolvedAiByokMode, development);

  private async Task<ResolvedKey> ResolveApiKeyAsync(CancellationToken cancellationToken)
  {
    await using AsyncServiceScope asyncServiceScope = ServiceScopeFactory.CreateAsyncScope();
    IChatTargetResolver? chatTargetResolver = asyncServiceScope.ServiceProvider.GetService<IChatTargetResolver>();
    if (chatTargetResolver is not null)
    {
      ResolvedChatTarget resolvedChatTarget = await chatTargetResolver.ResolveAsync(cancellationToken).ConfigureAwait(false);
      return new ResolvedKey(resolvedChatTarget.ApiKey, resolvedChatTarget.AiByokMode, resolvedChatTarget.ChatTargetOrigin);
    }

    ISiteChatTarget siteChatTarget = asyncServiceScope.ServiceProvider.GetRequiredService<ISiteChatTarget>();
    string? apiKey = await siteChatTarget.ResolveApiKeyAsync(cancellationToken).ConfigureAwait(false);
    return new ResolvedKey(apiKey, AiByokMode.Allow, ChatTargetOrigin.Site);
  }

  private async Task<ClientLease> GetClientAsync(
    AiChatOptions aiChatOptions,
    CancellationToken cancellationToken)
  {
    if (AllowFake && aiChatOptions.UseFakeUpstream)
    {
      AiByokMode fakeAiByokMode = OpenTurnAsyncLocal.Value?.ResolvedKey.AiByokMode ?? AiByokMode.Allow;
      return new ClientLease(AiFakeChatClient, new ResolvedKey(null, fakeAiByokMode, ChatTargetOrigin.Host));
    }

    ResolvedKey resolvedKey;
    if (OpenTurnAsyncLocal.Value is { Filled: true } keySlot)
    {
      resolvedKey = keySlot.ResolvedKey;
      OpenTurnAsyncLocal.Value = null;
    }
    else
    {
      resolvedKey = await ResolveApiKeyAsync(cancellationToken).ConfigureAwait(false);
    }

    if (string.IsNullOrWhiteSpace(resolvedKey.ApiKey))
    {
      return new ClientLease(null, resolvedKey);
    }

    string endpoint = string.IsNullOrWhiteSpace(aiChatOptions.Endpoint)
      ? AiChatDefaults.DefaultEndpoint
      : aiChatOptions.Endpoint;
    string model = string.IsNullOrWhiteSpace(aiChatOptions.Model)
      ? AiChatDefaults.DefaultModel
      : aiChatOptions.Model;

    IChatClient chatClient = AiChatClientCache.Rent(resolvedKey.ApiKey, endpoint, model, aiChatOptions.EnableSensitiveTelemetry);
    return new ClientLease(chatClient, resolvedKey);
  }

  private static SharedProblemDetails ToProblem(Exception exception, ResolvedKey resolvedKey)
  {
    if (exception is not ClientResultException clientResultException)
    {
      return AgentChatProblems.UpstreamFailed();
    }

    string? body = clientResultException.GetRawResponse()?.Content.ToString();
    return AiUpstreamFailure.ToProblem
    (
      clientResultException.Status,
      body,
      resolvedKey.ChatTargetOrigin,
      resolvedKey.AiByokMode
    );
  }

  private void LogFailure(Exception exception)
  {
    if (exception is ClientResultException clientResultException)
    {
      LogClientResult(Logger, clientResultException.Status, ResponseBodySnippet(clientResultException), clientResultException);
      return;
    }

    LogUpstreamFailed(Logger, exception);
  }

  private static string ResponseBodySnippet(ClientResultException clientResultException)
  {
    string? text = clientResultException.GetRawResponse()?.Content.ToString();
    if (string.IsNullOrWhiteSpace(text))
    {
      return "";
    }

    StringBuilder stringBuilder = new(Math.Min(text.Length, UpstreamErrorBodyLimit));
    bool pendingSpace = false;
    foreach (char character in text)
    {
      if (char.IsWhiteSpace(character))
      {
        pendingSpace = stringBuilder.Length > 0;
        continue;
      }

      if (pendingSpace)
      {
        if (stringBuilder.Length == UpstreamErrorBodyLimit)
        {
          break;
        }

        stringBuilder.Append(' ');
        pendingSpace = false;
      }

      if (stringBuilder.Length == UpstreamErrorBodyLimit)
      {
        break;
      }

      stringBuilder.Append(character);
    }

    return stringBuilder.ToString();
  }

  private void Release(IChatClient chatClient)
  {
    if (ReferenceEquals(chatClient, AiFakeChatClient))
    {
      return;
    }

    AiChatClientCache.Release(chatClient);
  }

  private readonly record struct ResolvedKey(string? ApiKey, AiByokMode AiByokMode, ChatTargetOrigin ChatTargetOrigin);

  private readonly record struct ClientLease(IChatClient? ChatClient, ResolvedKey ResolvedKey);

  private sealed class KeySlot
  {
    public bool Filled { get; set; }

    public ResolvedKey ResolvedKey { get; set; }
  }
}
