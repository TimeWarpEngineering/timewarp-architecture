#region Purpose
// Asks the target's provider whether a key is accepted before that target is stored.
#endregion

#region Design
// GET {endpoint}/models with Authorization: Bearer and a 10 second budget. The endpoint is the
// submitted one (trailing slashes removed), not AI:Endpoint, so a site or user target on another
// OpenAI-compatible provider is checked against that provider. The key is not placed in the URL and is not
// logged. 2xx accepts the key. 401 and 403 return the provider body with the key removed, capped,
// and flattened. Any other failure, including a timeout, does not save and uses a fixed sentence.
// The caller's cancellation still cancels. A timeout that the caller did not ask for is unreachable.
// The named client uses ChatTargetOutbound: no redirects, and ConnectCallback refuses blocked IPs.
// A blocked address or a 3xx returns EndpointBlocked and never echoes a resolved address.
// HttpClientName: Named SSRF-safe client, shared with Site and User chat completions.
#endregion

namespace TimeWarp.Architecture.Features.AgentChats;

internal sealed class ChatTargetProbe : IChatTargetProbe
{
  public const string HttpClientName = ChatTargetOutbound.HttpClientName;

  internal const string RejectedFallback = "The provider rejected the API key.";

  private static readonly TimeSpan Budget = TimeSpan.FromSeconds(10);

  private readonly IHttpClientFactory HttpClientFactory;

  public ChatTargetProbe(IHttpClientFactory httpClientFactory)
  {
    HttpClientFactory = httpClientFactory ?? throw new ArgumentNullException(nameof(httpClientFactory));
  }

  public async Task<OneOf<bool, SharedProblemDetails>> ValidateAsync(
    string endpoint,
    string apiKey,
    CancellationToken cancellationToken)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(endpoint);
    ArgumentException.ThrowIfNullOrWhiteSpace(apiKey);
    string url = ChatTargetFields.NormalizeEndpoint(endpoint) + "/models";
    using var budgetCancellationTokenSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
    budgetCancellationTokenSource.CancelAfter(Budget);
    try
    {
      HttpClient httpClient = HttpClientFactory.CreateClient(HttpClientName);
      using HttpRequestMessage httpRequestMessage = new(HttpMethod.Get, url);
      httpRequestMessage.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
      using HttpResponseMessage httpResponseMessage = await httpClient
        .SendAsync(httpRequestMessage, budgetCancellationTokenSource.Token)
        .ConfigureAwait(false);
      if (httpResponseMessage.IsSuccessStatusCode)
      {
        return true;
      }

      int status = (int)httpResponseMessage.StatusCode;
      if (status is >= 300 and < 400)
      {
        return UserChatTargetProblems.EndpointBlocked();
      }

      if (status is 401 or 403)
      {
        string body = await httpResponseMessage.Content.ReadAsStringAsync(budgetCancellationTokenSource.Token).ConfigureAwait(false);
        return UserChatTargetProblems.ProviderRejected(Scrub(body, apiKey));
      }

      return UserChatTargetProblems.ProviderUnreachable();
    }
    catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
    {
      throw;
    }
    catch (Exception exception) when (ChatTargetOutboundAddress.IsBlockedException(exception))
    {
      return UserChatTargetProblems.EndpointBlocked();
    }
    catch (Exception exception) when (exception is OperationCanceledException or HttpRequestException)
    {
      return UserChatTargetProblems.ProviderUnreachable();
    }
  }

  internal static string Scrub(string? body, string apiKey)
  {
    if (string.IsNullOrWhiteSpace(body))
    {
      return RejectedFallback;
    }

    string text = body.Replace(apiKey, "[redacted]", StringComparison.Ordinal);
    text = text.Replace("\r", " ", StringComparison.Ordinal).Replace("\n", " ", StringComparison.Ordinal).Trim();
    if (text.Length > 200)
    {
      text = text[..200].Trim();
    }

    if (text.Length == 0 || text.Contains(apiKey, StringComparison.Ordinal))
    {
      return RejectedFallback;
    }

    return text;
  }
}
