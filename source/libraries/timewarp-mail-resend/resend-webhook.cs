#region Purpose
// Authenticate Svix delivery bytes before processing Resend preference events.
#endregion

#region Design
// The host passes the original body bytes and svix-id, svix-timestamp and svix-signature.
// A false result rejects delivery. Store errors propagate so the host can return a retryable failure.
// Rotating secrets can produce multiple space-separated signatures. Writes are idempotent.
#endregion

namespace TimeWarp.Mail.Resend;

public sealed class ResendWebhook(IOptions<ResendOptions> resendOptions,
  IEmailSuppressionStore emailSuppressionStore, IEmailOptOutStore emailOptOutStore)
{
  public async Task<bool> HandleAsync(ReadOnlyMemory<byte> rawBody, string svixId, string svixTimestamp,
    string svixSignature, CancellationToken cancellationToken = default)
  {
    if (!Verify(rawBody.Span, svixId, svixTimestamp, svixSignature))
    {
      return false;
    }

    using var jsonDocument = JsonDocument.Parse(rawBody);
    JsonElement root = jsonDocument.RootElement;
    string? eventType = root.GetProperty("type").GetString();
    JsonElement data = root.GetProperty("data");
    if (eventType == "contact.updated" && data.GetProperty("unsubscribed").GetBoolean())
    {
      await emailOptOutStore.OptOutAsync(data.GetProperty("email").GetString()!, cancellationToken).ConfigureAwait(false);
    }
    else if (eventType is "email.bounced" or "email.complained")
    {
      foreach (JsonElement recipient in data.GetProperty("to").EnumerateArray())
      {
        string address = recipient.GetString()!;
        if (eventType == "email.complained")
        {
          await emailSuppressionStore.RecordComplaintAsync(address, cancellationToken).ConfigureAwait(false);
        }
        else
        {
          bool permanent = data.GetProperty("bounce").GetProperty("type").GetString() == "Permanent";
          await emailSuppressionStore.RecordBounceAsync(address, permanent, cancellationToken).ConfigureAwait(false);
        }
      }
    }

    return true;
  }

  private bool Verify(ReadOnlySpan<byte> body, string id, string timestamp, string signatures)
  {
    long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
    if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(signatures) ||
        !long.TryParse(timestamp, NumberStyles.None, CultureInfo.InvariantCulture, out long seconds) ||
        seconds < now - 300 || seconds > now + 300)
    {
      return false;
    }

    string? secret = resendOptions.Value.WebhookSecret;
    if (secret?.StartsWith("whsec_", StringComparison.Ordinal) != true)
    {
      return false;
    }

    byte[] key = Convert.FromBase64String(secret[6..]);
    if (key.Length == 0)
    {
      return false;
    }

    using var incrementalHash = IncrementalHash.CreateHMAC(HashAlgorithmName.SHA256, key);
    incrementalHash.AppendData(Encoding.UTF8.GetBytes($"{id}.{timestamp}."));
    incrementalHash.AppendData(body);
    byte[] expected = incrementalHash.GetHashAndReset();
    Span<byte> supplied = stackalloc byte[32];
    foreach (string signature in signatures.Split(' ', StringSplitOptions.RemoveEmptyEntries))
    {
      if (signature.StartsWith("v1,", StringComparison.Ordinal) &&
          Convert.TryFromBase64Chars(signature.AsSpan(3), supplied, out int written) &&
          CryptographicOperations.FixedTimeEquals(expected, supplied[..written]))
      {
        return true;
      }
    }

    return false;
  }
}
