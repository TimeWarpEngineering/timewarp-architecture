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
    if (!SvixSignature.Verify(resendOptions.Value.WebhookSecret, rawBody.Span, svixId, svixTimestamp, svixSignature))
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
}
