#region Purpose
// Thin HTTP client for agent identity + metered capability endpoints; surfaces non-2xx as status + raw body.
#endregion
#region Design
// CLI-local paths (not generated RouteTemplates) so this tool has zero web-contracts coupling.
// On non-2xx: return status + raw body (problem details) — never hide errors. Empty-body POSTs
// send "{}" because some hosts reject a truly empty application/json body.
// Metered GET returns headers (PAYMENT-REQUIRED / PAYMENT-RESPONSE) for the money path;
// x402 header names are protocol constants (PAYMENT-*) — hard-coded here, not a TimeWarp.X402 ref.
#endregion

namespace AgentIdentityCli.Services;

internal sealed class AgentHttpClient
{
  public const string RegisterOptionsPath = "/api/identity/agent/register/options";
  public const string RegisterPath = "/api/identity/agent/register";
  public const string TokenOptionsPath = "/api/identity/agent/token/options";
  public const string TokenPath = "/api/identity/agent/token";
  public const string MePath = "/api/identity/agent/me";
  public const string MeteredCapabilityPath = "/api/demo/metered-capability";

  public const string PaymentRequiredHeader = "PAYMENT-REQUIRED";

  public const string PaymentSignatureHeader = "PAYMENT-SIGNATURE";

  public const string PaymentResponseHeader = "PAYMENT-RESPONSE";

  private readonly CliJson CliJson;

  public AgentHttpClient(CliJson cliJson)
  {
    CliJson = cliJson;
  }

  public Task<HttpResult<ChallengeResponse>> PostRegisterOptionsAsync(string server, CancellationToken cancellationToken)
    => PostAsync<ChallengeResponse>(server, RegisterOptionsPath, body: new { }, bearer: null, cancellationToken);

  public Task<HttpResult<RegisterResponse>> PostRegisterAsync(string server, RegisterRequest registerRequest, CancellationToken cancellationToken)
    => PostAsync<RegisterResponse>(server, RegisterPath, registerRequest, bearer: null, cancellationToken);

  public Task<HttpResult<ChallengeResponse>> PostTokenOptionsAsync(string server, CancellationToken cancellationToken)
    => PostAsync<ChallengeResponse>(server, TokenOptionsPath, body: new { }, bearer: null, cancellationToken);

  public Task<HttpResult<TokenResponse>> PostTokenAsync(string server, TokenRequest tokenRequest, CancellationToken cancellationToken)
    => PostAsync<TokenResponse>(server, TokenPath, tokenRequest, bearer: null, cancellationToken);

  public Task<HttpResult<WhoAmIResponse>> GetMeAsync(string server, string accessToken, CancellationToken cancellationToken)
    => GetAsync<WhoAmIResponse>(server, MePath, accessToken, cancellationToken);

  public async Task<MeteredHttpResult> GetMeteredAsync(
    string server,
    string accessToken,
    string? paymentSignature,
    CancellationToken cancellationToken)
  {
    using HttpClient httpClient = CreateClient(server);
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
      meteredCapabilityWireResponse = CliJson.Deserialize<MeteredCapabilityWireResponse>(raw);
    }

    return new MeteredHttpResult(
      (int)httpResponseMessage.StatusCode,
      httpResponseMessage.IsSuccessStatusCode,
      meteredCapabilityWireResponse,
      raw,
      paymentRequired,
      paymentResponse);
  }

  private async Task<HttpResult<T>> PostAsync<T>(string server, string path, object? body, string? bearer, CancellationToken cancellationToken)
  {
    using HttpClient httpClient = CreateClient(server);
    using HttpRequestMessage httpRequestMessage = new(HttpMethod.Post, path);
    if (bearer is not null)
    {
      httpRequestMessage.Headers.Authorization = new AuthenticationHeaderValue("Bearer", bearer);
    }

    string json = body is null ? "{}" : CliJson.Serialize(body);
    httpRequestMessage.Content = new StringContent(json, Encoding.UTF8, "application/json");

    using HttpResponseMessage httpResponseMessage = await httpClient.SendAsync(httpRequestMessage, cancellationToken).ConfigureAwait(false);
    string raw = await httpResponseMessage.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
    return ParseResult<T>(httpResponseMessage, raw);
  }

  private async Task<HttpResult<T>> GetAsync<T>(string server, string path, string? bearer, CancellationToken cancellationToken)
  {
    using HttpClient httpClient = CreateClient(server);
    using HttpRequestMessage httpRequestMessage = new(HttpMethod.Get, path);
    if (bearer is not null)
    {
      httpRequestMessage.Headers.Authorization = new AuthenticationHeaderValue("Bearer", bearer);
    }

    using HttpResponseMessage httpResponseMessage = await httpClient.SendAsync(httpRequestMessage, cancellationToken).ConfigureAwait(false);
    string raw = await httpResponseMessage.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
    return ParseResult<T>(httpResponseMessage, raw);
  }

  private HttpResult<T> ParseResult<T>(HttpResponseMessage httpResponseMessage, string raw)
  {
    int status = (int)httpResponseMessage.StatusCode;
    if (!httpResponseMessage.IsSuccessStatusCode)
    {
      return HttpResult<T>.Fail(status, raw);
    }

    T? value = string.IsNullOrWhiteSpace(raw) ? default : CliJson.Deserialize<T>(raw);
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

  private static HttpClient CreateClient(string server)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(server);
    string baseUrl = server.TrimEnd('/') + "/";
    return new HttpClient
    {
      BaseAddress = new Uri(baseUrl, UriKind.Absolute),
      Timeout = TimeSpan.FromSeconds(60)
    };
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
