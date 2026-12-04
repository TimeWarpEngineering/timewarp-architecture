#region Purpose
// Proves GenAI spans, the sensitive-payload gate, and upstream error-body logging.
#endregion

#region Design
// The instrumented client is OpenAiXaiChatClientFactory.Instrument around a stub, so a completion
// never dials xAI. ActivityListener records spans for GenAiTelemetry.SourceName. CompleteAsync
// is built with a mutable options monitor and a factory that records the sensitive flag or throws
// ClientResultException. The response body is the only text the log may carry; an Authorization
// header value must stay out of the record and out of the client problem.
#endregion

namespace XaiChatTelemetry_;

using static TimeWarp.Architecture.Features.AgentChats.CompleteAgentChat;

internal class Instrument_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Instrument_Given_>();

  [Proves(typeof(OpenAiXaiChatClientFactory), nameof(OpenAiXaiChatClientFactory.Instrument))]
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
    using IChatClient chatClient = OpenAiXaiChatClientFactory.Instrument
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

  [Proves(typeof(OpenAiXaiChatClientFactory), nameof(OpenAiXaiChatClientFactory.Instrument))]
  public static async Task Omitted_Should_LeavePromptAndReplyOffTheSpan()
  {
    const string prompt = "SECRET-PROMPT-BETA";
    const string reply = "SECRET-REPLY-DELTA";
    List<Activity> stopped = [];
    using ActivityListener activityListener = Listen(stopped);
    using IChatClient chatClient = OpenAiXaiChatClientFactory.Instrument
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
    activity.Tags.ShouldContain(tag => tag.Key == "gen_ai.operation.name" && tag.Value == "chat");
    string tags = JoinTags(activity);
    tags.ShouldNotContain(prompt);
    tags.ShouldNotContain(reply);
  }

  private static ActivityListener Listen(List<Activity> stopped)
  {
    ActivityListener activityListener = new()
    {
      ShouldListenTo = source => source.Name == GenAiTelemetry.SourceName,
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

  [Proves(typeof(XaiChatClientCache), nameof(XaiChatClientCache.Rent))]
  public static async Task FlagChange_Should_BuildASeparateClient()
  {
    RecordingFactory recordingFactory = new();
    using XaiChatClientCache xaiChatClientCache = new(recordingFactory);

    IChatClient firstChatClient = xaiChatClientCache.Rent("xai-test-key", XaiChatDefaults.DefaultEndpoint, XaiChatDefaults.DefaultModel, false);
    IChatClient againChatClient = xaiChatClientCache.Rent("xai-test-key", XaiChatDefaults.DefaultEndpoint, XaiChatDefaults.DefaultModel, false);
    xaiChatClientCache.Release(againChatClient);
    IChatClient sensitiveChatClient = xaiChatClientCache.Rent("xai-test-key", XaiChatDefaults.DefaultEndpoint, XaiChatDefaults.DefaultModel, true);

    ReferenceEquals(firstChatClient, againChatClient).ShouldBeTrue();
    ReferenceEquals(firstChatClient, sensitiveChatClient).ShouldBeFalse();
    recordingFactory.Flags.ShouldBe([false, true]);
    await Task.CompletedTask;
  }
}

internal class CompleteAsync_Given_
{
  private const string Sentinel = "Bearer SENTINEL-KEY-SHOULD-NOT-LOG";
  private const string ErrorBody = """{"code":"invalid-argument","error":"Incorrect API key provided."}""";

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<CompleteAsync_Given_>();

  [Proves(typeof(XaiChatUpstream), nameof(XaiChatUpstream.CompleteAsync))]
  public static async Task ClientResult_Should_LogStatusAndBodyAndReturnUpstreamFailed()
  {
    ClientResultException clientResultException = new
    (
      "Status: 400 (Bad Request)",
      new ScriptedPipelineResponse(400, "Bad Request", ErrorBody, Sentinel),
      innerException: null
    );
    FakeLogger<XaiChatUpstream> fakeLogger = new();
    using XaiChatUpstream xaiChatUpstream = CreateUpstream(fakeLogger, new ThrowingFactory(clientResultException), enableSensitiveTelemetry: false);

    OneOf<Response, SharedProblemDetails> result = await xaiChatUpstream.CompleteAsync(UserTurn(), CancellationToken.None);

    result.IsT1.ShouldBeTrue();
    SharedProblemDetails sharedProblemDetails = result.AsT1;
    sharedProblemDetails.Status.ShouldBe(502);
    sharedProblemDetails.Title.ShouldBe("Model request failed");
    string detail = sharedProblemDetails.Detail.ShouldNotBeNull();
    detail.ShouldBe("The model request failed.");
    detail.ShouldNotContain("Incorrect API key");
    detail.ShouldNotContain(Sentinel);
    FakeLogRecord fakeLogRecord = fakeLogger.Collector.LatestRecord;
    fakeLogRecord.Level.ShouldBe(LogLevel.Error);
    IReadOnlyList<KeyValuePair<string, string?>> state = fakeLogRecord.StructuredState.ShouldNotBeNull();
    state.ShouldContain(pair => pair.Key == "Status" && pair.Value == "400");
    state.ShouldContain(pair => pair.Key == "ResponseBody" && pair.Value == ErrorBody);
    AssertNoSentinel(fakeLogRecord, state);
  }

  [Proves(typeof(XaiChatUpstream), nameof(XaiChatUpstream.CompleteAsync))]
  public static async Task ClientResult_Should_NormalizeAndCapTheBody()
  {
    string noisy = "  alpha\n\nbeta   " + new string('x', 600);
    ClientResultException clientResultException = new
    (
      "Status: 400 (Bad Request)",
      new ScriptedPipelineResponse(400, "Bad Request", noisy, Sentinel),
      innerException: null
    );
    FakeLogger<XaiChatUpstream> fakeLogger = new();
    using XaiChatUpstream xaiChatUpstream = CreateUpstream(fakeLogger, new ThrowingFactory(clientResultException), enableSensitiveTelemetry: false);

    OneOf<Response, SharedProblemDetails> result = await xaiChatUpstream.CompleteAsync(UserTurn(), CancellationToken.None);

    result.IsT1.ShouldBeTrue();
    result.AsT1.Detail.ShouldBe("The model request failed.");
    FakeLogRecord fakeLogRecord = fakeLogger.Collector.LatestRecord;
    IReadOnlyList<KeyValuePair<string, string?>> state = fakeLogRecord.StructuredState.ShouldNotBeNull();
    string? body = state.Single(pair => pair.Key == "ResponseBody").Value;
    body.ShouldNotBeNull();
    body.Length.ShouldBe(512);
    body.ShouldStartWith("alpha beta ");
    body.ShouldNotContain("\n");
    body.ShouldNotContain("  ");
    body[^1].ShouldBe('x');
    AssertNoSentinel(fakeLogRecord, state);
  }

  [Proves(typeof(XaiChatUpstream), nameof(XaiChatUpstream.CompleteAsync))]
  public static async Task OptionChange_Should_RentWithTheNewFlag()
  {
    RecordingFactory recordingFactory = new();
    MutableMonitor mutableMonitor = new()
    {
      CurrentValue = new XaiChatOptions
      {
        ApiKey = "xai-test-key",
        EnableSensitiveTelemetry = false
      }
    };
    FakeLogger<XaiChatUpstream> fakeLogger = new();
    using XaiChatUpstream xaiChatUpstream = CreateUpstream(fakeLogger, recordingFactory, mutableMonitor);

    OneOf<Response, SharedProblemDetails> first = await xaiChatUpstream.CompleteAsync(UserTurn(), CancellationToken.None);
    mutableMonitor.CurrentValue.EnableSensitiveTelemetry = true;
    OneOf<Response, SharedProblemDetails> second = await xaiChatUpstream.CompleteAsync(UserTurn(), CancellationToken.None);

    first.IsT0.ShouldBeTrue();
    second.IsT0.ShouldBeTrue();
    recordingFactory.Flags.ShouldBe([false, true]);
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

  private static XaiChatUpstream CreateUpstream(
    FakeLogger<XaiChatUpstream> fakeLogger,
    IXaiChatClientFactory xaiChatClientFactory,
    bool enableSensitiveTelemetry)
  {
    MutableMonitor mutableMonitor = new()
    {
      CurrentValue = new XaiChatOptions
      {
        ApiKey = "xai-test-key",
        EnableSensitiveTelemetry = enableSensitiveTelemetry
      }
    };
    return CreateUpstream(fakeLogger, xaiChatClientFactory, mutableMonitor);
  }

  private static XaiChatUpstream CreateUpstream(
    FakeLogger<XaiChatUpstream> fakeLogger,
    IXaiChatClientFactory xaiChatClientFactory,
    MutableMonitor mutableMonitor)
  {
    ServiceCollection serviceCollection = new();
    serviceCollection.AddSingleton<IXaiApiKeyResolver>(new FixedResolver("xai-test-key"));
    ServiceProvider serviceProvider = serviceCollection.BuildServiceProvider();
    return new XaiChatUpstream
    (
      mutableMonitor,
      new XaiChatUpstream_.XaiChatUpstreamFixture.NamedEnvironment("Production"),
      serviceProvider.GetRequiredService<IServiceScopeFactory>(),
      xaiChatClientFactory,
      fakeLogger
    );
  }

  private static Command UserTurn() => new()
  {
    Messages = [new Turn { Role = "user", Text = "What is on this page?" }]
  };

  private sealed class MutableMonitor : IOptionsMonitor<XaiChatOptions>
  {
    public required XaiChatOptions CurrentValue { get; set; }

    public XaiChatOptions Get(string? name) => CurrentValue;

    public IDisposable OnChange(Action<XaiChatOptions, string?> listener) => new Noop();

    private sealed class Noop : IDisposable
    {
      public void Dispose()
      {
      }
    }
  }

  private sealed class FixedResolver : IXaiApiKeyResolver
  {
    private readonly string ApiKey;

    public FixedResolver(string apiKey) => ApiKey = apiKey;

    public Task<ResolvedXaiApiKey> ResolveAsync(CancellationToken cancellationToken) =>
      Task.FromResult(new ResolvedXaiApiKey(ApiKey, XaiByokMode.Allow, XaiApiKeyOrigin.Host));
  }

  private sealed class ThrowingFactory : IXaiChatClientFactory
  {
    private readonly ClientResultException ClientResultException;

    public ThrowingFactory(ClientResultException clientResultException) => ClientResultException = clientResultException;

    public IChatClient Create(string apiKey, string endpoint, string model, bool enableSensitiveTelemetry)
    {
      _ = apiKey;
      _ = endpoint;
      _ = model;
      _ = enableSensitiveTelemetry;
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
    new XaiChatOptions().EnableSensitiveTelemetry.ShouldBeFalse();
    Bind("appsettings.json").EnableSensitiveTelemetry.ShouldBeFalse();
    Bind("appsettings.Production.json").EnableSensitiveTelemetry.ShouldBeFalse();
    Bind("appsettings.Development.json").EnableSensitiveTelemetry.ShouldBeTrue();
    await Task.CompletedTask;
  }

  private static XaiChatOptions Bind(string fileName)
  {
    string directory = ProjectContentRoot.Resolve(typeof(XaiChatRegistration).Assembly);
    IConfiguration configuration = new ConfigurationBuilder()
      .AddJsonFile(Path.Combine(directory, fileName))
      .Build();
    XaiChatOptions xaiChatOptions = new();
    configuration.GetSection(XaiChatOptions.SectionName).Bind(xaiChatOptions);
    return xaiChatOptions;
  }
}
