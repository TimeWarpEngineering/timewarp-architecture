#region Purpose
// Settle a signed EIP-3009 authorization through an x402 facilitator and check the actual ERC-20 transfer.
#endregion

#region Design
// MppRail authenticates the challenge before verification. Only an authorization from the
// transfer sender can settle. A public transaction hash is never a credential (draft-evm-charge-00
// section 10.4). Use the signed nonce and payer to find a previous submission.
// Spend the transaction hash atomically, including across distinct authorizations.
// Share verification and submission per replay key. Cancellation stops only the caller waiting.
// Finish submission even if the caller disconnects. The facilitator HTTP timeout still applies.
// Keep a successful settlement until expiry so a retry after RPC lag can check the same
// transaction without asking the facilitator to spend an already-used authorization.
#endregion

namespace TimeWarp.X402;

public sealed class EvmChargeMethod : IMppMethod
{
  public const string TransferTopic = "0xddf252ad1be2c89b69c2b068fc378daa952ba7f163c4a11628f55a4df523b3ef";

  private const int MaxDecimals = 18;

  private readonly IEvmReceiptReader EvmReceiptReader;

  private readonly IFacilitatorClient FacilitatorClient;
  private readonly TimeProvider TimeProvider;
  private sealed record Submission(long Expires, Lazy<Task<(string? Hash, string? Failure)>> ResultLazy);

  private readonly ConcurrentDictionary<string, Submission> Settlements = new();

  public EvmChargeMethod(IEvmReceiptReader evmReceiptReader, IFacilitatorClient facilitatorClient, TimeProvider timeProvider)
  {
    FacilitatorClient = facilitatorClient ?? throw new ArgumentNullException(nameof(facilitatorClient));
    TimeProvider = timeProvider ?? throw new ArgumentNullException(nameof(timeProvider));
    EvmReceiptReader = evmReceiptReader ?? throw new ArgumentNullException(nameof(evmReceiptReader));
  }

  public string Name => EvmChargeOptions.MethodName;

  public MppChargeRequest? BuildChargeRequest(PaymentOptions paymentOptions, MppMethodOptions mppMethodOptions)
  {
    ArgumentNullException.ThrowIfNull(paymentOptions);
    if (mppMethodOptions is not EvmChargeOptions evmChargeOptions
      || !string.Equals(evmChargeOptions.Currency, EvmNetworks.BaseSepoliaUsdc, StringComparison.OrdinalIgnoreCase)
      || evmChargeOptions.Decimals != 6
      || !EvmNetworks.TryParseChainId(paymentOptions.Network, out long chainId) || chainId != evmChargeOptions.ChainId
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
        ["credentialTypes"] = new JsonArray(EvmChargeOptions.AuthorizationCredentialType),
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

    string? key = AuthorizationKey(mppCredential);
    return key is not null && Settlements.TryGetValue(key, out Submission? cachedSubmission)
      && cachedSubmission.ResultLazy.IsValueCreated && cachedSubmission.ResultLazy.Value.IsCompletedSuccessfully
      && cachedSubmission.ResultLazy.Value.Result.Hash is string hash
      ? "evm:84532:" + hash : key;
  }

  private static string? AuthorizationKey(MppCredential mppCredential)
  {
    JsonElement payloadJsonElement = mppCredential.Payload;
    string? nonce = ReadString(payloadJsonElement, "nonce");
    string? payer = ReadString(payloadJsonElement, "from");
    return ReadString(payloadJsonElement, "type") == EvmChargeOptions.AuthorizationCredentialType
      && EvmNetworks.IsTransactionHash(nonce) && EvmNetworks.IsAddress(payer)
      ? $"evm:84532:{payer}:{nonce}".ToLowerInvariant() : null;
  }

  public async Task<MppMethodVerification> VerifyAsync(MppVerificationRequest mppVerificationRequest, CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(mppVerificationRequest);
    if (mppVerificationRequest.MppMethodOptions is not EvmChargeOptions evmChargeOptions
      || !EvmChargeOptions.SupportsChain(evmChargeOptions.ChainId))
    {
      return Failed("method_options_mismatch");
    }

    string? replayKey = AuthorizationKey(mppVerificationRequest.MppCredential);
    DateTimeOffset now = TimeProvider.GetUtcNow();
    var evmAuthorization = EvmAuthorization.Verify(mppVerificationRequest, now);
    if (replayKey is null || evmAuthorization is null || !SameHex(evmChargeOptions.Currency, EvmNetworks.BaseSepoliaUsdc)
      || !SameHex(ReadString(mppVerificationRequest.Request, "currency"), evmChargeOptions.Currency))
    {
      return Failed("invalid_payer_authorization");
    }

    cancellationToken.ThrowIfCancellationRequested();
    foreach (KeyValuePair<string, Submission> submissionKeyValuePair in Settlements)
    {
      if (submissionKeyValuePair.Value.Expires <= now.ToUnixTimeSeconds()
        && submissionKeyValuePair.Value.ResultLazy.IsValueCreated && submissionKeyValuePair.Value.ResultLazy.Value.IsCompleted)
      {
        Settlements.TryRemove(submissionKeyValuePair);
      }
    }

    Submission submission = Settlements.GetOrAdd(replayKey, key =>
      new Submission(evmAuthorization.Expires, new(() => SubmitAsync(key, evmAuthorization))));
    (string? transactionHash, string? failure) = await submission.ResultLazy.Value.WaitAsync(cancellationToken).ConfigureAwait(false);
    cancellationToken.ThrowIfCancellationRequested();
    if (transactionHash is null)
    {
      return Failed(failure!);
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

    return Check(evmTransactionReceipt, mppVerificationRequest, evmChargeOptions, transactionHash, evmAuthorization.Payer);
  }

  private async Task<(string? Hash, string? Failure)> SubmitAsync(string replayKey, EvmAuthorization evmAuthorization)
  {
    bool settled = false;
    try
    {
      FacilitatorPaymentRequest facilitatorPaymentRequest = evmAuthorization.FacilitatorPaymentRequest;
      FacilitatorVerifyResult facilitatorVerifyResult;
      try
      {
        facilitatorVerifyResult = await FacilitatorClient.VerifyAsync(facilitatorPaymentRequest, CancellationToken.None).ConfigureAwait(false);
      }
      catch (Exception exception) when (exception is HttpRequestException or JsonException or OperationCanceledException)
      {
        return (null, "facilitator_verify_failed");
      }

      if (facilitatorVerifyResult.UnreadableResponse)
      {
        return (null, "facilitator_verify_failed");
      }

      if (!facilitatorVerifyResult.IsValid)
      {
        return (null, facilitatorVerifyResult.InvalidReason ?? "authorization_refused");
      }

      FacilitatorSettleResult facilitatorSettleResult;
      try
      {
        facilitatorSettleResult = await FacilitatorClient.SettleAsync(facilitatorPaymentRequest, CancellationToken.None).ConfigureAwait(false);
      }
      catch (Exception exception) when (exception is HttpRequestException or JsonException or OperationCanceledException)
      {
        return (null, "settlement_uncertain");
      }

      if (facilitatorSettleResult.UnreadableResponse)
      {
        return (null, "settlement_uncertain");
      }

      if (!facilitatorSettleResult.Success || facilitatorSettleResult.Network != "eip155:84532"
        || !EvmNetworks.IsTransactionHash(facilitatorSettleResult.Transaction)
        || (facilitatorSettleResult.Payer is not null && !SameHex(facilitatorSettleResult.Payer, evmAuthorization.Payer)))
      {
        return (null, facilitatorSettleResult.ErrorReason ?? "settlement_uncertain");
      }

      settled = true;
      return (facilitatorSettleResult.Transaction.ToLowerInvariant(), null);
    }
    finally
    {
      if (!settled)
      {
        Settlements.TryRemove(replayKey, out _);
      }
    }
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
    string transactionHash,
    string payer)
  {
    if (!SameHex(evmTransactionReceipt.TransactionHash, transactionHash))
    {
      return Failed("transaction_mismatch");
    }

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

      if (!SameHex(evmLog.Topics[1], "0x000000000000000000000000" + payer[2..]))
      {
        failure = "payer_mismatch";
        continue;
      }

      JsonObject receiptJsonObject = new() { ["chainId"] = evmChargeOptions.ChainId };
      return new MppMethodVerified(transactionHash, payer, receiptJsonObject)
      {
        SettledReplayKey = "evm:84532:" + transactionHash,
      };
    }

    return Failed(failure);
  }

  private static MppMethodRejected Failed(string reason) => new(MppProblemTypes.VerificationFailed, reason);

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
