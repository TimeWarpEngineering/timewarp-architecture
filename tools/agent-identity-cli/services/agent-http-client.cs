#region Purpose
// Thin HTTP client for the agent whoami and metered capability endpoints; surfaces non-2xx as status + raw body.
#endregion
#region Design
// CLI-local paths (not generated RouteTemplates) so this tool has zero web-contracts coupling.
// The register and token ceremonies are not here: they run through AgentIdentityClient in
// TimeWarp.Identity, which uses an HttpClient from CreateHttpClient.
// On non-2xx: return status + raw body (problem details) — never hide errors.
// Metered GET returns headers (PAYMENT-REQUIRED / PAYMENT-RESPONSE) for the money path;
// x402 header names are protocol constants (PAYMENT-*) — hard-coded here, not a TimeWarp.X402 ref.
// No instance state: each call builds its own HttpClient and reads JSON through CliJsonContext.
#endregion

namespace AgentIdentityCli.Services;

internal static class AgentHttpClient
{
  public const string MePath = "/api/identity/agent/me";
  public const string MeteredCapabilityPath = "/api/demo/metered-capability";

  public const string PaymentRequiredHeader = "PAYMENT-REQUIRED";

  public const string PaymentSignatureHeader = "PAYMENT-SIGNATURE";

  public const string PaymentResponseHeader = "PAYMENT-RESPONSE";

  public static Task<HttpResult<WhoAmIResponse>> GetMeAsync(
    string server,
    string accessToken,
    AgentKeyPair agentKeyPair,
    CancellationToken cancellationToken)
    => GetAsync(server, MePath, accessToken, agentKeyPair, CliJsonContext.Default.WhoAmIResponse, cancellationToken);

  public static async Task<MeteredHttpResult> GetMeteredAsync(
    string server,
    string accessToken,
    AgentKeyPair agentKeyPair,
    string? paymentSignature,
    CancellationToken cancellationToken)
  {
    using HttpClient httpClient = CreateHttpClient(server, accessToken, agentKeyPair);
    using HttpRequestMessage httpRequestMessage = new(HttpMethod.Get, MeteredCapabilityPath);
    httpRequestMessage.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
    if (!string.IsNullOrWhiteSpace(paymentSignature))
    {
      httpRequestMessage.Headers.TryAddWithoutValidation(PaymentSignatureHeader, paymentSignature);
    }

    using HttpResponseMessage httpResponseMessage = await httpClient.SendAsync(httpRequestMessage, cancellationToken).ConfigureAwait(false);
    string raw = await httpResponseMessage.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
    string? paymentRequired = ReadHeader(httpResponseMessage, PaymentRequiredHeader);
    string? paymentResponse = ReadHeader(httpResponseMessage, PaymentResponseHeader);
    MeteredCapabilityWireResponse? meteredCapabilityWireResponse = null;
    if (httpResponseMessage.IsSuccessStatusCode && !string.IsNullOrWhiteSpace(raw))
    {
      meteredCapabilityWireResponse = CliJson.Deserialize(raw, CliJsonContext.Default.MeteredCapabilityWireResponse);
    }

    return new MeteredHttpResult(
      (int)httpResponseMessage.StatusCode,
      httpResponseMessage.IsSuccessStatusCode,
      meteredCapabilityWireResponse,
      raw,
      paymentRequired,
      paymentResponse);
  }

  private static async Task<HttpResult<T>> GetAsync<T>(
    string server,
    string path,
    string bearer,
    AgentKeyPair agentKeyPair,
    JsonTypeInfo<T> jsonTypeInfo,
    CancellationToken cancellationToken)
  {
    using HttpClient httpClient = CreateHttpClient(server, bearer, agentKeyPair);
    using HttpRequestMessage httpRequestMessage = new(HttpMethod.Get, path);
    httpRequestMessage.Headers.Authorization = new AuthenticationHeaderValue("Bearer", bearer);

    using HttpResponseMessage httpResponseMessage = await httpClient.SendAsync(httpRequestMessage, cancellationToken).ConfigureAwait(false);
    string raw = await httpResponseMessage.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
    return ParseResult(httpResponseMessage, raw, jsonTypeInfo);
  }

  private static HttpResult<T> ParseResult<T>(HttpResponseMessage httpResponseMessage, string raw, JsonTypeInfo<T> jsonTypeInfo)
  {
    int status = (int)httpResponseMessage.StatusCode;
    if (!httpResponseMessage.IsSuccessStatusCode)
    {
      return HttpResult<T>.Fail(status, raw);
    }

    T? value = string.IsNullOrWhiteSpace(raw) ? default : CliJson.Deserialize(raw, jsonTypeInfo);
    if (value is null)
    {
      return HttpResult<T>.Fail(status, string.IsNullOrWhiteSpace(raw) ? "(empty success body)" : raw);
    }

    return HttpResult<T>.Ok(status, value, raw);
  }

  private static string? ReadHeader(HttpResponseMessage httpResponseMessage, string name) =>
    httpResponseMessage.Headers.TryGetValues(name, out System.Collections.Generic.IEnumerable<string>? values)
      ? values.FirstOrDefault()
      : null;

  public static HttpClient CreateHttpClient(string server, string? accessToken = null, AgentKeyPair? agentKeyPair = null)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(server);
    var baseAddressUri = new Uri(server.TrimEnd('/') + "/", UriKind.Absolute);
    HttpClientHandler? httpClientHandler = null;
    DPoPDelegatingHandler? dPoPDelegatingHandler = null;
    try
    {
      httpClientHandler = new HttpClientHandler();
      HttpMessageHandler httpMessageHandler = httpClientHandler;
      if (accessToken is not null && agentKeyPair is not null)
      {
        dPoPDelegatingHandler = new DPoPDelegatingHandler(agentKeyPair, accessToken, httpClientHandler);
        httpMessageHandler = dPoPDelegatingHandler;
      }

      var httpClient = new HttpClient(httpMessageHandler, disposeHandler: true);
      httpClientHandler = null;
      dPoPDelegatingHandler = null;
      httpClient.BaseAddress = baseAddressUri;
      httpClient.Timeout = TimeSpan.FromSeconds(60);
      if (accessToken is not null)
      {
        httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
      }

      return httpClient;
    }
    finally
    {
      dPoPDelegatingHandler?.Dispose();
      httpClientHandler?.Dispose();
    }
  }
}

internal sealed class HttpResult<T>
{
  private HttpResult(bool success, int statusCode, T? value, string rawBody)
  {
    Success = success;
    StatusCode = statusCode;
    Value = value;
    RawBody = rawBody;
  }

  public bool Success { get; }
  public int StatusCode { get; }
  public T? Value { get; }
  public string RawBody { get; }

  public static HttpResult<T> Ok(int statusCode, T value, string rawBody) => new(true, statusCode, value, rawBody);
  public static HttpResult<T> Fail(int statusCode, string rawBody) => new(false, statusCode, default, rawBody);
}

internal sealed class MeteredHttpResult
{
  public MeteredHttpResult(
    int statusCode,
    bool success,
    MeteredCapabilityWireResponse? meteredCapabilityWireResponse,
    string rawBody,
    string? paymentRequiredHeader,
    string? paymentResponseHeader)
  {
    StatusCode = statusCode;
    Success = success;
    MeteredCapabilityWireResponse = meteredCapabilityWireResponse;
    RawBody = rawBody;
    PaymentRequiredHeader = paymentRequiredHeader;
    PaymentResponseHeader = paymentResponseHeader;
  }

  public int StatusCode { get; }
  public bool Success { get; }
  public MeteredCapabilityWireResponse? MeteredCapabilityWireResponse { get; }
  public string RawBody { get; }
  public string? PaymentRequiredHeader { get; }
  public string? PaymentResponseHeader { get; }
}
