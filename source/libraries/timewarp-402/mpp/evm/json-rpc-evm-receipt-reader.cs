#region Purpose
// Reads a transaction receipt over Ethereum JSON-RPC (eth_chainId, eth_getTransactionReceipt, eth_blockNumber, eth_getBlockByNumber).
#endregion

#region Design
// Four sequential POSTs of JSON-RPC 2.0 to the configured URL (a public Base RPC or a provider
// URL; read-only, no key material). eth_chainId lets the evm method refuse a node on the wrong
// chain. A JSON-RPC error member or a malformed result throws EvmRpcException; HTTP failures
// surface as HttpRequestException. No retries: the client retries the credential.
// The HttpClient is supplied by the host so handlers and timeouts are the host's; this type does
// not own or dispose it. The Func overload asks for a client per call (IHttpClientFactory), so a
// singleton reader still picks up handler rotation.
#endregion

namespace TimeWarp.X402;

public sealed class JsonRpcEvmReceiptReader : IEvmReceiptReader
{
  private readonly Func<HttpClient> CreateHttpClient;

  public JsonRpcEvmReceiptReader(HttpClient httpClient)
  {
    ArgumentNullException.ThrowIfNull(httpClient);
    CreateHttpClient = () => httpClient;
  }

  public JsonRpcEvmReceiptReader(Func<HttpClient> createHttpClient)
  {
    CreateHttpClient = createHttpClient ?? throw new ArgumentNullException(nameof(createHttpClient));
  }

  public async Task<EvmTransactionReceipt?> GetReceiptAsync(Uri rpcUri, string transactionHash, CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(rpcUri);
    ArgumentException.ThrowIfNullOrWhiteSpace(transactionHash);

    long chainId = ParseQuantity(await CallAsync(rpcUri, "eth_chainId", [], cancellationToken).ConfigureAwait(false));
    JsonElement receiptJsonElement = await CallAsync(rpcUri, "eth_getTransactionReceipt", [transactionHash], cancellationToken).ConfigureAwait(false);
    if (receiptJsonElement.ValueKind == JsonValueKind.Null)
    {
      return null;
    }

    if (receiptJsonElement.ValueKind != JsonValueKind.Object)
    {
      throw new EvmRpcException("eth_getTransactionReceipt returned a non-object result.");
    }

    string blockNumberHex = ReadString(receiptJsonElement, "blockNumber")
      ?? throw new EvmRpcException("Receipt has no blockNumber.");
    long blockNumber = ParseQuantity(blockNumberHex);
    long latestBlockNumber = ParseQuantity(await CallAsync(rpcUri, "eth_blockNumber", [], cancellationToken).ConfigureAwait(false));
    JsonElement blockJsonElement = await CallAsync(rpcUri, "eth_getBlockByNumber", [blockNumberHex, false], cancellationToken).ConfigureAwait(false);
    if (blockJsonElement.ValueKind != JsonValueKind.Object)
    {
      throw new EvmRpcException("eth_getBlockByNumber returned no block.");
    }

    long timestampSeconds = ParseQuantity(ReadString(blockJsonElement, "timestamp"));
    List<EvmLog> evmLogs = [];
    if (receiptJsonElement.TryGetProperty("logs", out JsonElement logsJsonElement) && logsJsonElement.ValueKind == JsonValueKind.Array)
    {
      foreach (JsonElement logJsonElement in logsJsonElement.EnumerateArray())
      {
        List<string> topics = [];
        if (logJsonElement.TryGetProperty("topics", out JsonElement topicsJsonElement) && topicsJsonElement.ValueKind == JsonValueKind.Array)
        {
          topics.AddRange(topicsJsonElement.EnumerateArray().Select(static topic => topic.GetString() ?? ""));
        }

        evmLogs.Add(new EvmLog(ReadString(logJsonElement, "address") ?? "", topics, ReadString(logJsonElement, "data") ?? "0x"));
      }
    }

    return new EvmTransactionReceipt
    {
      TransactionHash = ReadString(receiptJsonElement, "transactionHash") ?? transactionHash,
      ChainId = chainId,
      Succeeded = string.Equals(ReadString(receiptJsonElement, "status"), "0x1", StringComparison.OrdinalIgnoreCase),
      BlockNumber = blockNumber,
      BlockTimestamp = DateTimeOffset.FromUnixTimeSeconds(timestampSeconds),
      LatestBlockNumber = latestBlockNumber,
      From = ReadString(receiptJsonElement, "from"),
      Logs = evmLogs,
    };
  }

  private async Task<JsonElement> CallAsync(Uri rpcUri, string method, object[] parameters, CancellationToken cancellationToken)
  {
    JsonObject requestJsonObject = new()
    {
      ["jsonrpc"] = "2.0",
      ["id"] = 1,
      ["method"] = method,
      ["params"] = JsonSerializer.SerializeToNode(parameters),
    };

    using HttpRequestMessage httpRequestMessage = new(HttpMethod.Post, rpcUri)
    {
      Content = new StringContent(requestJsonObject.ToJsonString(), Encoding.UTF8, "application/json"),
    };
    using HttpResponseMessage httpResponseMessage = await CreateHttpClient().SendAsync(httpRequestMessage, cancellationToken).ConfigureAwait(false);
    httpResponseMessage.EnsureSuccessStatusCode();
    string body = await httpResponseMessage.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
    using var jsonDocument = JsonDocument.Parse(body);
    JsonElement rootJsonElement = jsonDocument.RootElement;
    if (rootJsonElement.TryGetProperty("error", out JsonElement errorJsonElement) && errorJsonElement.ValueKind != JsonValueKind.Null)
    {
      throw new EvmRpcException($"{method} failed: {errorJsonElement.GetRawText()}");
    }

    if (!rootJsonElement.TryGetProperty("result", out JsonElement resultJsonElement))
    {
      throw new EvmRpcException($"{method} returned no result.");
    }

    return resultJsonElement.Clone();
  }

  private static long ParseQuantity(JsonElement jsonElement) =>
    jsonElement.ValueKind == JsonValueKind.String
      ? ParseQuantity(jsonElement.GetString())
      : throw new EvmRpcException("Expected a hex quantity string.");

  private static long ParseQuantity(string? hex)
  {
    if (hex?.StartsWith("0x", StringComparison.OrdinalIgnoreCase) != true
      || !long.TryParse(hex.AsSpan(2), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out long value))
    {
      throw new EvmRpcException($"Not a hex quantity: {hex}");
    }

    return value;
  }

  private static string? ReadString(JsonElement jsonElement, string name) =>
    jsonElement.TryGetProperty(name, out JsonElement valueJsonElement) && valueJsonElement.ValueKind == JsonValueKind.String
      ? valueJsonElement.GetString()
      : null;
}
