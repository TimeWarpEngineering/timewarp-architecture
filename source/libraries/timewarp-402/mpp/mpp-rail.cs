#region Purpose
// The MPP Payment scheme for a paid resource: issue bound challenges, verify a credential through its method, spend the reference once, and encode the receipt.
#endregion

#region Design
// Method-neutral (draft-httpauth-payment-01). For each MppMethodOptions on the resource whose
// registered IMppMethod builds a charge request, BuildChallengesAsync issues one challenge: the
// method's IssueRequestAsync turns the offer request into this challenge's request (evm keeps
// it, lightning adds a fresh invoice; null leaves the method out of this 402), request is
// base64url of the JCS request JSON, expires is now plus the lifetime (RFC 3339, whole seconds,
// UTC), opaque carries the issue time and a random nonce so a method can refuse a payment made before the
// challenge, and id is the HMAC binding over all of those (MppChallengeBinder). No server state is
// kept per challenge: the binding is what proves a per-challenge value (a lightning payment hash)
// came from this server.
// VerifyAsync, in order: parse the credential (malformed-credential); check the id binding, the
// intent, the realm, the credential field, that the method is offered here, and that the method
// accepts the echoed request as one issued for this resource's offer now (IsIssuedRequest;
// invalid-challenge: a challenge for another resource, price, or recipient does not pay for this
// one); check expiry
// (payment-expired); take the method's replay key (invalid-payload when the payload type is not
// offered) and refuse a spent key (verification-failed); run the method's proof check against the
// echoed (issued) request; then spend
// the final key (the transaction hash for a facilitator settlement) atomically (a concurrent second use loses and is refused). The receipt is the method's
// members plus method, challengeId, reference, status "success", and timestamp, as base64url of
// JCS JSON; hosts send it only on a 2xx.
// The x402 rail is untouched: PaymentGate calls this type only when the resource has Mpp options.
#endregion

namespace TimeWarp.X402;

public sealed class MppRail
{
  private const string IssuedAtMember = "iat";

  private readonly Dictionary<string, IMppMethod> MppMethods;
  private readonly MppChallengeBinder MppChallengeBinder;
  private readonly IPaymentReferenceStore PaymentReferenceStore;
  private readonly TimeProvider TimeProvider;

  public MppRail
  (
    IEnumerable<IMppMethod> mppMethods,
    MppChallengeBinder mppChallengeBinder,
    IPaymentReferenceStore paymentReferenceStore,
    TimeProvider timeProvider
  )
  {
    ArgumentNullException.ThrowIfNull(mppMethods);
    MppChallengeBinder = mppChallengeBinder ?? throw new ArgumentNullException(nameof(mppChallengeBinder));
    PaymentReferenceStore = paymentReferenceStore ?? throw new ArgumentNullException(nameof(paymentReferenceStore));
    TimeProvider = timeProvider ?? throw new ArgumentNullException(nameof(timeProvider));
    MppMethods = new Dictionary<string, IMppMethod>(StringComparer.Ordinal);
    foreach (IMppMethod mppMethod in mppMethods)
    {
      MppMethods[mppMethod.Name] = mppMethod;
    }
  }

  public IReadOnlyList<MppOffer> GetOffers(PaymentOptions paymentOptions, bool dynamicAmount = false)
  {
    ArgumentNullException.ThrowIfNull(paymentOptions);
    List<MppOffer> offers = [];
    foreach ((IMppMethod mppMethod, MppMethodOptions _, MppChargeRequest mppChargeRequest) in Charges(paymentOptions))
    {
      offers.Add(new MppOffer(
        MppHeaders.ChargeIntent,
        mppMethod.Name,
        dynamicAmount ? null : mppChargeRequest.Amount,
        mppChargeRequest.Currency,
        paymentOptions.Description));
    }

    return offers;
  }

  public async Task<IReadOnlyList<MppChallenge>> BuildChallengesAsync(PaymentOptions paymentOptions, CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(paymentOptions);
    MppOptions? mppOptions = paymentOptions.MppOptions;
    if (mppOptions is null)
    {
      return [];
    }

    DateTimeOffset now = TimeProvider.GetUtcNow();
    var expiresAt = DateTimeOffset.FromUnixTimeSeconds((now + mppOptions.ChallengeLifetime).ToUnixTimeSeconds());
    string expires = FormatTimestamp(expiresAt);
    string opaque = EncodeJson(new JsonObject { [IssuedAtMember] = FormatTimestamp(now), ["nonce"] = Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(16)) });
    List<MppChallenge> mppChallenges = [];
    foreach ((IMppMethod mppMethod, MppMethodOptions mppMethodOptions, MppChargeRequest mppChargeRequest) in Charges(paymentOptions))
    {
      JsonObject? requestJsonObject = await mppMethod
        .IssueRequestAsync(mppChargeRequest, mppMethodOptions, now, expiresAt, cancellationToken)
        .ConfigureAwait(false);
      if (requestJsonObject is null)
      {
        continue;
      }

      MppChallenge mppChallenge = new()
      {
        Id = "",
        Realm = mppOptions.Realm,
        Method = mppMethod.Name,
        Intent = MppHeaders.ChargeIntent,
        Request = EncodeJson(requestJsonObject),
        Expires = expires,
        Description = paymentOptions.Description,
        Header = mppOptions.CredentialHeader,
        Opaque = opaque,
      };
      mppChallenges.Add(MppChallengeBinder.Bind(mppChallenge));
    }

    return mppChallenges;
  }

  public async Task<MppRailOutcome> VerifyAsync
  (
    PaymentOptions paymentOptions,
    string credentialHeaderValue,
    CancellationToken cancellationToken = default
  )
  {
    ArgumentNullException.ThrowIfNull(paymentOptions);
    MppOptions? mppOptions = paymentOptions.MppOptions;
    if (mppOptions is null)
    {
      return new MppRailRejected(MppProblemTypes.InvalidChallenge, "mpp_not_offered");
    }

    var mppCredential = MppCredential.TryParse(credentialHeaderValue, out string? reason);
    if (mppCredential is null)
    {
      return new MppRailRejected(MppProblemTypes.MalformedCredential, reason ?? "malformed_credential");
    }

    MppChallenge mppChallenge = mppCredential.MppChallenge;
    string? challengeProblem = CheckChallenge(mppChallenge, mppOptions);
    if (challengeProblem is not null)
    {
      return new MppRailRejected(MppProblemTypes.InvalidChallenge, challengeProblem);
    }

    (IMppMethod mppMethod, MppMethodOptions mppMethodOptions, MppChargeRequest mppChargeRequest) =
      Charges(paymentOptions).FirstOrDefault(charge => string.Equals(charge.MppMethod.Name, mppChallenge.Method, StringComparison.Ordinal));
    if (mppMethod is null)
    {
      return new MppRailRejected(MppProblemTypes.InvalidChallenge, "method_not_offered");
    }

    if (!TryDecodeObject(mppChallenge.Request, out JsonObject? issuedRequestJsonObject)
      || !mppMethod.IsIssuedRequest(issuedRequestJsonObject, mppChargeRequest))
    {
      return new MppRailRejected(MppProblemTypes.InvalidChallenge, "request_mismatch");
    }

    DateTimeOffset now = TimeProvider.GetUtcNow();
    if (!TryParseTimestamp(mppChallenge.Expires, out DateTimeOffset expiresAt))
    {
      return new MppRailRejected(MppProblemTypes.InvalidChallenge, "missing_expires");
    }

    if (now > expiresAt)
    {
      return new MppRailRejected(MppProblemTypes.PaymentExpired, "challenge_expired");
    }

    if (!TryReadIssuedAt(mppChallenge.Opaque, out DateTimeOffset issuedAt))
    {
      return new MppRailRejected(MppProblemTypes.InvalidChallenge, "missing_issued_at");
    }

    string? replayKey = mppMethod.GetReplayKey(mppCredential, mppMethodOptions);
    if (replayKey is null)
    {
      return new MppRailRejected(MppProblemTypes.InvalidPayload, "payload_not_supported");
    }

    if (await PaymentReferenceStore.IsConsumedAsync(replayKey, cancellationToken).ConfigureAwait(false))
    {
      return new MppRailRejected(MppProblemTypes.VerificationFailed, "payment_reference_already_used");
    }

    using var requestJsonDocument = JsonDocument.Parse(JsonCanonicalizer.Canonicalize(issuedRequestJsonObject));
    MppMethodVerification mppMethodVerification = await mppMethod
      .VerifyAsync(
        new MppVerificationRequest(mppCredential, requestJsonDocument.RootElement.Clone(), mppMethodOptions, issuedAt),
        cancellationToken)
      .ConfigureAwait(false);

    if (mppMethodVerification is MppMethodRejected mppMethodRejected)
    {
      return new MppRailRejected(mppMethodRejected.ProblemType, mppMethodRejected.Reason);
    }

    if (mppMethodVerification is not MppMethodVerified mppMethodVerified)
    {
      return new MppRailRejected(MppProblemTypes.VerificationFailed, "verification_unknown");
    }

    if (!await PaymentReferenceStore.TryConsumeAsync(mppMethodVerified.SettledReplayKey ?? replayKey, cancellationToken).ConfigureAwait(false))
    {
      return new MppRailRejected(MppProblemTypes.VerificationFailed, "payment_reference_already_used");
    }

    var receiptJsonObject = (JsonObject)mppMethodVerified.ReceiptJsonObject.DeepClone();
    receiptJsonObject["method"] = mppMethod.Name;
    receiptJsonObject["challengeId"] = mppChallenge.Id;
    receiptJsonObject["reference"] = mppMethodVerified.Reference;
    receiptJsonObject["status"] = "success";
    receiptJsonObject["timestamp"] = FormatTimestamp(now);
    return new MppRailSettled(mppMethod.Name, mppMethodVerified.Reference, mppMethodVerified.Payer, EncodeJson(receiptJsonObject));
  }

  public static string FormatTimestamp(DateTimeOffset value) =>
    value.ToUniversalTime().ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);

  public static string EncodeJson(JsonNode jsonNode) =>
    Base64Url.EncodeToString(Encoding.UTF8.GetBytes(JsonCanonicalizer.Canonicalize(jsonNode)));

  public static JsonDocument? TryDecodeJson(string? encoded)
  {
    if (string.IsNullOrWhiteSpace(encoded))
    {
      return null;
    }

    try
    {
      return JsonDocument.Parse(Base64Url.DecodeFromChars(encoded.Trim().TrimEnd('=')));
    }
    catch (FormatException)
    {
      return null;
    }
    catch (JsonException)
    {
      return null;
    }
  }

  private static bool TryDecodeObject(string? encoded, [NotNullWhen(true)] out JsonObject? jsonObject)
  {
    jsonObject = null;
    using JsonDocument? jsonDocument = TryDecodeJson(encoded);
    if (jsonDocument is null || jsonDocument.RootElement.ValueKind != JsonValueKind.Object)
    {
      return false;
    }

    jsonObject = JsonObject.Create(jsonDocument.RootElement.Clone());
    return jsonObject is not null;
  }

  private string? CheckChallenge(MppChallenge mppChallenge, MppOptions mppOptions)
  {
    if (!MppChallengeBinder.IsBound(mppChallenge))
    {
      return "challenge_id_mismatch";
    }

    if (!string.Equals(mppChallenge.Intent, MppHeaders.ChargeIntent, StringComparison.Ordinal))
    {
      return "intent_not_offered";
    }

    if (!string.Equals(mppChallenge.Realm, mppOptions.Realm, StringComparison.Ordinal))
    {
      return "realm_mismatch";
    }

    return string.Equals(mppChallenge.Header, mppOptions.CredentialHeader, StringComparison.Ordinal)
      ? null
      : "credential_field_mismatch";
  }

  private IEnumerable<(IMppMethod MppMethod, MppMethodOptions MppMethodOptions, MppChargeRequest MppChargeRequest)> Charges(PaymentOptions paymentOptions)
  {
    if (paymentOptions.MppOptions is null)
    {
      yield break;
    }

    foreach (MppMethodOptions mppMethodOptions in paymentOptions.MppOptions.Methods)
    {
      if (!MppMethods.TryGetValue(mppMethodOptions.Method, out IMppMethod? mppMethod))
      {
        continue;
      }

      MppChargeRequest? mppChargeRequest = mppMethod.BuildChargeRequest(paymentOptions, mppMethodOptions);
      if (mppChargeRequest is not null)
      {
        yield return (mppMethod, mppMethodOptions, mppChargeRequest);
      }
    }
  }

  private static bool TryParseTimestamp(string? value, out DateTimeOffset timestamp) =>
    DateTimeOffset.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out timestamp);

  private static bool TryReadIssuedAt(string? opaque, out DateTimeOffset issuedAt)
  {
    issuedAt = default;
    using JsonDocument? jsonDocument = TryDecodeJson(opaque);
    if (jsonDocument is null
      || jsonDocument.RootElement.ValueKind != JsonValueKind.Object
      || !jsonDocument.RootElement.TryGetProperty(IssuedAtMember, out JsonElement issuedAtJsonElement)
      || issuedAtJsonElement.ValueKind != JsonValueKind.String)
    {
      return false;
    }

    return TryParseTimestamp(issuedAtJsonElement.GetString(), out issuedAt);
  }
}
