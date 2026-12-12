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
// The request completes at headers, so the client never buffers a body. ValidateAsync does not
// read a 2xx body, so a slow or large body cannot block a valid save. A list body is read up to
// MaxListBodyBytes; a larger one is Malformed. A 401 or 403 body is read up to
// MaxRejectionBodyBytes and the rest is dropped. Other statuses are not read.
// The named client uses ChatTargetOutbound: no redirects, and ConnectCallback refuses blocked IPs.
// A blocked address or a 3xx returns EndpointBlocked and never echoes a resolved address.
// HttpClientName: Named SSRF-safe client, shared with Site and User chat completions.
#endregion

namespace TimeWarp.Architecture.Features.AgentChats;

internal sealed class ChatTargetProbe : IChatTargetProbe
{
  public const string HttpClientName = ChatTargetOutbound.HttpClientName;

  internal const string RejectedFallback = "The provider rejected the API key.";

  internal const int MaxListBodyBytes = 1024 * 1024;

  internal const int MaxRejectionBodyBytes = 4096;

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
    OneOf<(int Status, string? Body), SharedProblemDetails> sent = await SendModelsAsync(
        endpoint,
        apiKey,
        forList: false,
        cancellationToken)
      .ConfigureAwait(false);
    if (sent.TryPickT1(out SharedProblemDetails sharedProblemDetails, out (int Status, string? Body) modelsHttpResult))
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
    OneOf<(int Status, string? Body), SharedProblemDetails> sent = await SendModelsAsync(
        endpoint,
        apiKey,
        forList: true,
        cancellationToken)
      .ConfigureAwait(false);
    if (sent.TryPickT1(out SharedProblemDetails sharedProblemDetails, out (int Status, string? Body) modelsHttpResult))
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

  private async Task<OneOf<(int Status, string? Body), SharedProblemDetails>> SendModelsAsync(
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
        .SendAsync(httpRequestMessage, HttpCompletionOption.ResponseHeadersRead, budgetCancellationTokenSource.Token)
        .ConfigureAwait(false);
      int status = (int)httpResponseMessage.StatusCode;
      int maxBytes = status switch
      {
        >= 200 and < 300 => forList ? MaxListBodyBytes : 0,
        401 or 403 => MaxRejectionBodyBytes,
        _ => 0
      };
      string? body = maxBytes == 0
        ? null
        : await ReadCappedAsync(
            httpResponseMessage.Content,
            maxBytes,
            truncate: status is 401 or 403,
            budgetCancellationTokenSource.Token)
          .ConfigureAwait(false);
      return (status, body);
    }
    catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
    {
      throw;
    }
    catch (Exception exception) when (ChatTargetOutboundAddress.IsBlockedException(exception))
    {
      return UserChatTargetProblems.EndpointBlocked();
    }
    catch (Exception exception) when (exception is OperationCanceledException or HttpRequestException or IOException)
    {
      return forList ? UserChatTargetProblems.ListUnreachable() : UserChatTargetProblems.ProviderUnreachable();
    }
  }

  private static async Task<string?> ReadCappedAsync(
    HttpContent httpContent,
    int maxBytes,
    bool truncate,
    CancellationToken cancellationToken)
  {
    if (!truncate && httpContent.Headers.ContentLength > maxBytes)
    {
      return null;
    }

    Stream stream = await httpContent.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
    await using (stream.ConfigureAwait(false))
    {
      int limit = maxBytes + 1;
      byte[] buffer = System.Buffers.ArrayPool<byte>.Shared.Rent(limit);
      try
      {
        int total = 0;
        while (total < limit)
        {
          int read = await stream
            .ReadAsync(buffer.AsMemory(total, limit - total), cancellationToken)
            .ConfigureAwait(false);
          if (read == 0)
          {
            break;
          }

          total += read;
        }

        if (total > maxBytes)
        {
          if (!truncate)
          {
            return null;
          }

          total = maxBytes;
        }

        return Encoding.UTF8.GetString(buffer, 0, total);
      }
      finally
      {
        System.Buffers.ArrayPool<byte>.Shared.Return(buffer, clearArray: true);
      }
    }
  }

  private static SharedProblemDetails RejectionOrFailure(int status, string? body, string apiKey, bool forList)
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
