#region Purpose
// The MPP lightning charge method: a fresh BOLT11 invoice per challenge from the server's own NWC wallet, paid by showing its preimage.
#endregion

#region Design
// draft-lightning-charge-00. The offer request (BuildChargeRequest, also what discovery lists) is
// {amount (sats, decimal string), currency "sat", description?, externalId (the resource path)}.
// IssueRequestAsync asks the wallet for an invoice of amount * 1000 msat that expires InvoiceMargin
// after the challenge does, decodes the BOLT11 it gets back, and adds methodDetails {invoice,
// paymentHash, network} only when the invoice agrees: same amount, same network, a payment hash
// that matches the wallet's payment_hash when it sent one, and an expiry not before the
// challenge's (draft 7.2 and 10.1). Any wallet failure, timeout, or disagreement returns null and
// the rail issues the other methods' challenges without this one.
// The payment hash is bound to the challenge id by the rail's HMAC over the request, so no
// per-challenge server state is kept: draft section 9 looks the hash up in a challenge store, and
// the HMAC binding gives the same guarantee (the echoed hash is one this server issued).
// IsIssuedRequest accepts an echoed request whose members other than methodDetails equal the offer
// request (so a challenge for another price or resource cannot pay here) and whose methodDetails
// carries an invoice and a 64-hex paymentHash.
// Verify: preimage must be 64 lowercase hex (lightning malformed-credential), and
// sha256(preimage) must equal the paymentHash (lightning invalid-preimage). No wallet call. The
// replay key is lightning:<paymentHash>, spent atomically by the rail, and the receipt reference
// is the payment hash, never the preimage (a bearer secret). There is no payer to report.
// Invoice cap: this method has no rate limit of its own. A host that exposes the 402 to anonymous
// callers caps make_invoice around IssueRequestAsync (the web app's LightningInvoiceLimiter, task
// 609: a per-client window and an in-flight cap; a shared ingress without trusted forwarded headers
// makes that window one global partition). A denied call returns null like a wallet failure.
#endregion

namespace TimeWarp.X402;

public sealed partial class LightningChargeMethod : IMppMethod
{
  public static readonly TimeSpan InvoiceMargin = TimeSpan.FromSeconds(60);

  private const string MethodDetailsMember = "methodDetails";

  private readonly INwcClient NwcClient;
  private readonly ILogger<LightningChargeMethod> Logger;

  public LightningChargeMethod(INwcClient nwcClient, ILogger<LightningChargeMethod>? logger = null)
  {
    NwcClient = nwcClient ?? throw new ArgumentNullException(nameof(nwcClient));
    Logger = logger ?? NullLogger<LightningChargeMethod>.Instance;
  }

  public string Name => LightningChargeOptions.MethodName;

  public MppChargeRequest? BuildChargeRequest(PaymentOptions paymentOptions, MppMethodOptions mppMethodOptions)
  {
    ArgumentNullException.ThrowIfNull(paymentOptions);
    if (mppMethodOptions is not LightningChargeOptions lightningChargeOptions
      || lightningChargeOptions.AmountSats < 1
      || lightningChargeOptions.AmountSats > long.MaxValue / 1000
      || !LightningChargeOptions.Networks.Contains(lightningChargeOptions.Network, StringComparer.Ordinal))
    {
      return null;
    }

    string amount = lightningChargeOptions.AmountSats.ToString(CultureInfo.InvariantCulture);
    JsonObject requestJsonObject = new()
    {
      ["amount"] = amount,
      ["currency"] = LightningChargeOptions.SatCurrency,
      ["externalId"] = paymentOptions.Resource,
    };
    if (!string.IsNullOrWhiteSpace(paymentOptions.Description))
    {
      requestJsonObject["description"] = paymentOptions.Description;
    }

    return new MppChargeRequest(requestJsonObject, amount, LightningChargeOptions.SatCurrency);
  }

  public async Task<JsonObject?> IssueRequestAsync(
    MppChargeRequest mppChargeRequest,
    MppMethodOptions mppMethodOptions,
    DateTimeOffset issuedAt,
    DateTimeOffset expiresAt,
    CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(mppChargeRequest);
    if (mppMethodOptions is not LightningChargeOptions lightningChargeOptions)
    {
      return null;
    }

    long amountMsats = lightningChargeOptions.AmountSats * 1000;
    string? description = mppChargeRequest.RequestJsonObject["description"]?.GetValue<string>();
    NwcMakeInvoiceRequest nwcMakeInvoiceRequest = new(amountMsats, description, expiresAt - issuedAt + InvoiceMargin);
    NwcInvoice nwcInvoice;
    using var timeoutCancellationTokenSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
    timeoutCancellationTokenSource.CancelAfter(lightningChargeOptions.InvoiceTimeout);
    try
    {
      nwcInvoice = await NwcClient.MakeInvoiceAsync(lightningChargeOptions.NwcConnection, nwcMakeInvoiceRequest, timeoutCancellationTokenSource.Token)
        .ConfigureAwait(false);
    }
    catch (NwcException nwcException)
    {
      LogInvoiceFailed(Logger, nwcException.Code, nwcException.Message);
      return null;
    }
    catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
    {
      LogInvoiceFailed(Logger, NwcException.Timeout, "make_invoice did not finish within the invoice timeout.");
      return null;
    }

    var bolt11Invoice = Bolt11Invoice.TryParse(nwcInvoice.Invoice);
    string? problem = bolt11Invoice is null ? "the invoice is not BOLT11"
      : bolt11Invoice.AmountMsats != amountMsats ? "the invoice amount differs from the price"
      : !string.Equals(bolt11Invoice.Network, lightningChargeOptions.Network, StringComparison.Ordinal) ? "the invoice network differs from the configured network"
      : nwcInvoice.PaymentHash.Length > 0 && !string.Equals(nwcInvoice.PaymentHash, bolt11Invoice.PaymentHash, StringComparison.Ordinal) ? "the wallet payment_hash differs from the invoice"
      : bolt11Invoice.ExpiresAt < expiresAt ? "the invoice expires before the challenge"
      : null;
    if (problem is not null)
    {
      LogInvoiceRejected(Logger, problem);
      return null;
    }

    var requestJsonObject = (JsonObject)mppChargeRequest.RequestJsonObject.DeepClone();
    requestJsonObject[MethodDetailsMember] = new JsonObject
    {
      ["invoice"] = nwcInvoice.Invoice,
      ["paymentHash"] = bolt11Invoice!.PaymentHash,
      ["network"] = lightningChargeOptions.Network,
    };
    return requestJsonObject;
  }

  public bool IsIssuedRequest(JsonObject issuedRequestJsonObject, MppChargeRequest mppChargeRequest)
  {
    ArgumentNullException.ThrowIfNull(issuedRequestJsonObject);
    ArgumentNullException.ThrowIfNull(mppChargeRequest);
    if (issuedRequestJsonObject[MethodDetailsMember] is not JsonObject methodDetailsJsonObject
      || ReadString(methodDetailsJsonObject, "invoice") is null
      || !IsLowerHex64(ReadString(methodDetailsJsonObject, "paymentHash")))
    {
      return false;
    }

    var offerJsonObject = (JsonObject)issuedRequestJsonObject.DeepClone();
    offerJsonObject.Remove(MethodDetailsMember);
    return string.Equals(
      JsonCanonicalizer.Canonicalize(offerJsonObject),
      JsonCanonicalizer.Canonicalize(mppChargeRequest.RequestJsonObject),
      StringComparison.Ordinal);
  }

  public string? GetReplayKey(MppCredential mppCredential, MppMethodOptions mppMethodOptions)
  {
    ArgumentNullException.ThrowIfNull(mppCredential);
    if (mppMethodOptions is not LightningChargeOptions)
    {
      return null;
    }

    using JsonDocument? requestJsonDocument = MppRail.TryDecodeJson(mppCredential.MppChallenge.Request);
    string? paymentHash = requestJsonDocument is null ? null : ReadPaymentHash(requestJsonDocument.RootElement);
    return paymentHash is null ? null : LightningChargeOptions.MethodName + ":" + paymentHash;
  }

  public Task<MppMethodVerification> VerifyAsync(MppVerificationRequest mppVerificationRequest, CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(mppVerificationRequest);
    if (mppVerificationRequest.MppMethodOptions is not LightningChargeOptions)
    {
      return Task.FromResult<MppMethodVerification>(new MppMethodRejected(MppProblemTypes.VerificationFailed, "method_options_mismatch"));
    }

    JsonElement payload = mppVerificationRequest.MppCredential.Payload;
    string? preimage = payload.ValueKind == JsonValueKind.Object
      && payload.TryGetProperty("preimage", out JsonElement preimageJsonElement)
      && preimageJsonElement.ValueKind == JsonValueKind.String
      ? preimageJsonElement.GetString()
      : null;
    if (!IsLowerHex64(preimage))
    {
      return Task.FromResult<MppMethodVerification>(new MppMethodRejected(MppProblemTypes.LightningMalformedCredential, "preimage_malformed"));
    }

    string? paymentHash = ReadPaymentHash(mppVerificationRequest.Request);
    if (paymentHash is null)
    {
      return Task.FromResult<MppMethodVerification>(new MppMethodRejected(MppProblemTypes.VerificationFailed, "request_incomplete"));
    }

    byte[] computedHash = SHA256.HashData(Convert.FromHexString(preimage!));
    if (!CryptographicOperations.FixedTimeEquals(computedHash, Convert.FromHexString(paymentHash)))
    {
      return Task.FromResult<MppMethodVerification>(new MppMethodRejected(MppProblemTypes.LightningInvalidPreimage, "preimage_mismatch"));
    }

    return Task.FromResult<MppMethodVerification>(new MppMethodVerified(paymentHash, Payer: null, new JsonObject()));
  }

  public static bool IsLowerHex64(string? value)
  {
    if (value is null || value.Length != 64)
    {
      return false;
    }

    foreach (char character in value)
    {
      if (character is not ((>= '0' and <= '9') or (>= 'a' and <= 'f')))
      {
        return false;
      }
    }

    return true;
  }

  private static string? ReadPaymentHash(JsonElement requestJsonElement)
  {
    if (requestJsonElement.ValueKind != JsonValueKind.Object
      || !requestJsonElement.TryGetProperty(MethodDetailsMember, out JsonElement methodDetailsJsonElement)
      || methodDetailsJsonElement.ValueKind != JsonValueKind.Object
      || !methodDetailsJsonElement.TryGetProperty("paymentHash", out JsonElement paymentHashJsonElement)
      || paymentHashJsonElement.ValueKind != JsonValueKind.String)
    {
      return null;
    }

    string? paymentHash = paymentHashJsonElement.GetString();
    return IsLowerHex64(paymentHash) ? paymentHash : null;
  }

  private static string? ReadString(JsonObject jsonObject, string name) =>
    jsonObject[name] is JsonValue jsonValue && jsonValue.TryGetValue(out string? value) ? value : null;

  [LoggerMessage(EventId = 5750091, Level = LogLevel.Warning, Message = "MPP lightning challenge left out: NWC make_invoice failed ({Code}): {Detail}")]
  private static partial void LogInvoiceFailed(ILogger logger, string code, string detail);

  [LoggerMessage(EventId = 5750092, Level = LogLevel.Warning, Message = "MPP lightning challenge left out: {Problem}")]
  private static partial void LogInvoiceRejected(ILogger logger, string problem);
}
