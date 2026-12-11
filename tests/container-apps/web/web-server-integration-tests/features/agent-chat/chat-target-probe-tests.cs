#region Purpose
// The save-time chat target check calls the submitted endpoint, drops the key from a refusal, and does not treat a network failure as success.
#endregion

#region Design
// A stub HttpMessageHandler stands in for the provider and records the request it saw. The probe is the server type, visible here
// through InternalsVisibleTo. Nothing in the assertion is the submitted key.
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

  public static async Task Empty_Rejection_Uses_The_Provider_Sentence()
  {
    await using ServiceProvider serviceProvider = Build(HttpStatusCode.Forbidden, "");
    IChatTargetProbe chatTargetProbe = serviceProvider.GetRequiredService<IChatTargetProbe>();

    OneOf<bool, SharedProblemDetails> result = await chatTargetProbe.ValidateAsync(OtherEndpoint, Secret, CancellationToken.None);

    result.IsT1.ShouldBeTrue();
    result.AsT1.Detail.ShouldBe("The provider rejected the API key.");
  }

  private static ServiceProvider Build(HttpStatusCode httpStatusCode, string body, Exception? errorException = null) =>
    Build(new FixedHandler(httpStatusCode, body, errorException));

  private static ServiceProvider Build(FixedHandler fixedHandler)
  {
    ServiceCollection serviceCollection = new();
    serviceCollection.AddHttpClient(ChatTargetProbe.HttpClientName)
      .ConfigurePrimaryHttpMessageHandler(() => fixedHandler);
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
}
