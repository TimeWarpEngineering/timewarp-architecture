#region Purpose
// Creates and validates RFC 9449 DPoP proofs (dpop+jwt, ES256, ath) for bound agent tokens.
#endregion

#region Design
// Tokens stay opaque store-backed grants. The confirmation is the RFC 7638 JWK thumbprint
// stored on the grant, not a JWT cnf claim. Proofs are compact JWS with typ dpop+jwt, alg
// ES256, the public JWK in the header, and payload jti, htm, htu, iat, ath. JWS ES256 is
// IEEE P1363 (r‖s), not the RFC 3279 DER the agent-key ceremony uses. htu is the request
// URI without query or fragment. iat must fall in [now - MaxAge - ClockSkew, now + ClockSkew].
// jti is accepted once through IDpopReplayStore. WWW-Authenticate for any proof failure is
// WwwAuthenticateInvalidProof. Binding is required on every issued agent token. htm is
// compared case-sensitively (RFC 9449 §4.3); Create upper-cases the method it signs.
#endregion

namespace TimeWarp.Identity;

public static class DPoPProof
{
  public const string HeaderName = "DPoP";
  public const string AuthorizationScheme = "DPoP";
  public const string JwtType = "dpop+jwt";
  public const string Algorithm = "ES256";
  public const string WwwAuthenticateInvalidProof = "DPoP error=\"invalid_dpop_proof\" algs=\"ES256\"";

  public static readonly TimeSpan MaxAge = TimeSpan.FromSeconds(60);
  public static readonly TimeSpan ClockSkew = TimeSpan.FromSeconds(30);

  public static string Htu(Uri requestUri)
  {
    ArgumentNullException.ThrowIfNull(requestUri);
    Uri absoluteUri = requestUri.IsAbsoluteUri ? requestUri : throw new ArgumentException("Request URI must be absolute.", nameof(requestUri));
    return absoluteUri.GetLeftPart(UriPartial.Path);
  }

  public static string AccessTokenHash(string accessToken)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(accessToken);
    return Base64Url.EncodeToString(SHA256.HashData(Encoding.ASCII.GetBytes(accessToken)));
  }

  public static string Create(
    AgentKeyPair agentKeyPair,
    string httpMethod,
    string htu,
    string accessToken,
    TimeProvider? timeProvider = null,
    string? jti = null)
  {
    ArgumentNullException.ThrowIfNull(agentKeyPair);
    ArgumentException.ThrowIfNullOrWhiteSpace(httpMethod);
    ArgumentException.ThrowIfNullOrWhiteSpace(htu);
    ArgumentException.ThrowIfNullOrWhiteSpace(accessToken);

    TimeProvider resolvedTimeProvider = timeProvider ?? TimeProvider.System;
    string proofJti = string.IsNullOrWhiteSpace(jti)
      ? Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(16))
      : jti;
    long iat = resolvedTimeProvider.GetUtcNow().ToUnixTimeSeconds();

    JsonObject headerJsonObject = new()
    {
      ["typ"] = JwtType,
      ["alg"] = Algorithm,
      ["jwk"] = agentKeyPair.PublicEcP256Jwk.ToJsonObject(),
    };
    JsonObject payloadJsonObject = new()
    {
      ["jti"] = proofJti,
      ["htm"] = httpMethod.ToUpperInvariant(),
      ["htu"] = htu,
      ["iat"] = iat,
      ["ath"] = AccessTokenHash(accessToken),
    };

    string header = EncodeJson(headerJsonObject);
    string payload = EncodeJson(payloadJsonObject);
    string signingInput = header + "." + payload;
    byte[] signature = agentKeyPair.SignSha256IeeeP1363(Encoding.ASCII.GetBytes(signingInput));
    return signingInput + "." + Base64Url.EncodeToString(signature);
  }

  public static DPoPValidationResult Validate(
    string? compactJwt,
    string httpMethod,
    string htu,
    string accessToken,
    string expectedThumbprint,
    IDpopReplayStore dpopReplayStore,
    TimeProvider? timeProvider = null)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(httpMethod);
    ArgumentException.ThrowIfNullOrWhiteSpace(htu);
    ArgumentException.ThrowIfNullOrWhiteSpace(accessToken);
    ArgumentException.ThrowIfNullOrWhiteSpace(expectedThumbprint);
    ArgumentNullException.ThrowIfNull(dpopReplayStore);

    if (string.IsNullOrWhiteSpace(compactJwt))
    {
      return DPoPValidationResult.Failure(DPoPProofFailureReason.Missing);
    }

    string[] parts = compactJwt.Split('.');
    if (parts.Length != 3)
    {
      return DPoPValidationResult.Failure(DPoPProofFailureReason.Malformed);
    }

    if (!TryParseJsonObject(parts[0], out JsonObject? headerJsonObject)
      || !TryParseJsonObject(parts[1], out JsonObject? payloadJsonObject)
      || !TryDecode(parts[2], out byte[] signatureBytes))
    {
      return DPoPValidationResult.Failure(DPoPProofFailureReason.Malformed);
    }

    if (!TryHeaderJwk(headerJsonObject, out EcP256Jwk? presentedEcP256Jwk))
    {
      return DPoPValidationResult.Failure(DPoPProofFailureReason.Malformed);
    }

    if (!string.Equals(presentedEcP256Jwk.Thumbprint, expectedThumbprint, StringComparison.Ordinal))
    {
      return DPoPValidationResult.Failure(DPoPProofFailureReason.ConfirmationMismatch);
    }

    byte[] signingInput = Encoding.ASCII.GetBytes(parts[0] + "." + parts[1]);
    if (!VerifyIeeeP1363(presentedEcP256Jwk, signingInput, signatureBytes))
    {
      return DPoPValidationResult.Failure(DPoPProofFailureReason.InvalidSignature);
    }

    if (!TryString(payloadJsonObject, "htm", out string? htm)
      || !string.Equals(htm, httpMethod, StringComparison.Ordinal))
    {
      return DPoPValidationResult.Failure(DPoPProofFailureReason.MethodMismatch);
    }

    if (!TryString(payloadJsonObject, "htu", out string? presentedHtu)
      || !string.Equals(presentedHtu, htu, StringComparison.Ordinal))
    {
      return DPoPValidationResult.Failure(DPoPProofFailureReason.UriMismatch);
    }

    if (!TryString(payloadJsonObject, "ath", out string? ath)
      || !string.Equals(ath, AccessTokenHash(accessToken), StringComparison.Ordinal))
    {
      return DPoPValidationResult.Failure(DPoPProofFailureReason.AccessTokenHashMismatch);
    }

    TimeProvider resolvedTimeProvider = timeProvider ?? TimeProvider.System;
    DateTimeOffset now = resolvedTimeProvider.GetUtcNow();
    if (!TryInt64(payloadJsonObject, "iat", out long iat))
    {
      return DPoPValidationResult.Failure(DPoPProofFailureReason.Malformed);
    }

    DateTimeOffset issuedAt;
    try
    {
      issuedAt = DateTimeOffset.FromUnixTimeSeconds(iat);
    }
    catch (ArgumentOutOfRangeException)
    {
      return DPoPValidationResult.Failure(DPoPProofFailureReason.Malformed);
    }

    if (issuedAt > now + ClockSkew || issuedAt < now - MaxAge - ClockSkew)
    {
      return DPoPValidationResult.Failure(DPoPProofFailureReason.Stale);
    }

    if (!TryString(payloadJsonObject, "jti", out string? jti) || string.IsNullOrWhiteSpace(jti))
    {
      return DPoPValidationResult.Failure(DPoPProofFailureReason.Malformed);
    }

    DateTimeOffset replayExpiresAt = issuedAt + MaxAge + ClockSkew;
    if (!dpopReplayStore.TryAccept(jti, replayExpiresAt))
    {
      return DPoPValidationResult.Failure(DPoPProofFailureReason.Replay);
    }

    return DPoPValidationResult.Success();
  }

  private static bool TryHeaderJwk(JsonObject headerJsonObject, [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out EcP256Jwk? ecP256Jwk)
  {
    ecP256Jwk = null;
    if (!TryString(headerJsonObject, "typ", out string? typ)
      || !string.Equals(typ, JwtType, StringComparison.OrdinalIgnoreCase)
      || !TryString(headerJsonObject, "alg", out string? alg)
      || !string.Equals(alg, Algorithm, StringComparison.Ordinal)
      || headerJsonObject["jwk"] is not JsonObject jwkJsonObject)
    {
      return false;
    }

    if (jwkJsonObject.ContainsKey("d")
      || !TryString(jwkJsonObject, "kty", out string? kty)
      || !string.Equals(kty, EcP256Jwk.KeyType, StringComparison.Ordinal)
      || !TryString(jwkJsonObject, "crv", out string? crv)
      || !string.Equals(crv, EcP256Jwk.CurveName, StringComparison.Ordinal)
      || !TryString(jwkJsonObject, "x", out string? x)
      || !TryString(jwkJsonObject, "y", out string? y)
      || !TryDecode(x, out byte[] xBytes)
      || !TryDecode(y, out byte[] yBytes)
      || xBytes.Length != 32
      || yBytes.Length != 32)
    {
      return false;
    }

    var ecParameters = new ECParameters
    {
      Curve = ECCurve.NamedCurves.nistP256,
      Q = new ECPoint { X = xBytes, Y = yBytes },
    };
    ecP256Jwk = EcP256Jwk.FromParameters(ecParameters);
    return true;
  }

  private static bool VerifyIeeeP1363(EcP256Jwk ecP256Jwk, byte[] signingInput, byte[] signatureBytes)
  {
    ECDsa? ecdsa = null;
    try
    {
      if (!TryDecode(ecP256Jwk.X, out byte[] xBytes) || !TryDecode(ecP256Jwk.Y, out byte[] yBytes))
      {
        return false;
      }

      ecdsa = ECDsa.Create(
        new ECParameters
        {
          Curve = ECCurve.NamedCurves.nistP256,
          Q = new ECPoint { X = xBytes, Y = yBytes },
        });
      return ecdsa.VerifyData(signingInput, signatureBytes, HashAlgorithmName.SHA256, DSASignatureFormat.IeeeP1363FixedFieldConcatenation);
    }
    catch (CryptographicException)
    {
      return false;
    }
    finally
    {
      ecdsa?.Dispose();
    }
  }

  private static string EncodeJson(JsonObject jsonObject) =>
    Base64Url.EncodeToString(Encoding.UTF8.GetBytes(jsonObject.ToJsonString()));

  private static bool TryParseJsonObject(string base64Url, [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out JsonObject? jsonObject)
  {
    jsonObject = null;
    if (!TryDecode(base64Url, out byte[] bytes))
    {
      return false;
    }

    try
    {
      jsonObject = JsonNode.Parse(bytes) as JsonObject;
      return jsonObject is not null;
    }
    catch (JsonException)
    {
      return false;
    }
  }

  private static bool TryDecode(string base64Url, out byte[] bytes)
  {
    try
    {
      bytes = Base64Url.DecodeFromChars(base64Url);
      return true;
    }
    catch (FormatException)
    {
      bytes = [];
      return false;
    }
  }

  private static bool TryString(JsonObject jsonObject, string name, [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out string? value)
  {
    value = null;
    if (jsonObject[name] is not JsonValue jsonValue || !jsonValue.TryGetValue(out string? text) || string.IsNullOrEmpty(text))
    {
      return false;
    }

    value = text;
    return true;
  }

  private static bool TryInt64(JsonObject jsonObject, string name, out long value)
  {
    value = 0;
    if (jsonObject[name] is not JsonValue jsonValue)
    {
      return false;
    }

    if (jsonValue.TryGetValue(out long longValue))
    {
      value = longValue;
      return true;
    }

    if (jsonValue.TryGetValue(out int intValue))
    {
      value = intValue;
      return true;
    }

    return false;
  }
}
