#region Purpose
// Shared in-proc server host: mediator send, HTTP client, and loopback-only acceptance of the dev
// certificate.
#endregion

#region Design
// TestServerApplication: CI runners have no trusted ASP.NET dev certificate, so the test client must accept Kestrel's untrusted cert — but only for loopback hosts; real endpoints still validate.
#endregion

namespace TimeWarp.Architecture.Testing;

public abstract class TestServerApplication<TProgram> : IAsyncDisposable, IWebApiTestService, ISender
  where TProgram : IAspNetProgram
{
  private readonly ISender ScopedSender;
  private IWebApiTestService WebApiTestService { get; }

  public readonly WebApplicationHost<TProgram> WebApplicationHost;
  public HttpClient HttpClient { get; }

  protected TestServerApplication(WebApplicationHost<TProgram> webApplicationHost)
  {
    WebApplicationHost = webApplicationHost;

    ScopedSender = new ScopedSender(webApplicationHost.ServiceProvider);

    HttpClientHandler httpClientHandler = new()
    {
      ServerCertificateCustomValidationCallback = (httpRequestMessage, _, _, sslPolicyErrors) =>
        sslPolicyErrors == System.Net.Security.SslPolicyErrors.None || httpRequestMessage.RequestUri?.IsLoopback == true
    };

    HttpClient = new HttpClient(httpClientHandler)
    {
      BaseAddress = new Uri(WebApplicationHost.Urls[0])
    };

    WebApiTestService = CreateWebApiTestService(webApplicationHost);
  }

  public Task ConfirmEndpointValidationError<TResponse>(IApiRequest apiRequest, string attributeName) =>
    WebApiTestService.ConfirmEndpointValidationError<TResponse>(apiRequest, attributeName);

  #region IAyncDisposable
  public async ValueTask DisposeAsync()
  {
    Console.WriteLine("==== TestApplication.DisposeAsync ====");
    await DisposeAsyncCore().ConfigureAwait(false);
    GC.SuppressFinalize(this);
  }

  protected virtual ValueTask DisposeAsyncCore()
  {
    Console.WriteLine("==== TestApplication.DisposeAsyncCore ====");
    return WebApplicationHost.DisposeAsync();
  }

  #endregion

  #region IWebApiTestService

  public async Task<OneOf.OneOf<TResponse, FileResponse, SharedProblemDetails>> GetResponse<TResponse>
  (
    IApiRequest apiRequest,
    CancellationToken cancellationToken
  ) where TResponse : class =>
    await WebApiTestService.GetResponse<TResponse>(apiRequest, cancellationToken);

  #endregion

  #region ISender
  public ValueTask<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken = default) =>
    ScopedSender.Send(request, cancellationToken);

  public ValueTask Send<TRequest>(TRequest request, CancellationToken cancellationToken = default)
    where TRequest : IRequest => ScopedSender.Send(request, cancellationToken);

  public ValueTask<object?> Send(object request, CancellationToken cancellationToken = default) =>
    ScopedSender.Send(request, cancellationToken);

  #endregion

  protected abstract IWebApiTestService CreateWebApiTestService(WebApplicationHost<TProgram> webApplicationHost);
}
#if(api)
public class TestServerApplication : TestServerApplication<Api.Server.Program>
{
  public TestServerApplication(WebApplicationHost<Api.Server.Program> webApplicationHost) : base(webApplicationHost)
  {
  }

  protected override IWebApiTestService CreateWebApiTestService(WebApplicationHost<Api.Server.Program> webApplicationHost) =>
    new WebApiTestService(new TestApiService(HttpClient, ContractSerializationDefaults.JsonSerializerOptions));
}
#endif
