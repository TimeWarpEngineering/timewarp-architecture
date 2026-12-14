#region Purpose
// The SSRF-safe outbound handler refuses redirects and blocked addresses, and Host origin skips that transport.
#endregion

#region Design
// ConnectAsync is invoked with literal IPs so DNS is not required. The blocked exception must be the
// fixed sentence and must not contain the address. CreateClientOptions is the factory seam tests can
// inspect without dialing a provider. The registration test applies the same ConfigureHttpClientDefaults
// AddServiceDefaults uses, then walks the named client's handler chain. A control client proves the
// defaults applied, so a missing resilience handler on the outbound client is the registration's doing.
// The preset-header tests point the named client at a recording handler and run one real
// OpenAIClient chat completion, so the header is checked on the wire the SDK writes.
#endregion

namespace ChatTargetOutbound_;

internal class ChatTargetOutbound_Given_
{
  private const string ResilienceHandlerTypeName = "Microsoft.Extensions.Http.Resilience.ResilienceHandler";

  private const string ServiceDiscoveryHandlerTypeName = "Microsoft.Extensions.ServiceDiscovery.Http.ResolvingHttpDelegatingHandler";

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<ChatTargetOutbound_Given_>();

  public static Task Handler_Disables_Redirects()
  {
    SocketsHttpHandler socketsHttpHandler = ChatTargetOutbound.CreateHandler();
    socketsHttpHandler.AllowAutoRedirect.ShouldBeFalse();
    socketsHttpHandler.UseProxy.ShouldBeFalse();
    socketsHttpHandler.ConnectCallback.ShouldNotBeNull();
    return Task.CompletedTask;
  }

  [Input("127.0.0.1")]
  [Input("10.1.2.3")]
  [Input("172.16.0.9")]
  [Input("192.168.0.2")]
  [Input("169.254.169.254")]
  [Input("100.64.1.1")]
  [Input("0.0.0.0")]
  [Input("::1")]
  [Input("::ffff:127.0.0.1")]
  [Input("::ffff:169.254.169.254")]
  [Input("64:ff9b::a9fe:a9fe")]
  [Input("240.0.0.1")]
  public static async Task Connect_Refuses_Blocked_Addresses_Without_Echoing_Them(string address)
  {
    ChatTargetOutboundBlockedException chatTargetOutboundBlockedException =
      await Should.ThrowAsync<ChatTargetOutboundBlockedException>(
        async () => _ = await ChatTargetOutbound.ConnectAsync(new DnsEndPoint(address, 443), CancellationToken.None));

    chatTargetOutboundBlockedException.Message.ShouldBe(ChatTargetOutboundAddress.BlockedMessage);
    chatTargetOutboundBlockedException.Message.ShouldNotContain(address);
    chatTargetOutboundBlockedException.ToString().ShouldNotContain(address);
  }

  public static async Task Host_Origin_Does_Not_Install_The_Ssrf_Transport()
  {
    await using ServiceProvider serviceProvider = OutboundServices();
    IHttpClientFactory httpClientFactory = serviceProvider.GetRequiredService<IHttpClientFactory>();

    OpenAI.OpenAIClientOptions hostOpenAIClientOptions = OpenAiChatClientFactory.CreateClientOptions(
      "http://127.0.0.1:11434/v1",
      ChatTargetOrigin.Host,
      httpClientFactory);

    hostOpenAIClientOptions.Transport.ShouldBeNull();
  }

  [Input(ChatTargetOrigin.Site)]
  [Input(ChatTargetOrigin.User)]
  public static async Task Ui_Origin_Installs_The_Ssrf_Transport(ChatTargetOrigin chatTargetOrigin)
  {
    await using ServiceProvider serviceProvider = OutboundServices();
    IHttpClientFactory httpClientFactory = serviceProvider.GetRequiredService<IHttpClientFactory>();

    OpenAI.OpenAIClientOptions openAIClientOptions = OpenAiChatClientFactory.CreateClientOptions(
      "https://api.x.ai/v1",
      chatTargetOrigin,
      httpClientFactory);

    openAIClientOptions.Transport.ShouldBeOfType<System.ClientModel.Primitives.HttpClientPipelineTransport>();
  }

  public static async Task Registration_Drops_Host_Resilience_And_Service_Discovery_Handlers()
  {
    const string controlHttpClientName = "control";
    IConfiguration configuration = new ConfigurationBuilder().Build();
    ServiceCollection serviceCollection = new();
    serviceCollection.AddSingleton(configuration);
    serviceCollection.AddServiceDiscovery();
    serviceCollection.ConfigureHttpClientDefaults(static httpClientBuilder =>
    {
      httpClientBuilder.AddStandardResilienceHandler();
      httpClientBuilder.AddServiceDiscovery();
    });
    AiChatRegistration.ConfigureServices(serviceCollection, configuration);
    serviceCollection.AddHttpClient(controlHttpClientName);
    await using ServiceProvider serviceProvider = serviceCollection.BuildServiceProvider();
    IHttpMessageHandlerFactory httpMessageHandlerFactory = serviceProvider.GetRequiredService<IHttpMessageHandlerFactory>();

    List<string> controlHandlerTypeNames = HandlerTypeNames(httpMessageHandlerFactory.CreateHandler(controlHttpClientName));
    List<string> outboundHandlerTypeNames = HandlerTypeNames(httpMessageHandlerFactory.CreateHandler(ChatTargetOutbound.HttpClientName));

    controlHandlerTypeNames.ShouldContain(ResilienceHandlerTypeName);
    controlHandlerTypeNames.ShouldContain(ServiceDiscoveryHandlerTypeName);
    outboundHandlerTypeNames.ShouldNotContain(ResilienceHandlerTypeName);
    outboundHandlerTypeNames.ShouldNotContain(ServiceDiscoveryHandlerTypeName);
    outboundHandlerTypeNames.ShouldContain(typeof(SocketsHttpHandler).FullName!);
    serviceProvider.GetRequiredService<IHttpClientFactory>()
      .CreateClient(ChatTargetOutbound.HttpClientName)
      .Timeout.ShouldBe(Timeout.InfiniteTimeSpan);
  }

  [Input(ChatTargetOrigin.Site)]
  [Input(ChatTargetOrigin.User)]
  [Input(ChatTargetOrigin.Host)]
  public static async Task Anthropic_Chat_Completion_Sends_The_Preset_Version_Header(ChatTargetOrigin chatTargetOrigin)
  {
    RecordingHandler recordingHandler = new();
    string? anthropicVersion = await CompleteAsync("https://api.anthropic.com/v1", chatTargetOrigin, recordingHandler);

    anthropicVersion.ShouldBe(ChatTargetProviders.AnthropicVersion);
    recordingHandler.RequestUri.ShouldBe(new Uri("https://api.anthropic.com/v1/chat/completions"));
    recordingHandler.Authorization.ShouldBe("Bearer chat-key");
  }

  public static async Task Plain_Preset_Chat_Completion_Sends_No_Extra_Header()
  {
    RecordingHandler recordingHandler = new();
    string? anthropicVersion = await CompleteAsync("https://api.x.ai/v1", ChatTargetOrigin.Site, recordingHandler);

    anthropicVersion.ShouldBeNull();
    recordingHandler.RequestUri.ShouldBe(new Uri("https://api.x.ai/v1/chat/completions"));
  }

  private static async Task<string?> CompleteAsync(
    string endpoint,
    ChatTargetOrigin chatTargetOrigin,
    RecordingHandler recordingHandler)
  {
    ServiceCollection serviceCollection = new();
    serviceCollection.AddHttpClient(ChatTargetOutbound.HttpClientName)
      .ConfigurePrimaryHttpMessageHandler(() => recordingHandler);
    await using ServiceProvider serviceProvider = serviceCollection.BuildServiceProvider();
    OpenAI.OpenAIClientOptions openAIClientOptions = OpenAiChatClientFactory.CreateClientOptions(
      endpoint,
      chatTargetOrigin,
      serviceProvider.GetRequiredService<IHttpClientFactory>());
    if (chatTargetOrigin == ChatTargetOrigin.Host)
    {
      openAIClientOptions.Transport = new HttpClientPipelineTransport(new HttpClient(recordingHandler, disposeHandler: false));
    }

    OpenAI.OpenAIClient openAIClient = new(new ApiKeyCredential("chat-key"), openAIClientOptions);
    await openAIClient.GetChatClient("model-1").CompleteChatAsync([new OpenAI.Chat.UserChatMessage("hi")]);
    return recordingHandler.AnthropicVersion;
  }

  private static List<string> HandlerTypeNames(HttpMessageHandler httpMessageHandler)
  {
    List<string> handlerTypeNames = [];
    for (HttpMessageHandler? currentHttpMessageHandler = httpMessageHandler; currentHttpMessageHandler is not null;)
    {
      handlerTypeNames.Add(currentHttpMessageHandler.GetType().FullName!);
      currentHttpMessageHandler = currentHttpMessageHandler is DelegatingHandler delegatingHandler
        ? delegatingHandler.InnerHandler
        : null;
    }

    return handlerTypeNames;
  }

  private static ServiceProvider OutboundServices()
  {
    ServiceCollection serviceCollection = new();
    ChatTargetOutbound.Register(serviceCollection);
    return serviceCollection.BuildServiceProvider();
  }

  private sealed class RecordingHandler : HttpMessageHandler
  {
    private const string CompletionBody =
      """{"id":"c1","object":"chat.completion","created":0,"model":"model-1","choices":[{"index":0,"message":{"role":"assistant","content":"ok"},"finish_reason":"stop"}]}""";

    public Uri? RequestUri { get; private set; }

    public string? Authorization { get; private set; }

    public string? AnthropicVersion { get; private set; }

    protected override Task<HttpResponseMessage> SendAsync(
      HttpRequestMessage request,
      CancellationToken cancellationToken)
    {
      RequestUri = request.RequestUri;
      Authorization = request.Headers.Authorization?.ToString();
      AnthropicVersion = request.Headers.TryGetValues("anthropic-version", out IEnumerable<string>? values)
        ? string.Join(",", values)
        : null;
      return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
      {
        Content = new StringContent(CompletionBody, Encoding.UTF8, "application/json")
      });
    }
  }
}
