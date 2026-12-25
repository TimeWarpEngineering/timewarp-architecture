#region Purpose
// HTTP facilitator client for x402.org-shaped /verify, /settle, /supported endpoints.
#endregion

#region Design
// Wire body matches @x402/core HTTPFacilitatorClient: JSON with x402Version, paymentPayload,
// paymentRequirements. Auth is optional via createAuthHeaders — CDP JWT production stays in the
// host (or a future thin adapter); this type only applies whatever headers the factory returns.
// No merchant keys. No default network traffic in unit tests — inject HttpMessageHandler.
// Empty or non-JSON verify/settle bodies are fail-closed (null → facilitator_http_* / empty_*),
// never throw into PaymentGate.
// TryReadJsonAsync: Empty bodies throw from ReadFromJsonAsync; treat as absent payload.
#endregion

namespace TimeWarp.X402;

public sealed class HttpFacilitatorClient : IFacilitatorClient, IDisposable
{
  private static readonly JsonSerializerOptions JsonSerializerOptions = new()
  {
    PropertyNameCaseInsensitive = true,
  };

  private readonly HttpClient HttpClient;
  private readonly bool OwnsHttp;
  private readonly Func<string, CancellationToken, Task<IReadOnlyDictionary<string, string>>>? CreateAuthHeaders;

  public HttpFacilitatorClient(
    string facilitatorBase,
    HttpClient? httpClient = null,
    Func<string, CancellationToken, Task<IReadOnlyDictionary<string, string>>>? createAuthHeaders = null)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(facilitatorBase);

    string trimmed = facilitatorBase.TrimEnd('/');
    CreateAuthHeaders = createAuthHeaders;

    if (httpClient is null)
    {
      HttpClient = new HttpClient { BaseAddress = new Uri(trimmed + "/") };
      OwnsHttp = true;
    }
    else
    {
      HttpClient = httpClient;
      if (HttpClient.BaseAddress is null)
      {
        HttpClient.BaseAddress = new Uri(trimmed + "/");
      }

      OwnsHttp = false;
    }
  }

  public async Task<FacilitatorSupported> GetSupportedAsync(CancellationToken cancellationToken = default)
  {
    using HttpRequestMessage httpRequestMessage = new(HttpMethod.Get, "supported");
    await ApplyAuthAsync(httpRequestMessage, "supported", cancellationToken).ConfigureAwait(false);

    using HttpResponseMessage httpResponseMessage = await HttpClient
      .SendAsync(httpRequestMessage, cancellationToken)
      .ConfigureAwait(false);
    httpResponseMessage.EnsureSuccessStatusCode();

    FacilitatorSupported? bodyFacilitatorSupported = await httpResponseMessage.Content
      .ReadFromJsonAsync<FacilitatorSupported>(JsonSerializerOptions, cancellationToken)
      .ConfigureAwait(false);

    return bodyFacilitatorSupported ?? new FacilitatorSupported();
  }

  public async Task<FacilitatorVerifyResult> VerifyAsync(
    FacilitatorPaymentRequest facilitatorPaymentRequest,
    CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(facilitatorPaymentRequest);

    using HttpRequestMessage httpRequestMessage = new(HttpMethod.Post, "verify")
    {
      Content = JsonContent.Create(facilitatorPaymentRequest, options: JsonSerializerOptions),
    };
    await ApplyAuthAsync(httpRequestMessage, "verify", cancellationToken).ConfigureAwait(false);

    using HttpResponseMessage httpResponseMessage = await HttpClient
      .SendAsync(httpRequestMessage, cancellationToken)
      .ConfigureAwait(false);

    FacilitatorVerifyResult? bodyFacilitatorVerifyResult = await TryReadJsonAsync<FacilitatorVerifyResult>(
        httpResponseMessage,
        cancellationToken)
      .ConfigureAwait(false);

    if (bodyFacilitatorVerifyResult is not null)
    {
      return bodyFacilitatorVerifyResult;
    }

    if (!httpResponseMessage.IsSuccessStatusCode)
    {
      return new FacilitatorVerifyResult
      {
        IsValid = false,
        UnreadableResponse = true,
        InvalidReason = $"facilitator_http_{(int)httpResponseMessage.StatusCode}",
      };
    }

    return new FacilitatorVerifyResult { IsValid = false, UnreadableResponse = true, InvalidReason = "empty_verify_response" };
  }

  public async Task<FacilitatorSettleResult> SettleAsync(
    FacilitatorPaymentRequest facilitatorPaymentRequest,
    CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(facilitatorPaymentRequest);

    using HttpRequestMessage httpRequestMessage = new(HttpMethod.Post, "settle")
    {
      Content = JsonContent.Create(facilitatorPaymentRequest, options: JsonSerializerOptions),
    };
    await ApplyAuthAsync(httpRequestMessage, "settle", cancellationToken).ConfigureAwait(false);

    using HttpResponseMessage httpResponseMessage = await HttpClient
      .SendAsync(httpRequestMessage, cancellationToken)
      .ConfigureAwait(false);

    FacilitatorSettleResult? bodyFacilitatorSettleResult = await TryReadJsonAsync<FacilitatorSettleResult>(
        httpResponseMessage,
        cancellationToken)
      .ConfigureAwait(false);

    if (bodyFacilitatorSettleResult is not null)
    {
      return bodyFacilitatorSettleResult;
    }

    if (!httpResponseMessage.IsSuccessStatusCode)
    {
      return new FacilitatorSettleResult
      {
        Success = false,
        UnreadableResponse = true,
        ErrorReason = $"facilitator_http_{(int)httpResponseMessage.StatusCode}",
      };
    }

    return new FacilitatorSettleResult { Success = false, UnreadableResponse = true, ErrorReason = "empty_settle_response" };
  }

  private static async Task<T?> TryReadJsonAsync<T>(
    HttpResponseMessage httpResponseMessage,
    CancellationToken cancellationToken)
    where T : class
  {
    if (httpResponseMessage.Content is null)
    {
      return null;
    }

    long? length = httpResponseMessage.Content.Headers.ContentLength;
    if (length is 0)
    {
      return null;
    }

    try
    {
      return await httpResponseMessage.Content
        .ReadFromJsonAsync<T>(JsonSerializerOptions, cancellationToken)
        .ConfigureAwait(false);
    }
    catch (JsonException)
    {
      return null;
    }
  }

  private async Task ApplyAuthAsync(
    HttpRequestMessage httpRequestMessage,
    string path,
    CancellationToken cancellationToken)
  {
    if (CreateAuthHeaders is null)
    {
      return;
    }

    IReadOnlyDictionary<string, string> headers = await CreateAuthHeaders(path, cancellationToken)
      .ConfigureAwait(false);
    foreach ((string key, string value) in headers)
    {
      httpRequestMessage.Headers.TryAddWithoutValidation(key, value);
    }
  }

  public void Dispose()
  {
    if (OwnsHttp)
    {
      HttpClient.Dispose();
    }
  }
}
