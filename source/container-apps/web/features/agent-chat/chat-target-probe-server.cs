#region Purpose
// Asks the target's provider whether a key is accepted, and lists its model ids, using that provider preset's request shape.
#endregion

#region Design
// The endpoint is the submitted one (trailing slashes removed), not AI:Endpoint, so a site or user
// target on another provider is checked against that provider. ChatTargetProviders.ShapeFor picks
// the preset's ChatTargetRequestShape from that endpoint; Other is plain OpenAI-compatible. Every
// request sends Authorization: Bearer plus the shape's headers. The key is never in the URL and is
// not logged. One 10 second budget covers the whole call, including every list page.
// ValidateAsync calls GET {endpoint}{ValidatePath}; 2xx accepts the key and its body is not read,
// so a slow or large body cannot block a valid save. ListModelsAsync calls GET {endpoint}/models
// with the shape's ListQuery, parses data[].id, strips ModelIdPrefix, and returns sorted unique
// ids. With PageAfterParameter set, has_more true and a last_id fetch the next page, up to
// MaxListPages. 404 or 501 on the first list page is a non-blocking NotSupported; a malformed or
// oversized 2xx body is Malformed.
// Status mapping (RejectionOrFailure): 3xx is EndpointBlocked. 401 and 403 are ProviderRejected and
// any other 4xx is ProviderRefused; both carry the provider body read up to MaxRejectionBodyBytes,
// with the key removed, capped, and flattened (Scrub). 5xx, a timeout the caller did not ask for,
// and transport failures are unreachable. The caller's cancellation still cancels. Requests
// complete at headers, so the client never buffers a body. A list body is read up to
// MaxListBodyBytes; a larger one is Malformed.
// The named client uses ChatTargetOutbound: no redirects, and ConnectCallback refuses blocked IPs.
// A blocked address or a 3xx returns EndpointBlocked and never echoes a resolved address.
// HttpClientName: Named SSRF-safe client, shared with Site and User chat completions.
#endregion

namespace TimeWarp.Architecture.Features.AgentChats;

internal sealed class ChatTargetProbe : IChatTargetProbe
{
  public const string HttpClientName = ChatTargetOutbound.HttpClientName;

  internal const string RejectedFallback = "The provider rejected the API key.";

  internal const string RefusedFallback = "The provider refused the request.";

  internal const int MaxListBodyBytes = 1024 * 1024;

  internal const int MaxRejectionBodyBytes = 4096;

  internal const int MaxListPages = 10;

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
    ChatTargetRequestShape chatTargetRequestShape = ChatTargetProviders.ShapeFor(endpoint);
    string url = ChatTargetFields.NormalizeEndpoint(endpoint) + chatTargetRequestShape.ValidatePath;
    using var budgetCancellationTokenSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
    budgetCancellationTokenSource.CancelAfter(Budget);
    OneOf<(int Status, string? Body), SharedProblemDetails> sent = await SendAsync(
        url,
        chatTargetRequestShape,
        apiKey,
        forList: false,
        budgetCancellationTokenSource.Token,
        cancellationToken)
      .ConfigureAwait(false);
    if (sent.TryPickT1(out SharedProblemDetails sharedProblemDetails, out (int Status, string? Body) httpResult))
    {
      return sharedProblemDetails;
    }

    if (httpResult.Status is >= 200 and < 300)
    {
      return true;
    }

    return RejectionOrFailure(httpResult.Status, httpResult.Body, apiKey, forList: false);
  }

  public async Task<OneOf<ChatTargetModelList, SharedProblemDetails>> ListModelsAsync(
    string endpoint,
    string apiKey,
    CancellationToken cancellationToken)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(endpoint);
    ArgumentException.ThrowIfNullOrWhiteSpace(apiKey);
    ChatTargetRequestShape chatTargetRequestShape = ChatTargetProviders.ShapeFor(endpoint);
    string modelsUrl = ChatTargetFields.NormalizeEndpoint(endpoint) + ChatTargetRequestShape.ModelsPath;
    using var budgetCancellationTokenSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
    budgetCancellationTokenSource.CancelAfter(Budget);
    List<string> ids = [];
    string? afterId = null;
    for (int page = 0; page < MaxListPages; page++)
    {
      string url = ListUrl(modelsUrl, chatTargetRequestShape, afterId);
      OneOf<(int Status, string? Body), SharedProblemDetails> sent = await SendAsync(
          url,
          chatTargetRequestShape,
          apiKey,
          forList: true,
          budgetCancellationTokenSource.Token,
          cancellationToken)
        .ConfigureAwait(false);
      if (sent.TryPickT1(out SharedProblemDetails sharedProblemDetails, out (int Status, string? Body) httpResult))
      {
        return sharedProblemDetails;
      }

      if (httpResult.Status is < 200 or >= 300)
      {
        if (page == 0 && httpResult.Status is 404 or 501)
        {
          return ChatTargetModelList.NotSupported();
        }

        return RejectionOrFailure(httpResult.Status, httpResult.Body, apiKey, forList: true);
      }

      ModelPage? modelPage = ParsePage(httpResult.Body);
      if (modelPage is null)
      {
        return ChatTargetModelList.Malformed();
      }

      ids.AddRange(modelPage.Ids);
      if (chatTargetRequestShape.PageAfterParameter is null
        || !modelPage.HasMore
        || string.IsNullOrWhiteSpace(modelPage.LastId)
        || string.Equals(modelPage.LastId, afterId, StringComparison.Ordinal))
      {
        break;
      }

      afterId = modelPage.LastId;
    }

    return ChatTargetModelList.Loaded(Normalize(ids, chatTargetRequestShape));
  }

  internal static ChatTargetModelList ParseModels(string? body) =>
    ParseModels(body, ChatTargetRequestShape.OpenAiCompatibleChatTargetRequestShape);

  internal static ChatTargetModelList ParseModels(string? body, ChatTargetRequestShape chatTargetRequestShape)
  {
    ArgumentNullException.ThrowIfNull(chatTargetRequestShape);
    ModelPage? modelPage = ParsePage(body);
    return modelPage is null
      ? ChatTargetModelList.Malformed()
      : ChatTargetModelList.Loaded(Normalize(modelPage.Ids, chatTargetRequestShape));
  }

  private static string ListUrl(string modelsUrl, ChatTargetRequestShape chatTargetRequestShape, string? afterId)
  {
    List<string> parameters = [];
    if (chatTargetRequestShape.ListQuery is not null)
    {
      parameters.Add(chatTargetRequestShape.ListQuery);
    }

    if (afterId is not null && chatTargetRequestShape.PageAfterParameter is not null)
    {
      parameters.Add(chatTargetRequestShape.PageAfterParameter + "=" + Uri.EscapeDataString(afterId));
    }

    return parameters.Count == 0 ? modelsUrl : modelsUrl + "?" + string.Join("&", parameters);
  }

  private static List<string> Normalize(IEnumerable<string> ids, ChatTargetRequestShape chatTargetRequestShape)
  {
    HashSet<string> seen = new(StringComparer.OrdinalIgnoreCase);
    List<string> models = [];
    foreach (string id in ids)
    {
      string trimmed = id.Trim();
      string? prefix = chatTargetRequestShape.ModelIdPrefix;
      if (prefix is not null
        && trimmed.Length > prefix.Length
        && trimmed.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
      {
        trimmed = trimmed[prefix.Length..].Trim();
      }

      if (trimmed.Length > 0 && seen.Add(trimmed))
      {
        models.Add(trimmed);
      }
    }

    models.Sort(StringComparer.OrdinalIgnoreCase);
    return models;
  }

  private static ModelPage? ParsePage(string? body)
  {
    if (string.IsNullOrWhiteSpace(body))
    {
      return null;
    }

    try
    {
      using var jsonDocument = JsonDocument.Parse(body);
      JsonElement rootJsonElement = jsonDocument.RootElement;
      if (rootJsonElement.ValueKind != JsonValueKind.Object
        || !rootJsonElement.TryGetProperty("data", out JsonElement dataJsonElement)
        || dataJsonElement.ValueKind != JsonValueKind.Array)
      {
        return null;
      }

      List<string> ids = [];
      foreach (JsonElement itemJsonElement in dataJsonElement.EnumerateArray())
      {
        if (itemJsonElement.ValueKind != JsonValueKind.Object
          || !itemJsonElement.TryGetProperty("id", out JsonElement idJsonElement)
          || idJsonElement.ValueKind != JsonValueKind.String)
        {
          continue;
        }

        string? id = idJsonElement.GetString();
        if (!string.IsNullOrWhiteSpace(id))
        {
          ids.Add(id);
        }
      }

      bool hasMore = rootJsonElement.TryGetProperty("has_more", out JsonElement hasMoreJsonElement)
        && hasMoreJsonElement.ValueKind == JsonValueKind.True;
      string? lastId = rootJsonElement.TryGetProperty("last_id", out JsonElement lastIdJsonElement)
        && lastIdJsonElement.ValueKind == JsonValueKind.String
          ? lastIdJsonElement.GetString()
          : null;
      return new ModelPage(ids, hasMore, lastId);
    }
    catch (JsonException)
    {
      return null;
    }
  }

  private async Task<OneOf<(int Status, string? Body), SharedProblemDetails>> SendAsync(
    string url,
    ChatTargetRequestShape chatTargetRequestShape,
    string apiKey,
    bool forList,
    CancellationToken budgetCancellationToken,
    CancellationToken cancellationToken)
  {
    try
    {
      HttpClient httpClient = HttpClientFactory.CreateClient(HttpClientName);
      using HttpRequestMessage httpRequestMessage = new(HttpMethod.Get, url);
      httpRequestMessage.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
      foreach (KeyValuePair<string, string> headerKeyValuePair in chatTargetRequestShape.Headers)
      {
        httpRequestMessage.Headers.TryAddWithoutValidation(headerKeyValuePair.Key, headerKeyValuePair.Value);
      }

      using HttpResponseMessage httpResponseMessage = await httpClient
        .SendAsync(httpRequestMessage, HttpCompletionOption.ResponseHeadersRead, budgetCancellationToken)
        .ConfigureAwait(false);
      int status = (int)httpResponseMessage.StatusCode;
      bool refusal = status is >= 400 and < 500 && !(forList && status == 404);
      int maxBytes = status switch
      {
        >= 200 and < 300 => forList ? MaxListBodyBytes : 0,
        _ when refusal => MaxRejectionBodyBytes,
        _ => 0
      };
      string? body = maxBytes == 0
        ? null
        : await ReadCappedAsync(
            httpResponseMessage.Content,
            maxBytes,
            truncate: refusal,
            budgetCancellationToken)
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

    if (status is >= 400 and < 500)
    {
      return UserChatTargetProblems.ProviderRefused(Scrub(body, apiKey, RefusedFallback));
    }

    return forList ? UserChatTargetProblems.ListUnreachable() : UserChatTargetProblems.ProviderUnreachable();
  }

  internal static string Scrub(string? body, string apiKey) => Scrub(body, apiKey, RejectedFallback);

  internal static string Scrub(string? body, string apiKey, string fallback)
  {
    if (string.IsNullOrWhiteSpace(body))
    {
      return fallback;
    }

    string text = body.Replace(apiKey, "[redacted]", StringComparison.Ordinal);
    text = text.Replace("\r", " ", StringComparison.Ordinal).Replace("\n", " ", StringComparison.Ordinal).Trim();
    if (text.Length > 200)
    {
      text = text[..200].Trim();
    }

    if (text.Length == 0 || text.Contains(apiKey, StringComparison.Ordinal))
    {
      return fallback;
    }

    return text;
  }

  private sealed record ModelPage(List<string> Ids, bool HasMore, string? LastId);
}
