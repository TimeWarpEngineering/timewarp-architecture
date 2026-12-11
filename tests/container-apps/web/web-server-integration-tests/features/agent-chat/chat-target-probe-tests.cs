#region Purpose
// The save-time xAI check drops the key from a refusal and does not treat a network failure as success.
#endregion

#region Design
// A stub HttpMessageHandler stands in for api.x.ai. The probe is the server type, visible here
// through InternalsVisibleTo. Nothing in the assertion is the submitted key.
#endregion

namespace ChatTargetProbe_;

internal class ChatTargetProbe_Given_
{
  private const string Secret = "xai-probe-key-399-zzzz";

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<ChatTargetProbe_Given_>();

  public static async Task Rejection_Scrubs_The_Key()
  {
    await using ServiceProvider serviceProvider = Build(
      HttpStatusCode.Unauthorized,
      "invalid " + Secret + "\ntry again");
    IChatTargetProbe chatTargetProbe = serviceProvider.GetRequiredService<IChatTargetProbe>();

    OneOf<bool, SharedProblemDetails> result = await chatTargetProbe.ValidateAsync(Secret, CancellationToken.None);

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

    OneOf<bool, SharedProblemDetails> result = await chatTargetProbe.ValidateAsync(Secret, CancellationToken.None);

    result.IsT1.ShouldBeTrue();
    result.AsT1.Status.ShouldBe(503);
    result.AsT1.Detail.ShouldBe("xAI could not be reached. Nothing was saved.");
    result.AsT1.Detail!.ShouldNotContain(Secret);
  }

  private static ServiceProvider Build(HttpStatusCode httpStatusCode, string body, Exception? errorException = null)
  {
    ServiceCollection serviceCollection = new();
    serviceCollection.AddHttpClient(ChatTargetProbe.HttpClientName)
      .ConfigurePrimaryHttpMessageHandler(() => new FixedHandler(httpStatusCode, body, errorException));
    serviceCollection.AddOptions<AiChatOptions>()
      .Configure(options => options.Endpoint = AiChatDefaults.DefaultEndpoint);
    serviceCollection.AddSingleton<IChatTargetProbe, ChatTargetProbe>();
    return serviceCollection.BuildServiceProvider();
  }

  private sealed class FixedHandler(HttpStatusCode httpStatusCode, string body, Exception? errorException) : HttpMessageHandler
  {
    protected override Task<HttpResponseMessage> SendAsync(
      HttpRequestMessage request,
      CancellationToken cancellationToken)
    {
      _ = request;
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
