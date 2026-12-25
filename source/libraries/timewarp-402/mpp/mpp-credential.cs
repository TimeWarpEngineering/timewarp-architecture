#region Purpose
// Parses the MPP Payment credential a client sends on retry: the echoed challenge, the payer source, and the method payload.
#endregion

#region Design
// draft-httpauth-payment-01 section 5.2: the field value is "Payment " then base64url (no
// padding; padding is tolerated on read) of JSON {challenge, source?, payload}. The scheme token
// is case-insensitive. TryParse never throws on client input: a missing scheme, bad base64url,
// bad JSON, or a missing challenge or payload object returns null with a reason the host puts
// in a malformed-credential problem. The payload stays a JsonElement so each method reads its
// own shape (EVM authorization with signature). Encode builds the same field value for tests and clients.
#endregion

namespace TimeWarp.X402;

public sealed record MppCredential(MppChallenge MppChallenge, string? Source, JsonElement Payload)
{
  public static MppCredential? TryParse(string? headerValue, out string? reason)
  {
    reason = null;
    if (string.IsNullOrWhiteSpace(headerValue))
    {
      reason = "missing_credential";
      return null;
    }

    string trimmed = headerValue.Trim();
    int spaceIndex = trimmed.IndexOf(' ', StringComparison.Ordinal);
    if (spaceIndex <= 0 || !string.Equals(trimmed[..spaceIndex], MppHeaders.Scheme, StringComparison.OrdinalIgnoreCase))
    {
      reason = "not_payment_scheme";
      return null;
    }

    string token = trimmed[(spaceIndex + 1)..].Trim().TrimEnd('=');
    byte[] bytes;
    try
    {
      bytes = Base64Url.DecodeFromChars(token);
    }
    catch (FormatException)
    {
      reason = "credential_not_base64url";
      return null;
    }

    try
    {
      using var jsonDocument = JsonDocument.Parse(bytes);
      JsonElement rootJsonElement = jsonDocument.RootElement;
      if (rootJsonElement.ValueKind != JsonValueKind.Object
        || !rootJsonElement.TryGetProperty("challenge", out JsonElement challengeJsonElement)
        || !rootJsonElement.TryGetProperty("payload", out JsonElement payloadJsonElement)
        || payloadJsonElement.ValueKind != JsonValueKind.Object)
      {
        reason = "credential_missing_challenge_or_payload";
        return null;
      }

      var mppChallenge = MppChallenge.TryRead(challengeJsonElement);
      if (mppChallenge is null)
      {
        reason = "credential_challenge_incomplete";
        return null;
      }

      string? source = rootJsonElement.TryGetProperty("source", out JsonElement sourceJsonElement) && sourceJsonElement.ValueKind == JsonValueKind.String
        ? sourceJsonElement.GetString()
        : null;
      return new MppCredential(mppChallenge, source, payloadJsonElement.Clone());
    }
    catch (JsonException)
    {
      reason = "credential_not_json";
      return null;
    }
  }

  public static string Encode(MppChallenge mppChallenge, JsonObject payloadJsonObject, string? source = null)
  {
    ArgumentNullException.ThrowIfNull(mppChallenge);
    ArgumentNullException.ThrowIfNull(payloadJsonObject);
    JsonObject jsonObject = new()
    {
      ["challenge"] = mppChallenge.ToJsonObject(),
      ["payload"] = payloadJsonObject.DeepClone(),
    };
    if (source is not null)
    {
      jsonObject["source"] = source;
    }

    return MppHeaders.Scheme + " " + Base64Url.EncodeToString(Encoding.UTF8.GetBytes(JsonCanonicalizer.Canonicalize(jsonObject)));
  }
}
