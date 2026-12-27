#region Purpose
// Verify that factory clients retry a transient read failure without replaying a failed write.
#endregion

namespace Aspire.Tests;

[TestTag("Integration")]
internal class ServiceDefaultsHttpResilience_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<ServiceDefaultsHttpResilience_Given_>();

  [Input("POST", 1, HttpStatusCode.InternalServerError)]
  [Input("GET", 2, HttpStatusCode.OK)]
  public static async Task FirstResponse500_Should_RetryOnlySafeMethods(string method, int expectedAttempts, HttpStatusCode expectedHttpStatusCode)
  {
    HostApplicationBuilder hostApplicationBuilder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings { DisableDefaults = true });
    hostApplicationBuilder.AddServiceDefaults();
    using FirstFailureHandler firstFailureHandler = new();
    hostApplicationBuilder.Services.AddHttpClient("probe").ConfigurePrimaryHttpMessageHandler(() => firstFailureHandler);
    using IHost host = hostApplicationBuilder.Build();
    using HttpClient httpClient = host.Services.GetRequiredService<IHttpClientFactory>().CreateClient("probe");
    using HttpRequestMessage httpRequestMessage = new(new HttpMethod(method), new Uri("https://localhost/probe"));
    using HttpResponseMessage httpResponseMessage = await httpClient.SendAsync(httpRequestMessage).ConfigureAwait(false);

    firstFailureHandler.Attempts.ShouldBe(expectedAttempts);
    httpResponseMessage.StatusCode.ShouldBe(expectedHttpStatusCode);
  }

  private sealed class FirstFailureHandler : HttpMessageHandler
  {
    public int Attempts { get; private set; }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage httpRequestMessage, CancellationToken cancellationToken)
    {
      Attempts++;
      return Task.FromResult(new HttpResponseMessage(Attempts == 1 ? HttpStatusCode.InternalServerError : HttpStatusCode.OK)
      {
        RequestMessage = httpRequestMessage
      });
    }
  }
}
