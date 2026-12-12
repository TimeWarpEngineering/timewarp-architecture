#region Purpose
// The save-time chat target check calls the submitted endpoint, drops the key from a refusal, and does not treat a network failure as success.
#endregion

#region Design
// A stub HttpMessageHandler stands in for the provider and records the request it saw. Blocked-address
// cases use the real SSRF handler so ConnectCallback runs. The probe is the server type, visible here
// through InternalsVisibleTo. Nothing in the assertion is the submitted key or a resolved address.
#endregion

namespace ChatTargetProbe_;

internal class ChatTargetProbe_Given_
{
  private const string Secret = "xai-probe-key-399-zzzz";

  private const string OtherEndpoint = "https://llm.example.test/openai/v1/";

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<ChatTargetProbe_Given_>();

  public static async Task Rejection_Scrubs_The_Key()
  {
    await using ServiceProvider serviceProvider = Build(
      HttpStatusCode.Unauthorized,
      "invalid " + Secret + "\ntry again");
    IChatTargetProbe chatTargetProbe = serviceProvider.GetRequiredService<IChatTargetProbe>();

    OneOf<bool, SharedProblemDetails> result = await chatTargetProbe.ValidateAsync(AiChatDefaults.DefaultEndpoint, Secret, CancellationToken.None);

    result.IsT1.ShouldBeTrue();
    result.AsT1.Status.ShouldBe(400);
    result.AsT1.Detail.ShouldNotBeNull();
    result.AsT1.Detail!.ShouldContain("[redacted]");
    result.AsT1.Detail.ShouldNotContain(Secret);
    result.AsT1.Detail.ShouldNotContain("\n");
  }

  public static async Task Network_Failure_Does_Not_Accept_The_Key()
  {
    await using ServiceProvider serviceProvider = Build(
      HttpStatusCode.OK,
      "",
      new HttpRequestException("connection refused"));
    IChatTargetProbe chatTargetProbe = serviceProvider.GetRequiredService<IChatTargetProbe>();

    OneOf<bool, SharedProblemDetails> result = await chatTargetProbe.ValidateAsync(AiChatDefaults.DefaultEndpoint, Secret, CancellationToken.None);

    result.IsT1.ShouldBeTrue();
    result.AsT1.Status.ShouldBe(503);
    result.AsT1.Detail.ShouldBe("The provider could not be reached. Nothing was saved.");
    result.AsT1.Detail!.ShouldNotContain(Secret);
  }

  public static async Task Probe_Calls_The_Submitted_Endpoint_With_A_Bearer_Key()
  {
    FixedHandler fixedHandler = new(HttpStatusCode.OK, "{}", null);
    await using ServiceProvider serviceProvider = Build(fixedHandler);
    IChatTargetProbe chatTargetProbe = serviceProvider.GetRequiredService<IChatTargetProbe>();

    OneOf<bool, SharedProblemDetails> result = await chatTargetProbe.ValidateAsync(OtherEndpoint, Secret, CancellationToken.None);

    result.IsT0.ShouldBeTrue();
    result.AsT0.ShouldBeTrue();
    fixedHandler.RequestUri.ShouldBe(new Uri("https://llm.example.test/openai/v1/models"));
    fixedHandler.Authorization.ShouldBe("Bearer " + Secret);
  }

  public static async Task List_Models_Parses_Sorted_Unique_Ids()
  {
    const string body = """{"data":[{"id":"grok-4.7"},{"id":"grok-2"},{"id":"grok-4.7"},{"object":"model"}]}""";
    FixedHandler fixedHandler = new(HttpStatusCode.OK, body, null);
    await using ServiceProvider serviceProvider = Build(fixedHandler);
    IChatTargetProbe chatTargetProbe = serviceProvider.GetRequiredService<IChatTargetProbe>();

    OneOf<ChatTargetModelList, SharedProblemDetails> result =
      await chatTargetProbe.ListModelsAsync(OtherEndpoint, Secret, CancellationToken.None);

    result.IsT0.ShouldBeTrue();
    result.AsT0.Message.ShouldBeNull();
    result.AsT0.Models.ShouldBe(["grok-2", "grok-4.7"]);
    result.AsT0.Models.ShouldNotContain(Secret);
    fixedHandler.RequestUri.ShouldBe(new Uri("https://llm.example.test/openai/v1/models"));
    fixedHandler.Authorization.ShouldBe("Bearer " + Secret);
  }

  public static async Task List_Models_Treats_Missing_Route_As_Manual_Entry()
  {
    await using ServiceProvider serviceProvider = Build(HttpStatusCode.NotFound, "{}");
    IChatTargetProbe chatTargetProbe = serviceProvider.GetRequiredService<IChatTargetProbe>();

    OneOf<ChatTargetModelList, SharedProblemDetails> result =
      await chatTargetProbe.ListModelsAsync(OtherEndpoint, Secret, CancellationToken.None);

    result.IsT0.ShouldBeTrue();
    result.AsT0.Models.ShouldBeEmpty();
    result.AsT0.Message.ShouldBe(ChatTargetModelListCopy.NotSupported);
  }

  public static async Task List_Models_Treats_Malformed_Body_As_Manual_Entry()
  {
    await using ServiceProvider serviceProvider = Build(HttpStatusCode.OK, "not-json");
    IChatTargetProbe chatTargetProbe = serviceProvider.GetRequiredService<IChatTargetProbe>();

    OneOf<ChatTargetModelList, SharedProblemDetails> result =
      await chatTargetProbe.ListModelsAsync(OtherEndpoint, Secret, CancellationToken.None);

    result.IsT0.ShouldBeTrue();
    result.AsT0.Models.ShouldBeEmpty();
    result.AsT0.Message.ShouldBe(ChatTargetModelListCopy.Malformed);
    ChatTargetModelListCopy.Malformed.ShouldNotContain(Secret);
  }

  public static async Task List_Models_Treats_An_Oversized_Body_As_Manual_Entry()
  {
    string padding = new('a', ChatTargetProbe.MaxListBodyBytes);
    string body = "{\"data\":[{\"id\":\"grok-4.7\"}],\"pad\":\"" + padding + "\"}";
    await using ServiceProvider serviceProvider = Build(HttpStatusCode.OK, body);
    IChatTargetProbe chatTargetProbe = serviceProvider.GetRequiredService<IChatTargetProbe>();

    OneOf<ChatTargetModelList, SharedProblemDetails> result =
      await chatTargetProbe.ListModelsAsync(OtherEndpoint, Secret, CancellationToken.None);

    result.IsT0.ShouldBeTrue();
    result.AsT0.Models.ShouldBeEmpty();
    result.AsT0.Message.ShouldBe(ChatTargetModelListCopy.Malformed);
  }

  public static async Task List_Models_Treats_An_Oversized_Body_Without_Length_As_Manual_Entry()
  {
    string padding = new('a', ChatTargetProbe.MaxListBodyBytes);
    string body = "{\"data\":[{\"id\":\"grok-4.7\"}],\"pad\":\"" + padding + "\"}";
    ContentHandler contentHandler = new(HttpStatusCode.OK, () => new UnknownLengthContent(Encoding.UTF8.GetBytes(body)));
    await using ServiceProvider serviceProvider = Build(contentHandler);
    IChatTargetProbe chatTargetProbe = serviceProvider.GetRequiredService<IChatTargetProbe>();

    OneOf<ChatTargetModelList, SharedProblemDetails> result =
      await chatTargetProbe.ListModelsAsync(OtherEndpoint, Secret, CancellationToken.None);

    result.IsT0.ShouldBeTrue();
    result.AsT0.Models.ShouldBeEmpty();
    result.AsT0.Message.ShouldBe(ChatTargetModelListCopy.Malformed);
  }

  public static async Task Validate_Accepts_A_2xx_Without_Reading_The_Body()
  {
    ContentHandler contentHandler = new(HttpStatusCode.OK, static () => new ThrowingContent());
    await using ServiceProvider serviceProvider = Build(contentHandler);
    IChatTargetProbe chatTargetProbe = serviceProvider.GetRequiredService<IChatTargetProbe>();

    OneOf<bool, SharedProblemDetails> result = await chatTargetProbe.ValidateAsync(OtherEndpoint, Secret, CancellationToken.None);

    result.IsT0.ShouldBeTrue();
    result.AsT0.ShouldBeTrue();
  }

  public static async Task Oversized_Rejection_Is_Capped_And_Scrubbed()
  {
    string body = "invalid " + Secret + " " + new string('x', ChatTargetProbe.MaxRejectionBodyBytes * 4);
    await using ServiceProvider serviceProvider = Build(HttpStatusCode.Unauthorized, body);
    IChatTargetProbe chatTargetProbe = serviceProvider.GetRequiredService<IChatTargetProbe>();

    OneOf<bool, SharedProblemDetails> result = await chatTargetProbe.ValidateAsync(OtherEndpoint, Secret, CancellationToken.None);

    result.IsT1.ShouldBeTrue();
    result.AsT1.Detail.ShouldNotBeNull();
    result.AsT1.Detail!.ShouldStartWith("invalid [redacted]");
    result.AsT1.Detail.Length.ShouldBeLessThanOrEqualTo(200);
    result.AsT1.Detail.ShouldNotContain(Secret);
  }

  public static async Task List_Models_Rejection_Scrubs_The_Key()
  {
    await using ServiceProvider serviceProvider = Build(
      HttpStatusCode.Unauthorized,
      "invalid " + Secret + "\ntry again");
    IChatTargetProbe chatTargetProbe = serviceProvider.GetRequiredService<IChatTargetProbe>();

    OneOf<ChatTargetModelList, SharedProblemDetails> result =
      await chatTargetProbe.ListModelsAsync(AiChatDefaults.DefaultEndpoint, Secret, CancellationToken.None);

    result.IsT1.ShouldBeTrue();
    result.AsT1.Detail.ShouldNotBeNull();
    result.AsT1.Detail!.ShouldContain("[redacted]");
    result.AsT1.Detail.ShouldNotContain(Secret);
  }

  public static async Task Empty_Rejection_Uses_The_Provider_Sentence()
  {
    await using ServiceProvider serviceProvider = Build(HttpStatusCode.Forbidden, "");
    IChatTargetProbe chatTargetProbe = serviceProvider.GetRequiredService<IChatTargetProbe>();

    OneOf<bool, SharedProblemDetails> result = await chatTargetProbe.ValidateAsync(OtherEndpoint, Secret, CancellationToken.None);

    result.IsT1.ShouldBeTrue();
    result.AsT1.Detail.ShouldBe("The provider rejected the API key.");
  }

  public static async Task Redirect_Is_Blocked_Without_Following_It()
  {
    await using ServiceProvider serviceProvider = Build(HttpStatusCode.Redirect, "");
    IChatTargetProbe chatTargetProbe = serviceProvider.GetRequiredService<IChatTargetProbe>();

    OneOf<bool, SharedProblemDetails> result = await chatTargetProbe.ValidateAsync(OtherEndpoint, Secret, CancellationToken.None);

    result.IsT1.ShouldBeTrue();
    result.AsT1.Status.ShouldBe(400);
    result.AsT1.Detail.ShouldBe(ChatTargetOutboundAddress.BlockedMessage);
  }

  [Input("https://127.0.0.1/v1", "127.0.0.1")]
  [Input("https://10.0.0.1/v1", "10.0.0.1")]
  [Input("https://169.254.169.254/latest/meta-data/", "169.254.169.254")]
  [Input("https://[::1]/v1", "::1")]
  [Input("https://[::ffff:127.0.0.1]/v1", "127.0.0.1")]
  public static async Task Blocked_Address_Is_Refused_Without_Echoing_It(string endpoint, string address)
  {
    await using ServiceProvider serviceProvider = BuildOutbound();
    IChatTargetProbe chatTargetProbe = serviceProvider.GetRequiredService<IChatTargetProbe>();

    OneOf<bool, SharedProblemDetails> result = await chatTargetProbe.ValidateAsync(endpoint, Secret, CancellationToken.None);

    result.IsT1.ShouldBeTrue();
    result.AsT1.Status.ShouldBe(400);
    result.AsT1.Detail.ShouldBe(ChatTargetOutboundAddress.BlockedMessage);
    result.AsT1.Detail!.ShouldNotContain(address);
    result.AsT1.Detail!.ShouldNotContain(Secret);
  }

  private static ServiceProvider Build(HttpStatusCode httpStatusCode, string body, Exception? errorException = null) =>
    Build(new FixedHandler(httpStatusCode, body, errorException));

  private static ServiceProvider Build(HttpMessageHandler stubHttpMessageHandler)
  {
    ServiceCollection serviceCollection = new();
    serviceCollection.AddHttpClient(ChatTargetProbe.HttpClientName)
      .ConfigurePrimaryHttpMessageHandler(() => stubHttpMessageHandler);
    serviceCollection.AddSingleton<IChatTargetProbe, ChatTargetProbe>();
    return serviceCollection.BuildServiceProvider();
  }

  private static ServiceProvider BuildOutbound()
  {
    ServiceCollection serviceCollection = new();
    serviceCollection.AddHttpClient(ChatTargetProbe.HttpClientName)
      .ConfigurePrimaryHttpMessageHandler(static () => ChatTargetOutbound.CreateHandler());
    serviceCollection.AddSingleton<IChatTargetProbe, ChatTargetProbe>();
    return serviceCollection.BuildServiceProvider();
  }

  private sealed class FixedHandler(HttpStatusCode httpStatusCode, string body, Exception? errorException) : HttpMessageHandler
  {
    public Uri? RequestUri { get; private set; }

    public string? Authorization { get; private set; }

    protected override Task<HttpResponseMessage> SendAsync(
      HttpRequestMessage request,
      CancellationToken cancellationToken)
    {
      RequestUri = request.RequestUri;
      Authorization = request.Headers.Authorization?.ToString();
      cancellationToken.ThrowIfCancellationRequested();
      if (errorException is not null)
      {
        throw errorException;
      }

      return Task.FromResult(new HttpResponseMessage(httpStatusCode)
      {
        Content = new StringContent(body)
      });
    }
  }

  private sealed class ContentHandler(HttpStatusCode httpStatusCode, Func<HttpContent> createContent) : HttpMessageHandler
  {
    protected override Task<HttpResponseMessage> SendAsync(
      HttpRequestMessage request,
      CancellationToken cancellationToken)
    {
      cancellationToken.ThrowIfCancellationRequested();
      return Task.FromResult(new HttpResponseMessage(httpStatusCode) { Content = createContent() });
    }
  }

  private sealed class UnknownLengthContent(byte[] bytes) : HttpContent
  {
    protected override Task SerializeToStreamAsync(Stream stream, TransportContext? context) =>
      stream.WriteAsync(bytes, 0, bytes.Length);

    protected override Task<Stream> CreateContentReadStreamAsync() =>
      Task.FromResult<Stream>(new MemoryStream(bytes, writable: false));

    protected override bool TryComputeLength(out long length)
    {
      length = 0;
      return false;
    }
  }

  private sealed class ThrowingContent : HttpContent
  {
    protected override Task SerializeToStreamAsync(Stream stream, TransportContext? context) =>
      throw new IOException("The body must not be read.");

    protected override Task<Stream> CreateContentReadStreamAsync() =>
      throw new IOException("The body must not be read.");

    protected override bool TryComputeLength(out long length)
    {
      length = 0;
      return false;
    }
  }
}
