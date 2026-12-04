#region Purpose
// IApiService binding for the Api.Server backend, selected by named HttpClient.
#endregion

#region Design
// One concrete service (and marker interface) per backend lets callers pick the target server by
// injected interface rather than by URL, and lets DI configure each named HttpClient separately.
// The second constructor takes a raw HttpClient so tests can bypass IHttpClientFactory.
#endregion

namespace TimeWarp.Architecture.Services;

public sealed class ApiServerApiService : BaseApiService, IApiServerApiService
{
  public ApiServerApiService
  (
    IHttpClientFactory httpClientFactory,
    IAccessTokenProvider accessTokenProvider,
    IOptions<JsonSerializerOptions> options
  ) : base(httpClientFactory, ServiceNames.ApiServiceName, accessTokenProvider, options) { }

  public ApiServerApiService
  (
    HttpClient httpClient,
    IAccessTokenProvider accessTokenProvider,
    JsonSerializerOptions jsonSerializerOptions
  ) : base(httpClient, accessTokenProvider, jsonSerializerOptions) { }

}

public interface IApiServerApiService : IApiService;
