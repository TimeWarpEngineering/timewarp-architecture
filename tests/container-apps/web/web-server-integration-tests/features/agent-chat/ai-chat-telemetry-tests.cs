#region Purpose
// Proves GenAI spans, the sensitive-payload gate, upstream error-body logging, and the problem Ask shows for a provider refusal.
#endregion

#region Design
// The instrumented client is OpenAiChatClientFactory.Instrument around a stub, so a completion
// never dials the provider. ActivityListener records spans for GenAiTelemetry.SourceName. CompleteAsync
// is built with a mutable options monitor and a factory that records the sensitive flag or throws
// ClientResultException. The response body is the only text the log may carry; an Authorization
// header value must stay out of the record and out of the client problem.
// Task 581: the resolver is scripted with an origin and a BYOK mode, so each refusal (credits or
// spending limit, rejected key, rate limit, anything else) is checked for the wording the person
// sees with their own key and with the site's. The credits body is the real xAI shape, including a
// team id, which must not reach the detail. ai-upstream-failure-tests.cs pins the classifier alone.
#endregion

namespace AiChatTelemetry_;

using static TimeWarp.Architecture.Features.AgentChats.CompleteAgentChat;

internal class Instrument_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Instrument_Given_>();

  [Proves(typeof(OpenAiChatClientFactory), nameof(OpenAiChatClientFactory.Instrument))]
  public static async Task Sensitive_Should_RecordPromptReplyAndTokenUsage()
  {
    const string prompt = "SECRET-PROMPT-ALPHA";
    const string reply = "SECRET-REPLY-GAMMA";
    List<Activity> stopped = [];
    using ActivityListener activityListener = Listen(stopped);
    using MetricCollector<int> tokensMetricCollector = new
    (
      meterScope: null,
      meterName: GenAiTelemetry.MeterName,
      instrumentName: "gen_ai.client.token.usage"
    );
    using IChatClient chatClient = OpenAiChatClientFactory.Instrument
    (
      new ScriptedChatClient(reply),
      NullLoggerFactory.Instance,
      enableSensitiveTelemetry: true
    );

    ChatResponse chatResponse = await chatClient.GetResponseAsync
    (
      [new ChatMessage(ChatRole.User, prompt)],
      new ChatOptions { ModelId = "grok-4.7" }
    );

    chatResponse.Text.ShouldBe(reply);
    stopped.Count.ShouldBe(1);
    Activity activity = stopped[0];
    activity.Source.Name.ShouldBe(GenAiTelemetry.SourceName);
    string tags = JoinTags(activity);
    tags.ShouldContain(prompt);
    tags.ShouldContain(reply);
    tokensMetricCollector.GetMeasurementSnapshot().Count.ShouldBeGreaterThan(0);
  }

  [Proves(typeof(OpenAiChatClientFactory), nameof(OpenAiChatClientFactory.Instrument))]
  public static async Task Omitted_Should_LeavePromptAndReplyOffTheSpan()
  {
    const string prompt = "SECRET-PROMPT-BETA";
    const string reply = "SECRET-REPLY-DELTA";
    List<Activity> stopped = [];
    using ActivityListener activityListener = Listen(stopped);
    using IChatClient chatClient = OpenAiChatClientFactory.Instrument
    (
      new ScriptedChatClient(reply),
      NullLoggerFactory.Instance,
      enableSensitiveTelemetry: false
    );

    await chatClient.GetResponseAsync
    (
      [new ChatMessage(ChatRole.User, prompt)],
      new ChatOptions { ModelId = "grok-4.7" }
    );

    stopped.Count.ShouldBe(1);
    Activity activity = stopped[0];
    activity.Source.Name.ShouldBe(GenAiTelemetry.SourceName);
    activity.Tags.ShouldContain(tagKeyValuePair => tagKeyValuePair.Key == "gen_ai.operation.name" && tagKeyValuePair.Value == "chat");
    string tags = JoinTags(activity);
    tags.ShouldNotContain(prompt);
    tags.ShouldNotContain(reply);
  }

  private static ActivityListener Listen(List<Activity> stopped)
  {
    ActivityListener activityListener = new()
    {
      ShouldListenTo = activitySource => activitySource.Name == GenAiTelemetry.SourceName,
      Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded,
      ActivityStopped = activity => stopped.Add(activity)
    };
    ActivitySource.AddActivityListener(activityListener);
    return activityListener;
  }

  private static string JoinTags(Activity activity)
  {
    StringBuilder stringBuilder = new();
    foreach (KeyValuePair<string, string?> tagKeyValuePair in activity.Tags)
    {
      stringBuilder.Append(tagKeyValuePair.Key);
      stringBuilder.Append('=');
      stringBuilder.Append(tagKeyValuePair.Value);
      stringBuilder.Append('\n');
    }

    return stringBuilder.ToString();
  }
}

internal class Rent_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Rent_Given_>();

  [Proves(typeof(AiChatClientCache), nameof(AiChatClientCache.Rent))]
  public static async Task FlagChange_Should_BuildASeparateClient()
  {
    RecordingFactory recordingFactory = new();
    using AiChatClientCache aiChatClientCache = new(recordingFactory);

    IChatClient firstChatClient = aiChatClientCache.Rent("xai-test-key", AiChatDefaults.DefaultEndpoint, AiChatDefaults.DefaultModel, false, ChatTargetOrigin.Host);
    IChatClient againChatClient = aiChatClientCache.Rent("xai-test-key", AiChatDefaults.DefaultEndpoint, AiChatDefaults.DefaultModel, false, ChatTargetOrigin.Host);
    aiChatClientCache.Release(againChatClient);
    IChatClient sensitiveChatClient = aiChatClientCache.Rent("xai-test-key", AiChatDefaults.DefaultEndpoint, AiChatDefaults.DefaultModel, true, ChatTargetOrigin.Host);

    ReferenceEquals(firstChatClient, againChatClient).ShouldBeTrue();
    ReferenceEquals(firstChatClient, sensitiveChatClient).ShouldBeFalse();
    recordingFactory.Flags.ShouldBe([false, true]);
    await Task.CompletedTask;
  }
}

internal class CompleteAsync_Given_
{
  private const string Sentinel = "Bearer SENTINEL-KEY-SHOULD-NOT-LOG";
  private const string ErrorBody = """{"code":"invalid-argument","error":"Unsupported argument: temperature."}""";
  private const string TeamId = "0b6c7e9a-1111-2222-3333-444455556666";
  private const string CreditsBody =
    """{"code":"permission-denied","error":"Your team 0b6c7e9a-1111-2222-3333-444455556666 has either used all available credits or reached its monthly spending limit. To continue making API requests, please purchase more credits or raise your spending limit."}""";

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<CompleteAsync_Given_>();

  [Proves(typeof(AiChatUpstream), nameof(AiChatUpstream.CompleteAsync))]
  public static async Task ClientResult_Should_LogStatusAndBodyAndReturnUpstreamFailed()
  {
    ClientResultException clientResultException = new
    (
      "Status: 400 (Bad Request)",
      new ScriptedPipelineResponse(400, "Bad Request", ErrorBody, Sentinel),
      innerException: null
    );
    FakeLogger<AiChatUpstream> fakeLogger = new();
    using AiChatUpstream aiChatUpstream = CreateUpstream(fakeLogger, new ThrowingFactory(clientResultException), enableSensitiveTelemetry: false);

    OneOf<Response, SharedProblemDetails> result = await aiChatUpstream.CompleteAsync(UserTurn(), CancellationToken.None);

    result.IsT1.ShouldBeTrue();
    SharedProblemDetails sharedProblemDetails = result.AsT1;
    sharedProblemDetails.Status.ShouldBe(502);
    sharedProblemDetails.Title.ShouldBe("Model request failed");
    string detail = sharedProblemDetails.Detail.ShouldNotBeNull();
    detail.ShouldBe("The model request failed.");
    detail.ShouldNotContain("Unsupported argument");
    detail.ShouldNotContain(Sentinel);
    FakeLogRecord fakeLogRecord = fakeLogger.Collector.LatestRecord;
    fakeLogRecord.Level.ShouldBe(LogLevel.Error);
    IReadOnlyList<KeyValuePair<string, string?>> state = fakeLogRecord.StructuredState.ShouldNotBeNull();
    state.ShouldContain(keyValuePair => keyValuePair.Key == "Status" && keyValuePair.Value == "400");
    state.ShouldContain(keyValuePair => keyValuePair.Key == "ResponseBody" && keyValuePair.Value == ErrorBody);
    AssertNoSentinel(fakeLogRecord, state);
  }

  [Proves(typeof(AiChatUpstream), nameof(AiChatUpstream.CompleteAsync))]
  public static async Task ClientResult_Should_NormalizeAndCapTheBody()
  {
    string noisy = "  alpha\n\nbeta   " + new string('x', 600);
    ClientResultException clientResultException = new
    (
      "Status: 400 (Bad Request)",
      new ScriptedPipelineResponse(400, "Bad Request", noisy, Sentinel),
      innerException: null
    );
    FakeLogger<AiChatUpstream> fakeLogger = new();
    using AiChatUpstream aiChatUpstream = CreateUpstream(fakeLogger, new ThrowingFactory(clientResultException), enableSensitiveTelemetry: false);

    OneOf<Response, SharedProblemDetails> result = await aiChatUpstream.CompleteAsync(UserTurn(), CancellationToken.None);

    result.IsT1.ShouldBeTrue();
    result.AsT1.Detail.ShouldBe("The model request failed.");
    FakeLogRecord fakeLogRecord = fakeLogger.Collector.LatestRecord;
    IReadOnlyList<KeyValuePair<string, string?>> state = fakeLogRecord.StructuredState.ShouldNotBeNull();
    string? body = state.Single(keyValuePair => keyValuePair.Key == "ResponseBody").Value;
    body.ShouldNotBeNull();
    body.Length.ShouldBe(512);
    body.ShouldStartWith("alpha beta ");
    body.ShouldNotContain("\n");
    body.ShouldNotContain("  ");
    body[^1].ShouldBe('x');
    AssertNoSentinel(fakeLogRecord, state);
  }

  [Proves(typeof(AiChatUpstream), nameof(AiChatUpstream.CompleteAsync))]
  public static async Task OptionChange_Should_RentWithTheNewFlag()
  {
    RecordingFactory recordingFactory = new();
    MutableMonitor mutableMonitor = new()
    {
      CurrentValue = AiChatUpstream_.AiChatUpstreamFixture.CompleteHostOptions()
    };
    FakeLogger<AiChatUpstream> fakeLogger = new();
    using AiChatUpstream aiChatUpstream = CreateUpstream(fakeLogger, recordingFactory, mutableMonitor);

    OneOf<Response, SharedProblemDetails> first = await aiChatUpstream.CompleteAsync(UserTurn(), CancellationToken.None);
    mutableMonitor.CurrentValue.EnableSensitiveTelemetry = true;
    OneOf<Response, SharedProblemDetails> second = await aiChatUpstream.CompleteAsync(UserTurn(), CancellationToken.None);

    first.IsT0.ShouldBeTrue();
    second.IsT0.ShouldBeTrue();
    recordingFactory.Flags.ShouldBe([false, true]);
  }

  [Proves(typeof(AiChatUpstream), nameof(AiChatUpstream.CompleteAsync))]
  [Input(ChatTargetOrigin.Site, AiByokMode.Allow)]
  [Input(ChatTargetOrigin.Site, AiByokMode.Off)]
  [Input(ChatTargetOrigin.Host, AiByokMode.Allow)]
  [Input(ChatTargetOrigin.Host, AiByokMode.Off)]
  public static async Task SiteKeyCredits_Should_NameTheSiteNotTheTeam(ChatTargetOrigin chatTargetOrigin, AiByokMode aiByokMode)
  {
    FakeLogger<AiChatUpstream> fakeLogger = new();

    SharedProblemDetails sharedProblemDetails = await FailAsync(fakeLogger, 403, CreditsBody, chatTargetOrigin, aiByokMode);

    sharedProblemDetails.Status.ShouldBe(502);
    sharedProblemDetails.Title.ShouldBe("AI credits exhausted");
    string detail = sharedProblemDetails.Detail.ShouldNotBeNull();
    detail.ShouldContain("The site's AI service has run out of credits or reached its spending limit.");
    detail.ShouldContain("site administrator");
    detail.ShouldNotContain("team", Case.Insensitive);
    detail.ShouldNotContain("Your ", Case.Sensitive);
    detail.ShouldNotContain(TeamId);
    if (aiByokMode == AiByokMode.Allow)
    {
      detail.ShouldContain(AiByokCopy.OwnKeyHint);
    }
    else
    {
      detail.ShouldNotContain("Profile");
    }

    IReadOnlyList<KeyValuePair<string, string?>> state = fakeLogger.Collector.LatestRecord.StructuredState.ShouldNotBeNull();
    state.ShouldContain(keyValuePair => keyValuePair.Key == "Status" && keyValuePair.Value == "403");
    state.ShouldContain(keyValuePair => keyValuePair.Key == "ResponseBody" && keyValuePair.Value == CreditsBody);
  }

  [Proves(typeof(AiChatUpstream), nameof(AiChatUpstream.CompleteAsync))]
  public static async Task UserKeyCredits_Should_SpeakToTheUser()
  {
    SharedProblemDetails sharedProblemDetails = await FailAsync(new FakeLogger<AiChatUpstream>(), 403, CreditsBody, ChatTargetOrigin.User, AiByokMode.Allow);

    sharedProblemDetails.Status.ShouldBe(502);
    sharedProblemDetails.Title.ShouldBe("AI credits exhausted");
    string detail = sharedProblemDetails.Detail.ShouldNotBeNull();
    detail.ShouldStartWith("Your provider account has used its available credits or reached its spending limit.");
    detail.ShouldContain("update the chat target on Profile");
    detail.ShouldNotContain(TeamId);
    detail.ShouldNotContain("site administrator");
  }

  [Proves(typeof(AiChatUpstream), nameof(AiChatUpstream.CompleteAsync))]
  [Input(ChatTargetOrigin.User, AiByokMode.Allow)]
  [Input(ChatTargetOrigin.Site, AiByokMode.Allow)]
  [Input(ChatTargetOrigin.Host, AiByokMode.Off)]
  public static async Task Unauthorized_Should_SayWhoseKeyWasRejected(ChatTargetOrigin chatTargetOrigin, AiByokMode aiByokMode)
  {
    const string body = """{"code":"unauthenticated","error":"Incorrect API key provided: xai-test-key."}""";

    SharedProblemDetails sharedProblemDetails = await FailAsync(new FakeLogger<AiChatUpstream>(), 401, body, chatTargetOrigin, aiByokMode);

    sharedProblemDetails.Status.ShouldBe(502);
    sharedProblemDetails.Title.ShouldBe("AI key rejected");
    string detail = sharedProblemDetails.Detail.ShouldNotBeNull();
    detail.ShouldNotContain("xai-test-key");
    if (chatTargetOrigin == ChatTargetOrigin.User)
    {
      detail.ShouldBe("The provider rejected the API key on your chat target. Check or update it on Profile.");
      return;
    }

    detail.ShouldStartWith("The provider rejected the site chat target's API key. Ask a site administrator to check it.");
    detail.Contains(AiByokCopy.OwnKeyHint, StringComparison.Ordinal).ShouldBe(aiByokMode == AiByokMode.Allow);
  }

  [Proves(typeof(AiChatUpstream), nameof(AiChatUpstream.CompleteAsync))]
  [Input(ChatTargetOrigin.User)]
  [Input(ChatTargetOrigin.Site)]
  public static async Task RateLimited_Should_Return429WithTryAgain(ChatTargetOrigin chatTargetOrigin)
  {
    const string body = """{"code":"resource-exhausted","error":"Too many requests."}""";

    SharedProblemDetails sharedProblemDetails = await FailAsync(new FakeLogger<AiChatUpstream>(), 429, body, chatTargetOrigin, AiByokMode.Allow);

    sharedProblemDetails.Status.ShouldBe(429);
    sharedProblemDetails.Title.ShouldBe("AI rate limited");
    sharedProblemDetails.Detail.ShouldBe
    (
      chatTargetOrigin == ChatTargetOrigin.User
        ? "The provider is rate-limiting the API key you set. Wait a moment and try again."
        : "The site's AI service is rate-limited right now. Wait a moment and try again."
    );
  }

  [Proves(typeof(AiChatUpstream), nameof(AiChatUpstream.CompleteAsync))]
  public static async Task ServerErrorHtml_Should_ReturnTheGenericProblemWithoutTheKey()
  {
    const string body = "<html><body>500 Internal Server Error at https://internal.x.ai/v1 key=xai-test-key</body></html>";
    FakeLogger<AiChatUpstream> fakeLogger = new();

    SharedProblemDetails sharedProblemDetails = await FailAsync(fakeLogger, 500, body, ChatTargetOrigin.User, AiByokMode.Allow);

    sharedProblemDetails.Status.ShouldBe(502);
    sharedProblemDetails.Title.ShouldBe("Model request failed");
    string detail = sharedProblemDetails.Detail.ShouldNotBeNull();
    detail.ShouldBe("The model request failed.");
    detail.ShouldNotContain("xai-test-key");
    detail.ShouldNotContain("html");
    IReadOnlyList<KeyValuePair<string, string?>> state = fakeLogger.Collector.LatestRecord.StructuredState.ShouldNotBeNull();
    state.ShouldContain(keyValuePair => keyValuePair.Key == "Status" && keyValuePair.Value == "500");
  }

  private static async Task<SharedProblemDetails> FailAsync
  (
    FakeLogger<AiChatUpstream> fakeLogger,
    int status,
    string body,
    ChatTargetOrigin chatTargetOrigin,
    AiByokMode aiByokMode
  )
  {
    ClientResultException clientResultException = new
    (
      $"Status: {status}",
      new ScriptedPipelineResponse(status, "Refused", body, Sentinel),
      innerException: null
    );
    MutableMonitor mutableMonitor = new()
    {
      CurrentValue = AiChatUpstream_.AiChatUpstreamFixture.CompleteHostOptions()
    };
    using AiChatUpstream aiChatUpstream = CreateUpstream
    (
      fakeLogger,
      new ThrowingFactory(clientResultException),
      mutableMonitor,
      new FixedResolver("xai-test-key", aiByokMode, chatTargetOrigin)
    );

    OneOf<Response, SharedProblemDetails> result = await aiChatUpstream.CompleteAsync(UserTurn(), CancellationToken.None);

    result.IsT1.ShouldBeTrue();
    return result.AsT1;
  }

  private static void AssertNoSentinel(FakeLogRecord fakeLogRecord, IReadOnlyList<KeyValuePair<string, string?>> state)
  {
    fakeLogRecord.Message.ShouldNotContain(Sentinel);
    (fakeLogRecord.Exception?.ToString() ?? "").ShouldNotContain(Sentinel);
    foreach (KeyValuePair<string, string?> keyValuePair in state)
    {
      (keyValuePair.Value ?? "").ShouldNotContain(Sentinel);
    }
  }

  private static AiChatUpstream CreateUpstream(
    FakeLogger<AiChatUpstream> fakeLogger,
    IAiChatClientFactory aiChatClientFactory,
    bool enableSensitiveTelemetry)
  {
    MutableMonitor mutableMonitor = new()
    {
      CurrentValue = AiChatUpstream_.AiChatUpstreamFixture.CompleteHostOptions(enableSensitiveTelemetry)
    };
    return CreateUpstream(fakeLogger, aiChatClientFactory, mutableMonitor);
  }

  private static AiChatUpstream CreateUpstream(
    FakeLogger<AiChatUpstream> fakeLogger,
    IAiChatClientFactory aiChatClientFactory,
    MutableMonitor mutableMonitor) =>
    CreateUpstream(fakeLogger, aiChatClientFactory, mutableMonitor, new FixedResolver("xai-test-key", AiByokMode.Allow, ChatTargetOrigin.Host));

  private static AiChatUpstream CreateUpstream(
    FakeLogger<AiChatUpstream> fakeLogger,
    IAiChatClientFactory aiChatClientFactory,
    MutableMonitor mutableMonitor,
    FixedResolver fixedResolver)
  {
    ServiceCollection serviceCollection = new();
    serviceCollection.AddSingleton<IChatTargetResolver>(fixedResolver);
    ServiceProvider serviceProvider = serviceCollection.BuildServiceProvider();
    return new AiChatUpstream
    (
      mutableMonitor,
      new AiChatUpstream_.AiChatUpstreamFixture.NamedEnvironment("Production"),
      serviceProvider.GetRequiredService<IServiceScopeFactory>(),
      aiChatClientFactory,
      fakeLogger
    );
  }

  private static Command UserTurn() => new()
  {
    Messages = [new Turn { Role = "user", Text = "What is on this page?" }]
  };

  private sealed class MutableMonitor : IOptionsMonitor<AiChatOptions>
  {
    public required AiChatOptions CurrentValue { get; set; }

    public AiChatOptions Get(string? name) => CurrentValue;

    public IDisposable OnChange(Action<AiChatOptions, string?> listener) => new Noop();

    private sealed class Noop : IDisposable
    {
      public void Dispose()
      {
      }
    }
  }

  private sealed class FixedResolver : IChatTargetResolver
  {
    private readonly ResolvedChatTarget ResolvedChatTarget;

    public FixedResolver(string apiKey, AiByokMode aiByokMode, ChatTargetOrigin chatTargetOrigin) =>
      ResolvedChatTarget = new ResolvedChatTarget(AiChatDefaults.DefaultEndpoint, AiChatDefaults.DefaultModel, apiKey, aiByokMode, chatTargetOrigin);

    public Task<ResolvedChatTarget> ResolveAsync(CancellationToken cancellationToken) =>
      Task.FromResult(ResolvedChatTarget);
  }

  private sealed class ThrowingFactory : IAiChatClientFactory
  {
    private readonly ClientResultException ClientResultException;

    public ThrowingFactory(ClientResultException clientResultException) => ClientResultException = clientResultException;

    public IChatClient Create(string apiKey, string endpoint, string model, bool enableSensitiveTelemetry, ChatTargetOrigin chatTargetOrigin)
    {
      _ = (apiKey, endpoint, model, enableSensitiveTelemetry, chatTargetOrigin);
      return new ThrowingChatClient(ClientResultException);
    }
  }
}

internal class DevelopmentSettings_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<DevelopmentSettings_Given_>();

  public static async Task EnableSensitiveTelemetry_Should_DefaultOffAndBeOnInDevelopmentOnly()
  {
    new AiChatOptions().EnableSensitiveTelemetry.ShouldBeFalse();
    Bind("appsettings.json").EnableSensitiveTelemetry.ShouldBeFalse();
    Bind("appsettings.Production.json").EnableSensitiveTelemetry.ShouldBeFalse();
    Bind("appsettings.Development.json").EnableSensitiveTelemetry.ShouldBeTrue();
    await Task.CompletedTask;
  }

  private static AiChatOptions Bind(string fileName)
  {
    string directory = ProjectContentRoot.Resolve(typeof(AiChatRegistration).Assembly);
    IConfiguration configuration = new ConfigurationBuilder()
      .AddJsonFile(Path.Combine(directory, fileName))
      .Build();
    AiChatOptions aiChatOptions = new();
    configuration.GetSection(AiChatOptions.SectionName).Bind(aiChatOptions);
    return aiChatOptions;
  }
}
