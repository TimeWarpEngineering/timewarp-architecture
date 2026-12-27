#region Purpose
// Forwards one completion to the resolved chat target, or to the in-process fake when tests ask for it.
#endregion

#region Design
// Chat completions only (GetChatClient.AsIChatClient). The Responses API on adapter 10.10.0
// TypeLoadExceptions when a tool call meets OpenAI 2.14. The real client is created on first
// use so startup never dials the provider and a PostConfigure in tests wins over the key. The
// endpoint and model come from the resolved target (host, user, or site), not from AI:Endpoint and
// AI:Model directly, so a user or site target on another provider is what the factory receives.
// UseFakeUpstream is honored only in Development or Testing, and then it wins over a real key
// (AiFakeChatClient scripts the reply).
// BeginKeyResolution opens a slot on the caller's async flow. IsConfiguredAsync fills that slot
// with the target and the mode, and GetClientAsync consumes the key, so a completion that already
// checked configuration reads the database once. The slot has to be opened by the caller: a value
// stored inside IsConfiguredAsync does not flow back. The mode is a field on that slot, so
// MissingKeyDetail, ResolvedAiByokMode, and ResolvedModel read the same resolution. A call that did not open a slot
// resolves on its own, and CompleteAsync uses the mode returned with the client.
// Real clients are rented from AiChatClientCache and released in CompleteAsync's finally, so a
// client evicted mid-call is disposed only after that call returns. Dispose of this upstream
// disposes the cache and the fake.
// ResolveTargetAsync asks IChatTargetResolver when it is registered. Otherwise a host key is the
// Host origin and anything else is the site target, so the origin still picks the right transport.
// Relay-to-chat mapping is AiChatMapping. Failures are logged and replaced with a problem built
// from our own copy, so the client never sees exception text. A ClientResultException from the
// completion goes to AiUpstreamFailure with its status and body and the origin and mode of the key
// that turn used (task 581), so a billing, key, or rate-limit refusal reads as one actionable
// sentence for the person's own key or the site's. The resolved target travels with the client in
// a ClientLease (the slot stores the whole ResolvedChatTarget) so the origin is the one the call used.
// Any other exception, and a failure before the client exists, stays AgentChatProblems.UpstreamFailed.
// Answer scope (task 620): when AnswerScope.Applies to the lease's target (Host or Site origin,
// InstructionsOnly), a client system turn is a 400 before the provider is called, and
// ChatOptions.Instructions is the client text with the scope text inserted after the identity
// sentence. A User turn, Off, and None keep the client text and today's role rules. The fake
// upstream is a Host target with the default scope, so a fake turn is scoped too.
// ClientResultException also logs the HTTP status and a whitespace-normalized content snippet
// of at most 512 characters. Request headers are not read, so Authorization is not logged.
// Rent passes EnableSensitiveTelemetry so the cached pipeline matches that call.
// AiChatUpstream: OpenAI-compatible chat completions, or the deterministic fake.
// Model: Sync host-or-fake view. ResolvedModel is the model of the turn's resolved target.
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
      "Chat completion failed"
    );

  private static readonly Action<ILogger, int, string, Exception?> LogClientResult =
    LoggerMessage.Define<int, string>
    (
      LogLevel.Error,
      new EventId(2, nameof(LogClientResult)),
      "Chat completion failed with status {Status} body {ResponseBody}"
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

  private bool AllowFake => AiChatFakeUpstream.Allowed(HostEnvironment);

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

    ResolvedChatTarget resolvedChatTarget = await ResolveTargetAsync(cancellationToken).ConfigureAwait(false);
    if (OpenTurnAsyncLocal.Value is { } keySlot)
    {
      keySlot.ResolvedChatTarget = resolvedChatTarget;
      keySlot.Filled = true;
    }

    return !string.IsNullOrWhiteSpace(resolvedChatTarget.ApiKey);
  }

  public string? Model
  {
    get
    {
      AiChatOptions aiChatOptions = OptionsOptionsMonitor.CurrentValue;
      bool fake = AllowFake && aiChatOptions.UseFakeUpstream;
      if (fake)
      {
        return string.IsNullOrWhiteSpace(aiChatOptions.Model) ? AiChatDefaults.DefaultModel : aiChatOptions.Model;
      }

      return HostChatTarget.From(aiChatOptions)?.Model;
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
      return ChatTargetOutboundAddress.IsBlockedException(exception)
        ? ChatTargetProblems.EndpointBlocked()
        : AgentChatProblems.UpstreamFailed();
    }

    if (clientLease.ChatClient is not { } chatClient)
    {
      return clientLease.ResolvedChatTarget.StorageSharedProblemDetails ?? AgentChatProblems.NotConfigured(
        clientLease.ResolvedChatTarget.NeedsReplacement
          ? AiByokCopy.ReplaceYourKey
          : AiByokCopy.MissingKeyDetail(clientLease.ResolvedChatTarget.AiByokMode, HostEnvironment.IsDevelopment()));
    }

    try
    {
      bool scoped = AnswerScope.Applies(clientLease.ResolvedChatTarget);
      if (scoped && AnswerScope.RejectsTurn(command))
      {
        return AgentChatProblems.SystemRoleNotAccepted();
      }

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

      if (scoped)
      {
        chatOptions.Instructions = AnswerScope.InstructionsFor(clientLease.ResolvedChatTarget, command.Instructions);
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
        return ToProblem(exception, clientLease.ResolvedChatTarget);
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

  public AiByokMode ResolvedAiByokMode => OpenTurnAsyncLocal.Value?.ResolvedChatTarget?.AiByokMode ?? AiByokMode.Allow;

  public string? ResolvedModel => OpenTurnAsyncLocal.Value?.ResolvedChatTarget?.Model;

  public SharedProblemDetails? StorageSharedProblemDetails => OpenTurnAsyncLocal.Value?.ResolvedChatTarget?.StorageSharedProblemDetails;

  public bool NeedsReplacement => OpenTurnAsyncLocal.Value?.ResolvedChatTarget?.NeedsReplacement == true;

  public string MissingKeyDetail(bool development) =>
    NeedsReplacement ? AiByokCopy.ReplaceYourKey : AiByokCopy.MissingKeyDetail(ResolvedAiByokMode, development);

  private async Task<ResolvedChatTarget> ResolveTargetAsync(CancellationToken cancellationToken)
  {
    await using AsyncServiceScope asyncServiceScope = ServiceScopeFactory.CreateAsyncScope();
    IChatTargetResolver? chatTargetResolver = asyncServiceScope.ServiceProvider.GetService<IChatTargetResolver>();
    if (chatTargetResolver is not null)
    {
      return await chatTargetResolver.ResolveAsync(cancellationToken).ConfigureAwait(false);
    }

    if (HostChatTarget.From(OptionsOptionsMonitor.CurrentValue) is { } hostChatTarget)
    {
      return ResolvedChatTarget.From(hostChatTarget, AiByokMode.Allow, ChatTargetOrigin.Host);
    }

    ISiteChatTarget siteChatTarget = asyncServiceScope.ServiceProvider.GetRequiredService<ISiteChatTarget>();
    ChatTarget? chatTarget = await siteChatTarget.ResolveAsync(cancellationToken).ConfigureAwait(false);
    return chatTarget is null
      ? ResolvedChatTarget.None(AiByokMode.Allow)
      : ResolvedChatTarget.From(chatTarget, AiByokMode.Allow, ChatTargetOrigin.Site);
  }

  private async Task<ClientLease> GetClientAsync(
    AiChatOptions aiChatOptions,
    CancellationToken cancellationToken)
  {
    if (AllowFake && aiChatOptions.UseFakeUpstream)
    {
      AiByokMode fakeAiByokMode = OpenTurnAsyncLocal.Value?.ResolvedChatTarget?.AiByokMode ?? AiByokMode.Allow;
      return new ClientLease(AiFakeChatClient, new ResolvedChatTarget(null, null, null, fakeAiByokMode, ChatTargetOrigin.Host));
    }

    ResolvedChatTarget resolvedChatTarget;
    if (OpenTurnAsyncLocal.Value is { Filled: true, ResolvedChatTarget: { } slotResolvedChatTarget })
    {
      resolvedChatTarget = slotResolvedChatTarget;
      OpenTurnAsyncLocal.Value = null;
    }
    else
    {
      resolvedChatTarget = await ResolveTargetAsync(cancellationToken).ConfigureAwait(false);
    }

    if (string.IsNullOrWhiteSpace(resolvedChatTarget.ApiKey))
    {
      return new ClientLease(null, resolvedChatTarget);
    }

    if (string.IsNullOrWhiteSpace(resolvedChatTarget.Endpoint)
      || string.IsNullOrWhiteSpace(resolvedChatTarget.Model))
    {
      throw new InvalidOperationException(
        "A resolved chat target with an API key must include Endpoint and Model.");
    }

    IChatClient chatClient = AiChatClientCache.Rent(
      resolvedChatTarget.ApiKey,
      resolvedChatTarget.Endpoint,
      resolvedChatTarget.Model,
      aiChatOptions.EnableSensitiveTelemetry,
      resolvedChatTarget.ChatTargetOrigin);
    return new ClientLease(chatClient, resolvedChatTarget);
  }

  private static SharedProblemDetails ToProblem(Exception exception, ResolvedChatTarget resolvedChatTarget)
  {
    if (ChatTargetOutboundAddress.IsBlockedException(exception))
    {
      return ChatTargetProblems.EndpointBlocked();
    }

    if (exception is not ClientResultException clientResultException)
    {
      return AgentChatProblems.UpstreamFailed();
    }

    string? body = clientResultException.GetRawResponse()?.Content.ToString();
    return AiUpstreamFailure.ToProblem
    (
      clientResultException.Status,
      body,
      resolvedChatTarget.ChatTargetOrigin,
      resolvedChatTarget.AiByokMode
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

  private readonly record struct ClientLease(IChatClient? ChatClient, ResolvedChatTarget ResolvedChatTarget);

  private sealed class KeySlot
  {
    public bool Filled { get; set; }

    public ResolvedChatTarget? ResolvedChatTarget { get; set; }
  }
}
