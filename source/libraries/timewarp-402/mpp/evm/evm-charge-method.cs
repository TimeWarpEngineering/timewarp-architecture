#region Purpose
// The MPP evm charge method with the hash credential: the client broadcasts an ERC-20 transfer and the server checks its receipt.
#endregion

#region Design
// draft-evm-charge-00 sections 5.5 and 6.4. Request: amount (base units), currency (token),
// recipient (PayTo), description, externalId (the resource path, so a hash challenge names what
// it pays for), and methodDetails {chainId, credentialTypes ["hash"], decimals}.
// Verification, after MppRail checked binding, expiry, and the spent-key pre-check: read the
// receipt (a lookup failure or an unknown hash is verification-failed and spends nothing, so the
// client retries the same hash); require the challenge chain (the draft leaves that to the
// implementer; a node on another chain must not vouch), status 1, the configured confirmation
// depth, and a block timestamp not earlier than the challenge's issue time minus ClockSkew
// (card rule: a transfer made before the challenge cannot pay it; the draft has no timing rule);
// then a Transfer(address,address,uint256) log emitted by currency whose to topic is recipient
// and whose value equals amount exactly (draft 6.4 step 4 says equal; the card said at least).
// Addresses compare as 20-byte values (case-insensitive hex). The payer is the log's from topic.
// The receipt adds chainId. Replay key: evm:<chainId>:<lowercase hash>. Every challenge carries
// the same request (IssueRequestAsync returns it as built), so an echoed request must equal it.
#endregion

namespace TimeWarp.X402;

public sealed class EvmChargeMethod : IMppMethod
{
  public const string TransferTopic = "0xddf252ad1be2c89b69c2b068fc378daa952ba7f163c4a11628f55a4df523b3ef";

  private const int MaxDecimals = 18;

  private readonly IEvmReceiptReader EvmReceiptReader;

  public EvmChargeMethod(IEvmReceiptReader evmReceiptReader)
  {
    EvmReceiptReader = evmReceiptReader ?? throw new ArgumentNullException(nameof(evmReceiptReader));
  }

  public string Name => EvmChargeOptions.MethodName;

  public MppChargeRequest? BuildChargeRequest(PaymentOptions paymentOptions, MppMethodOptions mppMethodOptions)
  {
    ArgumentNullException.ThrowIfNull(paymentOptions);
    if (mppMethodOptions is not EvmChargeOptions evmChargeOptions
      || !EvmNetworks.IsAddress(evmChargeOptions.Currency)
      || !PayToValidator.IsValid(paymentOptions.PayTo)
      || !EvmChargeOptions.SupportsChain(evmChargeOptions.ChainId)
      || evmChargeOptions.RpcUri is null)
    {
      return null;
    }

    string? amount = ToBaseUnits(paymentOptions.Price, evmChargeOptions.Decimals);
    if (amount is null)
    {
      return null;
    }

    JsonObject requestJsonObject = new()
    {
      ["amount"] = amount,
      ["currency"] = evmChargeOptions.Currency,
      ["recipient"] = paymentOptions.PayTo,
      ["externalId"] = paymentOptions.Resource,
      ["methodDetails"] = new JsonObject
      {
        ["chainId"] = evmChargeOptions.ChainId,
        ["credentialTypes"] = new JsonArray(EvmChargeOptions.HashCredentialType),
        ["decimals"] = evmChargeOptions.Decimals,
      },
    };
    if (!string.IsNullOrWhiteSpace(paymentOptions.Description))
    {
      requestJsonObject["description"] = paymentOptions.Description;
    }

    return new MppChargeRequest(requestJsonObject, amount, evmChargeOptions.Currency);
  }

  public Task<JsonObject?> IssueRequestAsync(
    MppChargeRequest mppChargeRequest,
    MppMethodOptions mppMethodOptions,
    DateTimeOffset issuedAt,
    DateTimeOffset expiresAt,
    CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(mppChargeRequest);
    return Task.FromResult(mppMethodOptions is EvmChargeOptions evmChargeOptions && EvmChargeOptions.SupportsChain(evmChargeOptions.ChainId)
      ? mppChargeRequest.RequestJsonObject : null);
  }

  public bool IsIssuedRequest(JsonObject issuedRequestJsonObject, MppChargeRequest mppChargeRequest)
  {
    ArgumentNullException.ThrowIfNull(issuedRequestJsonObject);
    ArgumentNullException.ThrowIfNull(mppChargeRequest);
    return string.Equals(
      JsonCanonicalizer.Canonicalize(issuedRequestJsonObject),
      JsonCanonicalizer.Canonicalize(mppChargeRequest.RequestJsonObject),
      StringComparison.Ordinal);
  }

  public string? GetReplayKey(MppCredential mppCredential, MppMethodOptions mppMethodOptions)
  {
    ArgumentNullException.ThrowIfNull(mppCredential);
    if (mppMethodOptions is not EvmChargeOptions evmChargeOptions
      || !EvmChargeOptions.SupportsChain(evmChargeOptions.ChainId))
    {
      return null;
    }

    string? transactionHash = ReadHash(mppCredential.Payload);
    return transactionHash is null
      ? null
      : "evm:" + evmChargeOptions.ChainId.ToString(CultureInfo.InvariantCulture) + ":" + transactionHash;
  }

  public async Task<MppMethodVerification> VerifyAsync(MppVerificationRequest mppVerificationRequest, CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(mppVerificationRequest);
    if (mppVerificationRequest.MppMethodOptions is not EvmChargeOptions evmChargeOptions
      || !EvmChargeOptions.SupportsChain(evmChargeOptions.ChainId))
    {
      return Failed("method_options_mismatch");
    }

    string? transactionHash = ReadHash(mppVerificationRequest.MppCredential.Payload);
    if (transactionHash is null)
    {
      return new MppMethodRejected(MppProblemTypes.InvalidPayload, "payload_not_hash");
    }

    EvmTransactionReceipt? evmTransactionReceipt;
    try
    {
      evmTransactionReceipt = await EvmReceiptReader
        .GetReceiptAsync(evmChargeOptions.RpcUri, transactionHash, cancellationToken)
        .ConfigureAwait(false);
    }
    catch (HttpRequestException)
    {
      return Failed("receipt_lookup_failed");
    }
    catch (EvmRpcException)
    {
      return Failed("receipt_lookup_failed");
    }
    catch (JsonException)
    {
      return Failed("receipt_lookup_failed");
    }
    catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
    {
      return Failed("receipt_lookup_timeout");
    }

    if (evmTransactionReceipt is null)
    {
      return Failed("transaction_not_found");
    }

    return Check(evmTransactionReceipt, mppVerificationRequest, evmChargeOptions, transactionHash);
  }

  public static string? ToBaseUnits(string? price, int decimals)
  {
    if (decimals is < 0 or > MaxDecimals || !PaymentPrice.TryParseMajorUnits(price, out decimal majorUnits))
    {
      return null;
    }

    decimal scale = 1m;
    for (int index = 0; index < decimals; index++)
    {
      scale *= 10m;
    }

    decimal baseUnits;
    try
    {
      baseUnits = majorUnits * scale;
    }
    catch (OverflowException)
    {
      return null;
    }

    if (baseUnits != decimal.Truncate(baseUnits) || baseUnits <= 0m)
    {
      return null;
    }

    return decimal.Truncate(baseUnits).ToString("0", CultureInfo.InvariantCulture);
  }

  private static MppMethodVerification Check(
    EvmTransactionReceipt evmTransactionReceipt,
    MppVerificationRequest mppVerificationRequest,
    EvmChargeOptions evmChargeOptions,
    string transactionHash)
  {
    if (evmTransactionReceipt.ChainId != evmChargeOptions.ChainId)
    {
      return Failed("wrong_chain");
    }

    if (!evmTransactionReceipt.Succeeded)
    {
      return Failed("transaction_failed");
    }

    long confirmations = evmTransactionReceipt.LatestBlockNumber - evmTransactionReceipt.BlockNumber + 1;
    if (confirmations < Math.Max(1, evmChargeOptions.Confirmations))
    {
      return Failed("transaction_unconfirmed");
    }

    if (evmTransactionReceipt.BlockTimestamp < mppVerificationRequest.IssuedAt - evmChargeOptions.ClockSkew)
    {
      return Failed("transaction_predates_challenge");
    }

    JsonElement requestJsonElement = mppVerificationRequest.Request;
    string? amountText = ReadString(requestJsonElement, "amount");
    string? currency = ReadString(requestJsonElement, "currency");
    string? recipient = ReadString(requestJsonElement, "recipient");
    if (amountText is null || currency is null || recipient is null
      || !BigInteger.TryParse(amountText, NumberStyles.None, CultureInfo.InvariantCulture, out BigInteger amountBigInteger))
    {
      return Failed("request_incomplete");
    }

    string failure = "token_mismatch";
    foreach (EvmLog evmLog in evmTransactionReceipt.Logs)
    {
      if (!SameHex(evmLog.Address, currency)
        || evmLog.Topics.Count != 3
        || !string.Equals(evmLog.Topics[0], TransferTopic, StringComparison.OrdinalIgnoreCase))
      {
        continue;
      }

      if (!SameHex(TopicAddress(evmLog.Topics[2]), recipient))
      {
        failure = "recipient_mismatch";
        continue;
      }

      if (ParseUint(evmLog.Data) != amountBigInteger)
      {
        failure = "amount_mismatch";
        continue;
      }

      JsonObject receiptJsonObject = new() { ["chainId"] = evmChargeOptions.ChainId };
      return new MppMethodVerified(transactionHash, TopicAddress(evmLog.Topics[1]), receiptJsonObject);
    }

    return Failed(failure);
  }

  private static MppMethodRejected Failed(string reason) => new(MppProblemTypes.VerificationFailed, reason);

  private static string? ReadHash(JsonElement payload)
  {
    if (payload.ValueKind != JsonValueKind.Object
      || !string.Equals(ReadString(payload, "type"), EvmChargeOptions.HashCredentialType, StringComparison.Ordinal))
    {
      return null;
    }

    string? hash = ReadString(payload, "hash");
    return EvmNetworks.IsTransactionHash(hash) ? hash!.ToLowerInvariant() : null;
  }

  private static string? ReadString(JsonElement jsonElement, string name) =>
    jsonElement.ValueKind == JsonValueKind.Object
      && jsonElement.TryGetProperty(name, out JsonElement valueJsonElement)
      && valueJsonElement.ValueKind == JsonValueKind.String
      ? valueJsonElement.GetString()
      : null;

  private static string TopicAddress(string topic) =>
    topic.Length >= 40 ? "0x" + topic[^40..] : topic;

  private static bool SameHex(string? left, string? right) =>
    left is not null && right is not null
      && string.Equals(Strip(left), Strip(right), StringComparison.OrdinalIgnoreCase);

  private static string Strip(string value) =>
    value.StartsWith("0x", StringComparison.OrdinalIgnoreCase) ? value[2..] : value;

  private static BigInteger ParseUint(string data)
  {
    string hex = Strip(data);
    if (hex.Length == 0)
    {
      return BigInteger.MinusOne;
    }

    return BigInteger.TryParse("0" + hex, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out BigInteger valueBigInteger)
      ? valueBigInteger
      : BigInteger.MinusOne;
  }
}
