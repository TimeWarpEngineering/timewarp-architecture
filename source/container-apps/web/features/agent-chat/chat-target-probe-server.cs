#region Purpose
// Asks the target's provider whether a key is accepted, and parses GET {endpoint}/models into ids.
#endregion

#region Design
// GET {endpoint}/models with Authorization: Bearer and a 10 second budget. The endpoint is the
// submitted one (trailing slashes removed), not AI:Endpoint, so a site or user target on another
// OpenAI-compatible provider is checked against that provider. The key is not placed in the URL and is not
// logged. 2xx accepts the key. 401 and 403 return the provider body with the key removed, capped,
// and flattened. Any other failure, including a timeout, does not save and uses a fixed sentence.
// ListModelsAsync reuses that call: 2xx parses data[].id (sorted, unique); 404 and 501 are a
// non-blocking empty list; a malformed 2xx body is the same. The caller's cancellation still
// cancels. A timeout that the caller did not ask for is unreachable.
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
    OneOf<(int Status, string Body), SharedProblemDetails> sent = await SendModelsAsync(
        endpoint,
        apiKey,
        forList: false,
        cancellationToken)
      .ConfigureAwait(false);
    if (sent.TryPickT1(out SharedProblemDetails sharedProblemDetails, out (int Status, string Body) modelsHttpResult))
    {
      return sharedProblemDetails;
    }

    if (modelsHttpResult.Status is >= 200 and < 300)
    {
      return true;
    }

    return RejectionOrFailure(modelsHttpResult.Status, modelsHttpResult.Body, apiKey, forList: false);
  }

  public async Task<OneOf<ChatTargetModelList, SharedProblemDetails>> ListModelsAsync(
    string endpoint,
    string apiKey,
    CancellationToken cancellationToken)
  {
    OneOf<(int Status, string Body), SharedProblemDetails> sent = await SendModelsAsync(
        endpoint,
        apiKey,
        forList: true,
        cancellationToken)
      .ConfigureAwait(false);
    if (sent.TryPickT1(out SharedProblemDetails sharedProblemDetails, out (int Status, string Body) modelsHttpResult))
    {
      return sharedProblemDetails;
    }

    if (modelsHttpResult.Status is >= 200 and < 300)
    {
      return ParseModels(modelsHttpResult.Body);
    }

    if (modelsHttpResult.Status is 404 or 501)
    {
      return ChatTargetModelList.NotSupported();
    }

    return RejectionOrFailure(modelsHttpResult.Status, modelsHttpResult.Body, apiKey, forList: true);
  }

  internal static ChatTargetModelList ParseModels(string? body)
  {
    if (string.IsNullOrWhiteSpace(body))
    {
      return ChatTargetModelList.Malformed();
    }

    try
    {
      using var jsonDocument = JsonDocument.Parse(body);
      JsonElement rootJsonElement = jsonDocument.RootElement;
      if (rootJsonElement.ValueKind != JsonValueKind.Object
        || !rootJsonElement.TryGetProperty("data", out JsonElement dataJsonElement)
        || dataJsonElement.ValueKind != JsonValueKind.Array)
      {
        return ChatTargetModelList.Malformed();
      }

      HashSet<string> seen = new(StringComparer.OrdinalIgnoreCase);
      List<string> models = [];
      foreach (JsonElement itemJsonElement in dataJsonElement.EnumerateArray())
      {
        if (itemJsonElement.ValueKind != JsonValueKind.Object
          || !itemJsonElement.TryGetProperty("id", out JsonElement idJsonElement)
          || idJsonElement.ValueKind != JsonValueKind.String)
        {
          continue;
        }

        string? id = idJsonElement.GetString();
        if (string.IsNullOrWhiteSpace(id))
        {
          continue;
        }

        string trimmed = id.Trim();
        if (seen.Add(trimmed))
        {
          models.Add(trimmed);
        }
      }

      models.Sort(StringComparer.OrdinalIgnoreCase);
      return ChatTargetModelList.Loaded(models);
    }
    catch (JsonException)
    {
      return ChatTargetModelList.Malformed();
    }
  }

  private async Task<OneOf<(int Status, string Body), SharedProblemDetails>> SendModelsAsync(
    string endpoint,
    string apiKey,
    bool forList,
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
      string body = await httpResponseMessage.Content
        .ReadAsStringAsync(budgetCancellationTokenSource.Token)
        .ConfigureAwait(false);
      return ((int)httpResponseMessage.StatusCode, body);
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
      return forList ? UserChatTargetProblems.ListUnreachable() : UserChatTargetProblems.ProviderUnreachable();
    }
  }

  private static SharedProblemDetails RejectionOrFailure(int status, string body, string apiKey, bool forList)
  {
    if (status is >= 300 and < 400)
    {
      return UserChatTargetProblems.EndpointBlocked();
    }

    if (status is 401 or 403)
    {
      return UserChatTargetProblems.ProviderRejected(Scrub(body, apiKey));
    }

    return forList ? UserChatTargetProblems.ListUnreachable() : UserChatTargetProblems.ProviderUnreachable();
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
