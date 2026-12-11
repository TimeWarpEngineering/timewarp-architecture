#region Purpose
// Asks xAI whether a key is accepted before that key is stored.
#endregion

#region Design
// GET {endpoint}/models with Authorization: Bearer. The key is not placed in the URL and is not
// logged. 2xx accepts the key. 401 and 403 return the provider body with the key removed, capped,
// and flattened. Any other failure, including a timeout, does not save and uses a fixed sentence.
// The caller's cancellation still cancels. A timeout that the caller did not ask for is unreachable.
// HttpClientName: Named client. The key is a header, not a client default.
#endregion

namespace TimeWarp.Architecture.Features.AgentChats;

internal sealed class ChatTargetProbe : IChatTargetProbe
{
  public const string HttpClientName = "chat-target-probe";

  private static readonly TimeSpan Budget = TimeSpan.FromSeconds(10);

  private readonly IHttpClientFactory HttpClientFactory;
  private readonly IOptionsMonitor<AiChatOptions> OptionsOptionsMonitor;

  public ChatTargetProbe(IHttpClientFactory httpClientFactory, IOptionsMonitor<AiChatOptions> optionsMonitor)
  {
    HttpClientFactory = httpClientFactory ?? throw new ArgumentNullException(nameof(httpClientFactory));
    OptionsOptionsMonitor = optionsMonitor ?? throw new ArgumentNullException(nameof(optionsMonitor));
  }

  public async Task<OneOf<bool, SharedProblemDetails>> ValidateAsync(
    string apiKey,
    CancellationToken cancellationToken)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(apiKey);
    string endpoint = OptionsOptionsMonitor.CurrentValue.Endpoint;
    if (string.IsNullOrWhiteSpace(endpoint))
    {
      endpoint = AiChatDefaults.DefaultEndpoint;
    }

    string url = endpoint.TrimEnd('/') + "/models";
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
    catch (Exception exception) when (exception is OperationCanceledException or HttpRequestException)
    {
      return UserChatTargetProblems.ProviderUnreachable();
    }
  }

  internal static string Scrub(string? body, string apiKey)
  {
    if (string.IsNullOrWhiteSpace(body))
    {
      return "xAI rejected the API key.";
    }

    string text = body.Replace(apiKey, "[redacted]", StringComparison.Ordinal);
    text = text.Replace("\r", " ", StringComparison.Ordinal).Replace("\n", " ", StringComparison.Ordinal).Trim();
    if (text.Length > 200)
    {
      text = text[..200].Trim();
    }

    if (text.Length == 0 || text.Contains(apiKey, StringComparison.Ordinal))
    {
      return "xAI rejected the API key.";
    }

    return text;
  }
}
