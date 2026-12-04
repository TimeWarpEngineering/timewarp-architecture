#region Purpose
// Forwards one completion to xAI, or to the in-process fake when tests ask for it.
#endregion

#region Design
// Chat completions only (GetChatClient.AsIChatClient). The Responses API on adapter 10.10.0
// TypeLoadExceptions when a tool call meets OpenAI 2.14. The real client is created on first
// use so startup never dials xAI and a PostConfigure in tests wins over the key.
// UseFakeUpstream is honored only in Development or Testing, and then it wins over a real key
// (XaiFakeChatClient scripts the reply).
// BeginKeyResolution opens a slot on the caller's async flow. IsConfiguredAsync fills that slot
// with the key and the mode, and GetClientAsync consumes the key, so a completion that already
// checked configuration reads the database once. The slot has to be opened by the caller: a value
// stored inside IsConfiguredAsync does not flow back. The mode is a field on that slot, so
// MissingKeyDetail and ResolvedMode read the same resolution. A call that did not open a slot
// resolves on its own, and CompleteAsync uses the mode returned with the client.
// Real clients are rented from XaiChatClientCache and released in CompleteAsync's finally, so a
// client evicted mid-call is disposed only after that call returns. Dispose of this upstream
// disposes the cache and the fake.
// ResolveApiKeyAsync asks IXaiApiKeyResolver when it is registered and otherwise the site key.
// Relay-to-chat mapping is XaiChatMapping. Failures are logged and replaced with
// AgentChatProblems.UpstreamFailed so the client never sees exception text.
// ClientResultException also logs the HTTP status and a whitespace-normalized content snippet
// of at most 512 characters. Request headers are not read, so Authorization is not logged.
// Rent passes EnableSensitiveTelemetry so the cached pipeline matches that call.
// XaiChatUpstream: xAI chat completions, or the deterministic fake.
// ResponseBodySnippet: Response content only. Headers stay unread so an Authorization value cannot reach the log.
#endregion

namespace TimeWarp.Architecture.Features.AgentChats;

using static TimeWarp.Architecture.Features.AgentChats.CompleteAgentChat;

internal sealed class XaiChatUpstream : IAgentChatUpstream, IDisposable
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

  private readonly IOptionsMonitor<XaiChatOptions> OptionsOptionsMonitor;
  private readonly IHostEnvironment HostEnvironment;
  private readonly IServiceScopeFactory ServiceScopeFactory;
  private readonly ILogger<XaiChatUpstream> Logger;
  internal const int MaxCachedClients = XaiChatClientCache.MaxCachedClients;

  private static readonly AsyncLocal<KeySlot?> OpenTurnAsyncLocal = new();
  private readonly XaiFakeChatClient XaiFakeChatClient = new();
  private readonly XaiChatClientCache XaiChatClientCache;

  public XaiChatUpstream
  (
    IOptionsMonitor<XaiChatOptions> optionsMonitor,
    IHostEnvironment hostEnvironment,
    IServiceScopeFactory serviceScopeFactory,
    IXaiChatClientFactory xaiChatClientFactory,
    ILogger<XaiChatUpstream> logger
  )
  {
    OptionsOptionsMonitor = optionsMonitor;
    HostEnvironment = hostEnvironment;
    ServiceScopeFactory = serviceScopeFactory;
    XaiChatClientCache = new XaiChatClientCache(xaiChatClientFactory);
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
    XaiChatOptions xaiChatOptions = OptionsOptionsMonitor.CurrentValue;
    if (AllowFake && xaiChatOptions.UseFakeUpstream)
    {
      return true;
    }

    ResolvedKey resolvedKey = await ResolveApiKeyAsync(cancellationToken).ConfigureAwait(false);
    if (OpenTurnAsyncLocal.Value is { } keySlot)
    {
      keySlot.Key = resolvedKey.ApiKey;
      keySlot.XaiByokMode = resolvedKey.XaiByokMode;
      keySlot.Filled = true;
    }

    return !string.IsNullOrWhiteSpace(resolvedKey.ApiKey);
  }

  public string? Model
  {
    get
    {
      XaiChatOptions xaiChatOptions = OptionsOptionsMonitor.CurrentValue;
      bool hostOrFake = (AllowFake && xaiChatOptions.UseFakeUpstream) || !string.IsNullOrWhiteSpace(xaiChatOptions.ApiKey);
      if (!hostOrFake)
      {
        return null;
      }

      return string.IsNullOrWhiteSpace(xaiChatOptions.Model) ? XaiChatDefaults.DefaultModel : xaiChatOptions.Model;
    }
  }

  public async Task<OneOf<Response, SharedProblemDetails>> CompleteAsync
  (
    Command command,
    CancellationToken cancellationToken
  )
  {
    XaiChatOptions xaiChatOptions = OptionsOptionsMonitor.CurrentValue;
    IChatClient? chatClient;
    XaiByokMode xaiByokMode;
    try
    {
      (chatClient, xaiByokMode) = await GetClientAsync(xaiChatOptions, cancellationToken).ConfigureAwait(false);
    }
    catch (Exception exception) when (exception is not OperationCanceledException)
    {
      LogFailure(exception);
      return AgentChatProblems.UpstreamFailed();
    }

    if (chatClient is null)
    {
      return AgentChatProblems.NotConfigured(
        XaiByokCopy.MissingKeyDetail(xaiByokMode, HostEnvironment.IsDevelopment()));
    }

    try
    {
      ChatOptions chatOptions;
      List<ChatMessage> messages;
      try
      {
        chatOptions = XaiChatMapping.ToChatOptions(command);
        messages = XaiChatMapping.ToMessages(command);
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
        return AgentChatProblems.UpstreamFailed();
      }

      var mappedResponse = XaiChatMapping.ToResponse(chatResponse);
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
    XaiChatClientCache.Dispose();
    XaiFakeChatClient.Dispose();
  }

  public XaiByokMode ResolvedXaiByokMode => OpenTurnAsyncLocal.Value?.XaiByokMode ?? XaiByokMode.Allow;

  public string MissingKeyDetail(bool development) =>
    XaiByokCopy.MissingKeyDetail(ResolvedXaiByokMode, development);

  private async Task<ResolvedKey> ResolveApiKeyAsync(CancellationToken cancellationToken)
  {
    await using AsyncServiceScope asyncServiceScope = ServiceScopeFactory.CreateAsyncScope();
    IXaiApiKeyResolver? xaiApiKeyResolver = asyncServiceScope.ServiceProvider.GetService<IXaiApiKeyResolver>();
    if (xaiApiKeyResolver is not null)
    {
      ResolvedXaiApiKey resolvedXaiApiKey = await xaiApiKeyResolver.ResolveAsync(cancellationToken).ConfigureAwait(false);
      return new ResolvedKey(resolvedXaiApiKey.ApiKey, resolvedXaiApiKey.XaiByokMode);
    }

    ISiteXaiApiKey siteXaiApiKey = asyncServiceScope.ServiceProvider.GetRequiredService<ISiteXaiApiKey>();
    string? apiKey = await siteXaiApiKey.ResolveApiKeyAsync(cancellationToken).ConfigureAwait(false);
    return new ResolvedKey(apiKey, XaiByokMode.Allow);
  }

  private async Task<(IChatClient? Client, XaiByokMode Mode)> GetClientAsync(
    XaiChatOptions xaiChatOptions,
    CancellationToken cancellationToken)
  {
    if (AllowFake && xaiChatOptions.UseFakeUpstream)
    {
      return (XaiFakeChatClient, OpenTurnAsyncLocal.Value?.XaiByokMode ?? XaiByokMode.Allow);
    }

    string? apiKey;
    XaiByokMode xaiByokMode;
    if (OpenTurnAsyncLocal.Value is { Filled: true } keySlot)
    {
      apiKey = keySlot.Key;
      xaiByokMode = keySlot.XaiByokMode;
      OpenTurnAsyncLocal.Value = null;
    }
    else
    {
      ResolvedKey resolvedKey = await ResolveApiKeyAsync(cancellationToken).ConfigureAwait(false);
      apiKey = resolvedKey.ApiKey;
      xaiByokMode = resolvedKey.XaiByokMode;
    }

    if (string.IsNullOrWhiteSpace(apiKey))
    {
      return (null, xaiByokMode);
    }

    string endpoint = string.IsNullOrWhiteSpace(xaiChatOptions.Endpoint)
      ? XaiChatDefaults.DefaultEndpoint
      : xaiChatOptions.Endpoint;
    string model = string.IsNullOrWhiteSpace(xaiChatOptions.Model)
      ? XaiChatDefaults.DefaultModel
      : xaiChatOptions.Model;

    return (XaiChatClientCache.Rent(apiKey, endpoint, model, xaiChatOptions.EnableSensitiveTelemetry), xaiByokMode);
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
    if (ReferenceEquals(chatClient, XaiFakeChatClient))
    {
      return;
    }

    XaiChatClientCache.Release(chatClient);
  }

  private readonly record struct ResolvedKey(string? ApiKey, XaiByokMode XaiByokMode);

  private sealed class KeySlot
  {
    public bool Filled { get; set; }

    public string? Key { get; set; }

    public XaiByokMode XaiByokMode { get; set; }
  }
}
